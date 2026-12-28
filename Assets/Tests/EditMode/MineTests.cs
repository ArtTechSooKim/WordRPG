using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using WordRPG.Field;
using WordRPG.Game;
using WordRPG.Items;
using WordRPG.Monsters;

namespace WordRPG.Tests
{
    // 1.5 광산 (#324 사용자, GDD 9-19): 레일역·광차 · 큰 바위 더미(단어마이트) · 벽 횃불 · 도르래 승강기 · 보스 추격(ChaseRun) 규칙
    public class MineRulesTests
    {
        // 위 = 레일역 둘을 잇는 레일 (s ↔ s), 가운데 = 추격 레일역 c → 끝 역 s, 아래 = 바위 더미 & 둘이 붙은 덩어리 + 횃불
        private const string Map =
            "##########\n" +
            "#.srrrrs.#\n" +
            "#........#\n" +
            "#.crrrrs.#\n" +
            "#P.......#\n" +
            "#t###&&###\n" +
            "#....:...#\n" +
            "##########";

        private static FieldMap Parse() => FieldMap.Parse(Map);
        private static Vector2Int At(int x, int row) => new Vector2Int(x, 7 - row); // 글자 줄(위 = 0) → 맵 좌표(아래 = 0)

        [Test]
        public void ACartRidesTheTrackToTheOtherStation()
        {
            var map = Parse();
            var ride = MineRails.Ride(map, At(2, 1));
            Assert.AreEqual(5, ride.Count, "레일 4칸 + 도착 역");
            Assert.AreEqual(At(7, 1), ride.Last());
            Assert.AreEqual(At(2, 1), MineRails.Ride(map, At(7, 1)).Last(), "거꾸로도 탐");
            Assert.AreEqual(At(1, 1), MineRails.ExitCell(map, At(2, 1)), "레일 반대쪽에서 내림");
            Assert.AreEqual(At(8, 1), MineRails.ExitCell(map, At(7, 1)));
            Assert.IsEmpty(MineRails.Ride(map, At(1, 2)), "역이 아니면 길 없음");
        }

        [Test]
        public void TheChaseRailCannotBeRiddenBackwardsBeforeTheBoss()
        {
            var map = Parse();
            var chaseStation = At(2, 3);
            var end = At(7, 3);
            Assert.IsTrue(map.IsChaseStation(chaseStation));
            Assert.IsFalse(map.IsChaseStation(end));
            Assert.AreEqual(FieldTile.Station, map.Get(chaseStation), "추격 레일역도 레일역 칸");
            Assert.IsTrue(MineRails.CanRide(map, chaseStation, false), "보스 방 → 끝 역은 도망칠 때 탐");
            Assert.IsFalse(MineRails.CanRide(map, end, false), "보스를 이기기 전엔 끝 역 → 보스 방 못 감");
            Assert.IsTrue(MineRails.CanRide(map, end, true), "이긴 뒤엔 보통 레일");

            // 도달 검사도 같은 규칙: 끝 역 옆에서 출발하면 보스 방 쪽 역 옆에 못 감 (지금 맵은 걸어서도 이어져 있어 레일만 따로 봄)
            var walled = FieldMap.Parse(
                "##########\n" +
                "#Pcrrrrs.#\n" +
                "##########");
            var station = walled.FindAll(FieldTile.Station).First(c => !walled.IsChaseStation(c));
            var from = station + Vector2Int.right;
            var shut = FieldReach.Flood(walled, from: from, chaseOpen: false);
            Assert.IsFalse(shut.Contains(walled.Start), "닫힌 추격 레일은 거꾸로 못 탐");
            var open = FieldReach.Flood(walled, from: from, chaseOpen: true);
            Assert.IsTrue(open.Contains(walled.Start), "이긴 뒤엔 탐");
        }

