using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using WordRPG.Battle;
using WordRPG.Field;
using WordRPG.Game;
using WordRPG.Items;
using WordRPG.Monsters;
using Random = System.Random;

namespace WordRPG.Tests
{
    // 파묻두더지 (#310 사용자, GDD 9-18): 땅굴(한 차례 숨음 → 땅굴 공격 → 구멍에서 두더지 동료, 양옆 칸까지) ·
    // 반딧돌을 다 밝혔으면 눈부심(처음·땅굴에서 나왔을 때 아무나 때림 → 적응) / 아니면 아군이 어두워 아무나 때림 · 흙뿌리기
    public class BurrowGimmickTests
    {
        private const int Correct = 0; // FakeQuizProvider는 항상 0번이 정답
        private const int Wrong = 1;

        private static SkillData Burrow(int power = 1) =>
            TestData.Skill("burrow", SkillKind.Damage, SkillTarget.SingleEnemy, power).Set("chargeTurns", 1).Set("burrows", true);

        private static BattleEngine Start(bool dark, params SkillData[] bossSkills)
        {
            var strike = TestData.Skill("strike", SkillKind.Damage, SkillTarget.SingleEnemy, 1);
            var sweep = TestData.Skill("sweep", SkillKind.Damage, SkillTarget.AllEnemies, 1);
            var hero = TestData.Species("hero", new MonsterStats(5000, 10, 10), new MonsterStats(0, 0, 0), strike, sweep);
            var bite = TestData.Skill("bite", SkillKind.Damage, SkillTarget.SingleEnemy, 1);
            var pup = TestData.Species("pup", new MonsterStats(50, 1, 0), new MonsterStats(0, 0, 0), bite).Set("displayName", "꼬마두더지");
            var mole = TestData.Species("mole", new MonsterStats(9999, 1, 0), new MonsterStats(0, 0, 0), bossSkills)
                .Set("displayName", "파묻두더지").Set("gimmick", BossGimmick.Burrow).Set("minion", pup).Set("minionLevel", 5);
            return new BattleEngine(new List<MonsterInstance> { new MonsterInstance(hero, 1) }, new List<MonsterInstance> { new MonsterInstance(mole, 1) },
                new FakeQuizProvider(), new BattleConfig(10f, 3f, 1.5f, 0f, 2), new Random(1), canFlee: false) { ArenaDark = dark };
        }

        private static IReadOnlyList<BattleEvent> Use(BattleEngine battle, int skill, int answer)
        {
            var hero = battle.Party[0];
            var chosen = hero.Skills[skill].Target == SkillTarget.SingleEnemy ? battle.Enemies.FirstOrDefault(battle.CanTarget) : null;
            battle.SelectSkill(hero.Skills[skill], chosen);
            return battle.SubmitAnswer(answer, 1f);
        }

        [Test]
        public void BurrowHidesForATurnThenStrikesAndAMoleComesOutOfTheHole()
        {
            var battle = Start(dark: true, Burrow());
            var boss = battle.Enemies[0];
            var events = Use(battle, 1, Wrong);
            Assert.IsTrue(events.Any(e => e.Type == BattleEventType.Burrowed && e.Actor == boss), "땅굴을 팠다");
            Assert.IsTrue(battle.IsHidden(boss));
            Assert.IsFalse(battle.CanTarget(boss), "땅속이라 고를 수 없음");

            events = Use(battle, 1, Correct); // 광역도 땅속은 못 때림
            Assert.IsTrue(events.Any(e => e.Type == BattleEventType.Missed), "닿지 않음");
            Assert.IsFalse(events.Any(e => e.Type == BattleEventType.Damage && e.Target == boss), "땅속의 보스는 안 맞음");
            Assert.IsTrue(events.Any(e => e.Type == BattleEventType.SkillUsed && e.Actor == boss), "다음 차례에 땅굴 공격");
            Assert.IsTrue(events.Any(e => e.Type == BattleEventType.Damage && e.Target.IsPlayerSide), "주인공이 맞음");
            var grown = events.Single(e => e.Type == BattleEventType.MinionsGrown);
            Assert.AreEqual(1, grown.Summoned.Count, "구멍에서 하나씩");
            Assert.AreEqual(1, grown.Summoned[0].Index);
            Assert.AreEqual(5, grown.Summoned[0].Level);
            Assert.IsFalse(battle.IsHidden(boss), "땅굴에서 나옴");
        }

