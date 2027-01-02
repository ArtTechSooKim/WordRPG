using System;
using UnityEngine;

namespace WordRPG.UI
{
    // 코드로 읽은 도트 그림 한 장 (아래 줄부터)
    public class PixelArt
    {
        public readonly Color32[] Pixels;
        public readonly int Width, Height;

        public PixelArt(Color32[] pixels, int width, int height)
        {
            Pixels = pixels;
            Width = width;
            Height = height;
        }
    }

    // 지네의 최후 시네마틱 (#357 사용자: '폭발을 뒤로하고 광차로 탈출하며 지네 죽는 거 보여주는')의 그림: 시각(초)을 주면 135×300 도트 화면 한 장을 그림.
    //   ① 도화선 — 캄캄한 굴, 붉은 눈 앞에 폭탄 셋이 굴러와 타들어 감
    //   ② 탈출 — 정면. 광차가 이쪽으로 달려오고 뒤에서 폭발이 부풀며 지네가 불길을 뚫고 덮쳐 옴
    //   ③ 최후 — 불길 속 지네 얼굴이 가장자리부터 불티와 영어 글자로 부서지고(갉아 먹은 낱말이 풀려남) 눈이 마지막에 꺼짐
    //   ④ 탈출 성공 — 불길이 굴을 가득 채우며 따라오고 광차가 튀어 오름 → 연기가 화면을 덮으며 검게
    // 순수 계산이라 그래픽카드 없이도 그려짐 (미리보기·테스트). 모두 같은 크기의 점이라 도트 그림체가 맞음. 피·잔인한 그림 없음.
    // 화면에 올리는 일·소리·건너뛰기는 BlastCinematicView
    public class BlastPainter
    {
        public const int Width = 135, Height = 300;
        public const float EscapeAt = 1.9f, DeathAt = 4.9f, LeapAt = 7.3f, End = 9.3f;
        public static readonly float[] BombLands = { 0.35f, 0.6f, 0.85f };
        public static readonly float[] Bangs = { 0f, 0.2f, 0.42f }; // EscapeAt부터
        public const float HopAt = 0.95f;                            // LeapAt부터 — 광차가 튀어 오름

        private const int Margin = 12, NoiseSize = 64;
        private const int CenterX = Width / 2, CenterY = 172;        // 굴 끝 (소실점)
        private const int MapWidth = Width + Margin * 2, MapHeight = Height + Margin * 2;
        private const float CartScale = 3f;

        private static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
        private static readonly Color32[] Rock = { C(9, 7, 14), C(22, 16, 27), C(43, 29, 40), C(78, 46, 47), C(128, 72, 50), C(192, 112, 58), C(246, 178, 92) };
        private static readonly Color32[] Wood = { C(12, 8, 13), C(32, 20, 22), C(62, 37, 30), C(104, 62, 38), C(158, 98, 52), C(214, 146, 76), C(255, 208, 124) };
        private static readonly Color32[] Steel = { C(18, 16, 26), C(42, 38, 52), C(80, 74, 88), C(128, 118, 122), C(186, 166, 150), C(236, 208, 168), C(255, 240, 206) };
        private static readonly Color32[] Fire = { C(30, 18, 28), C(70, 26, 32), C(134, 36, 28), C(204, 66, 26), C(242, 118, 32), C(255, 178, 58), C(255, 226, 122), C(255, 250, 214) };
        private static readonly Color32[] Smoke = { C(6, 5, 9), C(15, 12, 18), C(28, 22, 30), C(46, 36, 42) };
        private static readonly Color32 Gold = C(255, 222, 116), GoldDark = C(150, 72, 30);

        private static readonly string[][] Letters =
        {
            new[] { ".###.", "#...#", "#####", "#...#", "#...#" }, new[] { "####.", "#...#", "####.", "#...#", "####." },
            new[] { ".####", "#....", "#....", "#....", ".####" }, new[] { "#####", "#....", "####.", "#....", "#####" },
            new[] { "#...#", "##..#", "#.#.#", "#..##", "#...#" }, new[] { "####.", "#...#", "####.", "#..#.", "#...#" },
            new[] { ".####", "#....", ".###.", "....#", "####." }, new[] { "#####", "..#..", "..#..", "..#..", "..#.." },
            new[] { "#...#", "#...#", "#.#.#", "##.##", "#...#" }, new[] { ".###.", "#...#", "#...#", "#...#", ".###." }
        };

        private static Color32 C(byte r, byte g, byte b) => new Color32(r, g, b, 255);

