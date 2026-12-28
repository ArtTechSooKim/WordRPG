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
    // 필드 > 장소: [확인]으로 쓰는 것들 — 보스 방 문·열쇠·사전 받침대·보스 도전·보물상자·기술문서·회복의 샘, 정식판 안내(출입구)
    public partial class FieldScreen
    {
        // 정식판이 필요한 지역(숲)으로 가는 출입구인데 아직 안 샀는지 (#40)
        private bool IsPaywalled(Vector2Int cell)
        {
            if (entitlements == null || entitlements.HasFullVersion) return false;
            var target = area.GetExit(cell)?.Target;
            return target != null && target.RequiresFullVersion;
        }

        // 정식판 안내 (Figma '필드 — 정식판 안내 (#40)'). 사면 바로 그 출입구로 들어갈 수 있다
        private void ShowPaywall(Vector2Int cell)
        {
            paywallArmed = false;
            var target = area.GetExit(cell).Target;
            paywall.Show(store, entitlements, OfferFor(target, database), () => ShowUnlocked(target));
        }

        // 설정 > 정식판 (#63): 정식판이 필요한 지역(지금은 숲)의 안내를 어디서든 띄운다
        private void OpenFullVersionOffer(FieldArea target) =>
            paywall.Show(store, entitlements, OfferFor(target, database), () => ShowUnlocked(target));

        // 정식판이 열린 알림 + 그때 받은 특전 (#233)
        private void ShowUnlocked(FieldArea target)
        {
            string gift = TakeGiftNotice();
            ShowToast($"정식판이 열렸어요! 이제 {UiKit.WithJosa(target.DisplayName, "으로", "로")} 들어갈 수 있어요." + (gift.Length > 0 ? "\n" + gift : ""),
                gift.Length > 0 ? 4.5f : 3f);
        }

        // 정식판이 필요한 지역: 게임 데이터에서 (없으면 지금 지역의 출입구가 이어지는 곳에서)
        private FieldArea FullVersionArea()
        {
            var first = PaywallOffer.FirstFullVersionArea(database != null ? database.Areas : null); // 이야기 순서로 가장 앞 (#233)
            if (first != null) return first;
            foreach (var exit in area.Exits)
                if (exit.Target != null && exit.Target.RequiresFullVersion) return exit.Target;
            return null;
        }

        private static PaywallOffer OfferFor(FieldArea target, GameDatabase gameDatabase) => PaywallOffer.For(target, gameDatabase);

        // 보스 방 문 (#76, 사용자가 정한 말): 열쇠가 없으면 / 단어가 모자라면 주인공 혼잣말, 다 갖췄으면 문이 열린다
        private void KnockGate()
        {
            switch (BossGate.State(area, session))
            {
                case BossGateState.NeedKey:
                    bubble.Say("열쇠가 필요한 것 같다", 3f);
                    break;
                case BossGateState.NeedStones:
                    bubble.Say("반딧돌을 모두 밝히면 열릴 것 같다", 3.5f,
                        $"반딧돌 {GlowStones.LitCount(area, session.World)} / {GlowStones.Stones(area).Count}");
                    break;
                case BossGateState.NeedSignposts: // #291
                    bubble.Say("문 너머 길도 뒤섞여 있다…\n이정표를 모두 바로잡아야 할 것 같다", 3.5f,
                        $"이정표 {Signposts.FixedCount(area, session.World)} / {Signposts.All(area).Count}");
                    break;
                case BossGateState.NeedWords:
                    bubble.Say("보스를 상대하려면 새로운 단어로 힘을 모아야해", 4f,
                        $"{area.Words.RegionName} 단어 {BossGate.WordsFound(area, session)} / {area.BossGateWords}");
                    break;
                case BossGateState.Ready:
                    if (!BossGate.TryOpen(area, session)) return;
                    foreach (var gate in BossGate.Cells(area))
                    {
                        tilemap.SetTile(new Vector3Int(gate.x, gate.y, 0), TileFor(FieldTile.Gate, true));
                        StartCoroutine(FieldFx.Play(transform, CellCenter(gate), Fx.Sparkle, 1.3f, animationScale, 12));
                    }
                    Sound.PlayJingle(Sfx.GateOpen);
                    ShowToast("보스 방 문이 열렸다!", 2.5f);
                    AfterFieldChange();
                    break;
            }
        }

        // 열쇠 받침대 'K' (#76): 처음 [확인]하면 열쇠를 얻고 빈 받침대가 된다
        private void TakeKey(Vector2Int cell)
        {
            if (!BossGate.TakeKey(area, session))
            {
                ShowToast("빈 받침대다.");
                return;
            }
            tilemap.SetTile(new Vector3Int(cell.x, cell.y, 0), TileFor(FieldTile.Key, true));
            Sound.Play(Sfx.Evolve);
            ShowToast($"{UiKit.WithJosa(area.BossKey.DisplayName, "을", "를")} 찾았다!\n" +
                (BossGate.AllSignpostsFixed(area, session) ? "보스 방 문을 열 수 있을 것 같다" : "남은 이정표도 바로잡아야 할 것 같다"), 3f); // #291
            AfterFieldChange();
        }

        // 문·열쇠처럼 맵 상태가 바뀐 뒤: 미니맵·이름표·목표 한 줄·메뉴 점을 다시 그리고 저장
        private void AfterFieldChange()
        {
            minimap.Redraw();
            RefreshNameTags();
            RefreshObjective();
            RefreshBadges();
            SaveNow();
            RefreshHud();
        }

        // 사전 받침대 (#45): 보스를 물리쳤으면 하루 한 번 읽고 이 지역 단어 하나를 발견.
        // 창 없이 주인공 머리 위 말풍선으로 (#46, 사용자 요청)
        private void ReadDictionary()
        {
            var now = LocalClock();
            var read = BossDictionary.Read(area, session, now, now.ToUniversalTime(), rng);
            switch (read.Outcome)
            {
                case DictionaryReadOutcome.Locked:
                    string boss = area.Boss != null && !BossReveal.IsUnseen(area, session.World) ? UiKit.WithJosa(area.Boss.Species.DisplayName, "을", "를") : "보스를"; // 못 본 보스는 이름을 안 부름 (#346)
                    bubble.Say($"빈 받침대다.\n{boss} 물리치면 무언가 놓일 것 같다.", 4f);
                    break;
                case DictionaryReadOutcome.AlreadyReadToday:
                    bubble.Say("오늘 책은 충분히 읽은 것 같다.", 4f, "내일 다시 읽을 수 있어요 (밤 12시에 바뀜)");
                    break;
                case DictionaryReadOutcome.AllDiscovered:
                    bubble.Say($"{area.DictionaryName}의 단어를 모두 발견했다!", 3f);
                    break;
                case DictionaryReadOutcome.Discovered:
                    StartCoroutine(SpeakDictionaryWord(read.Word));
                    break;
                default:
                    bubble.Say("빈 받침대다.", 3f);
                    break;
            }
        }

        // '.' → '..' → '...' → '!' 풍선 (그동안은 움직일 수 없음) → 새 단어 말풍선 (움직이면 사라짐)
        private IEnumerator SpeakDictionaryWord(WordEntry word)
        {
            IsReadingDictionary = true;
            transitioning = true;
            SaveNow();
            foreach (var step in new[] { SpeechBubble.Icon.Dot1, SpeechBubble.Icon.Dot2, SpeechBubble.Icon.Dot3, SpeechBubble.Icon.Exclaim })
            {
                bubble.ShowIcon(step);
                Sound.Play(Sfx.Click);
                yield return WaitUnscaled(step == SpeechBubble.Icon.Exclaim ? 0.55f : 0.45f);
            }
            var progress = Dex.GetProgress(area.Words, session.Vocabulary);
            Sound.Play(Sfx.NewWord);
            bubble.ShowWord("새로운 단어를 발견했다!", word.English, word.Meaning,
                $"{area.Words.RegionName} 도감 {progress.Discovered} / {progress.Total}", 12f);
            transitioning = false;
            IsReadingDictionary = false;
            var completed = session.ClaimDexRewards(new[] { area.Words });
            if (completed.Count > 0)
            {
                SaveNow();
                ShowToast($"{completed[0].Headline} 보상을 받았다", 3f);
            }
            RefreshHud();
            interactCooldown = 0.5f;
        }

        private void ChallengeBoss()
        {
            var boss = area.Boss;
            if (boss == null)
            {
                ShowToast("아무도 없다.");
                return;
            }
            string name = boss.Species.DisplayName;
            if (session.World.IsBossDefeated(area.BossId))
            {
                if (!afterBossRunning) OfferRematch(); // 이긴 직후의 알림·컷씬이 끝나기 전엔 안 열림 (연타)
                return;
            }
            if (boss.Species.Gimmick == BossGimmick.Chase) // 광산 갉아먹지네 (#324): 추격이 곧 보스전 — 턴제 전투 없음
            {
                StartCoroutine(BossChase(false));
                return;
            }
            var enemies = new List<MonsterInstance> { new MonsterInstance(boss.Species, boss.Level) };
            StartCoroutine(Encounter(enemies, BossLines.Intro(boss, session.Hero.DisplayName), true));
        }

        // 이긴 보스와 다시 싸우기 (#236 사용자 ㉓: 보스 기믹이 새로 생겼다는 업데이트를 보고 돌아올 수도 있음). 보상은 경험치·골드만.
        // 보스 자리에 남은 보석 옆에서 [확인] (#251 사용자: 정글·동굴은 넓은 풀밭의 한 칸을 밟아야 해서 찾을 수 없었음 → 막히는 물건으로).
        // 보석 = 기억의 결정 (#255 사용자, 스토리 문서): 돌아갈 곳이 없어 굳은 보스 자신의 기억. 그 기억 속에서 싸움을 다시 겪는 것이라 성유물은 나오지 않음
        private bool rematchBattle;
        public int Rematches { get; private set; } // 테스트용

        // 보석에 부딪히면 승리 뒤 글을 다시 (#207 — 전에 이긴 사람도 읽을 수 있게. #251부터 밟을 수 없어서 부딪힐 때).
        // 그 지역에 들어와 한 번만 (#288 사용자: 여운을 주는 글인데 부딪힐 때마다 나와서 너무 잦음) — 다른 지역에 다녀오면 다시.
        // 보스를 막 이겼을 때 나온 글도 그 한 번으로 침 (AfterBossVictory). 앱을 다시 켜면 처음 들어온 것으로 침
        private string bossAfterLineSaidIn; // 승리 뒤 글을 이미 보여 준 지역 (지역을 옮기면 지움)
        public bool BossAfterLineSaidHere => bossAfterLineSaidIn == area?.AreaId; // 테스트용

        private void SayBossAfterLine()
        {
            if (bubble.IsVisible || area.Boss == null || area.Boss.AfterLine.Length == 0 || !session.World.IsBossDefeated(area.BossId)) return;
            if (BossAfterLineSaidHere) return;
            bossAfterLineSaidIn = area.AreaId;
            bubble.Say(area.Boss.AfterLine, BossAfterLineSeconds, "[확인]을 누르면 다시 싸울 수 있어요");
            bubbleKeepUntil = Time.unscaledTime + 1.5f;
        }

        private void OfferRematch()
        {
            var boss = area.Boss;
            string name = boss.Species.DisplayName;
            returnDialog.Show($"{name}의 기억 속으로 들어갈까요?", "보상은 경험치와 골드만 받아요.", "다시 싸우기", false, () =>
            {
                if (boss.Species.Gimmick == BossGimmick.Chase)
                {
                    StartCoroutine(BossChase(true)); // 추격 다시 (#324)
                    return;
                }
                var enemies = new List<MonsterInstance> { new MonsterInstance(boss.Species, boss.Level) };
                StartCoroutine(Encounter(enemies, BossLines.Intro(boss, session.Hero.DisplayName), true, rematch: true));
            }, "star_full", "그만두기");
        }

        // 강화·구매·장착 직후 저장하고 HUD(주인공·성유물·골드) 갱신
        private void OnTownChanged()
        {
            SaveNow();
            RefreshHud();
        }

        private void OpenChest(Vector2Int cell)
        {
            var result = session.OpenChest(area, cell);
            if (result.WasEmpty)
            {
                ShowToast("빈 상자다.");
                return;
            }

            tilemap.SetTile(new Vector3Int(cell.x, cell.y, 0), TileFor(FieldTile.Chest, true));
            Sound.Play(result.Relic != null ? Sfx.Evolve : Sfx.Coin);
            minimap.Redraw();
            if (result.Relic != null)
            {
                ShowToast($"성유물 '{result.Relic.Data.DisplayName}'을(를) 손에 넣었다!\n" + RelicHint(result.Relic), 3.5f);
            }
            else
            {
                bool document = result.Item != null && result.Item.IsSkillDocument;
                string loot = result.Item != null ? (document ? result.Item.DisplayName : $"{result.Item.DisplayName} x{result.Count}") : "";
                if (result.Gold > 0) loot += (loot.Length > 0 ? " + " : "") + $"{result.Gold} 골드";
                ShowToast($"보물상자를 열었다!\n{loot} 획득", 2.5f);
            }
            SaveNow();
            RefreshHud();
            if (result.Item != null && result.Item.IsSkillDocument) OfferDocument(result.Item);
        }

        // 기술문서를 얻으면 바로 배울지 묻는다 (안 배워도 가방 > 아이템에서 언제든)
        private void OfferDocument(ItemData document)
        {
            if (document == null || !document.IsSkillDocument || session.Hero.Knows(document)) return;
            learnView.ShowDocument(session, document, learned =>
            {
                OnTownChanged();
                string name = document.TaughtSkill.DisplayName;
                string josa = UiKit.WithJosa(name, "을", "를").Substring(name.Length);
                ShowToast(learned ? $"새 기술 '{name}'{josa} 배웠다!\n전투에서 바로 쓸 수 있어요"
                    : "기술문서는 가방 > 아이템에서\n언제든 배울 수 있어요", 3f);
            });
        }

        // 새 성유물을 얻었을 때 안내: 빈 칸이 있어 바로 끼웠는지, 가방에서 바꿔 끼워야 하는지
        private string RelicHint(OwnedRelic relic) =>
            session.Hero.IsEquipped(relic) ? $"빈 칸에 끼웠다 — 새 기술 '{relic.Skill.DisplayName}'" : "칸이 가득 — 가방 > 성유물에서 바꿔 끼울 수 있어요";
    }
}
