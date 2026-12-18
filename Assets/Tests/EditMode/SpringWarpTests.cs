using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using WordRPG.Field;
using WordRPG.Game;

namespace WordRPG.Tests
{
    // 샘으로 다른 지역 가기 (#216): 이미 본 샘만, 정식판 지역은 샀을 때만, 도착 칸은 진행을 건너뛰지 않는 곳
    public class SpringWarpTests
    {
        private static Dictionary<string, FieldArea> RealAreas() =>
            AssetDatabase.FindAssets("t:FieldArea", new[] { "Assets/Data/Areas" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<FieldArea>(AssetDatabase.GUIDToAssetPath(guid)))
                .ToDictionary(area => area.AreaId);

        private static void See(WorldState world, FieldArea area)
        {
            var map = area.Map;
            world.Reveal(area.AreaId, map.Width, map.Height, SpringWarp.SpringOf(map).Value);
        }

        [Test]
        public void EveryRegionHasOneSpringAndASafePlaceToArrive()
        {
            foreach (var area in RealAreas().Values)
            {
                var map = area.Map;
                var springs = new List<Vector2Int>();
                for (int y = 0; y < map.Height; y++)
                for (int x = 0; x < map.Width; x++)
                    if (map.Get(new Vector2Int(x, y)) == FieldTile.Fountain) springs.Add(new Vector2Int(x, y));
                Assert.AreEqual(1, springs.Count, $"{area.name}: 샘은 지역마다 하나");
                Assert.AreEqual(springs[0], SpringWarp.SpringOf(map));

                var arrival = SpringWarp.ArrivalCell(map, springs[0]);
                Assert.AreEqual(1, Mathf.Abs(arrival.x - springs[0].x) + Mathf.Abs(arrival.y - springs[0].y), $"{area.name}: 샘 바로 옆");
                Assert.IsTrue(map.IsWalkable(arrival), area.name);
                Assert.AreNotEqual(FieldTile.Door, map.Get(arrival), $"{area.name}: 출입구에 내리지 않음");
                Assert.AreEqual(springs[0], arrival + SpringWarp.DirectionBetween(arrival, springs[0]).ToOffset(), $"{area.name}: 뛰어드는 방향");
                Assert.AreEqual(arrival, springs[0] + SpringWarp.DirectionBetween(springs[0], arrival).ToOffset(), $"{area.name}: 튀어나오는 방향");

                var friend = SpringWarp.CompanionCell(map, arrival, springs[0]);
                Assert.AreNotEqual(arrival, friend, $"{area.name}: 동료가 주인공과 겹치지 않음");
                Assert.AreNotEqual(springs[0], friend, $"{area.name}: 동료가 샘 위에 서지 않음");
                Assert.IsTrue(map.IsWalkable(friend), $"{area.name}: 동료가 설 수 있는 칸");

                // 문·다리를 열기 전에도 시작 칸에서 갈 수 있는 곳 → 이동으로 진행을 건너뛰지 않음
                Assert.IsTrue(FieldReach.Flood(map, gatesOpen: false, bridgesOpen: false).Contains(arrival), $"{area.name}: 문 밖 쉼터의 샘");
            }
        }

        [Test]
        public void RegionsAreListedInStoryOrder()
        {
            var areas = RealAreas();
            CollectionAssert.AllItemsAreUnique(areas.Values.Select(area => area.StoryOrder));
            Assert.IsTrue(areas.Values.All(area => area.StoryOrder > 0), "새 지역은 순서 번호가 필요");

            var world = new WorldState();
            foreach (var area in areas.Values) See(world, area);
            world.MarkBossDefeated(areas["library"].BossId);
            var list = SpringWarp.Destinations(areas.Values.OrderBy(area => area.AreaId), areas["cave"], world, true);
            CollectionAssert.AreEqual(new[] { "meadow", "library", "forest", "jungle", "deep_cave", "mine", "secret_forest" }, list.Select(area => area.AreaId)); // 비밀의 숲(#292)은 맨 뒤 · 깊은 동굴(#310) · 광산(#324)
        }

        // #232 사용자: 샘 길은 서고 보스(까먹대왕)를 물리친 뒤에 열림 — 그 전엔 샘을 봤어도 갈 곳 없음 (어르신이 알려 주는 이야기 순서)
        [Test]
        public void SpringsOpenOnlyAfterTheFirstBoss()
        {
            var areas = RealAreas();
            var all = areas.Values.ToList();
            var world = new WorldState();
            foreach (var area in all) See(world, area);
            Assert.IsFalse(SpringWarp.IsOpen(all, world));
            Assert.IsEmpty(SpringWarp.Destinations(all, areas["meadow"], world, true), "샘을 다 봤어도 서고 보스 전엔 못 감");
            world.MarkBossDefeated(areas["library"].BossId);
            Assert.IsTrue(SpringWarp.IsOpen(all, world));
            CollectionAssert.Contains(SpringWarp.Destinations(all, areas["meadow"], world, true), areas["library"]);
            Assert.AreSame(areas["meadow"], areas["library"].ReturnAfterBoss, "서고 보스 뒤 [돌아가기]는 초원으로");
            Assert.AreSame(areas["forest"], areas["forest"].ReturnAfterBoss, "다른 지역은 그 지역 시작 지점");
        }

        [Test]
        public void OnlySeenSpringsAndOwnedRegionsCanBeReached()
        {
            var areas = RealAreas();
            var all = areas.Values.ToList();
            var world = new WorldState();
            Assert.IsEmpty(SpringWarp.Destinations(all, areas["meadow"], world, true), "처음엔 갈 곳 없음");
            Assert.IsEmpty(SpringWarp.Destinations(null, areas["meadow"], world, true), "데이터가 없어도 안전");

            world.MarkBossDefeated(areas["library"].BossId);
            See(world, areas["meadow"]);
            Assert.IsEmpty(SpringWarp.Destinations(all, areas["meadow"], world, true), "지금 있는 지역은 안 나옴");

            // 지역에 들어갔어도 샘을 아직 못 봤으면 안 나옴
            var library = areas["library"];
            world.Reveal(library.AreaId, library.Map.Width, library.Map.Height, library.Map.Doors[0]);
            bool sawSpringAtDoor = world.IsExplored(library.AreaId, SpringWarp.SpringOf(library.Map).Value);
            Assert.AreEqual(sawSpringAtDoor, SpringWarp.Destinations(all, areas["meadow"], world, true).Contains(library));
            See(world, library);
            CollectionAssert.Contains(SpringWarp.Destinations(all, areas["meadow"], world, true), library);

            // 정식판 지역 (샘을 봤어도 정식판이 없으면 안 나옴 — 환불 등)
            See(world, areas["forest"]);
            Assert.IsTrue(areas["forest"].RequiresFullVersion);
            CollectionAssert.Contains(SpringWarp.Destinations(all, areas["meadow"], world, true), areas["forest"]);
            CollectionAssert.DoesNotContain(SpringWarp.Destinations(all, areas["meadow"], world, false), areas["forest"]);
            CollectionAssert.Contains(SpringWarp.Destinations(all, areas["meadow"], world, false), library, "무료 지역은 그대로");
        }

        // #314 사용자: 업데이트 전에 말줄임덩굴을 이긴 사람은 깊은 동굴에 가 본 적이 없어도 샘에서 바로 (계단 바로 아래 쉼터의 샘으로)
        [Test]
        public void TheDeepCaveSpringIsOpenToThoseWhoBeatTheVine()
        {
            var areas = RealAreas();
            var all = areas.Values.ToList();
            var deep = areas["deep_cave"];
            var world = new WorldState();
            world.MarkBossDefeated(areas["library"].BossId);
            foreach (var id in new[] { "meadow", "library", "forest", "jungle", "cave" }) See(world, areas[id]);
            CollectionAssert.DoesNotContain(SpringWarp.Destinations(all, areas["cave"], world, true), deep, "말줄임덩굴 전엔 안 나옴");

            world.MarkBossDefeated(areas["cave"].BossId);
            Assert.IsFalse(world.IsExplored(deep.AreaId, SpringWarp.SpringOf(deep.Map).Value), "깊은 동굴엔 아직 안 가 봄");
            CollectionAssert.Contains(SpringWarp.Destinations(all, areas["meadow"], world, true), deep, "어느 샘에서든 바로");
            CollectionAssert.Contains(SpringWarp.Destinations(all, areas["cave"], world, true), deep);
            CollectionAssert.DoesNotContain(SpringWarp.Destinations(all, areas["meadow"], world, false), deep, "정식판 지역은 그대로");

            // 미리 열리는 샘은 그 지역으로 가는 길을 여는 보스와 같아야 함 (다른 지역은 이야기 순서대로 — 본 샘만)
            foreach (var area in all)
            {
                if (area.SpringOpenedByBossOf == null) continue;
                Assert.AreEqual("deep_cave", area.AreaId, "미리 열리는 샘은 깊은 동굴만 (사용자 #314)");
                bool opensTheWay = all.Any(from => from.Exits.Any(exit => exit.Target == area && exit.OpenedByBossOf == area.SpringOpenedByBossOf));
                Assert.IsTrue(opensTheWay, $"{area.name}: 길을 여는 보스와 같은 보스");
            }
            Assert.AreSame(areas["cave"], deep.SpringOpenedByBossOf);
        }
    }
}