        [Test]
        public void BlastingABoulderOpensTheWholeHeap()
        {
            var map = Parse();
            var area = ScriptableObject.CreateInstance<FieldArea>().Set("areaId", "mine_test").Set("map", Map).Set("theme", FieldTheme.Cave);
            var world = new WorldState();
            var heap = At(5, 5);
            Assert.AreEqual(FieldTile.Boulder, map.Get(heap));
            Assert.IsFalse(Boulders.IsBlasted(area, world, heap));
            var opened = Boulders.Blast(area, world, heap);
            CollectionAssert.AreEquivalent(new[] { At(5, 5), At(6, 5) }, opened, "붙은 바위 더미가 한꺼번에");
            Assert.IsTrue(Boulders.IsBlasted(area, world, At(6, 5)));
            Assert.IsEmpty(Boulders.Blast(area, world, heap), "두 번 터지지 않음");
            Assert.IsEmpty(Boulders.Blast(area, world, At(1, 4)), "바위 더미가 아니면 그대로");

            var below = At(5, 6);
            Assert.IsFalse(FieldReach.Flood(map, hazeCleared: _ => false).Contains(below), "터뜨리기 전엔 아래로 못 감");
            Assert.IsTrue(FieldReach.Flood(map, hazeCleared: c => Boulders.IsBlasted(area, world, c)).Contains(below));
        }

        // #336 사용자: '위에서는 지름길 못 터뜨리게' — 한쪽에서만 터지는 덩어리는 정한 쪽에 서 있을 때만 (덩어리의 어느 칸을 적어도 됨)
        [Test]
        public void AOneWayBoulderBlastsOnlyFromItsSide()
        {
            var area = ScriptableObject.CreateInstance<FieldArea>().Set("areaId", "mine_test").Set("map", Map).Set("theme", FieldTheme.Cave);
            var heap = At(5, 5);
            var above = At(5, 4);
            var below = At(6, 6);
            Assert.IsTrue(Boulders.CanBlastFrom(area, heap, above), "정하지 않은 바위 더미는 어느 쪽에서나");
            Assert.IsTrue(Boulders.CanBlastFrom(area, heap, below));

            area.Set("oneWayBoulders", new List<OneWayBoulder> { new OneWayBoulder(At(6, 5), Direction.Down) });
            Assert.IsFalse(Boulders.CanBlastFrom(area, heap, above), "위에선 못 터뜨림");
            Assert.IsTrue(Boulders.CanBlastFrom(area, heap, below), "아래에선 터뜨림");
            Assert.IsTrue(Boulders.CanBlastFrom(area, At(6, 5), At(6, 6)), "덩어리의 다른 칸도 같음");

            area.Set("oneWayBoulders", new List<OneWayBoulder> { new OneWayBoulder(At(5, 5), Direction.Up) });
            Assert.IsTrue(Boulders.CanBlastFrom(area, heap, above));
            Assert.IsFalse(Boulders.CanBlastFrom(area, heap, below));
        }

        // #339 사용자 '지네가 사사삭 지나가는 연출': 보스를 이기기 전, 정한 칸(옆 칸까지)에 처음 오면 세이브마다 한 번
        [Test]
        public void TheBossOmenPlaysOnceNearItsCellBeforeTheBoss()
        {
            var bite = TestData.Skill("bite", SkillKind.Damage, SkillTarget.SingleEnemy, 1);
            var centipede = TestData.Species("centipede", new MonsterStats(40, 1, 5), new MonsterStats(0, 0, 0), bite);
            var area = ScriptableObject.CreateInstance<FieldArea>().Set("areaId", "mine_test").Set("map", Map).Set("theme", FieldTheme.Cave);
            var world = new WorldState();
            var trigger = At(4, 2);
            Assert.IsFalse(BossOmen.IsDue(area, world, trigger), "지나갈 길이 없으면 없음");
            area.Set("bossOmenTrigger", trigger).Set("bossOmenPath", new List<Vector2Int> { At(9, 2), At(0, 2) });
            Assert.IsFalse(BossOmen.IsDue(area, world, trigger), "보스가 없는 지역이면 없음");
            area.Set("boss", new BossEncounter(centipede, 3));
            Assert.IsTrue(BossOmen.IsDue(area, world, trigger));
            Assert.IsTrue(BossOmen.IsDue(area, world, trigger + new Vector2Int(1, 1)), "옆 칸(대각선)까지");
            Assert.IsFalse(BossOmen.IsDue(area, world, trigger + new Vector2Int(2, 0)), "멀면 아직");

            BossOmen.Mark(area, world);
            Assert.IsTrue(world.HasEvent("boss_omen:mine_test"), "세이브 = WorldState 이벤트");
            Assert.IsFalse(BossOmen.IsDue(area, world, trigger), "한 번만");

            var beaten = new WorldState();
            beaten.MarkBossDefeated(area.BossId);
            Assert.IsFalse(BossOmen.IsDue(area, beaten, trigger), "보스를 이긴 뒤엔 없음 (다시 싸우기만)");
        }

