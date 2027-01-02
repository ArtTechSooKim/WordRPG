using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using WordRPG.Battle;
using WordRPG.Field;
using WordRPG.Game;
using WordRPG.Heroes;
using WordRPG.Items;
using WordRPG.Monsters;
using WordRPG.UI;
using WordRPG.Words;
using static WordRPG.Tests.UiDriver;

namespace WordRPG.Tests
{
    // 1.5 광산 (#324 사용자, GDD 9-19): 도르래 승강기(파묻두더지 전엔 꿈쩍 안 함 → '내려가볼까?' + 내려가는 연출) ·
    // 레일역 광차 · 큰 바위 더미(단어마이트 한 문제로 '펑', 틀리면 '피식…') · 벽 횃불 · 보스 추격(맞히면 따돌림 = 승리 / 잡히면 보스 방에서 바로 다시)
    public class MineScreenTests
    {
        private static WordDatabase Words(string id)
        {
            var words = ScriptableObject.CreateInstance<WordDatabase>().Set("regionId", id).Set("regionName", id);
            words.ReplaceWords(TestData.SampleWords());
            return words;
        }

        private static FieldArea Area(string id, string name, string map, int storyOrder)
        {
            return ScriptableObject.CreateInstance<FieldArea>()
                .Set("areaId", id).Set("displayName", name).Set("map", map)
                .Set("theme", FieldTheme.Cave).Set("words", Words(id)).Set("storyOrder", storyOrder);
        }

        private static GameSession Session(FieldArea area)
        {
            var session = GameSession.NewGame(TestData.Hero(new MonsterStats(100, 10, 10)), 5);
            foreach (var word in area.Words.Words) session.Vocabulary.Discover(word.Id, System.DateTime.UtcNow.AddDays(-1));
            return session;
        }

        private static FieldScreen Field(FieldArea area, GameSession session, float animScale = 0.05f)
        {
            var field = new GameObject("MineField").AddComponent<FieldScreen>();
            field.Configure(area, session, step: 0.05f, animScale: animScale, tutorials: false);
            return field;
        }

        // 같은 이름의 확인 창 버튼이 여럿이라 (꺼진 창 포함) 켜져 있는 것만
        private static Button Showing(Component root, string name)
        {
            foreach (var button in root.GetComponentsInChildren<Button>(false))
                if (button.name == name && button.interactable) return button;
            return null;
        }

        // 단어 문제(선제공격 창)가 뜰 때마다 한 번씩 답함 — 끝날 때까지
        private static IEnumerator AnswerWhile(FieldScreen field, System.Func<bool> running, bool correct, float maxSeconds = 20f, int[] asked = null)
        {
            QuizQuestion last = null;
            float end = Time.realtimeSinceStartup + maxSeconds;
            while (running() && Time.realtimeSinceStartup < end)
            {
                var view = field.Preempt;
                if (view.IsOpen && view.Question != null && view.Question != last)
                {
                    last = view.Question;
                    int index = correct ? last.CorrectIndex : (last.CorrectIndex + 1) % last.Choices.Count;
                    var button = ActiveButton(field.transform, $"PreemptChoice_{index}");
                    if (button != null)
                    {
                        button.onClick.Invoke();
                        if (asked != null) asked[0]++;
                    }
                    else last = null; // 아직 고를 수 없음 — 다음 프레임에 다시
                }
                yield return null;
            }
        }

        // ------------------------------------------------------------------ 도르래 승강기

        private const string LiftMap =
            "#####\n" +
            "##e##\n" +
            "#.P.#\n" +
            "#####";

        [UnityTest]
        public IEnumerator LiftWaitsForTheMoleThenRidesDownAndBackUp()
        {
            var mole = TestData.Species("mole", new MonsterStats(40, 1, 5), new MonsterStats(0, 0, 0)).Set("displayName", "파묻두더지");
            var deep = Area("deep_test", "깊은 동굴", LiftMap, 6).Set("boss", new BossEncounter(mole, 5));
            var mine = Area("mine_test", "광산", LiftMap, 7);
            deep.Set("exits", new List<AreaExit> { new AreaExit(mine, 0, deep) });
            mine.Set("exits", new List<AreaExit> { new AreaExit(deep, 0) });
            var session = Session(deep);
            var field = Field(deep, session);
            yield return null;

            yield return FaceStick(field, Direction.Up);
            Assert.AreEqual(new Vector2Int(2, 1), field.PlayerCell, "승강기는 막힌 칸");
            yield return PressConfirm(field);
            Assert.AreEqual("도르래가 꿈쩍도 안 한다…", field.LastMineLine, "파묻두더지를 이기기 전 (#324 사용자)");
            Assert.AreSame(deep, field.CurrentArea);

            session.World.MarkBossDefeated(deep.BossId);
            yield return new WaitForSecondsRealtime(0.6f);
            yield return PressConfirm(field);
            Assert.AreEqual("내려가볼까?", field.LastMineLine);
            yield return WaitFor(() => field.LiftRides == 1, 8f);
            Assert.AreEqual(1, field.LiftDescents, "내려갈 때는 승강기 연출");
            Assert.AreEqual(6, LiftArt.Frames()?.Length ?? 0, "돌아가는 도르래 그림 6장 (#326)");
            Assert.Greater(field.LiftCutsceneWheelFrames, 0, "내려가는 연출에서도 바퀴가 돎 (#326)");
            Assert.Greater(field.LiftCutsceneRopeMoved, 100f, "위에서 잡고 있는 밧줄 무늬도 흘러감 (#334 사용자)");
            int departing = field.LiftWheelFrames;
            Assert.Greater(departing, 0, "어두워지기 전 필드 승강기 바퀴가 돎 (#326 사용자)");
            Assert.AreSame(mine, field.CurrentArea, "광산에 내림");
            Assert.AreEqual(new Vector2Int(2, 1), field.PlayerCell, "승강기 바로 앞");
            yield return WaitFor(() => !field.IsInBattle, 3f);
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.Greater(field.LiftWheelFrames, departing, "도착한 광산 승강기 바퀴가 돌다가 멈춤 (#326)");

            yield return FaceStick(field, Direction.Up);
            yield return PressConfirm(field);
            Assert.AreEqual("올라가볼까?", field.LastMineLine);
            int beforeUp = field.LiftWheelFrames;
            yield return WaitFor(() => field.LiftRides == 2, 8f);
            Assert.AreEqual(1, field.LiftDescents, "올라갈 때는 연출 없이 바로");
            Assert.Greater(field.LiftWheelFrames, beforeUp, "올라갈 때도 바퀴가 돎 (거꾸로)");
            Assert.AreSame(deep, field.CurrentArea);
            Object.Destroy(field.gameObject);
            yield return null;
        }

