using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using WordRPG.Monsters;

namespace WordRPG.UI
{
    // 보스가 도트 조각으로 부서져 흩날리다 보라 보석(보스의 기억)으로 모이는 연출 (#354 사용자: 디스인티그레이션, #355 나머지 보스도).
    // 굳음 → 발끝부터 부서져 날림(얼굴이 마지막, 사이사이 보스마다 다른 것 + 영어 글자) → 가운데로 빨려 들어감 → 보석.
    // 보스마다 다른 것은 아래 표 Styles 한 줄 (굳는 색·날리는 모양·바람/떨어짐·소리)
    // 조각 = 그림의 점 하나하나. 전부 네모로 그린 메시 한 장이라 그림을 더 읽지 않음. 시간은 부르는 쪽이 SetTime으로 넘김 (초, 보통 빠르기 기준)
    public class BossCrumble : MaskableGraphic
    {
        public const float Harden = 0.3f, LastRelease = 1.1f, Gather = 1.35f, Gem = 1.95f, End = 2.35f;
        private const float Closer = 1.75f;   // 굳는 동안 이만큼 커짐 — 조각이 가루처럼 작아 보이지 않게
        private const float ShapeDot = 0.027f; // 흩날리는 모양의 점 크기 (그림 크기 1 기준) — 그림이 몇 칸이든 글자가 같은 크기로 읽히게
        private const int ShapeCount = 56;     // 흩날리는 모양의 수 (그림 크기와 상관없이 비슷하게)
        public const float RematchSpeed = 2f; // 다시 싸우기에선 짧게 — 자주 보니까

        private static readonly Color Memory = new Color(0.72f, 0.36f, 1f); // 보석 색
        private static readonly Color LetterColor = new Color(1f, 0.93f, 0.72f);

        // 흩날리는 모양 하나: '#'은 Main, '-'는 Detail 색
        private class Shape
        {
            public string[] Rows;
            public Color Main, Detail;
            public Shape(Color main, Color detail, params string[] rows) { Main = main; Detail = detail; Rows = rows; }
        }

        private class Style
        {
            public Color Pale;            // 굳을 때 물드는 색
            public Shape[] Shapes;        // 글자 말고 흩날리는 것
            public Vector2 WindX, WindY;  // 날아가는 거리 (그림 크기 1 기준, 최소~최대)
            public float Sway = 0.05f;    // 살랑거림
            public float Fall;            // 떨어지는 힘 (0 = 바람에 떠다님)
            public bool FlipLetters;      // 뒤집힌 글자가 섞임 (헷갈너구리)
            public Sfx Sound;             // 부서지기 시작할 때
        }

        private static readonly Color Paper = new Color(0.95f, 0.88f, 0.7f), Ink = new Color(0.5f, 0.37f, 0.24f);
        private static readonly string[] Leaf = { "...##", ".##-#", "##-##", "#-##.", "-#..." };