        private readonly PixelArt face, eyes, leadCart, mateCart, bomb, hero, heroBack, mate;
        private readonly Color32[] screen = new Color32[Width * Height];
        private readonly float[] radius = new float[MapWidth * MapHeight], depth = new float[MapWidth * MapHeight], turn = new float[MapWidth * MapHeight];
        private readonly float[] noise = new float[NoiseSize * NoiseSize];
        private readonly float[] release, driftX, driftY; // 얼굴의 점마다: 부서지는 때·날아가는 방향
        private int shakeX, shakeY;

        public Color32[] Screen => screen;

        // 그림이 없으면(null) 그 부분만 빠짐. mate = 함께 다니는 동료 (없으면 광차 한 대)
        public BlastPainter(PixelArt face, PixelArt eyes, PixelArt leadCart, PixelArt mateCart, PixelArt bomb, PixelArt hero, PixelArt heroBack, PixelArt mate)
        {
            this.face = face;
            this.eyes = eyes;
            this.leadCart = leadCart;
            this.mateCart = mateCart;
            this.bomb = bomb;
            this.hero = hero;
            this.heroBack = heroBack;
            this.mate = mate;

            var random = new System.Random(357);
            BuildNoise(random);
            for (int y = 0; y < MapHeight; y++)
            for (int x = 0; x < MapWidth; x++)
            {
                float dx = x - Margin - CenterX, dy = (y - Margin - CenterY) * 0.82f;
                float ax = Mathf.Abs(dx), ay = Mathf.Abs(dy);
                float r = Mathf.Sqrt(Mathf.Sqrt(ax * ax * ax * ax + ay * ay * ay * ay)) + 0.5f; // 둥근 네모 굴
                int i = y * MapWidth + x;
                radius[i] = r;
                depth[i] = 60f / r;
                turn[i] = (Mathf.Atan2(dy, dx) / (Mathf.PI * 2f) + 1f) % 1f;
            }

            if (face == null) return;
            int count = face.Width * face.Height;
            release = new float[count];
            driftX = new float[count];
            driftY = new float[count];
            for (int i = 0; i < count; i++)
            {
                float fx = (i % face.Width + 0.5f) / face.Width - 0.5f, fy = (i / face.Width + 0.5f) / face.Height - 0.6f; // 눈 사이가 마지막
                float away = Mathf.Clamp01(Mathf.Sqrt(fx * fx + fy * fy) / 0.62f);
                release[i] = 0.5f + (1f - away) * 0.95f + (float)random.NextDouble() * 0.22f;
                float angle = Mathf.Atan2(fy, fx) + ((float)random.NextDouble() - 0.5f) * 1.2f, speed = 18f + (float)random.NextDouble() * 62f;
                driftX[i] = Mathf.Cos(angle) * speed;
                driftY[i] = Mathf.Sin(angle) * speed + 30f;
            }
        }

        // 이어지는 구름 무늬 (가로세로로 반복)
        private void BuildNoise(System.Random random)
        {
            for (int octave = 0; octave < 3; octave++)
            {
                int cells = 8 << octave, step = NoiseSize / cells;
                var grid = new float[cells * cells];
                for (int i = 0; i < grid.Length; i++) grid[i] = (float)random.NextDouble();
                float weight = octave == 0 ? 0.55f : octave == 1 ? 0.3f : 0.15f;
                for (int y = 0; y < NoiseSize; y++)
                for (int x = 0; x < NoiseSize; x++)
                {
                    int gx = x / step, gy = y / step, nx = (gx + 1) % cells, ny = (gy + 1) % cells;
                    float kx = Mathf.SmoothStep(0f, 1f, x % step / (float)step), ky = Mathf.SmoothStep(0f, 1f, y % step / (float)step);
                    noise[y * NoiseSize + x] += weight * Mathf.Lerp(Mathf.Lerp(grid[gy * cells + gx], grid[gy * cells + nx], kx),
                        Mathf.Lerp(grid[ny * cells + gx], grid[ny * cells + nx], kx), ky);
                }
            }
        }

        private float Noise(float u, float v)
        {
            int x = Mathf.FloorToInt(u * NoiseSize) & (NoiseSize - 1), y = Mathf.FloorToInt(v * NoiseSize) & (NoiseSize - 1);
            return noise[y * NoiseSize + x];
        }

        private static float Hash(int n)
        {
            unchecked
            {
                uint h = (uint)n * 2654435761u;
                h ^= h >> 15;
                h *= 2246822519u;
                h ^= h >> 13;
                return (h & 0xffffff) / (float)0x1000000;
            }
        }

