using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using WordRPG.Battle;
using WordRPG.Field;
using WordRPG.Game;
using WordRPG.Heroes;
using WordRPG.Items;
using WordRPG.Monsters;
using WordRPG.Words;

namespace WordRPG.UI
{
    // 필드 > 전투: 조우 → 전투 화면을 덮고 결과 처리, 보스를 이긴 뒤(시작 지점·길 열림 연출), 지면 다시 일어남, 수련
    public partial class FieldScreen
    {
        private IEnumerator Encounter(List<MonsterInstance> enemies = null, string intro = null, bool boss = false, bool rematch = false)
        {
            transitioning = true;
            // #251 사용자: 튜토리얼이 나오는 중에 전투에 들어가면 이상해짐 — 안내·말풍선을 치움. 못 끝낸 안내는 본 것으로 치지 않아 전투 뒤 그 상황에서 다시 나옴
            guide.Hide();
            bubble.Hide();
            Sound.Play(Sfx.Encounter);
            Sound.PlayBattleMusic(area.Theme, boss);
            flash.gameObject.SetActive(true);
            float duration = 0.4f * animationScale;
            for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
            {
                float k = t / duration;
                flash.color = new Color(1, 1, 1, Mathf.PingPong(k * 3f, 1f) * 0.85f);
                yield return null;
            }
            flash.gameObject.SetActive(false);

            enemies = enemies ?? area.Encounters.Roll(rng);
            transitioning = false;
            inBattle = true;
            bossBattle = boss;
            rematchBattle = rematch;
            HideToast();
            // 깜깜한 곳 = 어두운 지역인데 반딧돌을 다 밝히지 않음 (#310 파묻두더지: 아군이 아무나 때림 / 다 밝혔으면 두더지가 눈부심 — BattleEngine.ArenaDark)
            bool arenaDark = FieldDarkness.IsDark(area.Theme) && !GlowStones.AllLit(area, session.World);
            battle.BeginBattle(enemies, area.Words, OnBattleFinished, intro, area.Theme, boss, rematch, arenaDark);
        }

        private Music AreaMusic => ThemeLooks.Of(area.Theme).Music; // 테마 표 (#118)

        // 이기면 보상(보스면 길 열림 등), 지면 시작 지점에서 다시 일어남, 도망치면 (#53) 그 자리 그대로
        private void OnBattleFinished(BattlePhase outcome)
        {
            bool won = outcome == BattlePhase.Victory;
            inBattle = false;
            guide.Hide(); // 전투 안에서 띄운 안내가 필드에 남지 않게 (#251)
            var foughtRoamer = battleRoamer;
            battleRoamer = null;
            if (foughtRoamer != null && roaming != null)
            {
                if (won)
                {
                    roaming.Defeat(foughtRoamer);
                    roamerViews.Remove(foughtRoamer);
                }
                else roaming.Stun(foughtRoamer); // 도망쳤거나 져서 시작 지점으로 — 잠깐 멈춰 거리를 벌림
            }
            roaming?.Calm(); // 어떤 전투든 끝나면 2초 동안 주변 몬스터가 새로 알아채지 않음 (#123 — 풀숲 전투 뒤 바로 덮치지 않게)
            RefreshPreemptBooks();
            Sound.PlayMusic(AreaMusic);
            encounterCounter.Reset();
            bool wasBoss = bossBattle;
            bossBattle = false;
            bool wasRematch = rematchBattle;
            rematchBattle = false;
            if (won && wasRematch)
            {
                // 다시 싸운 보스 (#236): 보상은 결산의 경험치·골드뿐 — 길·성유물·사전은 이미 받음
                Rematches++;
                ShowToast($"{UiKit.WithJosa(area.Boss.Species.DisplayName, "을", "를")} 다시 물리쳤다!", 2.5f);
                RefreshHud();
                if (ReviewPrompt.Due(area, session)) StartCoroutine(WhileAfterBoss(AskForReview(area))); // 전에 이긴 사람(예전 세이브)은 아직 안 물어봤음
                return;
            }
            // #124 처음 시작 흐름: 첫 승리 뒤 목표(까먹대왕)를 한 번
            if (won && !wasBoss && heroSetup && !session.Tutorials.Has(TutorialProgress.Goal)) StartCoroutine(GoalReminder());

            if (won && wasBoss) WinBoss();
            else if (outcome == BattlePhase.Defeat)
            {
                // 패배: 전투 화면이 이미 주인공을 회복시켰다. 이 지역의 시작 위치로 돌아간다
                walker.WarpTo(walker.Map.Start);
                SnapPlayer();
                RefreshNameTags();
                session.World.SetPosition(area.AreaId, walker.Position);
                SaveNow();
                StartCoroutine(Respawn($"{area.DisplayName} 시작 지점으로 돌아왔다. HP가 회복되었다!"));
            }
            npcs.Refresh(area, session); // 보스를 이겼거나 단어를 찾았으면 말이 되돌아옴 (#209)
            RefreshHud();
        }