        [Test]
        public void MolesKeepComingUntilBothSideSlotsAreFull()
        {
            var battle = Start(dark: true, Burrow());
            var grownAt = new List<int>();
            for (int turn = 0; turn < 8; turn++)
                foreach (var e in Use(battle, 1, Wrong))
                    if (e.Type == BattleEventType.MinionsGrown) grownAt.AddRange(e.Summoned.Select(u => u.Index));
            CollectionAssert.AreEqual(new[] { 1, 2 }, grownAt, "보스 양옆 두 칸까지 (보스 + 동료 둘 = 3칸)");
            Assert.AreEqual(3, battle.Enemies.Count(e => !e.IsDefeated));
        }

        [Test]
        public void InTheDarkThePartyHitsAnyoneIncludingThemselves()
        {
            var scratch = TestData.Skill("scratch", SkillKind.Damage, SkillTarget.SingleEnemy, 1);
            var battle = Start(dark: true, scratch);
            Assert.IsTrue(battle.PartyBlinded);
            var hitTargets = new HashSet<BattleUnit>();
            int groping = 0;
            for (int turn = 0; turn < 30; turn++)
                foreach (var e in Use(battle, 0, Correct))
                {
                    if (e.Type == BattleEventType.Groping) groping++;
                    if (e.Type == BattleEventType.Damage && e.Actor == battle.Party[0]) hitTargets.Add(e.Target);
                }
            Assert.Greater(groping, 0, "어두워서 잘 안 보인다");
            Assert.IsTrue(hitTargets.Contains(battle.Party[0]), "자기 자신도 맞음");
            Assert.IsTrue(hitTargets.Contains(battle.Enemies[0]), "적도 맞음");
            Assert.IsFalse(battle.Party.Concat(battle.Enemies).Any(battle.IsDazzled), "어두우면 눈부심 없음");
        }

        [Test]
        public void WhenEveryStoneIsLitTheMoleIsDazzledAtFirstAndAfterComingOut()
        {
            var scratch = TestData.Skill("scratch", SkillKind.Damage, SkillTarget.SingleEnemy, 1);
            var battle = Start(dark: false, scratch, Burrow());
            var boss = battle.Enemies[0];
            Assert.IsFalse(battle.PartyBlinded, "밝으면 아군은 잘 보임");

            var first = Use(battle, 0, Wrong);
            int dazzled = first.ToList().FindIndex(e => e.Type == BattleEventType.Dazzled && e.Actor == boss);
            Assert.GreaterOrEqual(dazzled, 0, "처음에 눈이 부시다");
            Assert.IsTrue(first.Skip(dazzled).Any(e => e.Type == BattleEventType.SkillUsed && e.Actor == boss && e.Skill == scratch), "기본 공격(할퀴기)으로 아무나");
            Assert.IsTrue(first.Any(e => e.Type == BattleEventType.Adapted && e.Actor == boss), "밝기에 적응했다");
            Assert.IsFalse(first.Any(e => e.Type == BattleEventType.Groping), "아군은 고른 대상을 때림");

            // 땅굴에서 나온 다음 차례에 다시 눈이 부심
            bool emerged = false, dazzledAfter = false;
            for (int turn = 0; turn < 40 && !dazzledAfter; turn++)
            {
                var events = Use(battle, 0, Wrong);
                if (emerged) dazzledAfter = events.Any(e => e.Type == BattleEventType.Dazzled && e.Actor == boss);
                if (events.Any(e => e.Type == BattleEventType.MinionsGrown)) emerged = true;
            }
            Assert.IsTrue(emerged, "땅굴을 한 번은 팜");
            Assert.IsTrue(dazzledAfter, "땅굴에서 나오면 다시 눈이 부심");
        }

