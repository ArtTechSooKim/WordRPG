using UnityEngine;

namespace WordRPG.Field
{
    // 자동 테두리 (길·물가): 이웃 8칸이 같은 종류로 이어지는지로 마스크를 만들면, 그림 쪽(FieldArt.AutoTile)이
    // 그 모양에 맞는 조각(흙길 가장자리 풀, 물가 등)을 고른다. 맵은 글자 그대로 두고 모양만 이웃에서 계산한다.
    // 비트: 위 1, 오른위 2, 오른 4, 오른아래 8, 아래 16, 왼아래 32, 왼 64, 왼위 128 (화면 위 = y+1).
    // 모서리는 맞닿은 두 변이 모두 이어질 때만 센다 → 모양은 47가지 (Tools/import_ninja_art.py의 auto_normalize와 같은 규칙)
    public static class FieldAutotile
    {
        public const int N = 1, NE = 2, E = 4, SE = 8, S = 16, SW = 32, W = 64, NW = 128;

        private static readonly Vector2Int[] Offsets =
        {
            new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(1, 0), new Vector2Int(1, -1),
            new Vector2Int(0, -1), new Vector2Int(-1, -1), new Vector2Int(-1, 0), new Vector2Int(-1, 1)
        };

        // 테두리를 자동으로 그리는 칸: 길, 물, 얕은 강 (#80), 벽 (#100 — 초원 덤불 덩어리가 잔디와 둥글게 갈리게. 그림이 있는 테마만)
        // 풀숲 (#101·#102): 초원 풀숲의 테두리 따기 · 서고 바닥 안개 자리. 풀숲이 아닌 쪽은 모두 테두리
        // 나루터 (#121): 여러 칸 나무 부두 — 물에 닿는 쪽에만 말뚝·테두리 (그림이 있는 테마만: Jungle_Dock_auto)
        // 낡은 레일 (#324): 레일·광차 쪽으로 이어짐 (그림은 네 변만 봄 — 곧은 길·굽은 길·갈림길·끊긴 끝)
        // 광산 (#324): 달리는 레일은 레일·역 쪽으로, 낭떠러지는 낭떠러지·레일 쪽으로 (레일이 낭떠러지 위를 지나감 — 레일 옆엔 낭떠러지 가장자리가 없음)
        public static bool IsAutotiled(FieldTile tile) => tile == FieldTile.Floor || tile == FieldTile.Water || tile == FieldTile.Stream
                                                          || tile == FieldTile.Wall || tile == FieldTile.Grass || tile == FieldTile.Dock
                                                          || tile == FieldTile.Rail || tile == FieldTile.Track || tile == FieldTile.Chasm;

        // 이어지는 이웃: 길은 길·출입구(길이 문까지 이어지게), 물은 물. 얕은 강·덩굴 다리(물 위)·깊은 물은 한 물줄기로 이어진다 (#80)
        public static bool Connects(FieldTile tile, FieldTile neighbor)
        {
            switch (tile)
            {
                case FieldTile.Floor: return neighbor == FieldTile.Floor || neighbor == FieldTile.Door || neighbor == FieldTile.Gate; // 보스 방 문은 길이 이어지는 자리
                case FieldTile.Water:
                // 나루터 쪽도 이어진 물 (#121): 물가 풀 테두리가 부두를 감싸 땅 위에 놓인 것처럼 보이지 않게 — 부두 끝은 나루터 그림이 말뚝으로
                case FieldTile.Stream: return neighbor == FieldTile.Water || neighbor == FieldTile.Stream || neighbor == FieldTile.Bridge
                                              || neighbor == FieldTile.Dock;
                case FieldTile.Wall: return neighbor == FieldTile.Wall || neighbor == FieldTile.Torch || neighbor == FieldTile.Lift; // 횃불·승강기는 벽에 붙어 있음 (#324)
                // 풀숲은 풀숲끼리만 이어짐 (#102): 잔디·덤불·물·물건 쪽은 모두 풀잎 모양 테두리 — 짙은 네모 바탕이 드러나지 않게
                case FieldTile.Grass: return neighbor == FieldTile.Grass;
                // 나루터는 나루터·뭍(걸을 수 있는 땅)과 이어짐 → 물(얕은 강 포함)·벽 쪽만 부두 끝(말뚝)
                case FieldTile.Dock: return neighbor == FieldTile.Dock || (FieldMap.IsWalkable(neighbor) && neighbor != FieldTile.Stream);
                // 레일은 레일·광차와 이어짐 (#324). 광차 칸의 바닥도 레일 모양으로 그려서 레일이 광차 밑으로 지나감
                case FieldTile.Rail:
                case FieldTile.Minecart: return neighbor == FieldTile.Rail || neighbor == FieldTile.Minecart;
                case FieldTile.Track:
                case FieldTile.Station: return neighbor == FieldTile.Track || neighbor == FieldTile.Station;
                case FieldTile.Chasm: return neighbor == FieldTile.Chasm || neighbor == FieldTile.Track;
                default: return false;
            }
        }

        // 맵 밖: 물·벽은 이어진 것으로 (강이 맵 끝까지 흘러가게, 맵 가장자리 덤불은 바깥으로 이어진 숲), 길은 막힌 것으로
        public static int Mask(FieldMap map, Vector2Int cell) => MaskAs(map, cell, map.Get(cell));

        // 그 칸을 다른 종류로 보고 만든 마스크 (#324): 횃불·승강기 칸의 벽 바탕, 레일역 칸의 레일 바탕
        public static int MaskAs(FieldMap map, Vector2Int cell, FieldTile tile)
        {
            int mask = 0;
            for (int i = 0; i < Offsets.Length; i++)
            {
                var next = cell + Offsets[i];
                bool joined = map.InBounds(next) ? Connects(tile, map.Get(next)) : tile == FieldTile.Water || tile == FieldTile.Wall || tile == FieldTile.Grass;
                if (joined) mask |= 1 << i;
            }
            return Normalize(mask);
        }

        // 출입구 칸의 바닥 (#120): 길처럼 이웃 길과 이어지고, 맵 밖 쪽은 길이 바깥까지 이어진 것으로 (지역 밖으로 나가는 길)
        public static int DoorFloorMask(FieldMap map, Vector2Int cell)
        {
            int mask = 0;
            for (int i = 0; i < Offsets.Length; i++)
            {
                var next = cell + Offsets[i];
                if (!map.InBounds(next) || Connects(FieldTile.Floor, map.Get(next))) mask |= 1 << i;
            }
            return Normalize(mask);
        }

        // 출입구가 바깥으로 열린 쪽 (#120 빛이 비쳐 드는 쪽): 맵 밖과 맞닿은 변 → 없으면 걸을 수 있는 이웃의 반대쪽 → 그것도 없으면 오른쪽
        public static Vector2Int Outward(FieldMap map, Vector2Int cell)
        {
            foreach (var side in Sides)
                if (!map.InBounds(cell + side)) return side;
            foreach (var side in Sides)
                if (map.InBounds(cell + side) && FieldMap.IsWalkable(map.Get(cell + side))) return -side;
            return Vector2Int.right;
        }

        private static readonly Vector2Int[] Sides = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

        public static int Normalize(int mask)
        {
            if ((mask & N) == 0 || (mask & E) == 0) mask &= ~NE;
            if ((mask & S) == 0 || (mask & E) == 0) mask &= ~SE;
            if ((mask & S) == 0 || (mask & W) == 0) mask &= ~SW;
            if ((mask & N) == 0 || (mask & W) == 0) mask &= ~NW;
            return mask;
        }
    }
}