        [Test]
        public void ATorchLightsWhenTheHeroComesNear()
        {
            var area = ScriptableObject.CreateInstance<FieldArea>().Set("areaId", "mine_test").Set("map", Map).Set("theme", FieldTheme.Cave);
            var world = new WorldState();
            var torch = At(1, 5);
            Assert.AreEqual(FieldTile.Torch, area.Map.Get(torch));
            Assert.IsFalse(Torches.IsLit(area, world, torch));
            world.Reveal(area.AreaId, area.Map.Width, area.Map.Height, At(1, 4));
            Assert.IsTrue(Torches.IsLit(area, world, torch), "가까이 오면(탐험 기록) 켜짐 — 세이브 칸 없음");
            Assert.IsFalse(Torches.IsLit(area, world, At(1, 4)), "횃불 칸만");
            var lights = CaveLight.StaticLights(area.Map, _ => false, cell => world.IsExplored(area.AreaId, cell));
            Assert.IsTrue(lights.Any(l => Vector2.Distance(l.Center, new Vector2(torch.x + 0.5f, torch.y)) < 0.01f && l.Radius == CaveLight.TorchRadius),
                "켜진 횃불은 빛");
        }

        [Test]
        public void WordmiteWorksJustByCarryingTheDocument()
        {
            var doc = TestData.Item("skilldoc_wordmite").Set("kind", ItemKind.SkillDocument);
            var area = ScriptableObject.CreateInstance<FieldArea>().Set("areaId", "mine_test").Set("map", Map).Set("blastTool", doc);
            var session = GameSession.NewGame(TestData.Hero(new MonsterStats(100, 10, 10)), 3);
            Assert.IsFalse(Wordmite.Has(area, session));
            session.Inventory.Add(doc);
            Assert.IsTrue(Wordmite.Has(area, session), "배우지 않아도 가지고만 있으면 (곡괭이질과 같은 규칙)");
            Assert.IsFalse(Wordmite.Has(ScriptableObject.CreateInstance<FieldArea>(), session), "도구가 없는 지역");
            Assert.IsFalse(Wordmite.Has(null, session));
        }

        [Test]
        public void ArrivingByLiftStandsBesideIt()
        {
            var map = FieldMap.Parse("#####\n##e##\n#.P.#\n#####");
            var lift = map.Doors.Single();
            Assert.AreEqual(FieldTile.Lift, map.Get(lift), "승강기도 출입구 번호에 들어감");
            Assert.IsFalse(map.IsWalkable(lift), "막힌 칸 — [확인]으로 탐");
            Assert.AreEqual(lift + Vector2Int.down, MineLift.ArrivalCell(map, lift));
            var deep = ScriptableObject.CreateInstance<FieldArea>().Set("storyOrder", 6);
            var mine = ScriptableObject.CreateInstance<FieldArea>().Set("storyOrder", 7);
            Assert.IsTrue(MineLift.GoesDown(deep, mine), "'내려가볼까?' + 긴 연출");
            Assert.IsFalse(MineLift.GoesDown(mine, deep), "'올라가볼까?'");
        }

        // 추격 (#324 사용자 '추격이 곧 보스전'): 몇 초마다 한 문제 — 다 맞히면 따돌림, 다 틀리면 잡힘, 안 풀면 결국 잡힘
        private static ChaseRun Run(float length, bool? answer)
        {
            var run = new ChaseRun(length);
            for (int frame = 0; frame < 10000 && !run.Over; frame++)
            {
                if (run.QuestionDue && answer.HasValue)
                {
                    run.Answer(answer.Value);
                    continue;
                }
                run.Tick(1f / 30f);
            }
            return run;
        }

