using System;
using System.Collections.Generic;
using UnityEngine;

namespace WordRPG.Field
{
    // 빛 하나: 가운데(월드 좌표 — 칸 (x,y)의 가운데는 x+0.5, y+0.5)와 반지름(칸)
    public struct LightSource
    {
        public Vector2 Center;
        public float Radius;
        public float Strength; // 가장 밝은 곳의 밝기 (보통 1, 빛의 틈에서 멀어질수록 약한 빛 — #310)

        public LightSource(Vector2 center, float radius, float strength = 1f)
        {
            Center = center;
            Radius = radius;
            Strength = strength;
        }

        // 그 점의 밝기 0~Strength: 가운데는 Strength, 반지름 바깥은 0, 가장자리 Falloff칸에 걸쳐 부드럽게
        public float At(Vector2 point)
        {
            float d = Vector2.Distance(Center, point);
            return Mathf.Clamp01((Radius - d) / CaveLight.Falloff) * Strength;
        }
    }

    // 1.2 어두운 밀림 동굴의 빛 규칙 (#112, GDD 9-7 — 사용자 확정): 주인공 둘레 3.5칸, 동료를 데려가면 횃불로 +1칸.
    // 밝힌 글자 반딧돌은 둘레 6칸을 영영 밝히고, 쉼터 물건(샘·가게·제단·사전 받침대)은 모닥불처럼 둘레 4칸, 출입구는 바깥 빛 2.5칸.
    // 지나간 곳은 아주 희미하게 남는다(Memory). 그리기는 UI의 FieldDarkness — 여기는 숫자와 계산만
    public static class CaveLight
    {
        public const float HeroRadius = 3.5f;
        public const float TorchBonus = 1f;    // 동료(아라)가 든 횃불
        public const float StoneRadius = 6f;
        public const float CampRadius = 4f;
        public const float DoorRadius = 2.5f;
        public const float Memory = 0.08f;     // 지나간 곳의 밝기 (처음 가는 곳은 0 = 캄캄). Linear 색공간이라 작아도 꽤 보임
        public const float Falloff = 1.6f;     // 빛 가장자리가 옅어지는 폭 (칸)
        public const float EyesBelow = 0.3f;   // 이보다 어두운 곳의 몬스터는 눈 두 개만 보인다
        public const float AllLitGlow = 0.35f; // 반딧돌을 모두 밝히면 천장의 반딧불이 깨어나 동굴 전체가 이만큼 은은하게 (#113)
        public const float StoneGrowSeconds = 0.9f; // 밝힌 순간 빛이 퍼져 나가는 시간
        // 빛의 틈 (#310 깊은 동굴, GDD 9-18): 틈에서 걸어서 CrackReach칸까지 빛이 새어 들고, 가까울수록 밝다 (벽 너머로는 새지 않게 걷는 거리로).
        // 1.5엔 모래에 막혀 조금만 — 2.0에서 틈이 열리면 더 멀리 (Tools/deep_cave_map.py 미리보기 CRACK_OPEN 30)
        public const float CrackReach = 13f;
        public const float CrackSpot = 1.4f;   // 걸을 수 있는 칸마다 놓는 작은 빛의 반지름
        public const float CrackGlow = 3f;     // 틈 자체의 빛
        // 광산 (#324): 벽 횃불은 켜지면(가까이 가 본 칸) 둘레 4칸 · 승강기는 출입구처럼 · 레일역 광차의 랜턴은 작게
        public const float TorchRadius = 4f;
        public const float StationRadius = 2.2f;

        public static float HeroLightRadius(bool withCompanion) => HeroRadius + (withCompanion ? TorchBonus : 0f);

        public static LightSource Hero(Vector2 world, bool withCompanion) => new LightSource(world, HeroLightRadius(withCompanion));

        // 늘 켜진 빛: 밝힌 반딧돌 · 쉼터 물건 · 출입구
        // isTorchLit (#324 광산): 켜진 벽 횃불 (없으면 횃불은 꺼진 것으로)
        public static List<LightSource> StaticLights(FieldMap map, Func<Vector2Int, bool> isStoneLit, Func<Vector2Int, bool> isTorchLit = null)
        {
            var lights = new List<LightSource>();
            for (int y = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++)
            {
                var cell = new Vector2Int(x, y);
                var center = new Vector2(x + 0.5f, y + 0.5f);
                var tile = map.Get(cell);
                switch (tile)
                {
                    case FieldTile.GlowStone:
                        if (isStoneLit != null && isStoneLit(cell)) lights.Add(new LightSource(center, StoneRadius));
                        break;
                    case FieldTile.Door:
                    case FieldTile.Lift:
                        lights.Add(new LightSource(center, DoorRadius));
                        break;
                    case FieldTile.Station:
                        lights.Add(new LightSource(center, StationRadius));
                        break;
                    case FieldTile.Torch:
                        if (isTorchLit != null && isTorchLit(cell)) lights.Add(new LightSource(center + new Vector2(0f, -0.5f), TorchRadius)); // 벽 아래 절벽면에 걸림
                        break;
                    case FieldTile.LightCrack:
                        lights.Add(new LightSource(center, CrackGlow));
                        break;
                    default:
                        if (FieldTiles.Of(tile).IsCamp) lights.Add(new LightSource(center, CampRadius)); // 샘·가게·제단·사전
                        break;
                }
            }
            lights.AddRange(CrackLights(map));
            return lights;
        }