        // 파묻두더지를 이기면 카메라가 승강기를 비추며 '내려가는 승강기가 움직인다!' — 그때 도르래 바퀴도 돌기 시작했다가 멈춤 (#334 사용자)
        //  y=3 ##e##  ← 승강기 (2,3)
        //  y=2 #...#
        //  y=1 #BP.#  ← 파묻두더지 (1,1) · 시작 (2,1)
        [UnityTest]
        public IEnumerator BeatingTheMoleShowsTheLiftWheelTurning()
        {
            var bite = TestData.Skill("bite", SkillKind.Damage, SkillTarget.SingleEnemy, 1);
            var mole = TestData.Species("mole", new MonsterStats(40, 1, 50), new MonsterStats(0, 0, 0), bite).Set("displayName", "파묻두더지");
            var deep = Area("deep_test", "깊은 동굴", "#####\n##e##\n#...#\n#BP.#\n#####", 6).Set("boss", new BossEncounter(mole, 3));
            var mine = Area("mine_test", "광산", LiftMap, 7);
            deep.Set("exits", new List<AreaExit> { new AreaExit(mine, 0, deep) });
            mine.Set("exits", new List<AreaExit> { new AreaExit(deep, 0) });
            var database = ScriptableObject.CreateInstance<GameDatabase>();
            database.ReplaceContents(new[] { mole }, new ItemData[0], new[] { deep, mine });
            var strike = TestData.Skill("strike", SkillKind.Damage, SkillTarget.SingleEnemy, 40);
            var session = GameSession.NewGame(TestData.Hero(new MonsterStats(100, 30, 10)).Set("basicSkill", strike), 5);
            foreach (var word in deep.Words.Words) session.Vocabulary.Discover(word.Id, System.DateTime.UtcNow.AddDays(-1));
            var field = new GameObject("MineField").AddComponent<FieldScreen>();
            field.Configure(deep, session, step: 0.05f, animScale: 0.05f, gameDatabase: database, tutorials: false);
            yield return null;

            yield return FaceStick(field, Direction.Left);
            yield return PressConfirm(field);
            yield return WaitFor(() => field.Battle.IsRunning);
            yield return PlayUntilResult(field.Battle, answerCorrectly: true);
            int before = field.LiftWheelFrames;
            FindButton(field.Battle.transform, "ResultButton_Primary").onClick.Invoke();

            yield return WaitFor(() => field.IsRevealingGate);
            yield return WaitFor(() => !field.IsRevealingGate, 10f);
            Assert.AreEqual(1, field.RevealedGates.Count);
            Assert.AreEqual(new Vector2Int(2, 3), field.RevealedGates[0].Cell, "카메라가 비춘 곳 = 승강기");
            StringAssert.Contains("광산으로 내려가는 승강기가 움직인다", field.LastGateBanner);
            Assert.Greater(field.LiftWheelFrames, before + 3, "길이 열리는 연출에서 도르래 바퀴가 돎 (#334 사용자)");
            Object.Destroy(field.gameObject);
            yield return null;
        }

        // ------------------------------------------------------------------ 광차 · 바위 더미 · 횃불

        // 위 = 레일역 둘을 잇는 레일 (s (2,5) ↔ s (7,5)), 시작 P (2,4) 바로 아래. 바위 더미 & (5,3)·(6,3)가 아래 방을 막음, 횃불 t (1,3)
        private const string RailMap =
            "##########\n" +
            "#.srrrrs.#\n" +
            "#.P......#\n" +
            "#t###&&###\n" +
            "#........#\n" +
            "#........#\n" +
            "##########";