        [Test]
        public void AnsweringRightEscapesAndWrongGetsCaught()
        {
            const float length = 62f; // 실제 추격 레일쯤
            var good = Run(length, true);
            Assert.IsTrue(good.Escaped, "다 맞히면 끝 역까지");
            Assert.Greater(good.Correct, 2, "가는 동안 문제가 여러 번");
            Assert.AreEqual(0, good.Wrong);

            var bad = Run(length, false);
            Assert.IsTrue(bad.Caught, "다 틀리면 잡힘");
            Assert.Less(bad.Cart, length);

            Assert.IsTrue(Run(length, null).Caught, "문제를 안 풀면(광차가 느려서) 결국 잡힘");
        }

        [Test]
        public void ARightAnswerStopsTheBossAndAWrongOneBringsItClose()
        {
            var run = new ChaseRun(100f);
            run.Tick(1f);
            float gap = run.Gap;
            run.Answer(true);
            Assert.IsTrue(run.Stunned);
            run.Tick(ChaseRun.StunSeconds);
            Assert.AreEqual(Mathf.Min(ChaseRun.MaxGap, gap + ChaseRun.CartSpeed * ChaseRun.StunSeconds), run.Gap, 0.01f, "막힌 동안 광차만 감");
            Assert.LessOrEqual(run.Gap, ChaseRun.MaxGap, "너무 멀어지지 않음");
            gap = run.Gap;
            run.Answer(false);
            Assert.AreEqual(gap - ChaseRun.LungeCells, run.Gap, 0.01f);
            Assert.IsFalse(run.QuestionDue, "답한 뒤엔 조금 있다가 다음 문제");
            Assert.AreEqual(ChaseRun.QuestionEvery, run.UntilQuestion, 0.01f);
        }

        [Test]
        public void NoQuestionsRightBeforeTheEndStation()
        {
            var far = new ChaseRun(40f);
            far.Tick(ChaseRun.FirstQuestion + 0.01f);
            Assert.IsTrue(far.QuestionDue, "출발하고 조금 뒤 첫 문제");
            var near = new ChaseRun(ChaseRun.CartSpeed * ChaseRun.FirstQuestion + 2f);
            near.Tick(ChaseRun.FirstQuestion + 0.01f);
            Assert.IsFalse(near.Over);
            Assert.IsFalse(near.QuestionDue, "끝 역 몇 칸 앞부터는 그냥 달려 들어감");
        }
    }

    // 광산 데이터 (#324): 실제 에셋이 설계와 맞는지
    public class MineDataTests
    {
        private static FieldArea Load(string id) => AssetDatabase.LoadAssetAtPath<FieldArea>($"Assets/Data/Areas/{id}.asset");

        private static bool Touches(HashSet<Vector2Int> cells, Vector2Int cell) =>
            new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right }.Any(d => cells.Contains(cell + d));

        [Test]
        public void TheLiftJoinsTheDeepCaveAndTheMineAfterTheMole()
        {
            var deep = Load("deep_cave");
            var mine = Load("mine");
            Assert.IsNotNull(mine, "광산 지역 에셋 (Create Sample Data)");
            Assert.AreSame(mine, deep.Exits[1].Target, "깊은 동굴 1 = 갱도 끝 도르래 승강기");
            Assert.AreSame(deep, deep.Exits[1].OpenedByBossOf, "파묻두더지를 물리치면 (사용자)");
            Assert.AreEqual(FieldTile.Lift, deep.Map.Get(deep.Map.Doors[1]));
            Assert.AreSame(deep, mine.Exits.Single().Target);
            Assert.AreEqual(1, mine.Exits.Single().TargetDoorIndex);
            Assert.AreEqual(FieldTile.Lift, mine.Map.Get(mine.Map.Doors.Single()));
            Assert.IsTrue(MineLift.GoesDown(deep, mine));
            Assert.IsTrue(Touches(FieldReach.Flood(deep.Map), deep.Map.Doors[1]), "갱도 끝 승강기 앞까지 감");
            Assert.AreEqual(mine.Map.Start, MineLift.ArrivalCell(mine.Map, mine.Map.Doors.Single()) + Vector2Int.down,
                "승강기에서 내리면 바로 아래가 시작 자리");
        }