        private static float Ease(float k) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k));

        // 밝기 0~1 → 팔레트 (점무늬로 섞음)
        private static Color32 Pick(Color32[] palette, float value, int x, int y)
        {
            float level = Mathf.Clamp01(value) * (palette.Length - 1) + (Bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16f - 0.5f;
            return palette[Mathf.Clamp(Mathf.RoundToInt(level), 0, palette.Length - 1)];
        }

        private void Dot(int x, int y, Color32 color)
        {
            if (x >= 0 && y >= 0 && x < Width && y < Height) screen[y * Width + x] = color;
        }

        private void Block(float x, float y, int size, Color32 color)
        {
            int left = Mathf.RoundToInt(x - size / 2f), low = Mathf.RoundToInt(y - size / 2f);
            for (int j = 0; j < size; j++)
            for (int i = 0; i < size; i++)
                Dot(left + i, low + j, color);
        }

        // 그림 한 장: 가운데 (cx, cy), scale배, degrees만큼 돌림. rows = 아래에서 이 줄부터 위만(from) / 이 줄까지만(to). shade = (색, 그림 안 y) → 색
        private void Draw(PixelArt art, float cx, float cy, float scale, float degrees, Func<Color32, int, int, Color32> shade, int from = 0, int to = int.MaxValue)
        {
            if (art == null || scale <= 0.01f) return;
            to = Mathf.Min(to, art.Height);
            float rad = degrees * Mathf.Deg2Rad, cos = Mathf.Cos(rad), sin = Mathf.Sin(rad);
            float reach = Mathf.Sqrt(art.Width * art.Width + art.Height * art.Height) * scale / 2f + 1f;
            if (degrees == 0f) reach = Mathf.Max(art.Width, art.Height) * scale / 2f + 1f;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - reach)), x1 = Mathf.Min(Width - 1, Mathf.CeilToInt(cx + reach));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - reach)), y1 = Mathf.Min(Height - 1, Mathf.CeilToInt(cy + reach));
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float dx = (x + 0.5f - cx) / scale, dy = (y + 0.5f - cy) / scale;
                int px = Mathf.FloorToInt(dx * cos + dy * sin + art.Width / 2f), py = Mathf.FloorToInt(-dx * sin + dy * cos + art.Height / 2f);
                if (px < 0 || px >= art.Width || py < from || py >= to) continue;
                var color = art.Pixels[py * art.Width + px];
                if (color.a < 128) continue;
                screen[y * Width + x] = shade(color, x, y);
            }
        }

        private static Color32 Tint(Color32 color, float r, float g, float b) => new Color32(
            (byte)Mathf.Clamp(color.r * r, 0f, 255f), (byte)Mathf.Clamp(color.g * g, 0f, 255f), (byte)Mathf.Clamp(color.b * b, 0f, 255f), 255);

        private static Color32 Mix(Color32 a, Color32 b, float k) => Color32.Lerp(a, b, Mathf.Clamp01(k));

        public void Paint(float time)
        {
            time = Mathf.Clamp(time, 0f, End);
            if (time < EscapeAt) PaintFuses(time);
            else if (time < DeathAt) PaintEscape(time - EscapeAt);
            else if (time < LeapAt) PaintDeath(time - DeathAt);
            else PaintLeap(time - LeapAt);
        }

        private void Shake(float time, float strength)
        {
            int beat = Mathf.FloorToInt(time * 24f);
            shakeX = Mathf.Clamp(Mathf.RoundToInt((Hash(beat * 2 + 11) - 0.5f) * 2f * strength), -Margin, Margin);
            shakeY = Mathf.Clamp(Mathf.RoundToInt((Hash(beat * 2 + 12) - 0.5f) * 2f * strength), -Margin, Margin);
        }

        // ------------------------------------------------------------------ ① 도화선

        private void PaintFuses(float t)
        {
            const float floor = 112f;
            Shake(t, 0f);
            float lit = 0f;
            foreach (float at in BombLands) lit += Ease((t - at + 0.2f) / 0.3f) / BombLands.Length;
            float hurry = t / EscapeAt, flicker = 0.9f + 0.2f * Hash(Mathf.FloorToInt(t * 16f) + 70);
            float glow = lit * (0.62f + 0.55f * hurry * hurry) * flicker;
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                float dx = (x - CenterX) / 74f, dy = (y - 104f) / (y > 104f ? 92f : 60f), near = Mathf.Max(0f, 1f - dx * dx * 0.7f - dy * dy);
                float grain = Noise(x / 64f, y < floor ? y / 24f : y / 90f) - 0.5f;
                float value = 0.06f + glow * near * 0.62f + grain * 0.28f * (0.25f + glow * near);
                if (y < floor && y >= floor - 2f) value += glow * near * 0.2f; // 바닥 모서리
                screen[y * Width + x] = Pick(Rock, value, x, y);
            }

            // 지네: 눈부터, 도화선 빛이 밝아질수록 얼굴이 드러남 (아래에서 비춤)
            float scale = Mathf.Lerp(1.28f, 1.5f, hurry * hurry), cy = 190f - 6f * hurry, sway = Mathf.Sin(t * 2.1f) * 1.5f;
            Draw(face, CenterX + sway, cy, scale, 0f, (color, x, y) =>
            {
                float below = Mathf.Clamp01(1.15f - (y - floor) / 120f), k = 0.05f + glow * below * 1.15f;
                return Tint(color, k * 1.15f, k * 0.82f, k * 0.72f);
            });
            bool blink = t > 1.0f && t < 1.1f; // 폭탄을 보고 깜빡
            if (!blink) Draw(eyes, CenterX + sway, cy, scale, 0f, (color, x, y) => color);

            // 폭탄 셋이 굴러와 섬 → 도화선 불똥
            float[] xs = { 32f, 104f, 68f }, ys = { 98f, 96f, 86f };
            for (int i = 0; i < BombLands.Length; i++)
            {
                float k = Mathf.Clamp01((t - (BombLands[i] - 0.35f)) / 0.35f);
                if (k <= 0f) continue;
                float after = t - BombLands[i], hop = after > 0f ? Mathf.Max(0f, Mathf.Sin(Mathf.Min(after / 0.16f, 1f) * Mathf.PI)) * 5f : 0f;
                float x = Mathf.Lerp(CenterX, xs[i], k), y = Mathf.Lerp(-16f, ys[i], k) + Mathf.Sin(k * Mathf.PI) * 46f + hop;
                float size = Mathf.Lerp(4f, 2f, k), spin = (1f - k) * 520f;
                Draw(bomb, x, y, size, spin, (color, px, py) => Tint(color, 1.05f, 0.95f, 0.85f));
                if (k < 1f) continue;
                float burn = Mathf.Clamp01(after / (EscapeAt - BombLands[i]));
                Spark(x + 12f - 5f * burn, y + 14f - 7f * burn, t, i, 1f + burn);
            }
            if (t > EscapeAt - 0.09f) Flash(0.55f);
        }

        // 도화선 불똥: 가운데 하얀 점 + 사방으로 튀는 노란 점
        private void Spark(float x, float y, float t, int seed, float power)
        {
            int beat = Mathf.FloorToInt(t * 20f);
            for (int i = 0; i < 12; i++)
            {
                float angle = Hash(beat * 31 + seed * 977 + i) * Mathf.PI * 2f, far = (2f + Hash(beat * 17 + seed * 53 + i * 7) * 8f) * power;
                Dot(Mathf.RoundToInt(x + Mathf.Cos(angle) * far), Mathf.RoundToInt(y + Mathf.Sin(angle) * far), far > 7f ? Fire[4] : Fire[6]);
            }
            Block(x, y, 5, Fire[5]);
            Block(x, y, 3, Fire[7]);
        }

        private void Flash(float amount)
        {
            for (int i = 0; i < screen.Length; i++) screen[i] = Mix(screen[i], Fire[7], amount);
        }

        // ------------------------------------------------------------------ 달리는 굴 (② ④ 공통)

        // travelled = 달린 거리, blast = 불길의 반지름, heat = 굴 벽을 비추는 세기
        private void PaintTunnel(float travelled, float blast, float heat, float clock)
        {
            float edge = blast * 0.38f + 4f;
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                int i = (y + Margin + shakeY) * MapWidth + x + Margin + shakeX;
                float r = radius[i], z = depth[i], a = turn[i];
                float lick = Noise(a * 3f, r * 0.011f - clock * 0.9f), burn = (blast * (0.72f + lick * 0.62f) - r) / edge;
                if (burn > 0f)
                {
                    float inner = Noise(a * 2f + 0.3f, r * 0.008f - clock * 1.3f);
                    screen[y * Width + x] = Pick(Fire, 0.1f + burn * 0.62f + (inner - 0.5f) * 0.75f, x, y);
                    continue;
                }
                float along = z - travelled; // 굴에 붙은 자리 — 달릴수록 멀어짐 (뒤를 보는 카메라)
                float light = 0.1f + heat * Mathf.Exp(-(r - blast * 0.7f) / 46f) * 0.85f;
                float dx = x + shakeX - CenterX, dy = y + shakeY - CenterY, slope = dy < 0f ? Mathf.Abs(dx) / -dy : 9f;
                float beam = along / 1.25f - Mathf.Floor(along / 1.25f);
                if (slope < 0.5f && r > 9f)
                {
                    float tie = along / 0.26f - Mathf.Floor(along / 0.26f);
                    if (slope > 0.3f && slope < 0.37f) screen[y * Width + x] = Pick(Steel, light * 1.15f + 0.1f, x, y);
                    else if (tie < 0.45f && slope < 0.45f) screen[y * Width + x] = Pick(Wood, light * 0.95f, x, y);
                    else screen[y * Width + x] = Pick(Rock, light * 0.6f, x, y);
                }
                else if (beam < 0.15f)
                    screen[y * Width + x] = Pick(Wood, beam < 0.03f ? light * 0.45f : light * 1.12f + 0.04f, x, y); // 갱도 버팀목
                else
                {
                    float grain = Noise(a * 2f, along * 0.24f) - 0.5f, chip = Hash(Mathf.FloorToInt(a * 34f) * 131 + Mathf.FloorToInt(along * 3.2f) * 7919) - 0.5f;
                    screen[y * Width + x] = Pick(Rock, light * (1f + grain * 0.9f + chip * 0.45f) - 0.02f, x, y);
                }
            }
        }

        // 불길에서 튀어나오는 불티·돌: 소실점에서 바깥으로
        private void Embers(float clock, int count, float speed, bool rocks)
        {
            for (int i = 0; i < count; i++)
            {
                float life = clock * speed * (0.6f + Hash(i * 13 + 5) * 0.8f) + Hash(i * 7 + 1), k = life - Mathf.Floor(life);
                int born = Mathf.FloorToInt(life);
                float angle = Hash(i * 101 + born * 37) * Mathf.PI * 2f, far = 14f + k * k * 170f;
                float x = CenterX + Mathf.Cos(angle) * far - shakeX, y = CenterY + Mathf.Sin(angle) * far * 1.15f - k * k * 26f - shakeY;
                bool rock = rocks && i % 4 == 0;
                int size = 1 + Mathf.FloorToInt(k * (rock ? 9f : 2.6f));
                if (rock)
                {
                    Block(x, y, size + 2, Rock[0]);
                    Block(x, y, size, Rock[2]);
                    Block(x - size * 0.2f, y + size * 0.2f, Mathf.Max(1, size / 2), Rock[4]);
                }
                else Block(x, y, size, k < 0.35f ? Fire[6] : k < 0.7f ? Fire[5] : Fire[4]);
            }
        }

        // 광차와 탄 사람 (앞모습): 뒤판 → 사람 윗부분 → 앞판 (RidingCart와 같은 방법). 뒤의 불빛이 머리 가장자리에 비침
        private void PaintCart(PixelArt cart, PixelArt rider, float x, float bottom, float scale, float lean, float heat, float ground)
        {
            if (cart == null) return;
            Color32 Lit(Color32 color, int px, int py)
            {
                float k = 0.78f + heat * 0.12f;
                return Tint(color, k + 0.16f, k, k * 0.9f);
            }
            float cy = bottom + cart.Height * scale / 2f;
            // 바닥 그림자
            for (int i = -Mathf.RoundToInt(8f * scale); i <= 8f * scale; i++)
            for (int j = -2; j <= 2; j++)
                if (i * i / (64f * scale * scale) + j * j / 6f < 1f) Dot(Mathf.RoundToInt(x + i), Mathf.RoundToInt(ground + j), Rock[0]);
            Draw(cart, x, cy, scale, lean, Lit);
            if (rider != null)
            {
                int cut = Mathf.Max(0, rider.Height - RidingCart.SeatKeep);
                float seat = (RidingCart.RimFromBottom - RidingCart.SeatSink) * scale;
                Draw(rider, x, bottom + seat + (rider.Height / 2f - cut) * scale, scale, lean, Lit, cut);
            }
            Draw(cart, x, cy, scale, lean, Lit, 0, RidingCart.RimFromBottom);
        }

        private void PaintRiders(float clock, float x, float bottom, float scale, float heat, bool lookBack, float up = 0f)
        {
            float rattle = Mathf.FloorToInt(clock * 14f) % 2 == 0 ? 0f : 1f, lean = Mathf.Sin(clock * 5f) * 3f;
            if (mate != null)
                PaintCart(mateCart ?? leadCart, mate, x - 11f * scale * 0.9f, bottom + 9.5f * scale + (1f - rattle), scale * 0.76f, -lean, heat, bottom - up + 9.5f * scale);
            PaintCart(leadCart, lookBack && heroBack != null ? heroBack : hero, x, bottom + rattle, scale, lean, heat, bottom - up);
            if (up > 4f) return; // 공중에선 바퀴 불똥 없음
            for (int i = 0; i < 10; i++)
            {
                int beat = Mathf.FloorToInt(clock * 18f);
                float side = i % 2 == 0 ? -1f : 1f, out_ = Hash(beat * 41 + i * 3), high = Hash(beat * 23 + i * 5);
                Block(x + side * (5.5f * scale + out_ * 16f), bottom + 1f + high * 9f, out_ < 0.4f ? 2 : 1, out_ < 0.5f ? Fire[6] : Fire[4]);
            }
        }

        // 지네의 몸: 불길 속에서 얼굴 뒤로 이어지는 검은 마디와 다리
        private void PaintBody(float x, float y, float size, float clock)
        {
            for (int i = 6; i >= 1; i--)
            {
                float k = i / 7f, s = size * (1f - k * 0.86f), bx = Mathf.Lerp(x, CenterX, k) + Mathf.Sin(clock * 9f - i) * 4f * (1f - k), by = Mathf.Lerp(y + size * 8f, CenterY, k);
                int half = Mathf.RoundToInt(20f * s);
                for (int j = -half; j <= half; j++)
                for (int w = -half; w <= half; w++)
                    if (j * j + w * w * 0.7f <= half * half) Dot(Mathf.RoundToInt(bx + w), Mathf.RoundToInt(by + j), j > half * 0.55f ? Fire[1] : Rock[0]);
                float kick = Mathf.Sin(clock * 22f + i * 1.7f) * 5f * s;
                for (int side = -1; side <= 1; side += 2)
                for (int step = 0; step < 26 * s; step++)
                {
                    float fx = bx + side * (half + step), fy = by + 6f * s + kick * step / 20f - step * step * 0.035f / Mathf.Max(0.3f, s);
                    Block(fx, fy, s > 0.5f ? 3 : 2, Rock[0]);
                }
            }
        }

        // ------------------------------------------------------------------ ② 탈출

        private void PaintEscape(float t)
        {
            const float length = DeathAt - EscapeAt;
            float jolt = 0f, blast = 7f;
            foreach (float at in Bangs)
            {
                if (t < at) continue;
                jolt = Mathf.Max(jolt, 1f - (t - at) / 0.5f);
                blast += 9f * Ease((t - at) / 0.25f);
            }
            float k = t / length, lunge = Ease((t - (length - 0.55f)) / 0.45f);
            blast += 16f * k + 20f * lunge;
            Shake(t, 1.2f + 6f * Mathf.Max(0f, jolt) + 3f * lunge);
            PaintTunnel(t * 4.2f, blast, 0.9f + 0.5f * Mathf.Max(0f, jolt), t);

            // 충격파 고리
            foreach (float at in Bangs)
                if (t >= at && t < at + 0.4f) Ring(18f + (t - at) * 330f, 1f - (t - at) / 0.4f);

            // 지네: 불길을 뚫고 나와 덮쳐 옴 (뒤가 밝으니 어두운 모습에 붉은 눈)
            float come = Mathf.Clamp01((t - 0.55f) / (length - 0.55f));
            if (come > 0f)
            {
                float size = Mathf.Lerp(0.34f, 1.12f, Mathf.Pow(come, 1.35f)) + 0.5f * lunge, weave = Mathf.Sin(t * 5.5f) * 9f * (1f - come * 0.5f);
                float x = CenterX + weave * (1f - lunge), y = CenterY + 10f * come - 12f * lunge;
                PaintBody(x, y, size, t);
                float dark = Mathf.Lerp(0.3f, 0.62f, come);
                Draw(face, x - shakeX, y - shakeY, size, Mathf.Sin(t * 7f) * 5f * (1f - lunge), (color, px, py) => Tint(color, dark * 1.25f, dark * 0.85f, dark * 0.8f));
                Draw(eyes, x - shakeX, y - shakeY, size, Mathf.Sin(t * 7f) * 5f * (1f - lunge), (color, px, py) => color);
            }
            Embers(t, 46, 1.1f, true);
            bool back = t > 0.5f && t < 1.15f; // 놀라서 뒤돌아봄
            PaintRiders(t, CenterX + Mathf.Sin(t * 2.4f) * 7f, 54f - 4f * k, CartScale * (1f + 0.06f * k), 1f, back);
            if (t < 0.12f) Flash(1f - t / 0.12f);
            else foreach (float at in Bangs) if (t >= at && t < at + 0.07f) Flash(0.4f);
        }

        private void Ring(float r0, float strength)
        {
            float width = 3f + 5f * strength;
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                float r = radius[(y + Margin) * MapWidth + x + Margin];
                if (r < r0 || r > r0 + width) continue;
                int i = y * Width + x;
                screen[i] = Mix(screen[i], Fire[6], 0.55f * strength);
            }
        }

        // ------------------------------------------------------------------ ③ 최후

        private void PaintDeath(float t)
        {
            const float length = LeapAt - DeathAt, eyesOut = 1.95f;
            float cool = Ease((t - 0.9f) / 0.9f); // 불길이 가라앉고 어두워짐
            Shake(t, 4.5f * (1f - cool) + 1f);
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                int i = (y + Margin + shakeY) * MapWidth + x + Margin + shakeX;
                float r = radius[i], a = turn[i], swirl = Noise(a * 2f, r * 0.007f - t * 1.5f), fine = Noise(a * 4f + 0.4f, r * 0.013f - t * 2.1f);
                float value = 0.85f - Mathf.Max(r, 40f) / 190f + (swirl - 0.5f) * 0.9f + (fine - 0.5f) * 0.4f - cool * 0.95f;
                screen[y * Width + x] = value < 0.06f ? Pick(Smoke, 0.45f + value * 2f + (swirl - 0.5f) * 0.9f - cool * 0.25f, x, y) : Pick(Fire, value, x, y);
            }

            const float cx = CenterX, cy = 176f;
            float scale = 1.62f + 0.1f * t;
            if (face != null)
            {
                float heat = Ease(t / 0.55f);
                int dot = Mathf.CeilToInt(scale);
                // 아직 붙어 있는 점 (가장자리부터 달아오름) → 떨어진 점은 불티가 되어 위로
                for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < release.Length; i++)
                {
                    var color = face.Pixels[i];
                    if (color.a < 128) continue;
                    float age = t - release[i];
                    if (age <= 0f != (pass == 0)) continue;
                    float hx = cx + (i % face.Width + 0.5f - face.Width / 2f) * scale - shakeX, hy = cy + (i / face.Width + 0.5f - face.Height / 2f) * scale - shakeY;
                    if (pass == 0)
                    {
                        float soon = Mathf.Clamp01(1f + age / 0.34f); // 곧 떨어질 점은 하얗게 달아오름
                        var body = Tint(color, 0.5f + 0.25f * heat, 0.34f + 0.1f * heat, 0.36f);
                        Block(hx, hy, dot, soon > 0f ? Mix(body, soon > 0.6f ? Fire[6] : Fire[4], soon) : body);
                        continue;
                    }
                    if (age > 0.95f || (i * 7) % 5 >= 3 && age > 0.25f) continue;
                    float blown = 1f - Mathf.Exp(-2.4f * age);
                    float px = hx + driftX[i] * blown + Mathf.Sin(age * 9f + i) * 2f, py = hy + driftY[i] * blown + 24f * age * age;
                    Block(px, py, age < 0.45f ? 2 : 1, Fire[Mathf.Clamp(7 - Mathf.FloorToInt(age * 6.5f), 1, 7)]);
                }
            }

            // 갉아 먹은 낱말이 풀려남 — 금빛 영어 글자
            for (int i = 0; i < 34; i++)
            {
                float born = 0.55f + i * 0.034f, age = t - born;
                if (age < 0f || age > 1.15f) continue;
                float angle = Mathf.PI * (0.5f + (Hash(i * 19 + 3) - 0.5f) * 1.5f), speed = 55f + Hash(i * 29 + 8) * 75f, blown = 1f - Mathf.Exp(-1.9f * age);
                float x = cx + (Hash(i * 43 + 2) - 0.5f) * 60f + Mathf.Cos(angle) * speed * blown, y = cy - 10f + (Hash(i * 47 + 6) - 0.5f) * 50f + Mathf.Sin(angle) * speed * blown + 14f * age;
                float fade = Mathf.Clamp01((age - 0.75f) / 0.4f);
                if (fade > 0f && Hash(i * 3 + Mathf.FloorToInt(t * 15f)) < fade) continue; // 깜빡이며 사라짐
                Glyph(Letters[i % Letters.Length], x, y, i % 3 == 0 ? 3 : 2);
            }

            // 눈이 마지막까지 남았다가 깜빡, 꺼짐
            bool open = t < eyesOut && !(t > 1.62f && t < 1.72f);
            if (open)
            {
                float squint = Mathf.Clamp01((eyesOut - t) / 0.2f);
                Draw(eyes, cx - shakeX, cy - shakeY, scale, 0f, (color, px, py) => Tint(color, 0.35f + 0.65f * squint, 0.35f + 0.65f * squint, 0.35f + 0.65f * squint));
            }

            // 천장이 무너져 덮음
            for (int i = 0; i < 40; i++)
            {
                // 아래 줄부터 쌓여 올라와 마지막 줄이 눈을 덮음 (한 줄 5개, 엇갈리게)
                int row = i / 5;
                float fall = (t - 1.02f - row * 0.105f - Hash(i * 31) * 0.12f) / 0.36f;
                if (fall <= 0f) continue;
                int size = 32 + Mathf.FloorToInt(Hash(i * 11 + 4) * 14f);
                float x = (i % 5 + (row % 2) * 0.5f) * 29f + (Hash(i * 17) - 0.5f) * 8f, rest = 42f + row * 21f + Hash(i * 5 + 9) * 6f;
                Boulder(x, Mathf.Lerp(Height + size, rest, Mathf.Min(1f, fall * fall)), size, i);
            }
            if (t < 0.1f) Flash(0.8f * (1f - t / 0.1f));
            if (t > length - 0.12f) Darken((t - (length - 0.12f)) / 0.12f);
        }

        private void Glyph(string[] rows, float x, float y, int size)
        {
            for (int pass = 0; pass < 2; pass++)
            for (int j = 0; j < rows.Length; j++)
            for (int i = 0; i < rows[j].Length; i++)
                if (rows[j][i] == '#') Block(x + (i - 2) * size + (pass == 0 ? 1 : 0), y + (2 - j) * size - (pass == 0 ? 1 : 0), size, pass == 0 ? GoldDark : Gold);
        }

        private void Boulder(float cx, float cy, int size, int seed)
        {
            float half = size / 2f;
            for (int j = 0; j < size; j++)
            for (int i = 0; i < size; i++)
            {
                float dx = (i + 0.5f - half) / half, dy = (j + 0.5f - half) / half, d = Mathf.Sqrt(dx * dx + dy * dy) * 0.6f + Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) * 0.45f;
                d += (Hash((i / 3) * 7 + (j / 3) * 113 + seed * 997) - 0.5f) * 0.22f;
                if (d > 1f) continue;
                int shade = d > 0.9f ? 0 : dy - dx * 0.3f > 0.38f ? 3 : dy - dx * 0.4f > -0.25f ? 2 : 1;
                Dot(Mathf.RoundToInt(cx + i - half), Mathf.RoundToInt(cy + j - half), Rock[shade]);
            }
        }

        private void Darken(float amount)
        {
            for (int i = 0; i < screen.Length; i++) screen[i] = Mix(screen[i], Smoke[0], amount);
        }

        // ------------------------------------------------------------------ ④ 탈출 성공

        private void PaintLeap(float t)
        {
            const float length = End - LeapAt;
            float k = t / length, blast = Mathf.Lerp(26f, 92f, k * k * 0.75f + k * 0.25f);
            float hop = Mathf.Clamp01((t - HopAt) / 0.55f), up = Mathf.Sin(hop * Mathf.PI) * 30f, landed = Mathf.Clamp01(1f - Mathf.Abs(t - HopAt - 0.58f) / 0.16f);
            Shake(t, 2.2f + 3f * k + 5f * landed);
            PaintTunnel(20f + t * 5.2f, blast, 1.05f, t + 3f);
            Embers(t + 5f, 64, 1.35f, true);
            float scale = CartScale * (1f + 0.34f * k + 0.16f * Mathf.Sin(hop * Mathf.PI));
            PaintRiders(t + 7f, CenterX + Mathf.Sin(t * 2f + 1f) * 6f, 52f - 10f * k + up, scale, 1f, false, up);

            // 연기가 가장자리부터 덮으며 검게
            float cover = Mathf.Clamp01((t - (length - 0.62f)) / 0.55f);
            if (cover > 0f)
                for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int i = (y + Margin) * MapWidth + x + Margin;
                    float smoke = cover * 2.1f - 1f + radius[i] / 190f + (Noise(x / 90f, y / 90f - t * 0.5f) - 0.5f) * 1.1f;
                    if (smoke > 0f) screen[y * Width + x] = Pick(Smoke, 0.85f - smoke * 1.2f, x, y);
                }
            if (t > length - 0.07f) Darken(1f);
        }
    }
}