        [UnityTest]
        public IEnumerator CartRidesTheRailAndWordmiteBlastsTheBoulders()
        {
            var area = Area("mine_test", "광산", RailMap, 7);
            var session = Session(area);
            var field = Field(area, session, 0.2f); // 너무 빠르면 한 프레임이 끊길 때 광차가 도착해 버려 '타는 동안'을 볼 수 없음
            yield return null;

            var torches = field.GetComponentsInChildren<FieldTorch>();
            Assert.AreEqual(1, torches.Length, "벽 횃불");
            Assert.IsTrue(torches[0].Lit, "가까이(탐험 기록) 있으면 켜져 있음");

            // 광차: 레일역 옆 [확인] → 반대쪽 역 옆에 내림
            yield return FaceStick(field, Direction.Up);
            yield return PressConfirm(field);
            Assert.IsTrue(field.IsInBattle, "타는 동안은 다른 것이 눌리지 않음");
            yield return WaitFor(() => field.CartRides == 1, 5f);
            Assert.AreEqual(1, field.CartRides);
            Assert.AreEqual(new Vector2Int(8, 5), field.PlayerCell, "끝 역 너머에 내림");
            Assert.IsTrue(session.World.IsExplored(area.AreaId, new Vector2Int(5, 5)), "지나간 레일은 탐험 기록");

            // 바위 더미: 단어마이트가 없으면 혼잣말만
            yield return new WaitForSecondsRealtime(0.6f);
            yield return HoldStick(field, Direction.Down, () => field.PlayerCell.y <= 4);
            yield return HoldStick(field, Direction.Left, () => field.PlayerCell.x <= 6);
            yield return FaceStick(field, Direction.Down);
            Assert.AreEqual(new Vector2Int(6, 4), field.PlayerCell);
            yield return PressConfirm(field);
            StringAssert.Contains("폭탄이라도 있으면", field.LastMineLine);

            // 기술문서를 가지고만 있어도 (곡괭이질과 같은 규칙) → 확인 창 → 한 문제
            var doc = TestData.Item("skilldoc_wordmite").Set("kind", ItemKind.SkillDocument);
            area.Set("blastTool", doc);
            session.Inventory.Add(doc);

            // #336 사용자 '위에서는 지름길 못 터뜨리게': 한쪽(아래)에서만 터지는 바위 더미면 위에선 귀띔만 — 단어마이트가 있어도 창이 안 뜸
            area.Set("oneWayBoulders", new List<OneWayBoulder> { new OneWayBoulder(new Vector2Int(5, 3), Direction.Down) });
            yield return new WaitForSecondsRealtime(0.7f);
            yield return PressConfirm(field);
            StringAssert.Contains("반대쪽에서라면", field.LastMineLine);
            Assert.IsNull(Showing(field, "DialogConfirmButton"), "위에선 확인 창이 안 뜸");
            area.Set("oneWayBoulders", new List<OneWayBoulder>());

            yield return new WaitForSecondsRealtime(0.7f);
            yield return PressConfirm(field);
            var light = Showing(field, "DialogConfirmButton");
            Assert.IsNotNull(light, "단어마이트 확인 창");
            StringAssert.Contains("불붙일까?", AllText(field), "#327 사용자: 묻는 말");
            light.onClick.Invoke();
            yield return null;
            Assert.IsTrue(field.Preempt.IsOpen, "도화선 문제");
            Assert.IsTrue(field.IsBlasting);
            Assert.AreEqual(Sfx.FuseHiss, Sound.Looping, "푸는 동안 도화선 '치이이익' (#327)");
            yield return AnswerWhile(field, () => field.BlastFizzles == 0, false, 5f);
            yield return WaitFor(() => !field.Preempt.IsOpen, 3f);
            Assert.AreEqual(1, field.BlastFizzles, "틀리면 '피식…' 불발");
            Assert.IsNull(Sound.Looping, "답하면 도화선 소리가 멈춤");
            Assert.IsFalse(Boulders.IsBlasted(area, session.World, new Vector2Int(5, 3)));

            yield return new WaitForSecondsRealtime(0.9f);
            yield return PressConfirm(field);
            var sounds = new List<Sfx>();
            Sound.Recorder = (effect, _) => sounds.Add(effect);
            Showing(field, "DialogConfirmButton").onClick.Invoke();
            yield return null;
            yield return AnswerWhile(field, () => field.BouldersBlasted == 0, true, 5f);
            Sound.Recorder = null;
            Assert.AreEqual(1, field.BouldersBlasted, "맞히면 '펑'");
            CollectionAssert.Contains(sounds, Sfx.WordmiteBang, "'펑!' 소리 (#327)");
            Assert.IsTrue(Boulders.IsBlasted(area, session.World, new Vector2Int(5, 3)), "붙은 바위 더미가 한꺼번에 — 바로 세이브");
            Assert.IsTrue(Boulders.IsBlasted(area, session.World, new Vector2Int(6, 3)));
            yield return WaitFor(() => !field.IsInBattle, 3f);
            yield return HoldStick(field, Direction.Down, () => field.PlayerCell.y <= 2);
            Assert.AreEqual(2, field.PlayerCell.y, "날아간 자리로 지나감");
            Object.Destroy(field.gameObject);
            yield return null;
        }

        // ------------------------------------------------------------------ 보스 낌새 · 광부의 기록 (#339)

        // 12×7. 시작 P (4,2) = 낌새 칸, 바로 위 R (4,3) = 광부의 기록. 지네 길 = 오른쪽 벽 (11,1) → 왼쪽 벽 (0,1) — 주인공 한 칸 아래를 지나감
        private const string OmenMap =
            "############\n" +
            "#B.........#\n" +
            "#..........#\n" +
            "#...R......#\n" +
            "#...P......#\n" +
            "#..........#\n" +
            "############";

        // #339 사용자 '뜬금없이 지네가 나오나? → 추천대로 + 지네가 사사삭 지나가는 연출'
        [UnityTest]
        public IEnumerator TheCentipedeScurriesPastOnceAndTheMinerRecordReads()
        {
            var gnaw = TestData.Skill("gnaw", SkillKind.Damage, SkillTarget.SingleEnemy, 3);
            var centipede = TestData.Species("centipede", new MonsterStats(140, 10, 10), new MonsterStats(0, 0, 0), gnaw).Set("displayName", "갉아먹지네");
            var area = Area("mine_test", "광산", OmenMap, 7).Set("boss", new BossEncounter(centipede, 6))
                .Set("records", new List<string> { "밤마다 벽 너머에서 사각사각 소리가 난다." })
                .Set("recordName", "광부의 기록").Set("recordIntro", "벽에 옛 광부가 급히 새긴 글이 있다…")
                .Set("bossOmenTrigger", new Vector2Int(4, 2))
                .Set("bossOmenPath", new List<Vector2Int> { new Vector2Int(11, 1), new Vector2Int(0, 1) });
            var session = Session(area);
            var sounds = new List<Sfx>();
            Sound.Recorder = (effect, _) => sounds.Add(effect);
            var field = Field(area, session, 0.5f);
            yield return WaitFor(() => field.IsOmenRunning, 2f);

            Assert.IsTrue(field.IsOmenRunning, "보스를 이기기 전 그 칸에 서면 바로");
            Assert.IsTrue(session.World.HasEvent(BossOmen.EventId(area)), "시작하자마자 기록 — 중간에 앱을 꺼도 다시 안 나옴");
            Assert.IsTrue(field.IsInBattle, "지나가는 동안 다른 것이 눌리지 않음");
            var passing = field.GetComponentInChildren<ChaseCentipede>();
            Assert.IsNotNull(passing);
            Assert.AreEqual(0f, passing.Light(passing.Head), "빛 안에서도 검은 윤곽과 눈만 — 온몸은 보스 방에서 처음 (#346 사용자)");
            yield return WaitFor(() => !field.IsOmenRunning, 10f);
            Sound.Recorder = null;
            Assert.AreEqual(1, field.BossOmens);
            Assert.Greater(field.OmenSegmentsSeen, 3, "벽에서 나와 바닥 위로 마디가 보임");
            CollectionAssert.Contains(sounds, Sfx.CentipedeSkitter, "다리 '사사삭'");
            StringAssert.Contains("지나갔지", field.LastMineLine);
            Assert.AreEqual(0, field.GetComponentsInChildren<ChaseCentipede>().Length, "지네도 치움");

            // 다시 와도 한 번만
            yield return HoldStick(field, Direction.Right, () => field.PlayerCell.x >= 6);
            yield return HoldStick(field, Direction.Left, () => field.PlayerCell.x <= 4);
            Assert.AreEqual(new Vector2Int(4, 2), field.PlayerCell);
            yield return null;
            Assert.IsFalse(field.IsOmenRunning, "한 번만");
            Assert.AreEqual(1, field.BossOmens);

            // 광부의 기록: 이 지역의 앞말 + 글
            yield return new WaitForSecondsRealtime(0.5f);
            yield return FaceStick(field, Direction.Up);
            yield return PressConfirm(field);
            Assert.AreEqual("밤마다 벽 너머에서 사각사각 소리가 난다.", field.LastRecordRead);
            StringAssert.Contains("벽에 옛 광부가 급히 새긴 글이 있다", AllText(field), "깊은 동굴(첫 기록)과 다른 앞말");
            Object.Destroy(field.gameObject);
            yield return null;
        }

