using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WordRPG.Battle;
using WordRPG.Field;
using WordRPG.Game;
using WordRPG.Monsters;
using WordRPG.Words;

namespace WordRPG.UI
{
    // 필드 > 광산 보스 추격 (#324 사용자 '추격이 곧 보스전' — 턴제 전투 없음): 잠든 갉아먹지네 옆 [확인] → 대사 → 깨어나 쫓아옴 →
    // 보스 방 아래 추격 레일역 'c' 옆에 닿으면 저절로 광차에 탐 → 1페이즈 레일 추격(규칙 ChaseRun: 몇 초마다 단어 한 문제 — 맞히면 단어마이트로 천장이 무너져
    // 지네가 막힘 / 틀리면 바짝) → 끝 역 → 2·3페이즈 깊은 갱도(#327, FieldScreen.DeepChase) → 이기면 끝 역으로 돌아와 승리 (보상·보석은 전투와 같이 WinBoss).
    // 1페이즈에서 잡히면 벌점 없이 보스 방에서 바로 다시 (사용자). 지네 = ChaseCentipede(머리 자취를 마디가 따라옴), 배경 그늘 = ChaseGloom
    public partial class FieldScreen
    {
        private const float BossRunCellsPerSecond = 5f; // 필드에서 쫓아오는 빠르기 — 걷기(6.25칸/초)보다 조금 느림
        private const float BossWakeSeconds = 1.1f;     // 울부짖고 나서 쫓기 시작할 때까지
        private const float FieldCatchDistance = 1.1f;
        private const float FieldRunLimit = 30f;        // 너무 오래 달아나기만 하면 결국 잡힘 (초)

        private ChaseRun chase;
        private bool chaseRunning;
        private ChaseCentipede centipede; // 머리 자취를 마디가 따라오는 지네 (#327)
        private ChaseGloom gloom;         // 추격 동안 배경이 어두워짐 (#327)
        private Image chaseFill;
        private GameObject chaseBar;

        public bool IsChasing => chaseRunning;     // 테스트용
        public ChaseRun CurrentChase => chase;     // 레일 추격 중이면 (아니면 null)
        public int ChasesCaught { get; private set; }
        public int ChasesEscaped { get; private set; }
        public ChaseCentipede Centipede => centipede;  // 테스트용
        public Vector3 CentipedeWokeAt { get; private set; } // 깨어난 순간 머리 자리 (테스트용 — 자던 자리와 같은지)
        public float GloomStrength => gloom != null ? gloom.Strength : 0f;