        [Test]
        public void DirtThrowIsAnEventForTheScreen()
        {
            var dirt = TestData.Skill("dirt", SkillKind.Damage, SkillTarget.AllEnemies, 1).Set("throwsDirt", true);
            var battle = Start(dark: true, dirt);
            var events = Use(battle, 1, Wrong);
            var thrown = events.ToList().FindIndex(e => e.Type == BattleEventType.DirtThrown);
            Assert.GreaterOrEqual(thrown, 0, "흙뿌리기");
            Assert.Greater(thrown, events.ToList().FindIndex(e => e.Type == BattleEventType.SkillUsed && e.Actor == battle.Enemies[0]), "기술을 쓴 뒤");
        }

        [Test]
        public void OtherBossesIgnoreTheDarkness()
        {
            var bite = TestData.Skill("bite", SkillKind.Damage, SkillTarget.SingleEnemy, 1);
            var hero = TestData.Species("hero", new MonsterStats(500, 10, 10), new MonsterStats(0, 0, 0), bite);
            var vine = TestData.Species("vine", new MonsterStats(999, 1, 0), new MonsterStats(0, 0, 0), bite).Set("gimmick", BossGimmick.Overgrow);
            var battle = new BattleEngine(new List<MonsterInstance> { new MonsterInstance(hero, 1) }, new List<MonsterInstance> { new MonsterInstance(vine, 1) },
                new FakeQuizProvider(), new BattleConfig(), new Random(1), canFlee: false) { ArenaDark = true };
            Assert.IsFalse(battle.PartyBlinded, "어둠 기믹은 파묻두더지만 (동굴의 말줄임덩굴은 그대로)");
        }

        [Test]
        public void TheRealMoleMatchesWhatTheUserAskedFor()
        {
            var boss = AssetDatabase.LoadAssetAtPath<MonsterSpecies>("Assets/Data/Monsters/boss_burrow_mole.asset");
            Assert.IsNotNull(boss);
            Assert.AreEqual("파묻두더지", boss.DisplayName);
            Assert.AreEqual(BossGimmick.Burrow, boss.Gimmick);
            StringAssert.Contains("반딧돌", boss.GimmickHint, "패배 조언 = 반딧돌을 다 켜면 (사용자)");
            Assert.IsNotNull(boss.Minion, "구멍에서 나오는 두더지 동료");
            Assert.AreEqual(0, boss.Minion.ExpReward);
            Assert.AreEqual(0, boss.Minion.GoldReward);
            var skills = boss.Skills.ToList();
            Assert.IsTrue(skills.Any(s => s.Burrows && s.ChargeTurns == 1), "땅굴 공격 (한 차례 땅속)");
            Assert.IsTrue(skills.Any(s => s.ThrowsDirt), "흙뿌리기");
            Assert.IsTrue(skills.Any(s => !s.Burrows && s.ChargeTurns == 1 && s.DisplayName == "발톱 공격"), "힘을 모으다 → 발톱 공격");
            Assert.IsTrue(skills.Any(s => s.Target == SkillTarget.SingleEnemy && s.ChargeTurns == 0 && !s.Burrows && !s.ThrowsDirt),
                "눈이 부실 때 쓰는 기본 공격(할퀴기)");
        }
    }

    // 갈라진 틈 '%' · 곡괭이질 (#310 사용자): 기술문서 곡괭이질을 가지기만 해도 됨, 세 번 '깡'이면 벌어짐 (틀리면 '틱' — 벌점 없음)
    public class PickCrackTests
    {
        //  y=3  ##%%##   틈 둘 (2,3)(3,3) — 한 덩어리
        //  y=2  #::::#
        //  y=1  #P:::#
        //  y=0  ##D###
        private const string Map =
            "######\n" +
            "##%%##\n" +
            "#::::#\n" +
            "#P:::#\n" +
            "##D###";

