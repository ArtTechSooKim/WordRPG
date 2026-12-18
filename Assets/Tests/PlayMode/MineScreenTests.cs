using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using WordRPG.Battle;
using WordRPG.Field;
using WordRPG.Game;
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
            var field = Field(area, session);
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
            Assert.GreaterOrEqual(asked[0], 8, "2페이즈 문제 3 + 낙석 + 3페이즈 1 + 폭탄 3");
            foreach (var line in new[] { "휴.. 따돌린 것 같아", "쿠오..!!!", "무슨소리지?", "어떡해! 지네가 많이 화난 것 같아!", "이대로는 못 따돌리겠는데?",
                         "점점 가까워져!!", "폭탄을 여러개 써볼까?", "좋아 그럼 폭탄 3개를 한번에 불붙여서 터뜨려보자" })
                CollectionAssert.Contains(field.ChaseLines, line, "사용자 대사");
            Assert.AreEqual("확인", field.ConfirmText, "[선로 바꾸기]는 끝나면 [확인]으로");
            Assert.IsNull(Sound.Looping, "도화선 소리가 멈춤");
            Assert.IsNull(field.CurrentChase);
            Assert.AreEqual(new Vector2Int(32, 2), field.PlayerCell, "끝 역 너머에 내림");
            Assert.Greater(session.Inventory.Gold, gold, "보스 골드");
            yield return WaitFor(() => session.World.IsBossDefeated(area.BossId), 5f);
            Assert.IsTrue(session.World.IsBossDefeated(area.BossId), "전투로 이긴 것과 같이 (WinBoss)");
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
            Assert.AreEqual(1, field.DeepCatches);
            Assert.AreEqual(DeepCatch.Fell, field.LastDeepCatch, "위 레일은 끊겨 있음 — 꼭 갈아타야 함 (사용자)");
            Assert.AreEqual(0, field.ChasesCaught, "보스 방으로 돌아가지 않음");
            yield return WaitFor(() => field.DeepRuns == 2, 5f);
            Assert.AreEqual(2, field.CurrentDeep.Phase, "그 페이즈 처음부터 (사용자)");
            Assert.AreEqual(DeepTunnel.LandX, field.CurrentDeep.X, 0.5f);
            StringAssert.Contains("선로 바꾸기", field.ToastMessage, "도움말");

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

            yield return new WaitForSecondsRealtime(0.6f);
            yield return FaceStick(field, Direction.Up);
            yield return PressConfirm(field);
            yield return WaitFor(() => field.CurrentChase != null, 3f);
            yield return AnswerWhile(field, () => field.CurrentChase != null, false);
            yield return WaitFor(() => !field.IsChasing, 5f);
            Assert.AreEqual(1, field.ChasesCaught, "다 틀리면 잡힘");
            Assert.AreEqual(0, field.ChasesEscaped);
            Assert.IsFalse(session.World.IsBossDefeated(area.BossId));
            Assert.AreEqual(new Vector2Int(4, 3), field.PlayerCell, "벌점 없이 보스 방에서 바로 다시 (사용자)");
            Assert.AreEqual(100, session.Hero.CurrentHp, "HP 그대로");
            StringAssert.Contains("다시 도전", field.ToastMessage);

            yield return new WaitForSecondsRealtime(0.7f);
            yield return FaceStick(field, Direction.Up);
            yield return PressConfirm(field);
            yield return WaitFor(() => field.CurrentChase != null, 3f);
            Assert.IsTrue(field.IsChasing, "바로 다시 도전");
            Object.Destroy(field.gameObject);
            yield return null;
        }
    }
}