        private IEnumerator BossChase(bool rematch)
        {
            var boss = area.Boss;
            var station = FindChaseStation();
            var bossCell = area.Map.BossPosition;
            if (boss == null || !station.HasValue || !bossCell.HasValue)
            {
                Debug.LogError("[FieldScreen] 추격 보스인데 맵에 추격 레일역 'c'나 보스 칸이 없음");
                yield break;
            }
            transitioning = true;
            chaseRunning = true;
            guide.Hide();
            bubble.Hide();
            if (moving) SnapPlayer();
            var startCell = walker.Position;

            // 자던 지네가 그 자리·그 모양·그 크기 그대로 깨어남 (#328 — 이긴 뒤 다시 하기면 보석 자리에서 나타남)
            bool sleptHere = bigBoss != null;
            if (bigBoss != null) bigBoss.SetActive(false);
            if (bossGem != null) bossGem.SetActive(false);
            bossBody = BossBody.None;
            var coilAt = sleptHere ? CoilCenter(boss, bossCell.Value) : new Vector3(bossCell.Value.x + 0.5f, bossCell.Value.y + 0.5f, 0f);
            StopChaseViews();
            centipede = ChaseCentipede.Create(transform, coilAt, Vector3.up, 9, coil: true); // 둘둘 말고 자던 모습 그대로 — 눈만 뜸
            centipede.Curled = true;
            centipede.Light = MineLight;
            var bossPos = centipede.Head;
            CentipedeWokeAt = bossPos;
            gloom = ChaseGloom.Create(transform, cam, ChaseGloomMine);
            BeginProwl();

            if (boss.BossLine.Length > 0)
            {
                bubble.Speak(centipede.HeadTransform, boss.Species.DisplayName, boss.BossLine, 3f);
                yield return WaitLine(3f);
            }
            if (boss.HeroLine.Length > 0)
            {
                bubble.Say(boss.HeroLine, 2.5f);
                yield return WaitLine(2.5f);
            }
            bubble.Hide();
            yield return WakeUp(); // 캄캄해짐 → 빨간 눈 → 얼굴이 덮치며 포효 (#341)
            centipede.Curled = false; // 다리를 펴고 일어남
            centipede.SetOrder(MineCentipedeOrder);
            centipede.Loom = 1f;
            Sound.PlayMusic(Music.BossChase); // 추격 전용 곡 (#330 사용자 — 예전엔 동굴 보스곡 · #341 멜로디 없는 공포 곡으로)
            StartCoroutine(ShakeCamera(0.8f, 0.18f));
            ShowToast("도망쳐! 아래 광차까지!", 2.2f);
            transitioning = false;

            // 필드 달아나기: 지네가 주인공이 지나간 자취를 따라옴
            float scale = Mathf.Max(0.01f, animationScale);
            var trail = new List<Vector3> { player.position };
            float elapsed = 0f, skitter = 0f;
            bool caught = false;
            while (true)
            {
                if (IsPanelOpen || inBattle)
                {
                    yield return null; // 가방 등을 여는 동안은 멈춤
                    continue;
                }
                elapsed += Time.unscaledDeltaTime;
                if ((player.position - trail[trail.Count - 1]).sqrMagnitude > 0.04f) trail.Add(player.position);
                if (elapsed > BossWakeSeconds * scale)
                {
                    // 멈칫하다 확 (#341) — 평균 빠르기는 그대로
                    float step = BossRunCellsPerSecond * (0.55f + 1.07f * ChaseProwl.Surge(elapsed / scale - BossWakeSeconds)) * Time.unscaledDeltaTime / scale;
                    while (step > 0f)
                    {
                        var to = trail[0];
                        var delta = to - bossPos;
                        float length = delta.magnitude;
                        if (length <= step)
                        {
                            bossPos = to;
                            step -= length;
                            if (trail.Count > 1) trail.RemoveAt(0);
                            else break;
                        }
                        else
                        {
                            bossPos += delta / length * step;
                            step = 0f;
                        }
                    }
                    if ((bossPos - player.position).magnitude < FieldCatchDistance || elapsed > FieldRunLimit * scale)
                    {
                        caught = true;
                        break;
                    }
                }
                centipede.MoveTo(bossPos);
                seenGap = (bossPos - player.position).magnitude;
                Feel(Time.unscaledDeltaTime / scale);
                Tremble();
                if (elapsed > BossWakeSeconds * scale) skitter = Skitter(skitter, Time.unscaledDeltaTime / scale, seenGap);
                if (!moving && IsBeside(walker.Position, station.Value)) break; // 레일역 옆 = 저절로 광차에
                yield return null;
            }
            if (caught)
            {
                yield return CaughtByBoss(startCell, null, station.Value);
                yield break;
            }
            yield return RailChase(boss, station.Value, bossPos, startCell, rematch);
        }

        private Vector2Int? FindChaseStation()
        {
            var map = area.Map;
            for (int y = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++)
                if (map.IsChaseStation(new Vector2Int(x, y))) return new Vector2Int(x, y);
            return null;
        }

        private static bool IsBeside(Vector2Int a, Vector2Int b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y) == 1;

