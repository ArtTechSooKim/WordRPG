using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using WordRPG.Field;
using WordRPG.Game;

namespace WordRPG.Tests
{
    // 광산 보스 추격 2·3페이즈 (#327 사용자 '추격 3배'): 더 깊은 갱도(두 줄 레일) — 갈림길 · 낙석 · 땅속 앞지르기 · 폭탄 3개, 잡히면 그 페이즈 처음부터
    public class DeepChaseTests
    {
        // 끝날 때까지 달림: answer = 문제마다 답(문제 종류, 몇 번째), press = [선로 바꾸기]를 누를지
        private static DeepChase Ride(DeepChase run, System.Func<DeepStep, int, bool> answer, System.Func<DeepStep, bool> press = null,
            List<DeepEvent> said = null)
        {
            int asked = 0;
            for (int frame = 0; frame < 20000 && !run.Over; frame++)
            {
                while (said != null && run.TryTakeLine(out var line)) said.Add(line);
                if (run.Asking.HasValue)
                {
                    run.Answer(answer(run.Asking.Value, asked++));
                    continue;
                }
                var window = run.SwitchWindow;
                if (window.HasValue && (press == null || press(window.Value))) run.PressSwitch();
                run.Tick(1f / 30f);
            }
            while (said != null && run.TryTakeLine(out var rest)) said.Add(rest);
            return run;
        }

        private static DeepChase Ride(int phase, bool answer, System.Func<DeepStep, bool> press = null) =>
            Ride(new DeepChase(phase), (_, __) => answer, press);

        [Test]
        public void TheTunnelMapMatchesTheScript()
        {
            var map = FieldMap.Parse(DeepTunnel.Map);
            Assert.AreEqual(DeepTunnel.Width, map.Width);
            Assert.AreEqual(DeepTunnel.Height, map.Height);
            Vector2Int At(float x, int row) => new Vector2Int(Mathf.FloorToInt(x), row);
            Assert.AreEqual(FieldTile.Track, map.Get(At(DeepTunnel.LandX, DeepTunnel.UpperRow)), "떨어지는 곳 = 위 레일");
            for (int x = 2; x <= DeepTunnel.EndX; x++)
            {
                bool broken = x >= DeepTunnel.BrokenFrom && x <= DeepTunnel.BrokenTo;
                Assert.AreEqual(broken ? FieldTile.Chasm : FieldTile.Track, map.Get(At(x, DeepTunnel.UpperRow)), $"위 레일 x={x}");
                Assert.AreEqual(x >= DeepTunnel.ForkX ? FieldTile.Track : FieldTile.Floor, map.Get(At(x, DeepTunnel.LowerRow)), $"아래 레일은 갈림길부터 x={x}");
            }
            int middle = (DeepTunnel.UpperRow + DeepTunnel.LowerRow) / 2;
            Assert.AreEqual(FieldTile.Track, map.Get(At(DeepTunnel.ForkX, middle)), "갈림길 = 두 레일을 잇는 칸");
            Assert.AreEqual(FieldTile.Track, map.Get(At(DeepTunnel.DigX, middle)), "땅속 앞지르기 때 갈아타는 칸");
            Assert.AreEqual(FieldTile.Wall, map.Get(At(DeepTunnel.EndX + 3, DeepTunnel.LowerRow)), "막다른 곳");
            Assert.AreEqual(FieldTile.Wall, map.Get(At(1, DeepTunnel.UpperRow)), "왼쪽 벽 — 지네가 뚫고 나옴");
            Assert.Less(DeepTunnel.ForkX + 1, DeepTunnel.BrokenFrom, "갈림길을 지나 끊긴 곳이 보임");
            Assert.Less(DeepTunnel.DigDiveX + 1, DeepTunnel.DigX - DeepTunnel.SwitchLead, "땅속으로 들어간 뒤 [선로 바꾸기]");
            Assert.Less(DeepTunnel.DigX + 1, DeepTunnel.BurstX, "갈아탄 뒤 불룩한 땅");
        }

