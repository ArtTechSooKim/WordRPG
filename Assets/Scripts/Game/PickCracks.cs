using System.Collections.Generic;
using UnityEngine;
using WordRPG.Field;

namespace WordRPG.Game
{
    // 깊은 동굴의 갈라진 틈 '%' (#310 사용자): 틈 사이로 반짝이는 것(열쇠)이 보임 → 기술문서 '곡괭이질'이 있으면(배우지 않고 가방에만 있어도)
    // [확인]으로 곡괭이질 — 선제공격처럼 단어 한 문제, 맞히면 '깡' 하고 틈이 조금 벌어짐 → 다음 문제.
    // HitsNeeded번 연속으로 맞히면 틈이 벌어져 지나갈 수 있음 (세이브 = WorldState 이벤트 — 세이브 칸 없음).
    // 한 번이라도 틀리면 '팅' 하고 곡괭이가 튕겨 나와 끝 — 다시 하면 처음부터 (#321 사용자: 기회를 너무 계속 줌)
    public static class PickCracks
    {
        public const int HitsNeeded = 3;
        private const string EventPrefix = "crack:";

        public static string EventId(FieldArea area, Vector2Int cell) => EventPrefix + area.CrackId(cell);

        public static bool IsOpen(FieldArea area, WorldState world, Vector2Int cell) => world.HasEvent(EventId(area, cell));

        // 곡괭이가 있는지: 그 지역 도구(기술문서 곡괭이질)를 가방에 가졌거나 배웠음
        public static bool HasTool(FieldArea area, GameSession session)
        {
            var tool = area != null ? area.CrackTool : null;
            if (tool == null) return false;
            return session.Inventory.GetCount(tool) > 0 || session.Hero.Knows(tool);
        }

        // 빛의 틈 앞에서 화석이 떨리는지 (#314 사용자 — 2.0 고리 ①): 이 지역 보스의 보상 성유물(깊은 동굴 = 옛말 화석)을 가졌음
        public static bool FossilStirs(FieldArea area, Heroes.Hero hero)
        {
            var fossil = area != null && area.Boss != null ? area.Boss.RewardRelic : null;
            return fossil != null && hero != null && hero.Owns(fossil);
        }

        // 붙어 있는 틈 칸 한 덩어리 (두 칸 통로면 두 칸 — 한 번에 벌어짐)
        public static List<Vector2Int> Group(FieldArea area, Vector2Int cell)
        {
            var group = new List<Vector2Int>();
            if (area.Map.Get(cell) != FieldTile.Crack) return group;
            var seen = new HashSet<Vector2Int> { cell };
            var queue = new Queue<Vector2Int>(seen);
            var steps = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            while (queue.Count > 0)
            {
                var at = queue.Dequeue();
                group.Add(at);
                foreach (var step in steps)
                {
                    var next = at + step;
                    if (area.Map.Get(next) == FieldTile.Crack && seen.Add(next)) queue.Enqueue(next);
                }
            }
            return group;
        }

        // 벌림. 반환 = 이번에 벌어진 칸들 (틈이 아니거나 이미 벌어졌으면 빈 목록)
        public static IReadOnlyList<Vector2Int> Open(FieldArea area, WorldState world, Vector2Int cell)
        {
            if (area.Map.Get(cell) != FieldTile.Crack || IsOpen(area, world, cell)) return new Vector2Int[0];
            var group = Group(area, cell);
            foreach (var crack in group) world.MarkEvent(EventId(area, crack));
            return group;
        }
    }

    // 곡괭이질 한 번의 흐름 (#310): 문제마다 Swing(맞혔는지) → HitsNeeded번 연속으로 맞히면 Done, 한 번이라도 틀리면 Failed (#321)
    public class PickaxeDig
    {
        public int Hits { get; private set; }
        public int Swings { get; private set; }
        public bool Failed { get; private set; } // '팅' — 곡괭이가 튕겨 나옴, 이번 곡괭이질은 끝
        public bool Done => Hits >= PickCracks.HitsNeeded;
        public bool Over => Done || Failed;

        // 반환 = 이번에 '깡' (맞힘)
        public bool Swing(bool correct)
        {
            if (Over) return false;
            Swings++;
            if (correct) Hits++;
            else Failed = true;
            return correct;
        }
    }
}