        // ------------------------------------------------------------------ 보스 추격

        private const float TestTunnelZoom = 15f;

        // 끝날 때까지: 문제마다 답하고, [확인] 자리에 [선로 바꾸기]가 뜨면 누름 (pressSwitch = false면 안 누름)
        private static IEnumerator ChaseThrough(FieldScreen field, System.Func<bool> running, bool correct, bool pressSwitch = true,
            float maxSeconds = 90f, int[] asked = null)
        {
            QuizQuestion last = null;
            float end = Time.realtimeSinceStartup + maxSeconds;
            while (running() && Time.realtimeSinceStartup < end)
            {
                var view = field.Preempt;
                if (view.IsOpen && view.Question != null && view.Question != last)
                {
                    last = view.Question;
                    int index = correct ? last.CorrectIndex : (last.CorrectIndex + 1) % last.Choices.Count;
                    var button = ActiveButton(field.transform, $"PreemptChoice_{index}");
                    if (button != null)
                    {
                        button.onClick.Invoke();
                        if (asked != null) asked[0]++;
                    }
                    else last = null;
                }
                else if (pressSwitch && field.SwitchPromptShowing) FindButton(field.transform, "Pad_Confirm").onClick.Invoke();
                yield return null;
            }
        }

        // 34×6. 보스 B (4,4), 시작 P (4,3) = 보스 바로 아래 · 추격 레일역 c (4,2) 바로 위. 레일 26칸 → 끝 역 s (31,2), 내리는 곳 (32,2)
        private static string ChaseMap()
        {
            var rows = new List<string>();
            rows.Add(new string('#', 34));
            rows.Add("#...B" + new string('.', 28) + "#");
            rows.Add("#...P" + new string('.', 28) + "#");
            rows.Add("#...c" + new string('r', 26) + "s.#");
            rows.Add("#" + new string('.', 32) + "#");
            rows.Add(new string('#', 34));
            return string.Join("\n", rows);
        }

        // 34×14. 문·바위 없이 넓은 방 — 보스 B (8,8), 시작 P (8,7), 안쪽 벽 횃불 t (8,12), 추격 레일역 c (8,2) → 레일 → 끝 역 s (31,2)
        private static string EntranceMap()
        {
            var rows = new List<string>();
            rows.Add(new string('#', 34));
            rows.Add(new string('#', 8) + "t" + new string('#', 25));
            rows.Add("#" + new string('.', 32) + "#");
            rows.Add("#" + new string('.', 32) + "#");
            rows.Add("#" + new string('.', 32) + "#");
            rows.Add("#.......B" + new string('.', 24) + "#");
            rows.Add("#.......P" + new string('.', 24) + "#");
            for (int i = 0; i < 4; i++) rows.Add("#" + new string('.', 32) + "#");
            rows.Add("#.......c" + new string('r', 22) + "s.#");
            rows.Add("#" + new string('.', 32) + "#");
            rows.Add(new string('#', 34));
            return string.Join("\n", rows);
        }