        [Test]
        public void TheMineIsAFullVersionCaveWithTheSameWords()
        {
            var deep = Load("deep_cave");
            var mine = Load("mine");
            Assert.AreEqual(FieldTheme.Cave, mine.Theme);
            Assert.IsTrue(mine.RequiresFullVersion);
            Assert.AreSame(deep.Words, mine.Words, "고급 300을 같이 (시놉시스 7장)");
            Assert.AreEqual(180, mine.BossGateWords, "깊은 동굴 150 다음");
            Assert.AreEqual(EncounterStyle.Roaming, mine.EncounterStyle);
            Assert.IsNotNull(mine.WaterEncounters, "녹물 웅덩이의 녹물도롱뇽");
            Assert.Greater(mine.StoryOrder, deep.StoryOrder);
            Assert.Less(mine.StoryOrder, Load("secret_forest").StoryOrder, "비밀의 숲은 맨 뒤");
            Assert.IsTrue(mine.HasDictionary);
        }

        [Test]
        public void MonstersAreStrongerVersionsOfTheDeepCaveOnes()
        {
            var mine = Load("mine");
            var deep = Load("deep_cave");
            var ids = mine.Encounters.Entries.Select(e => e.Species.SpeciesId).Concat(mine.WaterEncounters.Entries.Select(e => e.Species.SpeciesId)).ToList();
            CollectionAssert.AreEquivalent(new[] { "round_bat", "pick_skeleton", "overwrite_spider", "rust_newt" }, ids);
            int deepTop = deep.Encounters.Entries.Max(e => e.MaxLevel);
            Assert.IsTrue(mine.Encounters.Entries.All(e => e.MinLevel > deepTop), "깊은 동굴보다 높은 레벨 (Lv26~29)");
            Assert.IsTrue(mine.Encounters.Entries.All(e => e.MaxLevel <= 29));
            Assert.Greater(mine.Boss.Level, deep.Boss.Level);
        }

        [Test]
        public void TheBossIsAChase()
        {
            var mine = Load("mine");
            var boss = mine.Boss;
            Assert.AreEqual("boss_gnaw_centipede", boss.Species.SpeciesId);
            Assert.AreEqual(BossGimmick.Chase, boss.Species.Gimmick, "추격이 곧 보스전 (사용자)");
            Assert.IsNotEmpty(boss.Species.GimmickHint, "잡혔을 때 조언");
            Assert.AreEqual("relic_word_ore", boss.RewardRelic.RelicId);
            var chase = mine.Map.FindAll(FieldTile.Station).Where(mine.Map.IsChaseStation).ToList();
            Assert.AreEqual(1, chase.Count, "보스 방 아래 추격 레일역 하나");
            var ride = MineRails.Ride(mine.Map, chase[0]);
            Assert.Greater(ride.Count, 30, "추격은 긴 레일");
            var end = ride.Last();
            Assert.IsFalse(MineRails.CanRide(mine.Map, end, false), "이기기 전엔 끝 역에서 거꾸로 못 탐");

            // 보스 방은 문(G) 안: 문을 열지 않으면 보스·추격 레일역에 못 감, 끝 역에서도 거꾸로 못 들어감
            var shut = FieldReach.Flood(mine.Map, gatesOpen: false);
            Assert.IsFalse(Touches(shut, mine.Map.BossPosition.Value), "보스는 문 안");
            Assert.IsFalse(Touches(shut, chase[0]), "추격 레일역도 문 안");
            Assert.IsTrue(Touches(shut, end), "끝 역은 문 밖 (아래 굴)");
        }