        [Test]
        public void AnsweringRightAndSwitchingBuriesTheCentipede()
        {
            var said = new List<DeepEvent>();
            var run = Ride(new DeepChase(), (_, __) => true, null, said);
            Assert.IsTrue(run.Blasted, "폭탄 3개 = 갱도가 무너져 지네가 묻힘");
            Assert.IsFalse(run.Caught);
            Assert.AreEqual(DeepChase.BombsNeeded, run.BombsLit);
            Assert.AreEqual(3, run.Phase);
            Assert.IsTrue(run.Switched(DeepTunnel.ForkX), "갈림길에서 아래로");
            Assert.IsTrue(run.Switched(DeepTunnel.DigX), "땅속 앞지르기를 피함");
            Assert.AreEqual(1, run.Bursts, "지네가 옆에서 튀어나옴");
            Assert.Less(run.X, DeepTunnel.EndX, "막다른 곳 전에");
            Assert.GreaterOrEqual(run.Correct, 7, "2페이즈 3문제 + 낙석 + 폭탄 3개 (#328 — 낙석과 땅속 앞지르기 사이 문제는 뺌)");
            CollectionAssert.AreEqual(new[]
            {
                "어떡해! 지네가 많이 화난 것 같아!", "이대로는 못 따돌리겠는데?", "점점 가까워져!!", "폭탄을 여러개 써볼까?",
                "좋아 그럼 폭탄 3개를 한번에 불붙여서 터뜨려보자"
            }, said.Select(l => l.Text).ToArray(), "사용자 대사 그대로, 차례대로");
            Assert.AreEqual(ChaseSpeaker.Companion, said[3].Speaker, "아라: 폭탄을 여러개 써볼까?");
        }

        [Test]
        public void WrongAnswersGetCaughtInPhaseTwo()
        {
            var run = Ride(2, false);
            Assert.AreEqual(DeepCatch.Bitten, run.Catch);
            Assert.AreEqual(2, run.Phase, "2페이즈에서 잡힘 → 2페이즈 처음부터");
            var three = Ride(3, false);
            Assert.AreEqual(DeepCatch.Bitten, three.Catch);
            Assert.AreEqual(3, three.Phase);
        }

        [Test]
        public void OneWrongAnswerCanBeMadeUpForButTwoInARowCannot()
        {
            for (int miss = 0; miss < 9; miss++)
            {
                int wrong = miss;
                var run = Ride(new DeepChase(), (_, i) => i != wrong);
                Assert.IsTrue(run.Blasted, $"{wrong + 1}번째 문제만 틀려도 이어서 맞히면 버팀 ({run.Catch} x={run.X:0.0})");
            }
            Assert.IsTrue(Ride(new DeepChase(), (_, i) => i > 1).Caught, "처음 두 문제를 연달아 틀리면 잡힘");
        }

        [Test]
        public void StayingOnTheBrokenUpperRailFalls()
        {
            var run = Ride(2, true, step => step != DeepStep.Fork);
            Assert.AreEqual(DeepCatch.Fell, run.Catch, "위 레일은 끊겨 있음 — 꼭 갈아타야 함 (사용자)");
            Assert.AreEqual(2, run.Phase);
            Assert.AreEqual(DeepTunnel.BrokenFrom - 0.5f, run.X, 0.01f);
        }

        [Test]
        public void TheSwitchWindowOpensRightBeforeTheConnector()
        {
            var run = new DeepChase();
            while (run.X < DeepTunnel.ForkX - DeepTunnel.SwitchLead - 0.5f)
            {
                if (run.Asking.HasValue) run.Answer(true);
                else run.Tick(1f / 30f);
                Assert.IsNull(run.SwitchWindow, "갈림길에서 먼 곳");
                Assert.IsFalse(run.PressSwitch(), "아무 때나 누르면 안 바뀜");
            }
            while (!run.SwitchWindow.HasValue) run.Tick(1f / 30f);
            Assert.AreEqual(DeepStep.Fork, run.SwitchWindow);
            Assert.Greater(run.SwitchLeft, 0.8f, "막 떴음");
            Assert.AreEqual(ChaseLane.Upper, run.Lane);
            Assert.IsTrue(run.PressSwitch());
            Assert.IsNull(run.SwitchWindow, "한 번 누르면 끝");
            Assert.AreEqual(ChaseLane.Upper, run.Lane, "갈아타는 칸에 닿기 전엔 아직 위");
            while (run.X < DeepTunnel.ForkX + 1.5f) run.Tick(1f / 30f);
            Assert.AreEqual(ChaseLane.Lower, run.Lane);
            Assert.AreEqual(DeepTunnel.LowerRow, run.RowAt(run.X), 0.01f);
            float middle = run.RowAt(DeepTunnel.ForkX);
            Assert.That(middle, Is.GreaterThan(DeepTunnel.LowerRow).And.LessThan(DeepTunnel.UpperRow), "갈아타는 칸에선 두 레일 사이 (부드럽게)");
            Assert.AreEqual(DeepTunnel.UpperRow, run.RowAt(DeepTunnel.ForkX - 2f), 0.01f, "뒤쪽(지네가 지나는 곳)은 위 레일 그대로");
        }