        private IEnumerator RailChase(BossEncounter boss, Vector2Int station, Vector3 bossStart, Vector2Int startCell, bool rematch)
        {
            transitioning = true;
            guide.Hide();
            var path = MineRails.Ride(area.Map, station);
            var points = new List<Vector3> { CellCenter(station) };
            foreach (var cell in path) points.Add(CellCenter(cell));
            var dest = path[path.Count - 1];
            var cart = BeginCart(station, dest);
            chase = new ChaseRun(points.Count - 1);
            var back = (bossStart - points[0]).sqrMagnitude > 1e-4f ? (bossStart - points[0]).normalized : Vector3.up;
            ShowChaseBar(true);
            Sound.Play(Sfx.CartRumble);

            var books = Preemptive.QuizBooks(area.Words != null ? area.Words.Words : null,
                TrainingBooks().ConvertAll(b => (IReadOnlyList<WordEntry>)b.Words), session.Vocabulary);
            var quiz = books.Count > 0 ? PuzzleWords(books) : null;
            float scale = Mathf.Max(0.01f, animationScale), skitter = 0f, spark = 0.3f;
            var facing = walker.Facing;
            var lastCell = station;
            Vector3 bossPos = bossStart;
            float zoom = 0f;
            seenAlong = float.NegativeInfinity;
            while (!chase.Over)
            {
                if (preemptView.IsOpen)
                {
                    Sound.StopRolling(); // 문제를 푸는 동안은 멈춤 — 굴러가는 소리도
                    // …하지만 지네는 스르르 다가옴 (#341 — 보이기만, 거리 규칙은 그대로)
                    float near = Stalk(), creptTo = chase.Cart - Behind(near);
                    MoveCentipede(RailProwlPoint(points, creptTo, near, back), creptTo);
                    bossPos = centipede.Head;
                    Tremble();
                    yield return null;
                    continue;
                }
                if (chase.QuestionDue && quiz != null)
                {
                    AskChaseQuestion(quiz, () => bossPos);
                    yield return null;
                    continue;
                }
                Sound.PlayRolling(Sfx.CartRoll);
                float dt = Time.unscaledDeltaTime / scale;
                chase.Tick(dt);
                var (position, direction) = AlongPath(points, chase.Cart);
                facing = direction ?? facing;
                PlaceCart(cart, position, facing, PathPoint(points, chase.Cart - FieldFollower.Gap));
                zoom = Mathf.MoveTowards(zoom, 1f, dt * 1.2f);
                tilesAcrossOverride = Mathf.Lerp(tilesAcross, MineChaseAcross, Mathf.SmoothStep(0f, 1f, zoom));
                float seen = Prowl(chase.Gap, dt, chase.Stunned), along = chase.Cart - Behind(seen);
                MoveCentipede(RailProwlPoint(points, along, seen, back), along, ChaseRun.CartSpeed * 2.5f * dt);
                bossPos = centipede.Head;
                ClimbEffects(IsRock(bossPos), dt, ChaseFxOrder, 4);
                Tremble();
                UpdateChaseBar(chase.Gap, ChaseRun.MaxGap);
                var cellNow = new Vector2Int(Mathf.FloorToInt(position.x), Mathf.FloorToInt(position.y));
                if (cellNow != lastCell)
                {
                    lastCell = cellNow;
                    if (session.World.Reveal(area.AreaId, area.Map.Width, area.Map.Height, cellNow) > 0) minimap.Redraw();
                    RefreshDarkness();
                }
                skitter = Skitter(skitter, dt, onWall ? Mathf.Min(seen, SkitterGap) : seen);
                spark -= dt;
                if (spark <= 0f)
                {
                    spark = 0.4f;
                    StartCoroutine(FieldFx.Play(transform, position + new Vector3(0f, -0.35f, 0f), Fx.Spark, 0.5f, animationScale, 12,
                        tint: new Color(1f, 0.8f, 0.45f)));
                }
                yield return null;
            }

            if (chase.Caught)
            {
                yield return CaughtByBoss(startCell, cart, station, dest);
                yield break;
            }
            // 끝 역 — 마지막 단어마이트로 갱도 입구가 무너져 지네가 갇힘 (…처럼 보였는데, #327 사용자: 이것이 1페이즈)
            int correct = chase.Correct;
            Sound.StopRolling();
            Sound.Play(Sfx.CartStop);
            Sound.Play(Sfx.WordmiteBang);
            Sound.Play(Sfx.CentipedeRoar);
            StartCoroutine(SoundLater(Sfx.CaveIn, 0.25f)); // 펑 → 천장이 무너짐 '쿠구구구' (#328)
            StartCoroutine(FieldFx.Play(transform, bossPos, Fx.Explosion, 3.6f, animationScale, ChaseFxOrder, tint: new Color(1f, 0.85f, 0.65f)));
            for (int i = 0; i < 6; i++)
                StartCoroutine(FieldFx.Play(transform, bossPos + new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(-0.8f, 1.8f), 0f), Fx.Rock, 1.6f, animationScale, ChaseFxOrder));
            if (dread != null) dread.Calm();
            StartCoroutine(ShakeCamera(0.7f, 0.2f));
            yield return WaitUnscaled(0.5f);
            if (centipede != null) Destroy(centipede.gameObject);
            centipede = null;
            chase = null;

