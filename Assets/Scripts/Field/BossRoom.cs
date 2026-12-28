using System.Collections.Generic;
using UnityEngine;

namespace WordRPG.Field
{
    // 보스 방 (#346 — 광산 갉아먹지네의 등장을 감추기): 보스 칸 둘레에서 걸어서 닿는 곳.
    // 문·바위 더미·레일역은 닫힌 그대로 보고 넘지 않으므로, 벽 하나 너머 통로는 가까워도 방이 아님
    public static class BossRoom
    {
        private static readonly Vector2Int[] Steps = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        public static HashSet<Vector2Int> Cells(FieldMap map)
        {
            var room = new HashSet<Vector2Int>();
            var boss = map.BossPosition;
            if (!boss.HasValue) return room;
            room.Add(boss.Value);
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(boss.Value);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                foreach (var step in Steps)
                    if (map.IsWalkable(cell + step) && map.Get(cell + step) != FieldTile.Door && room.Add(cell + step)) queue.Enqueue(cell + step);
            }
            return room;
        }

        // 방 안쪽 벽 횃불 (방에 붙은 것 중 보스 칸에서 가장 가까운 것). 없으면 null
        public static Vector2Int? Torch(FieldMap map, ICollection<Vector2Int> room)
        {
            var boss = map.BossPosition;
            Vector2Int? best = null;
            if (!boss.HasValue) return null;
            foreach (var torch in map.FindAll(FieldTile.Torch))
            {
                bool inside = false;
                foreach (var step in Steps) inside |= room.Contains(torch + step);
                if (inside && (!best.HasValue || (torch - boss.Value).sqrMagnitude < (best.Value - boss.Value).sqrMagnitude)) best = torch;
            }
            return best;
        }

        // 보스가 뚫고 나올 벽: 횃불이 걸린 벽, 횃불이 없으면 보스 칸에서 곧장 위로 가다 처음 만나는 벽
        public static Vector2Int EntranceWall(FieldMap map, ICollection<Vector2Int> room)
        {
            var torch = Torch(map, room);
            if (torch.HasValue) return torch.Value;
            var cell = map.BossPosition ?? map.Start;
            do cell += Vector2Int.up;
            while (map.InBounds(cell) && map.IsWalkable(cell));
            return cell;
        }

        // 발톱 자국이 남을 벽: 바로 아래가 방인 벽 가운데 보스 칸에서 reach칸 안 — 셋에 하나꼴로 (칸 위치로 정해 늘 같은 자리)
        public static List<Vector2Int> ClawedWalls(FieldMap map, ICollection<Vector2Int> room, int reach = 7)
        {
            var walls = new List<Vector2Int>();
            var boss = map.BossPosition;
            if (!boss.HasValue) return walls;
            foreach (var cell in map.FindAll(FieldTile.Wall))
            {
                if (!room.Contains(cell + Vector2Int.down) || Mathf.Abs(cell.x - boss.Value.x) > reach || Mathf.Abs(cell.y - boss.Value.y) > reach) continue;
                if ((cell.x * 7 + cell.y * 13) % 3 == 0) walls.Add(cell);
            }
            return walls;
        }
    }
}