        // 빛의 틈에서 새어 드는 빛 (#310): 틈 옆 칸부터 걸어서 CrackReach칸까지, 걸을 수 있는 칸마다 작은 빛 — 밝기 = (1 - 거리/CrackReach)^0.7
        public static List<LightSource> CrackLights(FieldMap map)
        {
            var lights = new List<LightSource>();
            var cracks = map.FindAll(FieldTile.LightCrack);
            if (cracks.Count == 0) return lights;
            var steps = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            var distance = new Dictionary<Vector2Int, int>();
            var queue = new Queue<Vector2Int>();
            foreach (var crack in cracks)
            foreach (var step in steps)
            {
                var next = crack + step;
                if (!map.IsWalkable(next) || distance.ContainsKey(next)) continue;
                distance[next] = 1;
                queue.Enqueue(next);
            }
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                int d = distance[cell];
                if (d >= CrackReach) continue;
                foreach (var step in steps)
                {
                    var next = cell + step;
                    if (!map.IsWalkable(next) || distance.ContainsKey(next)) continue;
                    distance[next] = d + 1;
                    queue.Enqueue(next);
                }
            }
            foreach (var pair in distance)
            {
                float strength = Mathf.Pow(Mathf.Clamp01(1f - (pair.Value - 1) / CrackReach), 0.7f);
                if (strength > 0.02f) lights.Add(new LightSource(new Vector2(pair.Key.x + 0.5f, pair.Key.y + 0.5f), CrackSpot, strength));
            }
            return lights;
        }
    }

    // 맵 전체의 '늘 켜진 밝기'를 칸보다 잘게(칸마다 PixelsPerCell × PixelsPerCell) 들고 있다가, 주인공 빛과 합쳐 어둠 그림을 칠한다.
    // 픽셀 (0,0) = 맵 왼쪽 아래 (월드 좌표와 같은 방향). 늘 켜진 밝기는 반딧돌을 밝히거나 새 칸을 지나갈 때만 다시 계산
    public class DarknessMap
    {
        private readonly float[] staticLight;

        public int Width { get; }        // 픽셀
        public int Height { get; }
        public int PixelsPerCell { get; }

        public DarknessMap(int mapWidth, int mapHeight, int pixelsPerCell = 2)
        {
            PixelsPerCell = Mathf.Max(1, pixelsPerCell);
            Width = mapWidth * PixelsPerCell;
            Height = mapHeight * PixelsPerCell;
            staticLight = new float[Width * Height];
        }

        private Vector2 PixelCenter(int px, int py) => new Vector2((px + 0.5f) / PixelsPerCell, (py + 0.5f) / PixelsPerCell);

        // ambient: 맵 전체에 깔리는 밝기 (반딧돌을 모두 밝혔을 때 CaveLight.AllLitGlow)
        public void SetStatic(IEnumerable<LightSource> lights, Func<Vector2Int, bool> explored, float ambient = 0f)
        {
            for (int py = 0; py < Height; py++)
            for (int px = 0; px < Width; px++)
                staticLight[py * Width + px] = Mathf.Max(ambient,
                    explored != null && explored(new Vector2Int(px / PixelsPerCell, py / PixelsPerCell)) ? CaveLight.Memory : 0f);
            if (lights == null) return;
            foreach (var light in lights)
                ForEachPixelIn(light, (index, value) => { if (value > staticLight[index]) staticLight[index] = value; });
        }

        // 늘 켜진 빛 + 지나간 곳 (주인공 빛 제외)
        public float StaticAt(Vector2 world)
        {
            int px = Mathf.FloorToInt(world.x * PixelsPerCell), py = Mathf.FloorToInt(world.y * PixelsPerCell);
            if (px < 0 || py < 0 || px >= Width || py >= Height) return 0f;
            return staticLight[py * Width + px];
        }

        public float Brightness(Vector2 world, LightSource hero) => Mathf.Max(StaticAt(world), hero.At(world));

        // 어둠 그림: 밝기 b인 픽셀의 불투명도 = alpha × (1 - b), 색은 dark
        public void Paint(LightSource hero, Color32[] pixels, Color32 dark, float alpha)
        {
            if (pixels == null || pixels.Length != Width * Height) throw new ArgumentException("픽셀 배열 크기가 맞지 않습니다");
            for (int i = 0; i < staticLight.Length; i++)
                pixels[i] = new Color32(dark.r, dark.g, dark.b, (byte)Mathf.RoundToInt(255f * alpha * (1f - staticLight[i])));
            ForEachPixelIn(hero, (index, value) =>
            {
                float b = Mathf.Max(staticLight[index], value);
                pixels[index].a = (byte)Mathf.RoundToInt(255f * alpha * (1f - b));
            });
        }

        // 빛의 반지름 안 픽셀만 돈다
        private void ForEachPixelIn(LightSource light, Action<int, float> visit)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt((light.Center.x - light.Radius) * PixelsPerCell));
            int x1 = Mathf.Min(Width - 1, Mathf.CeilToInt((light.Center.x + light.Radius) * PixelsPerCell));
            int y0 = Mathf.Max(0, Mathf.FloorToInt((light.Center.y - light.Radius) * PixelsPerCell));
            int y1 = Mathf.Min(Height - 1, Mathf.CeilToInt((light.Center.y + light.Radius) * PixelsPerCell));
            for (int py = y0; py <= y1; py++)
            for (int px = x0; px <= x1; px++)
            {
                float value = light.At(PixelCenter(px, py));
                if (value > 0f) visit(py * Width + px, value);
            }
        }
    }
}
