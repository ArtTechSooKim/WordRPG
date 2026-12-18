using System;
using System.Collections.Generic;
using UnityEngine;

namespace WordRPG.Field
{
    // 시작 칸에서 갈 수 있는 칸 (걷기 + 뗏목, #80). 데이터 검사(모든 상자·출입구에 갈 수 있는지, 보스 방 문을 열어야만 보스에게 가는지)가 쓴다.
    // gatesOpen: 보스 방 문(G)을 연 것으로 / bridgesOpen: 덩굴 다리(H)를 놓은 것으로 본다. 뗏목은 나루터(J)에서 강으로 들어가고 나루터로 내린다
    // hazeCleared (#279 숲): 그 헷갈 안개(M)·숨은 안개(V·Z, #292)·갈라진 틈(%, #310 깊은 동굴) 칸이 걷혔는지(벌어졌는지) — 없으면 모두 걷힌 것으로. 맴도는 안개(W)는 늘 막힘
    public static class FieldReach
    {
        private static readonly Vector2Int[] Steps = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        // 광산 (#324): 레일역 옆에 서면 광차로 다른 역 옆까지 (MineRails 규칙과 같음). 보스 추격 레일을 거꾸로 타는 것은 chaseOpen일 때만 (기본 = gatesOpen).
        // 큰 바위 더미(&)도 hazeCleared로 (폭파했는지)
        public static HashSet<Vector2Int> Flood(FieldMap map, bool gatesOpen = true, bool bridgesOpen = true, Vector2Int? from = null,
            Func<Vector2Int, bool> hazeCleared = null, bool? chaseOpen = null)
        {
            bool chase = chaseOpen ?? gatesOpen;
            var start = from ?? map.Start;
            var seen = new HashSet<(Vector2Int cell, bool raft)> { (start, map.IsRaftWater(start)) };
            var queue = new Queue<(Vector2Int cell, bool raft)>(seen);
            while (queue.Count > 0)
            {
                var (cell, raft) = queue.Dequeue();
                foreach (var step in Steps)
                {
                    var next = cell + step;
                    var tile = map.Get(next);
                    (Vector2Int, bool)? reached = null;
                    if (raft)
                    {
                        if (map.IsRaftWater(next)) reached = (next, true);
                        else if (tile == FieldTile.Dock) reached = (next, false);
                    }
                    else
                    {
                        bool passable = map.IsWalkable(next) || gatesOpen && tile == FieldTile.Gate || bridgesOpen && tile == FieldTile.Bridge
                                        || (tile == FieldTile.Haze || tile == FieldTile.SecretHaze || tile == FieldTile.BossHaze || tile == FieldTile.Crack
                                            || tile == FieldTile.Boulder) && (hazeCleared == null || hazeCleared(next));
                        if (passable) reached = (next, false);
                        else if (map.Get(cell) == FieldTile.Dock && map.IsRaftWater(next)) reached = (next, true);
                        else if (tile == FieldTile.Station) RideFrom(map, next, chase, hazeCleared, seen, queue);
                    }
                    if (reached.HasValue && seen.Add(reached.Value)) queue.Enqueue(reached.Value);
                }
            }
            var cells = new HashSet<Vector2Int>();
            foreach (var (cell, _) in seen) cells.Add(cell);
            return cells;
        }

        // 레일역 옆에서 광차를 타면 도착 역 옆 걸을 수 있는 칸들에 닿음 (#324). 추격 레일역으로 가는 것은 chaseOpen일 때만
        private static void RideFrom(FieldMap map, Vector2Int station, bool chaseOpen, Func<Vector2Int, bool> hazeCleared,
            HashSet<(Vector2Int, bool)> seen, Queue<(Vector2Int, bool)> queue)
        {
            var path = RidePath(map, station);
            if (path.Count == 0) return;
            var end = path[path.Count - 1];
            if (map.IsChaseStation(end) && !chaseOpen) return;
            foreach (var step in Steps)
            {
                var off = end + step;
                var tile = map.Get(off);
                bool stand = map.IsWalkable(off) || tile == FieldTile.Boulder && (hazeCleared == null || hazeCleared(off));
                if (stand && seen.Add((off, false))) queue.Enqueue((off, false));
            }
        }