        // #346 사용자: '지네가 처음부터 보이니까 별로 안 무서운 것 같아 — 처음에는 가리고 등장씬이 나온 뒤에 도망'
        [Test]
        public void TheBossStaysHiddenAndUnnamedUntilItAppears()
        {
            var mine = Load("mine");
            var world = new WorldState();
            Assert.IsTrue(BossReveal.Hides(mine));
            Assert.IsTrue(BossReveal.IsUnseen(mine, world));
            Assert.AreEqual("???", BossReveal.NameOf(mine, world), "이름표·지도·목표 글");
            BossReveal.Mark(mine, world);
            Assert.IsFalse(BossReveal.IsUnseen(mine, world), "한 번 나타나면");
            Assert.AreEqual("갉아먹지네", BossReveal.NameOf(mine, world));
            Assert.AreEqual("boss_seen:mine", BossReveal.EventId(mine), "세이브에 적히는 이름 — 출시 뒤 바꾸지 말 것");

            var beaten = new WorldState();
            beaten.MarkBossDefeated(mine.BossId);
            Assert.AreEqual("갉아먹지네", BossReveal.NameOf(mine, beaten), "이 규칙이 생기기 전에 이긴 세이브도 이름이 나옴");
            foreach (var id in new[] { "library", "forest", "jungle", "cave", "deep_cave" })
            {
                Assert.IsFalse(BossReveal.Hides(Load(id)), $"{id}: 다른 보스는 그대로 서 있음");
                Assert.AreEqual(Load(id).Boss.Species.DisplayName, BossReveal.NameOf(Load(id), new WorldState()));
            }
            // 만나기 전에 읽는 글에 이름이 새지 않게
            StringAssert.DoesNotContain("지네", mine.BossKey.Description);
            foreach (var record in mine.Records) StringAssert.DoesNotContain("지네", record);
        }

        [Test]
        public void TheBossRoomIsBehindTheGateWithOneTorchOnItsWall()
        {
            var mine = Load("mine");
            var map = mine.Map;
            var boss = map.BossPosition.Value;
            var room = BossRoom.Cells(map);
            Assert.IsTrue(room.Contains(boss + Vector2Int.down) && room.Contains(boss + Vector2Int.left * 5), "보스 방 안");
            var outside = FieldReach.Flood(map, gatesOpen: false, hazeCleared: _ => true, chaseOpen: false);
            Assert.IsFalse(room.Any(outside.Contains), "문 밖 통로는 가까워도 방이 아님");
            Assert.IsTrue(room.Any(c => FindChase(map).Any(s => (s - c).sqrMagnitude == 1)), "추격 레일역은 방에서 닿음");

            var torch = BossRoom.Torch(map, room);
            Assert.IsTrue(torch.HasValue, "안쪽 벽 횃불");
            Assert.AreEqual(torch.Value, BossRoom.EntranceWall(map, room), "지네는 그 횃불 벽을 뚫고 나옴");
            Assert.Greater(torch.Value.y, boss.y, "방 안쪽(위) 벽 — 달아날 레일역은 반대쪽 아래");
            Assert.AreEqual(boss.x, torch.Value.x, "더미 바로 위 — 캄캄할 때 눈이 정면에서 뜸");
            Assert.IsFalse(new WorldState().IsExplored(mine.AreaId, torch.Value));

            var clawed = BossRoom.ClawedWalls(map, room);
            Assert.GreaterOrEqual(clawed.Count, 3, "벽의 발톱 자국");
            Assert.IsTrue(clawed.All(c => map.Get(c) == FieldTile.Wall && room.Contains(c + Vector2Int.down)), "방에서 보이는 벽에만");
        }

        private static List<Vector2Int> FindChase(FieldMap map) => map.FindAll(FieldTile.Station).Where(map.IsChaseStation).ToList();