        private static ItemData Pickaxe()
        {
            var skill = TestData.Skill("pick", SkillKind.Damage, SkillTarget.SingleEnemy, 42);
            return TestData.Item("skilldoc_pick").Set("kind", ItemKind.SkillDocument).Set("taughtSkill", skill);
        }

        private static FieldArea Area(ItemData tool) =>
            ScriptableObject.CreateInstance<FieldArea>().Set("areaId", "deep").Set("map", Map).Set("theme", FieldTheme.Cave).Set("crackTool", tool);

        private static GameSession Session() => GameSession.NewGame(TestData.Hero(new MonsterStats(100, 10, 10)), 3);

        [Test]
        public void TheCrackIsATaggedBlockThatOpensWhenDone()
        {
            var area = Area(Pickaxe());
            var crack = new Vector2Int(2, 3);
            Assert.AreEqual(FieldTile.Crack, area.Map.Get(crack));
            Assert.IsFalse(FieldMap.IsWalkable(FieldTile.Crack));
            Assert.IsTrue(FieldMap.IsInteractive(FieldTile.Crack));
            Assert.AreEqual("갈라진 틈", area.LandmarkName(crack));
            Assert.IsTrue(FieldThemes.Supports(FieldTheme.Cave, FieldTile.Crack));
            Assert.IsFalse(FieldThemes.Supports(FieldTheme.Forest, FieldTile.Crack), "깊은 동굴(동굴 테마)에서만");

            var session = Session();
            Assert.IsFalse(CellState.IsPassable(area, session, crack));
            var opened = PickCracks.Open(area, session.World, crack);
            CollectionAssert.AreEquivalent(new[] { new Vector2Int(2, 3), new Vector2Int(3, 3) }, opened, "붙은 틈은 한 번에");
            Assert.IsTrue(CellState.IsPassable(area, session, new Vector2Int(3, 3)));
            Assert.IsTrue(CellState.IsDone(area, session, crack), "벌어진 모습");
            Assert.IsEmpty(PickCracks.Open(area, session.World, crack), "이미 벌어짐");

            var copy = JsonUtility.FromJson<WorldState>(JsonUtility.ToJson(session.World));
            Assert.IsTrue(PickCracks.IsOpen(area, copy, crack), "세이브에 남음 (WorldState 이벤트)");
        }

        [Test]
        public void HoldingTheDocumentIsEnough()
        {
            var tool = Pickaxe();
            var area = Area(tool);
            var session = Session();
            Assert.IsFalse(PickCracks.HasTool(area, session), "곡괭이가 필요하겠어…");
            session.Inventory.Add(tool);
            Assert.IsTrue(PickCracks.HasTool(area, session), "기술문서만 가져도 (사용자)");
            session.Inventory.TryRemove(tool);
            session.Hero.LearnSkill(tool);
            Assert.IsTrue(PickCracks.HasTool(area, session), "배웠어도");
            Assert.IsFalse(PickCracks.HasTool(Area(null), session), "도구가 정해지지 않은 지역");
        }

        [Test]
        public void ThreeClangsInARowOpenIt()
        {
            var dig = new PickaxeDig();
            Assert.IsTrue(dig.Swing(true), "깡");
            Assert.IsTrue(dig.Swing(true));
            Assert.IsFalse(dig.Done);
            Assert.IsTrue(dig.Swing(true));
            Assert.IsTrue(dig.Done, "연속 세 번 깡");
            Assert.IsFalse(dig.Failed);
            Assert.AreEqual(3, dig.Swings);
            Assert.IsFalse(dig.Swing(true), "다 벌어지면 끝");
            Assert.AreEqual(3, dig.Swings);
        }