            // 2·3페이즈: 바닥이 무너져 더 깊은 갱도로 — 이길 때까지 (잡히면 그 페이즈 처음부터)
            deepCorrect = 0;
            yield return DeepChaseRun(boss, cart, bossPos, quiz);
            correct += deepCorrect;
            ChasesEscaped++;

            // 보상: 전투와 같은 셈 (보스 경험치·골드 + 맞힌 수) — 다시 하기는 경험치·골드만.
            // 깊은 갱도 막다른 곳에서 받음 (#328 사용자: 적을 처치하고 보상을 먹은 뒤 사다리로 올라감)
            var enemy = new MonsterInstance(boss.Species, boss.Level);
            var reward = BattleRewardCalculator.Calculate(new List<MonsterInstance> { enemy }, correct, battleConfig, rng, session.Hero.Level);
            if (rematch) reward = reward.WithoutItems();
            int levels = BattleRewardCalculator.Apply(reward, session.Hero, session.Inventory);
            if (session.PartyCompanion != null) BattleRewardCalculator.ApplyTo(reward, session.PartyCompanion);
            Sound.Play(Sfx.Victory);
            string name = boss.Species.DisplayName;
            string gained = $"경험치 +{reward.Exp} · {reward.Gold} 골드{(levels > 0 ? " · 레벨 업!" : "")}";
            transitioning = true;
            ShowToast($"{UiKit.WithJosa(name, "을", "를")} {(rematch ? "다시 " : "")}따돌렸다!\n{gained}", 3f);
            RefreshHud();
            yield return WaitLine(2.4f);

            // 사다리로 올라가 광산 끝 역 옆 구멍으로 나옴 (#328 사용자 — 이기면 1페이즈 끝 역으로는 #327 결정)
            yield return ClimbOutOfTunnel(cart);
            var back2 = deepFade != null ? deepFade : GateCutscene.Create(transform);
            deepFade = null;
            yield return back2.Fade(1f, 1f, 0f); // 사다리 꼭대기에서 검게 끝남 — 그대로
            ClearTunnel();
            StopChaseViews();
            EndCart(cart, station, dest, Direction.Right);
            ShowChaseBar(false);
            Sound.PlayMusic(AreaMusic);
            yield return RiseFromLadder(back2); // 구멍에서 올라옴 → "휴 다행이다"
            chaseRunning = false;
            transitioning = false;
            if (rematch)
            {
                Rematches++;
                SaveNow();
            }
            else WinBoss(); // 보석·성유물·사전·길 열림·돌아가기 — 전투로 이긴 것과 같이
            npcs.Refresh(area, session);
            RefreshHud();
        }