        [Test]
        public void NotDodgingTheBulgingGroundGetsAmbushed()
        {
            var run = Ride(3, true, step => step != DeepStep.Dig);
            Assert.AreEqual(DeepCatch.Ambushed, run.Catch, "땅속에서 덮침");
            Assert.AreEqual(3, run.Phase, "3페이즈 처음부터");

            var dodge = new DeepChase(3);
            while (!dodge.Burrowed && !dodge.Over)
            {
                if (dodge.Asking.HasValue) dodge.Answer(true);
                else dodge.Tick(1f / 30f);
            }
            Assert.IsTrue(dodge.Burrowed, "지네가 땅속으로");
            Assert.AreEqual(ChaseLane.Lower, dodge.BulgeLane, "지금 달리는 레일의 앞쪽 땅이 불룩");
            float gap = dodge.Gap;
            dodge.Tick(0.5f);
            Assert.AreEqual(gap, dodge.Gap, 0.001f, "땅속에 있는 동안은 거리를 재지 않음");
        }

        [Test]
        public void ARockfallAnswerSpeedsUpOrSlowsTheCart()
        {
            DeepChase AtRock()
            {
                var run = new DeepChase(3);
                while (run.Asking != DeepStep.Rockfall)
                {
                    Assert.IsFalse(run.Over);
                    run.Tick(1f / 30f);
                    if (run.X > DeepTunnel.RockX - DeepTunnel.RockWarn + 0.5f && run.X < DeepTunnel.RockX) Assert.IsTrue(run.RockShadows, "돌 그림자가 먼저 보임");
                }
                Assert.IsTrue(run.RockShadows);
                return run;
            }
            var good = AtRock();
            good.Answer(true);
            Assert.Greater(good.BoostLeft, 0f, "맞히면 빨라져서 피함");
            Assert.Greater(good.StunLeft, 0f, "돌이 지네 위로");
            float x = good.X;
            good.Tick(0.5f);
            Assert.AreEqual(x + DeepChase.CartSpeed * DeepChase.BoostSpeed * 0.5f, good.X, 0.01f);
            Assert.IsFalse(good.RockShadows);

            var bad = AtRock();
            bad.Answer(false);
            Assert.Greater(bad.SlowLeft, 0f, "틀리면 돌에 맞아 느려짐");
            x = bad.X;
            bad.Tick(0.3f);
            Assert.AreEqual(x + DeepChase.CartSpeed * DeepChase.SlowSpeed * 0.3f, bad.X, 0.01f);
        }

        [Test]
        public void ThreeBombsAreNeededBeforeTheDeadEnd()
        {
            var oneDud = Ride(new DeepChase(3), (step, i) => step != DeepStep.Bombs || i != 2);
            Assert.IsTrue(oneDud.Blasted, "불발 하나는 괜찮음");
            Assert.AreEqual(1, oneDud.Duds);
            Assert.AreEqual(3, oneDud.BombsLit);

            var noBombs = Ride(new DeepChase(3), (step, _) => step != DeepStep.Bombs);
            Assert.IsTrue(noBombs.Caught, "폭탄을 못 붙이면 결국 잡힘");
            Assert.AreEqual(0, noBombs.BombsLit);
        }