        // #335 사용자: '열쇠로 여는 것 말고도 단어마이트로 터뜨려야 보스 방 — 자물쇠는 1줄만' · '승강장 아래 바위 더미를 터뜨리면 지나가게'
        // #336 사용자: '위에서는 지름길 못 터뜨리게' — 아래(먼 길로 돌아온 쪽)에서만
        [Test]
        public void TheBossRoomNeedsTheKeyAndAWordmiteBlastAndTheShortcutOpensFromBelow()
        {
            var mine = Load("mine");
            var map = mine.Map;
            var gate = map.FindAll(FieldTile.Gate);
            Assert.AreEqual(3, gate.Count, "자물쇠 문은 1줄 (세로 3칸)");
            Assert.AreEqual(1, gate.Select(c => c.x).Distinct().Count());
            var boss = map.BossPosition.Value;
            // 문을 열어도 바위 더미를 안 터뜨리면 보스에 못 감 (추격 레일을 거꾸로 타는 길은 빼고)
            Assert.IsFalse(Touches(FieldReach.Flood(map, gatesOpen: true, hazeCleared: _ => false, chaseOpen: false), boss), "열쇠만으로는 안 됨");
            Assert.IsTrue(Touches(FieldReach.Flood(map, gatesOpen: true, chaseOpen: false), boss), "문 + 바위 더미 폭파 = 보스 방");
            Assert.IsTrue(gate.Any(g => new[] { Vector2Int.left, Vector2Int.right }.Any(d => map.Get(g + d) == FieldTile.Boulder)), "바위 더미는 문 바로 안쪽");

            // 승강장 방에서 걸어서(레일·폭파 없이) 닿는 바위 더미가 있음 = 지름길 (터뜨리면 아래 굴 서쪽 길과 이어짐)
            var walk = new HashSet<Vector2Int> { map.Start };
            var queue = new Queue<Vector2Int>(walk);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                    if (map.IsWalkable(cell + d) && walk.Add(cell + d)) queue.Enqueue(cell + d);
            }
            var shortcut = map.FindAll(FieldTile.Boulder).Where(b => Touches(walk, b)).ToList();
            Assert.IsNotEmpty(shortcut, "승강장 방 바로 아래 바위 더미");
            var below = shortcut.Select(b => b + Vector2Int.down).First(c => map.IsWalkable(c));
            Assert.IsFalse(walk.Contains(below), "터뜨리기 전엔 막힘");
            Assert.IsTrue(FieldReach.Flood(map, gatesOpen: false, hazeCleared: _ => true).Contains(below), "터뜨리면 아래 길로");