        private static readonly Dictionary<BossGimmick, Style> Styles = new Dictionary<BossGimmick, Style>
        {
            // 까먹대왕: 낡은 책장
            [BossGimmick.Forget] = new Style
            {
                Pale = new Color(0.93f, 0.9f, 1f), WindX = new Vector2(-0.45f, 0.95f), WindY = new Vector2(-0.05f, 0.7f), Sound = Sfx.SkillGuardBook,
                Shapes = new[] { new Shape(Paper, Ink, "#####", "#---#", "#####", "#---#", "#--##", "#####") }
            },
            // 헷갈너구리: 나뭇잎이 크게 살랑살랑 + 뒤집힌 글자
            [BossGimmick.Shuffle] = new Style
            {
                Pale = new Color(0.9f, 1f, 0.84f), WindX = new Vector2(-0.8f, 0.8f), WindY = new Vector2(0f, 0.75f), Sway = 0.12f, FlipLetters = true, Sound = Sfx.SkillPlant,
                Shapes = new[]
                {
                    new Shape(new Color(0.45f, 0.78f, 0.32f), new Color(0.24f, 0.5f, 0.22f), Leaf),
                    new Shape(new Color(0.95f, 0.62f, 0.25f), new Color(0.65f, 0.34f, 0.14f), Leaf)
                }
            },
            // 빈칸두꺼비: 물방울이 튀어 올랐다 떨어짐 + 빈칸 네모
            [BossGimmick.Blank] = new Style
            {
                Pale = new Color(0.66f, 0.9f, 1f), WindX = new Vector2(-0.75f, 0.75f), WindY = new Vector2(0.35f, 1.15f), Sway = 0.02f, Fall = 0.6f, Sound = Sfx.SkillWater,
                Shapes = new[]
                {
                    new Shape(new Color(0.36f, 0.72f, 0.98f), new Color(0.88f, 0.97f, 1f), "..#..", ".###.", "#-###", "#-###", ".###."),
                    new Shape(new Color(0.95f, 0.98f, 1f), Color.white, "#####", "#...#", "#...#", "#...#", "#####")
                }
            },
            // 말줄임덩굴: 시들어 마른 잎 + 말줄임표 '…'
            [BossGimmick.Overgrow] = new Style
            {
                Pale = new Color(0.86f, 0.74f, 0.5f), WindX = new Vector2(-0.35f, 0.95f), WindY = new Vector2(-0.1f, 0.6f), Sway = 0.1f, Fall = 0.1f, Sound = Sfx.SneakPotion,
                Shapes = new[]
                {
                    new Shape(new Color(0.74f, 0.52f, 0.28f), new Color(0.45f, 0.29f, 0.16f), Leaf),
                    new Shape(LetterColor, LetterColor, "##..##..##", "##..##..##")
                }
            },
            // 파묻두더지: 흙덩이가 튀어 올랐다 떨어짐 + 글자 반딧돌 빛
            [BossGimmick.Burrow] = new Style
            {
                Pale = new Color(0.82f, 0.68f, 0.5f), WindX = new Vector2(-0.8f, 0.8f), WindY = new Vector2(0.3f, 1.1f), Sway = 0.015f, Fall = 0.65f, Sound = Sfx.MoleDig,
                Shapes = new[]
                {
                    new Shape(new Color(0.58f, 0.4f, 0.24f), new Color(0.76f, 0.57f, 0.36f), ".##.", "#--#", "####", ".##."),
                    new Shape(new Color(0.55f, 0.95f, 0.85f), Color.white, "..#..", ".#-#.", "#---#", ".#-#.", "..#..")
                }
            }
        };

        // 영단어 게임이라 영어 글자 (#355 사용자)
        private static readonly Shape[] Letters =
        {
            Glyph(".###.", "#...#", "#####", "#...#", "#...#"), // A
            Glyph("####.", "#...#", "####.", "#...#", "####."), // B
            Glyph(".####", "#....", "#....", "#....", ".####"), // C
            Glyph("####.", "#...#", "#...#", "#...#", "####."), // D
            Glyph("#####", "#....", "####.", "#....", "#####"), // E
            Glyph("#####", "#....", "####.", "#....", "#...."), // F
            Glyph(".####", "#....", "#..##", "#...#", ".####"), // G
            Glyph("#..#.", "#.#..", "##...", "#.#..", "#..#."), // K
            Glyph("#...#", "##..#", "#.#.#", "#..##", "#...#"), // N
            Glyph("####.", "#...#", "####.", "#..#.", "#...#"), // R
            Glyph(".####", "#....", ".###.", "....#", "####."), // S
            Glyph("#####", "..#..", "..#..", "..#..", "..#.."), // T
            Glyph("#...#", "#...#", "#.#.#", "##.##", "#...#"), // W
            Glyph("#...#", ".#.#.", "..#..", ".#.#.", "#...#")  // X
        };