        [Test]
        public void TryingAgainSkipsTheLinesAlreadySaid()
        {
            var said = new List<DeepEvent>();
            Ride(new DeepChase(2, 40f), (_, __) => true, null, said);
            CollectionAssert.AreEqual(new[] { "점점 가까워져!!", "폭탄을 여러개 써볼까?", "좋아 그럼 폭탄 3개를 한번에 불붙여서 터뜨려보자" },
                said.Select(l => l.Text).ToArray(), "이미 본 말은 건너뜀");
            var three = new DeepChase(3);
            Assert.AreEqual(DeepTunnel.Phase3X, three.X);
            Assert.AreEqual(ChaseLane.Lower, three.Lane, "3페이즈는 아래 레일에서");
            Assert.AreEqual(DeepChase.Phase3Gap, three.Gap);
        }

        // #328 사용자: "폭탄 던지는 거와 다리 끊겨 있는 기믹이 너무 가까워서 눈이 너무 바쁨" — 해야 할 일 사이엔 늘 쉬는 구간
        [Test]
        public void BusyMomentsAreFarApartSoTheScreenIsReadable()
        {
            var busy = DeepTunnel.Busy().OrderBy(b => b.from).ToList();
            Assert.GreaterOrEqual(busy.Count, 7);
            for (int i = 1; i < busy.Count; i++)
                Assert.GreaterOrEqual(busy[i].from - busy[i - 1].to, DeepTunnel.MinCalmCells,
                    $"{busy[i - 1].step}({busy[i - 1].to}) → {busy[i].step}({busy[i].from}) 사이가 너무 가까움");
            Assert.GreaterOrEqual(DeepTunnel.MinCalmCells / DeepChase.CartSpeed, 2f, "광차 빠르기로 2초 넘게");
            foreach (var line in DeepTunnel.Events.Where(e => e.Step == DeepStep.Line))
                Assert.IsFalse(busy.Any(b => b.step == DeepStep.Fork && line.At >= b.from && line.At <= b.to), $"'{line.Text}' — [선로 바꾸기] 동안엔 말하지 않음");
        }

        // #328 사용자: 이긴 뒤 보상 → "근데 어떻게 올라가지?" "저기봐 사다리가 있어!" "올라가보자" → 올라와서 "휴 다행이다"
        [Test]
        public void AfterWinningTheyClimbTheLadderWithTheUsersLines()
        {
            CollectionAssert.AreEqual(new[] { "근데 어떻게 올라가지?", "저기봐 사다리가 있어!", "올라가보자" },
                DeepTunnel.ClimbLines.Select(l => l.Text).ToArray(), "사용자 대사 그대로 ('자기봐'만 고침)");
            Assert.AreEqual(ChaseSpeaker.Companion, DeepTunnel.ClimbLines[1].Speaker, "사다리를 찾는 말은 동료가 (없으면 주인공)");
            Assert.AreEqual("휴 다행이다", DeepTunnel.SafeAtLast);
            var map = FieldMap.Parse(DeepTunnel.Map);
            Assert.AreNotEqual(FieldTile.Wall, map.Get(new Vector2Int(DeepTunnel.LadderX, DeepTunnel.UpperRow + 1)), "사다리 아래는 바닥 — 광차에서 내려 걸어감");
            Assert.AreEqual(FieldTile.Wall, map.Get(new Vector2Int(DeepTunnel.LadderX, DeepTunnel.Height - 1)), "사다리는 위 벽을 타고 올라감");
        }

        // 사용자 '추격 3배': 1페이즈(실제 광산 추격 레일) + 깊은 갱도를 합친 길이가 1페이즈의 3배쯤
        [Test]
        public void TheWholeChaseIsAboutThreeTimesTheFirstPhase()
        {
            var mine = AssetDatabase.LoadAssetAtPath<FieldArea>("Assets/Data/Areas/mine.asset");
            Assert.IsNotNull(mine);
            var map = mine.Map;
            Vector2Int? station = null;
            for (int y = 0; y < map.Height && !station.HasValue; y++)
            for (int x = 0; x < map.Width; x++)
                if (map.IsChaseStation(new Vector2Int(x, y)))
                {
                    station = new Vector2Int(x, y);
                    break;
                }
            Assert.IsTrue(station.HasValue);
            float first = MineRails.Ride(map, station.Value).Count;
            float total = first + (DeepTunnel.BombsX + 6f - DeepTunnel.LandX);
            Assert.That(total / first, Is.InRange(2.6f, 3.6f), $"1페이즈 {first}칸 · 전체 {total}칸");
        }
    }
}