            // 한쪽에서만: 그 바위 더미는 아래에서만 터지고, 아래쪽은 그 바위 더미를 안 터뜨려도 먼 길(레일·아래 굴·서쪽 길)로 닿음
            var oneWay = mine.OneWayBoulders.Single();
            Assert.AreEqual(Direction.Down, oneWay.Side);
            var heap = map.Group(oneWay.Cell);
            Assert.AreEqual(FieldTile.Boulder, map.Get(oneWay.Cell), "적은 칸이 바위 더미 (맵을 옮기면 같이 고칠 것)");
            CollectionAssert.IsSubsetOf(shortcut, heap, "적은 바위 더미 = 승강장 아래 지름길");
            var above = shortcut.Select(b => b + Vector2Int.up).First(c => walk.Contains(c));
            Assert.IsFalse(Boulders.CanBlastFrom(mine, oneWay.Cell, above), "위(승강장 쪽)에선 못 터뜨림");
            Assert.IsTrue(Boulders.CanBlastFrom(mine, oneWay.Cell, below), "아래에선 터뜨림");
            var longWay = FieldReach.Flood(map, gatesOpen: false, hazeCleared: c => !heap.Contains(c));
            Assert.IsTrue(longWay.Contains(below), "아래쪽은 먼 길로 닿아야 지름길을 열 수 있음");
        }

        [Test]
        public void WordmiteComesFirstAndTheKeyIsBehindABoulder()
        {
            var mine = Load("mine");
            var map = mine.Map;
            Assert.IsNotNull(mine.BlastTool);
            Assert.AreEqual(ItemKind.SkillDocument, mine.BlastTool.Kind);
            Assert.AreEqual("단어마이트", mine.BlastTool.TaughtSkill.DisplayName);
            Assert.AreEqual(SkillTarget.AllEnemies, mine.BlastTool.TaughtSkill.Target, "전투에선 적 전체 (시놉시스 4장)");
            Assert.AreSame(mine.BlastTool, Load("deep_cave").BlastTool, "깊은 동굴 갈라진 틈도 한 번에 (곡괭이 상위호환)");

            var shut = FieldReach.Flood(map, gatesOpen: false, hazeCleared: _ => false);
            var key = map.FindAll(FieldTile.Key).Single();
            Assert.IsFalse(Touches(shut, key), "바위 더미를 터뜨리지 않으면 열쇠에 못 감");
            var open = FieldReach.Flood(map, gatesOpen: false);
            Assert.IsTrue(Touches(open, key), "터뜨리면 감");

            int index = mine.ChestContents.ToList().FindIndex(c => c.Item == mine.BlastTool);
            Assert.GreaterOrEqual(index, 0, "상자에 단어마이트 기술문서");
            var chests = map.FindAll(FieldTile.Chest).OrderByDescending(c => c.y).ThenBy(c => c.x).ToList();
            var walkOnly = FieldReach.Flood(map, gatesOpen: false, hazeCleared: _ => false);
            Assert.IsTrue(Touches(walkOnly, chests[index]), "단어마이트는 바위를 터뜨리기 전에 얻음");
            Assert.IsTrue(map.FindAll(FieldTile.Torch).Count >= 6, "벽 횃불");
        }

        // #339 사용자 '뜬금없이 지네가 나오나? → 추천대로 + 사사삭': 늙은 광부 귀띔 · 광부의 기록 둘 · 아래 굴에 처음 오면 지네가 앞을 지나 보스 방 쪽 벽으로
        [Test]
        public void MinerRecordsAndACentipedeOmenHintAtTheBoss()
        {
            var mine = Load("mine");
            var map = mine.Map;
            var records = map.FindAll(FieldTile.Record);
            Assert.AreEqual(2, records.Count, "광부의 기록 둘");
            Assert.AreEqual(records.Count, mine.Records.Count, "R마다 글 한 줄");
            var reach = FieldReach.Flood(map, gatesOpen: false);
            foreach (var record in records)
            {
                Assert.IsTrue(map.IsWalkable(record + Vector2Int.down) && reach.Contains(record + Vector2Int.down), $"{record} 아래에서 읽음 (깊은 동굴과 같게)");
                Assert.AreEqual("광부의 기록", mine.LandmarkName(record));
                Assert.IsNotEmpty(mine.RecordLine(record));
            }
            Assert.IsNotEmpty(mine.RecordIntro, "깊은 동굴(첫 기록)과 다른 앞말");
            StringAssert.Contains("사각사각", mine.RecordLine(records.OrderByDescending(r => r.y).First()), "위 = 처음 들린 소리");
            Assert.AreEqual("첫 기록", Load("deep_cave").LandmarkName(Load("deep_cave").Map.FindAll(FieldTile.Record)[0]), "깊은 동굴은 그대로");

            Assert.IsTrue(BossOmen.Has(mine));
            var trigger = mine.BossOmenTrigger;
            Assert.IsTrue(map.IsWalkable(trigger) && reach.Contains(trigger), "낌새 칸은 보스 전에 닿는 바닥");
            Assert.IsTrue(BossOmen.IsDue(mine, new WorldState(), trigger));
            var path = mine.BossOmenPath;
            Assert.IsFalse(map.IsWalkable(path[0]), "벽 속에서 나와");
            Assert.IsFalse(map.IsWalkable(path[path.Count - 1]), "벽 속으로 사라짐");
            var boss = map.BossPosition.Value;
            Assert.Less((path[path.Count - 1] - boss).magnitude, (trigger - boss).magnitude, "보스 방 쪽으로 감");

            // 바닥 위로 보이는 곳이 주인공 바로 앞을 지나되 밟고 지나가진 않음 (칸 가운데를 이은 꺾은선을 촘촘히 잼)
            var hero = new Vector2(trigger.x + 0.5f, trigger.y + 0.5f);
            float nearest = float.MaxValue;
            int onFloor = 0;
            for (int i = 1; i < path.Count; i++)
            {
                var a = new Vector2(path[i - 1].x + 0.5f, path[i - 1].y + 0.5f);
                var b = new Vector2(path[i].x + 0.5f, path[i].y + 0.5f);
                for (float t = 0f; t <= 1f; t += 0.05f)
                {
                    var p = Vector2.Lerp(a, b, t);
                    var cell = new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y));
                    if (!map.IsWalkable(cell)) continue;
                    onFloor++;
                    nearest = Mathf.Min(nearest, Vector2.Distance(p, hero));
                }
            }
            Assert.Greater(onFloor, 0, "바닥 위로 지나감");
            Assert.LessOrEqual(nearest, 3f, "주인공 바로 앞");
            Assert.GreaterOrEqual(nearest, 1.5f, "주인공을 밟고 지나가진 않음");
        }
    }
}