        private static Shape Glyph(params string[] rows) => new Shape(LetterColor, LetterColor, rows);

        private struct Piece
        {
            public Vector2 Home, Drift; // 그림 크기를 1로 본 자리·날아가는 거리
            public Color Color;
            public float Release, Phase, Lag;
            public Shape Shape;         // null = 점 하나
            public bool Flip;
        }

        private readonly List<Piece> pieces = new List<Piece>();
        private Style style;
        private float time;
        private float dot; // 점 하나의 크기 (그림 크기 1 기준)

        public int PieceCount => pieces.Count; // 테스트용

        // 부서지는 보스인지 — 갉아먹지네는 추격이라 없음 (새 보스는 Styles에 한 줄)
        public static bool Supports(BossGimmick gimmick) => Styles.ContainsKey(gimmick);
        public static Sfx SoundOf(BossGimmick gimmick) => Styles[gimmick].Sound;

        public static BossCrumble Create(Transform parent, Image source, BossGimmick gimmick)
        {
            var go = new GameObject("BossCrumble", typeof(RectTransform), typeof(CanvasRenderer)); // CanvasRenderer를 먼저 (UiRing과 같음)
            go.transform.SetParent(parent, false);
            var crumble = go.AddComponent<BossCrumble>();
            crumble.raycastTarget = false;
            crumble.style = Styles[gimmick];
            var rect = source.rectTransform.rect;
            float size = Mathf.Min(rect.width, rect.height); // 보스 그림은 정사각 (preserveAspect)
            crumble.rectTransform.sizeDelta = new Vector2(size, size);
            crumble.transform.position = source.rectTransform.TransformPoint(rect.center);
            crumble.Build(source.sprite);
            return crumble;
        }

        private void Build(Sprite sprite)
        {
            var pixels = ReadPixels(sprite, out int width, out int height);
            if (pixels == null) return;
            dot = 1f / Mathf.Max(width, height);
            int low = height, high = 0, solid = 0;
            for (int i = 0; i < pixels.Length; i++)
                if (pixels[i].a > 127) { solid++; low = Mathf.Min(low, i / width); high = Mathf.Max(high, i / width); }

            var random = new System.Random(354); // 보이는 것뿐이라 늘 같은 모양
            float Next(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                var color = pixels[y * width + x];
                if (color.a <= 127) continue;
                float up = (y - low) / (float)Mathf.Max(1, high - low); // 0 = 발끝, 1 = 머리 끝
                bool shaped = random.Next(Mathf.Max(1, solid)) < ShapeCount, letter = random.Next(2) == 0;
                pieces.Add(new Piece
                {
                    Home = new Vector2((x + 0.5f - width / 2f) * dot, (y + 0.5f - height / 2f) * dot),
                    Drift = new Vector2(Next(style.WindX.x, style.WindX.y), Next(style.WindY.x, style.WindY.y)),
                    Color = new Color32(color.r, color.g, color.b, 255),
                    Release = Mathf.Lerp(Harden, LastRelease, Mathf.Clamp01(up * 0.88f + Next(0f, 0.12f))),
                    Phase = Next(0f, Mathf.PI * 2f),
                    Lag = Next(0f, 0.25f),
                    Shape = !shaped ? null : letter ? Letters[random.Next(Letters.Length)] : style.Shapes[random.Next(style.Shapes.Length)],
                    Flip = letter && style.FlipLetters && random.Next(2) == 0
                });
            }
        }