        // #346 사용자: '지네가 처음부터 보이니까 별로 안 무서운 것 같아 — 처음에는 가리고 등장씬이 나온 뒤에 도망가는 걸로'
        [UnityTest]
        public IEnumerator TheCentipedeIsHiddenUntilItBurstsOutOfTheWall()
        {
            var area = ChaseArea().Set("map", EntranceMap());
            area.Boss.Set("fieldSize", new Vector2(3, 2)).Set("bossLine", "다 갉아 먹으면…").Set("heroLine", "잊으면 안 되는 말도 있어!");
            var session = Session(area);
            session.Record.RecordBattle(true, 1, 0); // 첫 전투는 한 사람 — 목표가 보스로
            var field = Field(area, session, 0.1f);
            yield return null;
            yield return null;

            Assert.AreEqual(0, field.GetComponentsInChildren<ChaseCentipede>(true).Length, "방에 지네가 없음");
            Assert.IsNotNull(field.BigBoss, "그 자리엔 갉아 먹다 만 낱말석 더미");
            StringAssert.StartsWith("BossPile", field.BigBoss.name);
            Assert.AreEqual(6, field.BossBodyCells.Count, "더미 3×2칸이 막힘");
            Assert.IsTrue(field.BossTorchLit, "방에 있으면 안쪽 벽 횃불 하나가 켜져 있음");
            Assert.Greater(field.BossTraceCount, 0, "벽의 발톱 자국");
            CollectionAssert.Contains(field.VisibleNameTags, "???");
            StringAssert.Contains("???", field.ObjectiveText, "목표 글에도 이름이 안 나옴");
            StringAssert.DoesNotContain("갉아먹지네", AllText(field));
            yield return WaitFor(() => field.CeilingDusts > 0, 3f);
            Assert.Greater(field.CeilingDusts, 0, "가끔 천장에서 돌가루");

            var sounds = new List<Sfx>();
            Sound.Recorder = (effect, _) => sounds.Add(effect);
            yield return FaceStick(field, Direction.Up);
            yield return PressConfirm(field);
            yield return null;
            Assert.AreEqual(Music.None, Sound.CurrentMusic, "음악이 뚝");
            yield return WaitFor(() => field.Darkened >= 1f, 3f);
            Assert.AreEqual(1f, field.Darkened, "횃불이 꺼지고 캄캄");
            Assert.IsFalse(field.BossTorchLit);
            yield return WaitFor(() => field.Centipede != null && field.Centipede.EyesLit, 3f);
            Assert.IsTrue(field.Centipede.EyesLit, "캄캄한 데서 빨간 눈만");
            Assert.AreEqual(1f, field.Darkened, "몸은 아직 안 보임");
            Assert.AreEqual(0, field.FaceShots);
            CollectionAssert.IsEmpty(field.VisibleNameTags, "캄캄한 데서 이름표가 떠 있지 않게");

            yield return WaitFor(() => Sound.CurrentMusic == Music.BossChase, 5f);
            Assert.AreEqual(Music.BossChase, Sound.CurrentMusic, "벽을 뚫고 나오는 순간 추격 곡 (#330·#345)");
            Assert.IsTrue(field.BossTorchLit, "횃불이 다시 확");
            Assert.AreEqual(1, field.FaceShots, "그 전에 얼굴이 덮침");
            yield return WaitFor(() => field.ChaseStartGap > 0f, 3f);
            Assert.AreEqual(ChaseProwl.EntranceGap, field.ChaseStartGap, 0.1f, "달아나기 시작할 거리는 예전과 같음");
            Assert.AreEqual(0f, field.Darkened);
            Assert.AreEqual(ChaseCentipede.Segments, field.Centipede.VisibleSegments, "온몸이 벽에서 다 나옴");
            Assert.IsFalse(field.BigBoss.gameObject.activeSelf, "더미는 치여서 부서짐");
            CollectionAssert.AreEqual(new[] { "이빨 자국…?\n방금 갉은 것 같은데.", "???: 사각… 사각…", "???: 다 갉아 먹으면…", "잊으면 안 되는 말도 있어!" }, field.EntranceLines);
            CollectionAssert.IsSubsetOf(new[] { Sfx.CentipedeSkitter, Sfx.Heartbeat, Sfx.CentipedeRoar, Sfx.CaveIn, Sfx.TorchIgnite }, sounds);
            Assert.IsTrue(session.World.HasEvent(BossReveal.EventId(area)), "이제 이름을 앎");
            StringAssert.Contains("갉아먹지네", field.ObjectiveText, "나타난 뒤엔 목표 글에도 이름");

            // 잡히면 (가만히 있음) 지네는 다시 벽 속으로 — 더미가 제자리에, 이름표엔 이름
            yield return WaitFor(() => !field.IsChasing, 8f);
            Assert.AreEqual(1, field.ChasesCaught);
            Assert.AreEqual(0, field.GetComponentsInChildren<ChaseCentipede>(true).Length);
            Assert.IsTrue(field.BigBoss != null && field.BigBoss.gameObject.activeSelf);
            Assert.AreEqual(new Vector2Int(8, 7), field.PlayerCell);
            CollectionAssert.Contains(field.VisibleNameTags, "갉아먹지네");

            // 다시 하면 짧게: 혼잣말·대사·얼굴 없이 포효 → 벽
            sounds.Clear();
            int faces = field.FaceShots;
            yield return new WaitForSecondsRealtime(0.7f);
            yield return FaceStick(field, Direction.Up);
            float pressed = Time.realtimeSinceStartup;
            yield return PressConfirm(field);
            yield return WaitFor(() => field.BossEntrances == 2 && Sound.CurrentMusic == Music.BossChase, 3f);
            Assert.AreEqual(Music.BossChase, Sound.CurrentMusic);
            Assert.IsEmpty(field.EntranceLines);
            Assert.AreEqual(faces, field.FaceShots, "얼굴 클로즈업은 처음 한 번");
            CollectionAssert.Contains(sounds, Sfx.CentipedeRoar);
            Sound.Recorder = null;
            Object.Destroy(field.gameObject);
            yield return null;
        }

        private static FieldArea ChaseArea()
        {
            var gnaw = TestData.Skill("gnaw", SkillKind.Damage, SkillTarget.SingleEnemy, 3);
            var centipede = TestData.Species("centipede", new MonsterStats(140, 10, 10), new MonsterStats(0, 0, 0), gnaw)
                .Set("displayName", "갉아먹지네").Set("gimmick", BossGimmick.Chase).Set("gimmickHint", "문제를 맞히면 천장을 무너뜨려!")
                .Set("expReward", 50).Set("goldReward", 80);
            return Area("mine_test", "광산", ChaseMap(), 7).Set("boss", new BossEncounter(centipede, 6));
        }