        // 보스를 처음 이겼을 때 (전투 · 광산 추격 #324): 보석·성유물·보상 아이템·사전 → 길 열림·배웅·돌아가기
        private void WinBoss()
        {
            session.World.MarkBossDefeated(area.BossId);
            var bossCell = walker.Map.BossPosition.Value;
            tilemap.SetTile(new Vector3Int(bossCell.x, bossCell.y, 0), TileFor(FieldTile.Boss, true));
            DrawBigBoss(area); // 크게 서 있던 보스도 사라짐 (#233)
            SetUpSkull(); // 의학 용어면 보석 옆에 힐끔해골 (#281)
            var lectern = walker.Map.Find(FieldTile.Lectern);
            if (lectern.HasValue && area.HasDictionary)
                tilemap.SetTile(new Vector3Int(lectern.Value.x, lectern.Value.y, 0), TileFor(FieldTile.Lectern, true));
            minimap.Redraw();
            BuildNameTags(); // '의 기억 · 다시 싸우기' (#251·#255)
            RefreshNameTags();
            string name = area.Boss.Species.DisplayName;
            var relic = session.GrantRelic(area.Boss.RewardRelic);
            var rewardItem = area.Boss.RewardItem; // 기술문서 등
            if (rewardItem != null) session.Inventory.Add(rewardItem);
            SaveNow();
            string message = relic != null
                ? $"★ {UiKit.WithJosa(name, "을", "를")} 물리쳤다!\n성유물 '{relic.Data.DisplayName}' 획득 — {RelicHint(relic)}"
                : $"★ {UiKit.WithJosa(name, "을", "를")} 물리쳤다!\n{area.DisplayName}에 잊혀진 기억이 돌아왔다";
            if (rewardItem != null) message += $"\n{rewardItem.DisplayName} 획득!";
            if (area.HasDictionary) message += $"\n쉼터 받침대에 {UiKit.WithJosa(area.DictionaryName, "이", "가")} 놓였다";
            // 이 보스가 여는 출입구가 있으면 카메라가 가서 보여 준다 → 기술 배우기 → 시작 지점으로 돌아갈지 묻기
            var gates = database != null ? FieldArea.GatesOpenedBy(area, database.Areas) : new List<AreaGate>();
            StartCoroutine(WhileAfterBoss(AfterBossVictory(message, gates, rewardItem != null && rewardItem.IsSkillDocument ? rewardItem : null)));
        }