        // 가져온 그림은 코드로 읽을 수 없게 되어 있어(메모리 절약) 렌더 텍스처에 한 번 그려서 읽음. 그래픽카드가 없는 테스트에선 null
        internal static Color32[] ReadPixels(Sprite sprite, out int width, out int height)
        {
            width = height = 0;
            if (sprite == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return null;
            var texture = sprite.texture;
            width = texture.width;
            height = texture.height;
            var target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var before = RenderTexture.active;
            Graphics.Blit(texture, target);
            RenderTexture.active = target;
            var copy = new Texture2D(width, height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(target);
            var pixels = copy.GetPixels32();
            Destroy(copy);
            return pixels;
        }

        public void SetTime(float seconds)
        {
            time = seconds;
            transform.localScale = Vector3.one * Mathf.Lerp(1f, Closer, Mathf.SmoothStep(0f, 1f, seconds / Harden));
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float size = rectTransform.rect.width, d = dot * size;
            float harden = Mathf.Clamp01(time / Harden);
            foreach (var piece in pieces)
            {
                float age = time - piece.Release;
                var home = piece.Home * size;
                if (age <= 0f)
                {
                    Quad(vh, home, d, d, Color.Lerp(piece.Color, style.Pale, harden * 0.55f)); // 아직 붙어 있음 — 굳는 중
                    continue;
                }

                // 바람: 처음엔 확, 점점 느리게 + 살랑살랑
                float blown = 1f - Mathf.Exp(-1.9f * age);
                var at = home + piece.Drift * (size * blown)
                         + new Vector2(Mathf.Sin(age * 5f + piece.Phase), Mathf.Cos(age * 4f + piece.Phase)) * (size * style.Sway * blown)
                         + Vector2.down * (size * style.Fall * age * age);
                // 가운데로 소용돌이치며 빨려 들어감
                float pull = Mathf.Clamp01((time - Gather - piece.Lag) / (Gem - Gather - 0.25f));
                if (pull >= 1f) continue;
                float eased = pull * pull;
                at = Rotate(at, eased * 2.6f) * (1f - eased);

                float fresh = Mathf.Clamp01(1f - age / 0.25f); // 막 떨어진 조각은 밝게
                if (piece.Shape == null)
                {
                    float s = d * Mathf.Lerp(1f, 0.6f, pull);
                    Quad(vh, at, s, s, Color.Lerp(Color.Lerp(piece.Color, style.Pale, 0.25f + 0.5f * fresh), Memory, pull));
                    continue;
                }

                // 글자·잎·물방울…: 점 여러 개짜리 그림이 팔랑팔랑 (가로 폭이 줄었다 늘었다)
                float grow = Mathf.Clamp01(age / 0.15f) * Mathf.Lerp(1f, 0.4f, pull) * size * ShapeDot;
                float flutter = Mathf.Lerp(0.3f, 1f, Mathf.Abs(Mathf.Cos(age * 4.5f + piece.Phase)));
                float side = piece.Flip ? -flutter : flutter;
                var rowsOf = piece.Shape.Rows;
                int rows = rowsOf.Length, columns = rowsOf[0].Length;
                for (int r = 0; r < rows; r++)
                for (int c = 0; c < columns; c++)
                {
                    char mark = rowsOf[r][c];
                    if (mark == '.') continue;
                    var offset = new Vector2((c - (columns - 1) / 2f) * grow * side, ((rows - 1) / 2f - r) * grow);
                    Quad(vh, at + offset, grow * flutter, grow, Color.Lerp(mark == '-' ? piece.Shape.Detail : piece.Shape.Main, Memory, pull));
                }
            }
        }

        private static Vector2 Rotate(Vector2 v, float radians)
        {
            float sin = Mathf.Sin(radians), cos = Mathf.Cos(radians);
            return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
        }

        private static void Quad(VertexHelper vh, Vector2 center, float width, float height, Color32 color)
        {
            int start = vh.currentVertCount;
            if (start > 64000) return; // 메시 한 장의 한도
            float x = width / 2f, y = height / 2f;
            vh.AddVert(new Vector3(center.x - x, center.y - y), color, Vector4.zero);
            vh.AddVert(new Vector3(center.x - x, center.y + y), color, Vector4.zero);
            vh.AddVert(new Vector3(center.x + x, center.y + y), color, Vector4.zero);
            vh.AddVert(new Vector3(center.x + x, center.y - y), color, Vector4.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