        [UnityTest]
        public IEnumerator AnsweringRightOnTheCartEscapesTheBossAndWins()
        {
            var area = ChaseArea();
            var session = Session(area);
            int gold = session.Inventory.Gold;
            var field = Field(area, session, 0.1f);
            yield return null;

            yield return FaceStick(field, Direction.Up);
            Assert.AreEqual(new Vector2Int(4, 3), field.PlayerCell, "보스 칸은 막힘");
            yield return PressConfirm(field);
            yield return WaitFor(() => field.CurrentChase != null, 3f);
            Assert.IsTrue(field.IsChasing, "추격이 곧 보스전 — 턴제 전투 없음");
            StringAssert.Contains("갉아먹지네와의 거리", AllText(field), "거리 막대");

            Assert.IsNotNull(field.Centipede, "마디가 이어진 지네 (#327)");
            Assert.Greater(field.GloomStrength, 0f, "추격 동안 배경이 어두워짐 (#327 사용자)");
            var asked = new int[1];
            yield return ChaseThrough(field, () => field.IsChasing && field.CurrentDeep == null, true, asked: asked); // 1페이즈 레일 (여기선 짧음)
            Assert.IsNotNull(field.CurrentDeep, "끝 역 → 바닥이 무너져 깊은 갱도로");
            Assert.AreEqual(TestTunnelZoom, field.CameraTilesAcross, 0.01f, "깊은 갱도에선 조금 멀리 봄");
            yield return WaitFor(() => field.Centipede != null && field.Centipede.LegFrames > 3, 10f);
            Assert.Greater(field.Centipede.LegFrames, 3, "달리는 동안 다리가 움직임 (#327 사용자)");
            yield return ChaseThrough(field, () => field.IsChasing, true, asked: asked);
            Assert.AreEqual(1, field.ChasesEscaped, "갱도가 무너져 지네가 묻힘 = 따돌림");
            Assert.AreEqual(0, field.ChasesCaught);
            Assert.AreEqual(1, field.DeepRuns, "2·3페이즈를 한 번에 (잡히지 않음)");
            Assert.AreEqual(0, field.DeepCatches);
            Assert.AreEqual(2, field.TrackSwitches, "갈림길 · 땅속 앞지르기에서 [선로 바꾸기]");
            Assert.AreEqual(1, field.BombsBlasted, "폭탄 3개");
            Assert.IsFalse(AllText(field).Contains("와의 거리"), "이긴 뒤엔 거리 막대가 없음");
            Assert.AreEqual(1, field.BlastCinemas, "폭탄 셋을 다 붙이면 지네의 최후 시네마틱 (#357 사용자)");
            Assert.AreEqual(0, field.GetComponentsInChildren<BlastCinematicView>(true).Length, "끝나면 치움");
            Assert.GreaterOrEqual(asked[0], 7, "2페이즈 문제 3 + 낙석 + 폭탄 3");
            foreach (var line in new[] { "휴.. 따돌린 것 같아", "쿠오..!!!", "무슨소리지?", "어떡해! 지네가 많이 화난 것 같아!", "이대로는 못 따돌리겠는데?",
                         "점점 가까워져!!", "폭탄을 여러개 써볼까?", "좋아 그럼 폭탄 3개를 한번에 불붙여서 터뜨려보자",
                         "근데 어떻게 올라가지?", "저기봐 사다리가 있어!", "올라가보자", "휴 다행이다" })
                CollectionAssert.Contains(field.ChaseLines, line, "사용자 대사");
            Assert.AreEqual(1, field.LadderClimbs, "이긴 뒤 사다리로 올라옴 (#328 사용자)");
            Assert.AreEqual("확인", field.ConfirmText, "[선로 바꾸기]는 끝나면 [확인]으로");
            Assert.AreEqual(1, field.FaceShots, "처음 나타날 때 얼굴 클로즈업 한 번 (#341 사용자 '진짜 공포스럽게')");
            Assert.GreaterOrEqual(field.WallClimbs, 3, "벽을 타고 옴 (#341 사용자 '벽도 막 타고')");
            Assert.IsNull(field.Dread, "끝나면 붉은 가장자리·심장박동도 치움");
            Assert.AreEqual(11f, field.CameraTilesAcross, 0.01f, "카메라도 제자리로");
            Assert.IsNull(Sound.Looping, "도화선 소리가 멈춤");
            Assert.IsNull(Sound.Rolling, "광차 굴러가는 소리가 멈춤 (#328)");
            Assert.IsTrue(field.PlayerVisible, "광차에서 내리면 주인공 그림이 다시 보임");
            Assert.IsNull(field.CurrentChase);
            var hole = field.LadderHoleCell;
            Assert.LessOrEqual(Mathf.Abs(hole.x - 32) + Mathf.Abs(hole.y - 2), 1, "구멍 = 끝 역에서 내리는 칸(32,2) 둘레");
            Assert.AreNotEqual(new Vector2Int(31, 3), hole, "끝 역 이름표가 덮는 칸(역 바로 위)엔 구멍을 두지 않음 (#328 캡처)");
            Assert.AreEqual(1, Mathf.Abs(field.PlayerCell.x - hole.x) + Mathf.Abs(field.PlayerCell.y - hole.y), "구멍에서 올라와 바로 옆 칸으로 (동료가 없으면)");
            Assert.AreEqual(hole.y, field.PlayerCell.y, "옆(가로)으로 — 위로 내리면 구멍이 발밑에 가려 보임");
            Assert.AreNotEqual(new Vector2Int(31, 2), field.PlayerCell, "역 칸이 아님");
            Assert.Greater(session.Inventory.Gold, gold, "보스 골드");
            yield return WaitFor(() => session.World.IsBossDefeated(area.BossId), 5f);
            Assert.IsTrue(session.World.IsBossDefeated(area.BossId), "전투로 이긴 것과 같이 (WinBoss)");
            Object.Destroy(field.gameObject);
            yield return null;
        }