        private void AskChaseQuestion(TrainingQuizProvider quiz, System.Func<Vector3> bossAt)
        {
            var question = quiz.NextQuestion(QuizDirection.EnglishToMeaning);
            var look = new PreemptLook
            {
                Banner = "단어마이트!",
                BannerSub = "맞히면 뒤로 던져 천장을 무너뜨린다!",
                HitTitle = "펑!",
                HitSub = "천장이 무너져 지네가 막혔다!",
                MissTitle = "놓쳤다!",
                MissSub = "지네가 바짝 따라붙었다!",
                TimeoutSub = "시간 초과! 지네가 바짝 따라붙었다!",
                HitSound = Sfx.WordmiteBang,
                MissSound = Sfx.CentipedeGrowl,
                Slash = false
            };
            Vector2? Focus() => MarkPoint(centipede != null ? centipede.HeadTransform.position : bossAt()); // 과녁은 머리에
            Sound.PlayLoop(Sfx.FuseHiss); // 도화선 '치이이익' (#327)
            preemptView.Show(question, Preemptive.AnswerSeconds, index =>
            {
                Sound.StopLoop();
                bool correct = question.IsCorrect(index);
                quiz.SubmitAnswer(question, correct);
                if (chase == null) return;
                chase.Answer(correct);
                var at = bossAt();
                if (correct)
                {
                    // 무너지는 천장: 지네 앞에 폭발 + 돌덩이 · 펑 → '쿠구구구' (#328 사용자)
                    StartCoroutine(SoundLater(Sfx.CaveIn, 0.25f));
                    StartCoroutine(FieldFx.Play(transform, at + new Vector3(0f, 0.6f, 0f), Fx.Explosion, 2.8f, animationScale, ChaseFxOrder, tint: new Color(1f, 0.85f, 0.65f)));
                    for (int i = 0; i < 4; i++)
                        StartCoroutine(FieldFx.Play(transform, at + new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(-0.4f, 1.4f), 0f), Fx.Rock, 1.5f, animationScale, ChaseFxOrder));
                    StartCoroutine(ShakeCamera(0.4f, 0.14f));
                }
                else StartCoroutine(ShakeCamera(0.3f, 0.08f));
            }, Focus, TilePixels, 0, settings != null && settings.Vibration, look);
        }

        // 잡힘: 벌점 없이 보스 방에서 바로 다시 (사용자 결정) — 잠든 지네(또는 보석) 앞으로
        private IEnumerator CaughtByBoss(Vector2Int startCell, GameObject cart, Vector2Int station, Vector2Int? dest = null)
        {
            transitioning = true;
            ChasesCaught++;
            Sound.Play(Sfx.CentipedeGrowl);
            StartCoroutine(ShakeCamera(0.5f, 0.2f));
            ShowToast($"{area.Boss.Species.DisplayName}에게 잡혔다!", 2f);
            yield return Bitten(player.position); // 얼굴이 덮치고 턱이 콱 (#341)
            var cutscene = GateCutscene.Create(transform);
            yield return cutscene.Fade(0f, 1f, 0.2f * animationScale);
            EndBite();
            StopChaseViews();
            DropCart(cart);
            SetStationCart(station, true);
            if (dest.HasValue) SetStationCart(dest.Value, true);
            cameraFocus = null;
            ShowChaseBar(false);
            chase = null;
            walker.WarpTo(startCell);
            walker.Face(Direction.Up);
            SnapPlayer();
            session.World.SetPosition(area.AreaId, walker.Position);
            DrawBigBoss(area); // 잠든 지네(이긴 뒤면 보석)가 제자리에
            Sound.PlayMusic(AreaMusic);
            RefreshDarkness();
            RefreshNameTags();
            yield return cutscene.Fade(1f, 0f, 0.4f * animationScale);
            Destroy(cutscene.gameObject);
            chaseRunning = false;
            transitioning = false;
            interactCooldown = 0.6f;
            string hint = area.Boss.Species.GimmickHint;
            ShowToast("보스 방으로 돌아왔다 — 다시 도전해 보자" + (hint.Length > 0 ? $"\n{hint}" : ""), 4f);
        }

        private const float ChaseGloomMine = 0.75f; // 광산에서 쫓기는 동안 배경 그늘 (#327 사용자 '보스전에서는 배경이 더 어두워졌으면' · #341 더 어둡게)

        // 그 자리가 바위벽인지 (지네가 벽을 타는 중)
        private bool IsRock(Vector3 at) => area.Map.Get(new Vector2Int(Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.y))) == FieldTile.Wall;

        // 쫓아오는 지네·그늘·도화선·굴러가는 소리를 치움
        private void StopChaseViews()
        {
            if (centipede != null) Destroy(centipede.gameObject);
            centipede = null;
            if (gloom != null) Destroy(gloom.gameObject);
            gloom = null;
            EndProwl();
            tilesAcrossOverride = null;
            Sound.StopLoop();
            Sound.StopRolling();
        }

        // 바짝 따라붙으면 지네 다리 '사사삭' (#328 — 빠진 효과음): 남은 시간을 돌려줌
        private float Skitter(float left, float dt, float gap)
        {
            if (gap > SkitterGap) return 0f;
            left -= dt;
            if (left > 0f) return left;
            Sound.Play(Sfx.CentipedeSkitter);
            return Mathf.Lerp(0.5f, 0.24f, ChaseProwl.Dread(gap)); // 가까울수록 촘촘히 (#341)
        }

        private const float SkitterGap = 5f; // 화면에 보이는 거리 (#341 — 예전 3칸)

        private IEnumerator SoundLater(Sfx effect, float seconds)
        {
            yield return WaitUnscaled(seconds);
            Sound.Play(effect);
        }

        // 화면 아래쪽 거리 막대: 지네와 멀수록 길고 가까우면 빨강
        private void ShowChaseBar(bool show)
        {
            if (!show)
            {
                if (chaseBar != null) Destroy(chaseBar);
                chaseBar = null;
                return;
            }
            if (chaseBar != null) return;
            // 알림(0.29~) 아래 · 스틱 위 — 광차에 탄 동안은 스틱을 안 씀. 위쪽은 미니맵·메뉴와 겹치고, 가운데는 지네와의 사이를 가림
            var panel = UiKit.RoundPanel("ChaseBar", hudRoot, Palette.Scrim, UiKit.RadiusMd, 0.08f, 0.222f, 0.92f, 0.282f);
            panel.raycastTarget = false;
            chaseBar = panel.gameObject;
            var label = UiKit.Display(UiKit.OneLine(UiKit.Label("Label", panel.transform, $"{UiKit.WithJosa(area.Boss.Species.DisplayName, "과", "와")}의 거리", 34, Palette.Text,
                0.04f, 0.52f, 0.96f, 0.98f)));
            label.raycastTarget = false;
            var track = UiKit.Panel("Track", panel.transform, Palette.Track, 0.04f, 0.14f, 0.96f, 0.46f);
            track.raycastTarget = false;
            chaseFill = UiKit.Panel("Fill", track.transform, Palette.Gold);
            chaseFill.raycastTarget = false;
            if (chase != null) UpdateChaseBar(chase.Gap, ChaseRun.MaxGap);
        }

        private void UpdateChaseBar(float gap, float maxGap)
        {
            if (chaseFill == null) return;
            float k = Mathf.Clamp01(gap / Mathf.Max(0.1f, maxGap));
            chaseFill.rectTransform.anchorMax = new Vector2(k, 1f);
            chaseFill.color = gap < 3f ? Palette.Bad : Palette.Gold;
        }
    }
}