        // #321 사용자: 한 번이라도 틀리면 '팅' 하고 끝 — 다시 하면 처음부터 (예전엔 틀려도 다음 문제)
        [Test]
        public void OneMissEndsTheDig()
        {
            var dig = new PickaxeDig();
            dig.Swing(true);
            dig.Swing(true);
            Assert.IsFalse(dig.Swing(false), "팅");
            Assert.IsTrue(dig.Failed);
            Assert.IsTrue(dig.Over);
            Assert.IsFalse(dig.Done, "두 번 깡이어도 안 벌어짐");
            Assert.IsFalse(dig.Swing(true), "끝난 뒤엔 더 휘두를 수 없음");
            Assert.AreEqual(2, dig.Hits);
            Assert.AreEqual(3, dig.Swings);
            var again = new PickaxeDig();
            Assert.AreEqual(0, again.Hits, "다시 하면 처음부터");
        }
    }

    // 깊은 동굴 지역 데이터 (#310): 첫 기록 · 빛의 틈 빛 · 열쇠는 틈 안 · 동굴과 계단으로 이어짐
    public class DeepCaveDataTests
    {
        private static FieldArea Load(string id) => AssetDatabase.LoadAssetAtPath<FieldArea>($"Assets/Data/Areas/{id}.asset");

        [Test]
        public void RecordsAreReadInMapOrder()
        {
            var area = Load("deep_cave");
            var records = area.Map.FindAll(FieldTile.Record);
            Assert.AreEqual(4, records.Count, "첫 기록 4줄 (시놉시스)");
            Assert.AreEqual(records.Count, area.Records.Count, "R마다 글 한 줄");
            var top = records.OrderByDescending(c => c.y).First();
            var bottom = records.OrderBy(c => c.y).First();
            StringAssert.StartsWith("우리는 처음 생긴 말", area.RecordLine(top), "맨 위 = 메아리 회랑");
            StringAssert.Contains("· · ·", area.RecordLine(bottom), "빛의 틈 쪽은 모래에 깎임");
            Assert.IsNull(area.RecordLine(area.Map.Start), "R이 아니면 없음");
        }

        // 이어진 갈라진 틈 두 칸에 이름표가 둘 붙어 '갈라진 갈라진 틈'처럼 겹쳐 보였음 (#310 캡처) → 한 덩어리에 하나
        [Test]
        public void AJoinedCrackHasOneNameTag()
        {
            var area = Load("deep_cave");
            var cracks = area.Map.FindAll(FieldTile.Crack);
            Assert.Greater(cracks.Count, 1, "틈이 두 칸 이상 이어짐");
            Assert.AreEqual(1, cracks.Count(c => area.LandmarkName(c) != null), "이름표는 하나");
            Assert.AreEqual("갈라진 틈", cracks.Select(area.LandmarkName).Single(n => n != null));
        }

        [Test]
        public void TheKeyIsBehindTheCrackAndThePickaxeIsBeforeIt()
        {
            var area = Load("deep_cave");
            var map = area.Map;
            Assert.IsNotNull(area.CrackTool, "곡괭이 = 기술문서");
            Assert.AreEqual(ItemKind.SkillDocument, area.CrackTool.Kind);
            Assert.AreEqual("곡괭이질", area.CrackTool.TaughtSkill.DisplayName);
            Assert.IsNotEmpty(map.FindAll(FieldTile.Crack));

            var shut = FieldReach.Flood(map, gatesOpen: false, hazeCleared: _ => false);
            var key = map.FindAll(FieldTile.Key).Single();
            bool Touches(HashSet<Vector2Int> cells, Vector2Int cell) =>
                new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right }.Any(d => cells.Contains(cell + d));
            Assert.IsFalse(Touches(shut, key), "틈을 벌리지 않으면 열쇠에 못 감");
            Assert.IsTrue(map.FindAll(FieldTile.Crack).Any(c => Touches(shut, c)), "틈 앞까지는 감");
            // 곡괭이 기술문서는 틈 밖 상자 (무너진 갱도)
            int index = area.ChestContents.ToList().FindIndex(c => c.Item == area.CrackTool);
            Assert.GreaterOrEqual(index, 0, "상자에 곡괭이질 기술문서");
            var chestCells = map.FindAll(FieldTile.Chest).OrderByDescending(c => c.y).ThenBy(c => c.x).ToList();
            Assert.IsTrue(Touches(shut, chestCells[index]), "곡괭이는 틈을 벌리기 전에 얻음");
        }