        // #357: 시네마틱은 저절로 끝나고, [건너뛰기]를 누르면 바로 끝남. 소리도 남지 않음
        [UnityTest]
        public IEnumerator TheBlastCinematicPlaysThroughAndCanBeSkipped()
        {
            var sounds = new List<Sfx>();
            Sound.Recorder = (effect, _) => sounds.Add(effect);
            var host = new GameObject("Host");
            var view = BlastCinematicView.Create(host.transform, null);
            yield return view.Play(0.15f);
            Assert.AreEqual(1f, view.Time01);
            Assert.Greater(view.Frames, 5);
            int blast = sounds.IndexOf(Sfx.TunnelBlast), screech = sounds.IndexOf(Sfx.CentipedeScreech);
            Assert.GreaterOrEqual(blast, 0, "큰 폭발");
            Assert.Greater(screech, blast, "그다음 지네의 비명");
            Assert.IsNull(Sound.Looping);
            Assert.IsNull(Sound.Rolling);
            Object.Destroy(view.gameObject);

            view = BlastCinematicView.Create(host.transform, null);
            float start = Time.realtimeSinceStartup;
            bool done = false;
            IEnumerator Run()
            {
                yield return view.Play(1f);
                done = true;
            }
            view.StartCoroutine(Run());
            yield return null;
            yield return null;
            Assert.IsFalse(done);
            FindButton(host.transform, "BlastSkipButton").onClick.Invoke();
            yield return WaitFor(() => done, 3f);
            Assert.IsTrue(done);
            Assert.Less(Time.realtimeSinceStartup - start, 3f, "9초를 기다리지 않음");
            Assert.IsNull(Sound.Looping, "도화선 소리도 멈춤");
            Sound.Recorder = null;
            Object.Destroy(host);
            yield return null;
        }

        // #328 사용자: "카트를 탄 게 아니라 카트 밑에 있어서 이상함 — 하반신을 자르고 머리만 카트 위에, 아라가 있으면 카트 두 개를 이어 붙이면 됨"
        [UnityTest]
        public IEnumerator WithACompanionTwoCartsAreCoupledAndBothClimbTheLadder()
        {
            var area = ChaseArea();
            var session = Session(area);
            var pebble = TestData.Skill("ara_pebble", SkillKind.Damage, SkillTarget.SingleEnemy, 12).Set("displayName", "돌팔매");
            var ara = ScriptableObject.CreateInstance<CompanionData>()
                .Set("companionId", "ara").Set("displayName", "아라").Set("baseStats", new MonsterStats(50, 10, 10)).Set("basicSkill", pebble);
            session.SetPartyCompanion(session.AddCompanion(ara));
            var field = Field(area, session, 0.1f);
            yield return null;
            yield return null;
            var sounds = new List<Sfx>();
            Sound.Recorder = (effect, _) => sounds.Add(effect);

            yield return FaceStick(field, Direction.Up);
            yield return PressConfirm(field);
            yield return WaitFor(() => field.RidingCart != null, 10f);
            Assert.IsNotNull(field.RidingCart, "보스 방 아래 레일역에서 광차에 탐");
            Assert.IsTrue(field.RidingCart.HasTail, "동료가 있으면 광차 두 개를 이어 붙임");
            Assert.IsFalse(field.PlayerVisible, "진짜 주인공 그림은 숨기고 광차 안 그림으로");
            yield return null;
            Assert.IsNotNull(field.RidingCart.HeroSprite, "광차 안 주인공");
            Assert.Less(field.RidingCart.HeroSprite.rect.height, 16f, "하반신은 잘림 — 머리만 광차 위로");
            Assert.IsNotNull(field.RidingCart.MateSprite, "뒤 광차에 동료");
            Sound.Recorder = null;
            CollectionAssert.Contains(sounds, Sfx.CartRoll, "광차 굴러가는 소리 (#328 — 문제 창이 뜨면 멈추니 지금 울리는지 대신 울린 적이 있는지)");

            yield return ChaseThrough(field, () => field.IsChasing, true);
            Assert.AreEqual(1, field.ChasesEscaped);
            Assert.AreEqual(1, field.LadderClimbs);
            Assert.IsTrue(field.PlayerVisible);
            Assert.IsNull(field.RidingCart);
            CollectionAssert.Contains(field.ChaseLines, "저기봐 사다리가 있어!");
            Assert.IsNull(Sound.Rolling);
            var hole = field.LadderHoleCell;
            var mateAt = field.Follower.Position;
            Assert.Greater(Vector2.Distance(mateAt, (Vector2)hole + Vector2.one * 0.5f), 0.9f, "아라도 구멍에서 올라와 옆으로 비켜 섬");
            Assert.AreEqual(hole.y, field.PlayerCell.y, "주인공·구멍이 가로로 나란히");
            Object.Destroy(field.gameObject);
            yield return null;
        }