        // 역에서 레일 'r'을 따라 다른 역까지 (Game.MineRails.Ride와 같은 규칙 — Field 쪽에서 쓰려고 여기 둠). 역은 빼고 도착 역까지
        public static List<Vector2Int> RidePath(FieldMap map, Vector2Int station)
        {
            var path = new List<Vector2Int>();
            if (map.Get(station) != FieldTile.Station) return path;
            var cameFrom = new Dictionary<Vector2Int, Vector2Int> { [station] = station };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(station);
            Vector2Int? end = null;
            while (queue.Count > 0 && end == null)
            {
                var cell = queue.Dequeue();
                foreach (var step in Steps)
                {
                    var next = cell + step;
                    if (cameFrom.ContainsKey(next)) continue;
                    var tile = map.Get(next);
                    if (tile == FieldTile.Station && cell != station)
                    {
                        cameFrom[next] = cell;
                        end = next;
                        break;
                    }
                    if (tile != FieldTile.Track) continue;
                    cameFrom[next] = cell;
                    queue.Enqueue(next);
                }
            }
            if (end == null) return path;
            for (var cell = end.Value; cell != station; cell = cameFrom[cell]) path.Add(cell);
            path.Reverse();
            return path;
        }

        // from에서 goal까지 걸어서 가는 가장 짧은 길 (from은 빼고 goal까지). 갈 수 없으면 빈 목록 (#234 컷씬)
        public static List<Vector2Int> PathTo(FieldMap map, Vector2Int from, Vector2Int goal, Func<Vector2Int, bool> canStand)
        {
            var path = new List<Vector2Int>();
            if (from == goal) return path;
            var cameFrom = new Dictionary<Vector2Int, Vector2Int> { [from] = from };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(from);
            while (queue.Count > 0 && !cameFrom.ContainsKey(goal))
            {
                var cell = queue.Dequeue();
                foreach (var step in Steps)
                {
                    var next = cell + step;
                    if (cameFrom.ContainsKey(next) || !map.InBounds(next) || (next != goal && !canStand(next))) continue;
                    cameFrom[next] = cell;
                    queue.Enqueue(next);
                }
            }
            if (!cameFrom.ContainsKey(goal)) return path;
            for (var cell = goal; cell != from; cell = cameFrom[cell]) path.Add(cell);
            path.Reverse();
            return path;
        }

        // from에서 걸어서 가장 가까운 목표 칸까지의 길 (#133 처음 하는 사람에게 풀숲 가는 길 보여 주기).
        // from은 빼고 다음 칸부터 목표 칸까지, 갈 수 없으면 빈 목록. 목표에 닿은 뒤 같은 방향으로 이어진 목표 칸을 extra칸까지 더 간다 (풀숲 안으로)
        public static List<Vector2Int> PathToNearest(FieldMap map, Vector2Int from, Func<Vector2Int, bool> canStand,
            Func<FieldTile, bool> isGoal, int extra = 0)
        {
            var path = new List<Vector2Int>();
            var cameFrom = new Dictionary<Vector2Int, Vector2Int> { [from] = from };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(from);
            Vector2Int? goal = null;
            while (queue.Count > 0 && goal == null)
            {
                var cell = queue.Dequeue();
                foreach (var step in Steps)
                {
                    var next = cell + step;
                    if (cameFrom.ContainsKey(next) || !map.InBounds(next) || !canStand(next)) continue;
                    cameFrom[next] = cell;
                    if (isGoal(map.Get(next)))
                    {
                        goal = next;
                        break;
                    }
                    queue.Enqueue(next);
                }
            }
            if (goal == null) return path;

            for (var cell = goal.Value; cell != from; cell = cameFrom[cell]) path.Add(cell);
            path.Reverse();
            var direction = path[path.Count - 1] - (path.Count > 1 ? path[path.Count - 2] : from);
            for (int i = 0; i < extra; i++)
            {
                var next = path[path.Count - 1] + direction;
                if (!map.InBounds(next) || !canStand(next) || !isGoal(map.Get(next))) break;
                path.Add(next);
            }
            return path;
        }

        // 그 칸 바로 옆(위·아래·왼·오른)에 갈 수 있는지 — 옆에서 [확인]으로 쓰는 물건용
        public static bool Touches(HashSet<Vector2Int> reachable, Vector2Int cell)
        {
            foreach (var step in Steps)
                if (reachable.Contains(cell + step)) return true;
            return false;
        }
    }
}