        // #314 사용자 (2.0 고리 ①): 옛말 화석을 가지고 빛의 틈 앞에 서면 화석이 떨림 — 2.0에서 화석이 틈을 엶
        [Test]
        public void TheFossilStirsAtTheLightCrack()
        {
            var area = Load("deep_cave");
            var fossil = area.Boss.RewardRelic;
            Assert.AreEqual("relic_fossil", fossil.RelicId, "파묻두더지의 보상 = 옛말 화석");
            var session = GameSession.NewGame(TestData.Hero(new MonsterStats(100, 10, 10)), 3);
            Assert.IsFalse(PickCracks.FossilStirs(area, session.Hero), "화석이 없으면 바람 냄새만");
            session.Hero.AddRelic(fossil);
            Assert.IsTrue(PickCracks.FossilStirs(area, session.Hero));
            Assert.IsFalse(PickCracks.FossilStirs(Load("cave"), session.Hero), "다른 지역 보스의 보상이 아님");
            Assert.IsFalse(PickCracks.FossilStirs(null, session.Hero), "데이터가 없어도 안전");
        }

        [Test]
        public void TheLightCrackLeaksLightAlongTheWayNotThroughWalls()
        {
            var map = Load("deep_cave").Map;
            var crack = map.FindAll(FieldTile.LightCrack).Single();
            var lights = CaveLight.CrackLights(map);
            Assert.IsNotEmpty(lights);
            foreach (var light in lights)
            {
                var cell = new Vector2Int(Mathf.FloorToInt(light.Center.x), Mathf.FloorToInt(light.Center.y));
                Assert.IsTrue(map.IsWalkable(cell), $"걸을 수 있는 칸에만 {cell}");
            }
            var near = lights.OrderBy(l => (l.Center - (Vector2)crack).sqrMagnitude).First();
            var far = lights.OrderByDescending(l => (l.Center - (Vector2)crack).sqrMagnitude).First();
            Assert.Greater(near.Strength, far.Strength, "틈에 가까울수록 밝음");
        }

        [Test]
        public void StairsJoinTheCaveBossRoomAndTheDeepCave()
        {
            var cave = Load("cave");
            var deep = Load("deep_cave");
            var jungle = Load("jungle");
            Assert.AreEqual(2, cave.Exits.Count);
            Assert.AreSame(deep, cave.Exits[0].Target, "동굴 0 = 깊은 동굴 (맨 위 계단)");
            Assert.AreSame(cave, cave.Exits[0].OpenedByBossOf, "말줄임덩굴을 물리치면 열림");
            Assert.AreSame(jungle, cave.Exits[1].Target);
            Assert.AreEqual(1, jungle.Exits.First(e => e.Target == cave).TargetDoorIndex, "정글 → 동굴은 아래 출입구(1번)");
            Assert.AreEqual(2, deep.Exits.Count, "깊은 동굴 0 = 계단(동굴) · 1 = 갱도 끝 도르래 승강기(광산 #324)");
            Assert.AreSame(cave, deep.Exits[0].Target);
            Assert.AreEqual(0, deep.Exits[0].TargetDoorIndex);
            Assert.AreEqual(FieldTheme.Cave, deep.Theme);
            Assert.IsTrue(deep.RequiresFullVersion);
            Assert.AreSame(cave.Words, deep.Words, "단어는 같이 씀 (사용자)");
            Assert.AreEqual(150, deep.BossGateWords);
            Assert.Greater(deep.StoryOrder, cave.StoryOrder);
            var top = cave.Map.Doors.OrderByDescending(d => d.y).First();
            Assert.AreEqual(FieldTile.Stairs, cave.Map.Get(top + Vector2Int.down), "동굴 맨 위 출입구 앞은 돌계단");
        }
    }
}