        // 보스를 이긴 뒤 (#60 사용자 요청): 승리 알림(또는 길 열림 연출) → 기술문서를 받았으면 배우기 →
        // "시작 지점으로 돌아갈까요?" — 보스 방은 대개 지역 맨 끝이라 걸어서 돌아가는 수고를 덜어 준다
        private IEnumerator AfterBossVictory(string message, List<AreaGate> gates, ItemData document)
        {
            var bossArea = area;
            if (gates.Count > 0) yield return RevealGates(gates, message);
            else
            {
                transitioning = true; // 이 소식·말을 보는 동안 [확인]은 넘기기만 (#251 사용자: 막 누르면 다른 것이 눌려 이상하게 넘어감)
                ShowToast(message, 4.5f);
                yield return WaitLine(2.5f); // 받은 성유물·사전 소식을 먼저 읽게
                transitioning = false;
            }
            string afterLine = bossArea.Boss.AfterLine; // 되찾은 것 + 다음 단서 한 줄 (#207)
            if (afterLine.Length > 0 && area == bossArea)
            {
                bossAfterLineSaidIn = area.AreaId; // 곧바로 보석에 부딪혀도 다시 안 나옴 (#288)
                transitioning = true;
                bubble.Say(afterLine, BossAfterLineSeconds);
                yield return WaitLine(BossAfterLineSeconds);
                if (lineSkipped) bubble.Hide();
                transitioning = false;
            }
            var seer = area == bossArea ? BossSeer() : null; // 그 지역 인물이 배웅 (#234 숲 나무꾼) — 기술 배우기·돌아가기 묻기 전에
            if (seer != null) yield return BossCutscene(seer, gates);
            if (document != null && !session.Hero.Knows(document))
            {
                OfferDocument(document);
                while (learnView.IsOpen) yield return null;
            }
            while (inBattle || transitioning || IsPanelOpen) yield return null;
            // 서고 보스 뒤엔 초원 시작 지점으로 (#232 사용자: 던전을 깨고 돌아가면 당연히 마을 — 어르신 샘 이야기도 거기서)
            var home = bossArea.ReturnAfterBoss;
            if (area == bossArea && !(home == area && walker.Position == walker.Map.Start)) // 이미 다른 지역이나 시작 지점이면 묻지 않음
                returnDialog.Show(BossDefeatedTitle, $"{home.DisplayName} 시작 지점으로 돌아갈까요?", "돌아가기", false,
                    () => StartCoroutine(ReturnToStart(home)), "star_full", "여기 있기");
            if (ReviewPrompt.Due(bossArea, session)) yield return AskForReview(bossArea); // 물을 때만 기다림 — 괜히 한 프레임 늦추면 그 사이 걸어가서 '돌아갈까요?'가 걸음 도중에 뜸
        }

        // 후기 (#252·#254 사용자): 보스를 이긴 소식과 돌아가기 묻기까지 다 끝난 뒤 애플 기본 창을 한 번 — 창끼리 겹치지 않게. 규칙 = ReviewPrompt
        private IEnumerator AskForReview(FieldArea bossArea)
        {
            while (inBattle || transitioning || IsPanelOpen) yield return null;
            if (!ReviewPrompt.Due(bossArea, session)) yield break;
            session.World.MarkEvent(ReviewPrompt.EventId);
            SaveNow();
            ReviewPrompt.NativeRequest();
        }

        private const string BossDefeatedTitle = "보스를 물리쳤다!";
        private const float BossAfterLineSeconds = 4.5f; // 승리 뒤 글이 머리 위에 머무는 시간

        // 시작 지점으로: 어두워짐 + 문 소리 → 시작 지점에 정면으로 서서 밝아짐
        private IEnumerator ReturnToStart(FieldArea home)
        {
            transitioning = true;
            ReturnsToStart++;
            Sound.Play(Sfx.Door);
            bubble.Hide();
            var cutscene = GateCutscene.Create(transform);
            yield return cutscene.Fade(0f, 1f, 0.35f * animationScale);
            if (home != null && home != area)
            {
                EnterArea(home, home.Map.Start); // 다른 지역(서고 → 초원)의 시작 지점
                walker.Face(Direction.Down);
                SnapPlayer();
            }
            else
            {
                walker.WarpTo(walker.Map.Start);
                walker.Face(Direction.Down);
                SnapPlayer();
                if (session.World.Reveal(area.AreaId, walker.Map.Width, walker.Map.Height, walker.Position) > 0)
                {
                    minimap.Redraw();
                    RefreshDarkness();
                }
            }
            RefreshNameTags();
            session.World.SetPosition(area.AreaId, walker.Position);
            SaveNow();
            UpdateCamera();
            yield return cutscene.Fade(1f, 0f, 0.35f * animationScale);
            Destroy(cutscene.gameObject);
            transitioning = false;
            ShowToast($"{area.DisplayName} 시작 지점으로 돌아왔다");
        }