        // #341 사용자 '진짜 공포스럽게 다가오면 좋겠어': 문제를 푸는 동안 지네가 스르르 다가오고 몸을 일으킴 — 보이기만, 거리 규칙은 그대로
        [UnityTest]
        public IEnumerator TheCentipedeCreepsCloserWhileTheQuestionIsOpen()
        {
            var area = ChaseArea();
            var field = Field(area, Session(area), 0.1f);
            yield return null;
            var sounds = new List<Sfx>();
            Sound.Recorder = (effect, _) => sounds.Add(effect);

            yield return FaceStick(field, Direction.Up);
            yield return PressConfirm(field);
            yield return WaitFor(() => field.CurrentChase != null && field.Preempt.IsOpen, 5f);
            Assert.IsTrue(field.Preempt.IsOpen, "레일 추격의 첫 문제");
            yield return null;
            yield return null;
            float rule = field.CurrentChase.Gap, seen = field.SeenGap;
            yield return new WaitForSecondsRealtime(2.5f);
            Assert.AreEqual(rule, field.CurrentChase.Gap, 1e-4f, "규칙의 거리는 멈춰 있음");
            Assert.Less(field.SeenGap, seen - 0.3f, "화면에선 다가옴");
            Assert.GreaterOrEqual(field.SeenGap, ChaseProwl.NearestSeen);
            Assert.Greater(field.Centipede.Loom, 0.2f, "몸을 일으킴");
            Assert.IsTrue(field.Centipede.EyesLit, "빨간 눈");
            Assert.IsNotNull(field.Dread);
            Assert.Greater(field.Dread.Beats, 0, "심장박동");
            Sound.Recorder = null;
            CollectionAssert.Contains(sounds, Sfx.Heartbeat);
            CollectionAssert.Contains(sounds, Sfx.CentipedeRoar, "나타나며 포효");
            Object.Destroy(field.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator MissingTheForkFallsAndStartsThatPhaseAgain()
        {
            var area = ChaseArea();
            var session = Session(area);
            var field = Field(area, session, 0.1f);
            yield return null;

            yield return FaceStick(field, Direction.Up);
            yield return PressConfirm(field);
            yield return ChaseThrough(field, () => field.DeepCatches == 0, true, pressSwitch: false, maxSeconds: 40f);
            // 떨어지는 모습이 보임 (#352 사용자: 화면만 바뀌어 죽은 줄 모름) — 비명 → 작아지고 돌며 어두워짐 → 쿵
            var sounds = new System.Collections.Generic.List<Sfx>();
            Sound.Recorder = (s, _) => sounds.Add(s);
            var cart = field.GetComponentInChildren<RidingCart>();
            yield return WaitFor(() => field.PitFalls == 1 && cart.transform.localScale.x < 0.8f, 5f);
            Assert.Less(cart.transform.localScale.x, 0.8f, "멀어지며 작아짐");
            Assert.AreNotEqual(0f, cart.transform.localEulerAngles.z, "빙글 돎");
            Assert.AreEqual("으아아아아!!", field.LastMineLine);
            Assert.AreEqual(1, field.DeepCatches);
            Assert.AreEqual(DeepCatch.Fell, field.LastDeepCatch, "위 레일은 끊겨 있음 — 꼭 갈아타야 함 (사용자)");
            Assert.AreEqual(0, field.ChasesCaught, "보스 방으로 돌아가지 않음");
            yield return WaitFor(() => field.DeepRuns == 2, 5f);
            Sound.Recorder = null;
            CollectionAssert.IsSubsetOf(new[] { Sfx.FallWhoosh, Sfx.SkillHeavy }, sounds);
            CollectionAssert.DoesNotContain(sounds, Sfx.CentipedeScreech, "떨어진 것 — 잡힌 게 아님");
            Assert.IsTrue(cart.gameObject.activeSelf);
            Assert.AreEqual(1f, cart.transform.localScale.x, 1e-4f, "광차는 다시 원래대로");
            Assert.AreEqual(0f, cart.transform.localEulerAngles.z, 1e-3f);
            Assert.AreEqual(2, field.CurrentDeep.Phase, "그 페이즈 처음부터 (사용자)");
            Assert.AreEqual(DeepTunnel.LandX, field.CurrentDeep.X, 0.5f);
            StringAssert.Contains("선로 바꾸기", field.ToastMessage, "도움말");

            // 다 틀리면 잡힘 — 지네는 광차 자리에서 덮침 (#352: 맵 원점으로 날아가 화면에서 사라졌음)
            int faces = field.FaceShots;
            yield return ChaseThrough(field, () => field.DeepCatches == 1, false, maxSeconds: 40f);
            Assert.AreEqual(DeepCatch.Bitten, field.LastDeepCatch);
            var bittenAt = field.RidingCart.LeadBottom;
            yield return WaitFor(() => field.FaceShots == faces + 1, 5f);
            Assert.Less(Vector2.Distance(field.Centipede.Head, bittenAt), 1.5f, "지네가 광차를 덮침");
            yield return WaitFor(() => field.DeepRuns == 3, 5f);

            yield return ChaseThrough(field, () => field.IsChasing, true);
            Assert.AreEqual(1, field.ChasesEscaped, "다시 해서 이김");
            Assert.IsTrue(session.World.IsBossDefeated(area.BossId) || field.ChasesEscaped == 1);
            Object.Destroy(field.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator GettingCaughtStartsAgainFromTheBossRoom()
        {
            var area = ChaseArea();
            var session = Session(area);
            var field = Field(area, session, 0.1f);
            yield return null;

            // 깨우기 전의 추격 레일역
            yield return FaceStick(field, Direction.Down);
            yield return PressConfirm(field);
            StringAssert.Contains("이 광차로 도망쳐야겠어", field.LastMineLine);
            Assert.AreEqual(0, field.CartRides, "보스를 이기기 전엔 그냥 못 탐");
            var sounds = new System.Collections.Generic.List<Sfx>();
            Sound.Recorder = (s, _) => sounds.Add(s);

            yield return new WaitForSecondsRealtime(0.6f);
            yield return FaceStick(field, Direction.Up);
            yield return PressConfirm(field);
            yield return WaitFor(() => field.CurrentChase != null, 3f);
            yield return AnswerWhile(field, () => field.CurrentChase != null, false);
            yield return WaitFor(() => !field.IsChasing, 5f);
            Sound.Recorder = null;
            int screech = sounds.IndexOf(Sfx.CentipedeScreech);
            Assert.GreaterOrEqual(screech, 0, "얼굴이 덮치는 순간 괴성 (#352 사용자)");
            Assert.Greater(sounds.IndexOf(Sfx.CentipedeBite), screech, "그다음 턱이 콱");
            Assert.AreEqual(1, field.ChasesCaught, "다 틀리면 잡힘");
            Assert.AreEqual(0, field.ChasesEscaped);
            Assert.IsFalse(session.World.IsBossDefeated(area.BossId));
            Assert.AreEqual(new Vector2Int(4, 3), field.PlayerCell, "벌점 없이 보스 방에서 바로 다시 (사용자)");
            Assert.AreEqual(100, session.Hero.CurrentHp, "HP 그대로");
            Assert.AreEqual(2, field.FaceShots, "나타남 + 잡힘 (얼굴이 덮치고 턱이 콱 #341)");
            Assert.AreEqual(0, field.GetComponentsInChildren<CentipedeFace>(true).Length, "얼굴도 치움");
            StringAssert.Contains("다시 도전", field.ToastMessage);

            yield return new WaitForSecondsRealtime(0.7f);
            yield return FaceStick(field, Direction.Up);
            yield return PressConfirm(field);
            yield return WaitFor(() => field.CurrentChase != null, 3f);
            Assert.IsTrue(field.IsChasing, "바로 다시 도전");
            Assert.AreEqual(2, field.FaceShots, "다시 할 땐 클로즈업 없이 포효만 — 여러 번 보면 지침");
            Object.Destroy(field.gameObject);
            yield return null;
        }
    }
}