        // 지고 나서 시작 지점에서 다시 일어나는 연출: 어둠이 걷힘 → 쓰러진 주인공이 발밑 빛 고리 속에 나타남 + 소리 →
        // 반짝이와 함께 쓰러짐 → 웅크림 → 서기 (팩의 '쓰러짐' 그림을 거꾸로 — #51 사용자 요청). 빛 효과는 #43 그대로
        private IEnumerator Respawn(string message)
        {
            transitioning = true;
            RespawnsPlayed++;
            var cutscene = GateCutscene.Create(transform);
            yield return cutscene.Fade(1f, 1f, 0f);
            var home = player.position;
            walker.Face(Direction.Down);
            playerRenderer.sprite = PlayerArt.Pose(PlayerPose.Dead);
            playerRenderer.color = new Color(1f, 1f, 1f, 0f);
            UpdateCamera();
            yield return cutscene.Fade(1f, 0f, 0.5f * animationScale);

            // 빛 고리 속에 쓰러진 채로 나타남
            Sound.Play(Sfx.Respawn);
            // 빛 고리는 주인공 뒤에 (쓰러진 모습이 빛에 가리지 않게), 반짝이는 앞에
            StartCoroutine(FieldFx.Play(transform, home, Fx.Heal, 2.6f, animationScale * 1.5f, 9));
            float appear = 0.45f * animationScale;
            for (float t = 0f; t < appear; t += Time.unscaledDeltaTime)
            {
                playerRenderer.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t / Mathf.Max(0.0001f, appear)));
                yield return null;
            }
            playerRenderer.color = Color.white;
            StartCoroutine(FieldFx.Play(transform, home + Vector3.up * 0.35f, Fx.Sparkle, 1.9f, animationScale * 1.3f, 12));
            yield return WaitUnscaled(0.35f);

            // 거꾸로 돌린 쓰러짐: 웅크림 → 서기
            playerRenderer.sprite = PlayerArt.Pose(PlayerPose.Crouch);
            SawRespawnPose = true;
            yield return WaitUnscaled(0.25f);
            playerRenderer.sprite = PlayerArt.Get(Direction.Down, 0);
            player.position = home;
            yield return WaitUnscaled(0.35f);
            Destroy(cutscene.gameObject);
            transitioning = false;
            ShowToast(message);
        }

        // ------------------------------------------------------------------ 길 열림 연출

        // 승리 알림을 잠깐 보여 준 뒤, 열린 출입구마다: 어두워짐 → 그 지역의 출입구 앞으로 카메라 이동 →
        // 막힌 덤불이 흔들리며 사라지고 '열렸다!' → 어두워짐 → 원래 자리로
        private IEnumerator RevealGates(List<AreaGate> gates, string victoryMessage)
        {
            transitioning = true;
            revealingGate = true;
            ShowToast(victoryMessage, 30f);
            yield return WaitUnscaled(2.4f);
            HideToast();

            foreach (var gate in gates) yield return RevealGate(gate);

            revealingGate = false;
            transitioning = false;
            var last = gates[gates.Count - 1];
            string target = last.Exit.Target != null ? last.Exit.Target.DisplayName : "새 지역";
            ShowToast($"{last.Area.DisplayName}에서 {UiKit.WithJosa(target, "으로", "로")} 가는 길이 열렸다!", 4f);
        }

        private IEnumerator RevealGate(AreaGate gate)
        {
            var cutscene = GateCutscene.Create(transform);
            yield return cutscene.Fade(0f, 1f, 0.35f * animationScale);

            // 그 지역을 그려 두고 (이 출입구만 아직 잠긴 모습으로) 카메라를 출입구 조금 앞에서 출발
            hudCanvas.enabled = false;
            player.gameObject.SetActive(false);
            DrawTiles(gate.Area, cell => cell == gate.Cell || IsDoorLocked(gate.Area, cell));
            var gateCenter = CellCenter(gate.Cell);
            var approach = ApproachDirection(gate.Area.Map, gate.Cell);
            // 출입구는 대개 맵 끝에 있으므로 카메라는 출입구보다 몇 칸 안쪽을 비춘다 (맵 밖 빈 곳이 덜 보이게).
            // 동굴 입구는 맵 가운데의 큰 그림이라 그림 한가운데를 비춘다 (#244 사용자)
            bool lift = gate.Area.Map.Get(gate.Cell) == FieldTile.Lift; // 광산 도르래 승강기 (#324) — 벽에 붙은 큰 그림이라 그림을 비춤
            var focus = gate.Area.Map.IsCaveMouth(gate.Cell) ? CaveMouthMiddle(gate.Cell) : lift ? gateCenter + Vector3.up * 0.5f : gateCenter - approach * 3f;
            cameraFocus = focus - approach * 4f;
            cutscene.ShowLetterbox(gate.Area.DisplayName);
            yield return cutscene.Fade(1f, 0f, 0.35f * animationScale);

            // 카메라가 천천히 출입구로
            float pan = 1.2f * animationScale;
            var from = cameraFocus.Value;
            for (float t = 0; t < pan; t += Time.unscaledDeltaTime)
            {
                cameraFocus = Vector3.Lerp(from, focus, Mathf.SmoothStep(0f, 1f, t / pan));
                yield return null;
            }
            cameraFocus = focus;
            yield return WaitUnscaled(0.4f);

            // 덤불이 흔들리다가 연기와 함께 사라짐 → 열린 출입구
            Sound.PlayJingle(Sfx.GateOpen);
            float shake = 0.6f * animationScale;
            for (float t = 0; t < shake; t += Time.unscaledDeltaTime)
            {
                cameraFocus = focus + new Vector3(Mathf.Sin(t * 70f), Mathf.Cos(t * 55f), 0f) * 0.08f;
                yield return null;
            }
            cameraFocus = focus;
            UpdateCamera();
            StartCoroutine(cutscene.PlaySmoke(cam, gateCenter, animationScale));
            if (lift)
            {
                Sound.Play(Sfx.LiftCreak); // 승강기는 그림 그대로 — 도르래가 삐걱 풀리며
                WakeLiftWheel(gate.Cell);  // 바퀴가 돌기 시작했다가 천천히 멈춤 (#334 사용자)
            }
            else tilemap.SetTile(new Vector3Int(gate.Cell.x, gate.Cell.y, 0), DoorTile(gate.Area, gate.Cell, false));
            string target = gate.Exit.Target != null ? gate.Exit.Target.DisplayName : "새 지역";
            cutscene.ShowBanner(lift ? $"{UiKit.WithJosa(target, "으로", "로")} 내려가는 승강기가 움직인다!" : $"{UiKit.WithJosa(target, "으로", "로")} 가는 길이 열렸다!");
            lastGateBanner = cutscene.BannerText;
            lastGateCamera = cam.transform.position;
            revealedGates.Add(gate);
            yield return WaitUnscaled(2.2f);

            // 원래 자리로
            yield return cutscene.Fade(0f, 1f, 0.35f * animationScale);
            cameraFocus = null;
            cutscene.HideLetterbox();
            DrawTiles(area, IsDoorLocked);
            BuildNameTags();
            RefreshNameTags();
            player.gameObject.SetActive(true);
            hudCanvas.enabled = true;
            UpdateCamera();
            yield return cutscene.Fade(1f, 0f, 0.35f * animationScale);
            Destroy(cutscene.gameObject);
        }

        // 동굴 입구 그림의 눈에 보이는 부분 한가운데: 그림은 3×3칸이고 칸 아래쪽에서 위로 놓이며, 맨 아래 반 칸은 투명
        private static Vector3 CaveMouthMiddle(Vector2Int door) => new Vector3(door.x + 0.5f, door.y + 1.75f, 0f);

        // 출입구로 걸어 들어가는 방향 (출입구 옆 걸을 수 있는 칸 → 출입구). 카메라가 그 길을 따라 다가간다
        private static Vector3 ApproachDirection(FieldMap map, Vector2Int door)
        {
            foreach (var direction in new[] { Direction.Left, Direction.Down, Direction.Right, Direction.Up })
            {
                var from = door - direction.ToOffset();
                if (map.IsWalkable(from)) return new Vector3(direction.ToOffset().x, direction.ToOffset().y, 0f);
            }
            return Vector3.up;
        }

        // ------------------------------------------------------------------ 수련 (#44)

        // 수련할 단어장: 모든 지역의 단어장 (도감 속 단어). GameDatabase가 없으면(테스트) 지금 지역만
        private List<WordDatabase> TrainingBooks()
        {
            var books = new List<WordDatabase>();
            if (database != null)
                foreach (var candidate in database.Areas)
                    if (candidate != null && candidate.Words != null && !books.Contains(candidate.Words)) books.Add(candidate.Words);
            if (!books.Contains(area.Words)) books.Insert(0, area.Words);
            return books;
        }

        // 필드 문제(이정표·석판·반딧돌)가 같이 쓰는 '이미 본 단어 한 바퀴' (#290 사용자: 이정표에 같은 단어가 또 나옴).
        // 문제를 열 때마다 새로 만들면 바퀴가 처음부터라 다른 이정표·석판에 같은 단어가 또 나왔음 → 본 단어를 한 바퀴 다 낼 때까지 겹치지 않게.
        // 문제를 낼 단어장(Preemptive.QuizBooks — 지역이 바뀌면 달라짐)이나 세션이 바뀔 때만 새로 (앱을 다시 켜면 처음부터, 세이브 칸 없음)
        private TrainingQuizProvider puzzleWords;
        private List<IReadOnlyList<WordEntry>> puzzleBooks;
        private VocabularyProgress puzzleVocabulary;

        private TrainingQuizProvider PuzzleWords(List<IReadOnlyList<WordEntry>> books)
        {
            bool same = puzzleWords != null && puzzleVocabulary == session.Vocabulary && puzzleBooks.Count == books.Count;
            for (int i = 0; same && i < books.Count; i++) same = ReferenceEquals(puzzleBooks[i], books[i]);
            if (!same)
            {
                puzzleWords = new TrainingQuizProvider(books, session.Vocabulary, battle.MasteryRules, TrainingMode.All, rng);
                puzzleBooks = books;
                puzzleVocabulary = session.Vocabulary;
            }
            return puzzleWords;
        }

        private MonsterSpecies TrainingDummy()
        {
            if (database == null) return null;
            foreach (var monster in database.Monsters)
                if (monster != null && monster.IsTrainingDummy) return monster;
            return null;
        }

        private void OpenTraining()
        {
            if (!CanOpenMenu) return;
            ClearBadge(MenuBadges.Training);
            var books = TrainingBooks().ConvertAll(b => b.Words);
            var (discovered, wrong) = TrainingQuizProvider.Count(books, session.Vocabulary);
            trainingView.Show(discovered, wrong);
        }

        private void StartTraining(TrainingMode mode)
        {
            var dummy = TrainingDummy();
            if (dummy == null || inBattle || transitioning)
            {
                ShowToast("수련장을 준비하고 있어요");
                return;
            }
            inBattle = true;
            HideToast();
            Sound.PlayBattleMusic(area.Theme);
            battle.BeginTraining(dummy, TrainingBooks(), area.Words, mode, OnTrainingFinished, area.Theme);
        }

        private void OnTrainingFinished()
        {
            inBattle = false;
            Sound.PlayMusic(AreaMusic);
            SaveNow();
            RefreshHud();
        }
    }
}
