using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using WordRPG.Monsters;

namespace WordRPG.UI
{
    // 보스가 도트 조각으로 부서져 흩날리다 보라 보석(보스의 기억)으로 모이는 연출 (#354 사용자: 디스인티그레이션 — 까먹대왕만 시험).
    // 하얗게 굳음 → 발끝부터 부서져 바람에 날림(얼굴이 마지막, 일부는 책장·글자) → 가운데로 빨려 들어감 → 보석.
    // 조각 = 그림의 점 하나하나. 전부 네모로 그린 메시 한 장이라 그림을 더 읽지 않음. 시간은 부르는 쪽이 SetTime으로 넘김 (초, 보통 빠르기 기준)
    public class BossCrumble : MaskableGraphic
    {
        public const float Harden = 0.3f, LastRelease = 1.1f, Gather = 1.35f, Gem = 1.95f, End = 2.35f;
        private const float Closer = 1.75f;   // 굳는 동안 이만큼 커짐 — 조각이 가루처럼 작아 보이지 않게
        private const float ShapeSize = 1.35f; // 책장·글자의 점은 몸의 점보다 크게 (읽히도록)
        public const float RematchSpeed = 2f; // 다시 싸우기에선 짧게 — 자주 보니까

        private static readonly Color Pale = new Color(0.93f, 0.9f, 1f);
        private static readonly Color Memory = new Color(0.72f, 0.36f, 1f); // 보석 색
        private static readonly Color Paper = new Color(0.95f, 0.88f, 0.7f), PaperLine = new Color(0.5f, 0.37f, 0.24f);
        private static readonly Color Letter = new Color(1f, 0.93f, 0.72f);

        // 까먹대왕이 흘리는 것: 낡은 책장(#) 한 가지 + 글자들. '-'는 책장의 글줄
        private static readonly string[] Page = { "#####", "#---#", "#####", "#---#", "#--##", "#####" };
        private static readonly string[][] Letters =
        {
            new[] { "#####", "....#", "....#", "....#", "....#" }, // ㄱ
            new[] { ".#...", ".#...", ".###.", ".#...", ".#..." }, // ㅏ
            new[] { "#...#", "#...#", "#####", "#...#", "#####" }, // ㅂ
            new[] { ".###.", "#...#", "#...#", "#...#", ".###." }, // ㅇ
            new[] { ".###.", "#...#", "...#.", ".....", "..#.." }, // ?
        };

        private struct Piece
        {
            public Vector2 Home, Drift; // 그림 크기를 1로 본 자리·날아가는 거리
            public Color Color;
            public float Release, Phase, Lag;
            public string[] Shape;      // null = 점 하나
        }

        private readonly List<Piece> pieces = new List<Piece>();
        private float time;
        private float dot; // 점 하나의 크기 (그림 크기 1 기준)

        public int PieceCount => pieces.Count; // 테스트용

        // 부서지는 보스인지 — 지금은 까먹대왕만 (마음에 들면 보스마다 흩날리는 것을 달리해 넓힘)
        public static bool Supports(BossGimmick gimmick) => gimmick == BossGimmick.Forget;

        public static BossCrumble Create(Transform parent, Image source)
        {
            var go = new GameObject("BossCrumble", typeof(RectTransform), typeof(CanvasRenderer)); // CanvasRenderer를 먼저 (UiRing과 같음)
            go.transform.SetParent(parent, false);
            var crumble = go.AddComponent<BossCrumble>();
            crumble.raycastTarget = false;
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
            int low = height, high = 0;
            for (int i = 0; i < pixels.Length; i++)
                if (pixels[i].a > 127) { low = Mathf.Min(low, i / width); high = Mathf.Max(high, i / width); }

            var random = new System.Random(354); // 보이는 것뿐이라 늘 같은 모양
            float Next(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                var color = pixels[y * width + x];
                if (color.a <= 127) continue;
                float up = (y - low) / (float)Mathf.Max(1, high - low); // 0 = 발끝, 1 = 머리 끝
                int roll = random.Next(100);
                pieces.Add(new Piece
                {
                    Home = new Vector2((x + 0.5f - width / 2f) * dot, (y + 0.5f - height / 2f) * dot),
                    Drift = new Vector2(Next(-0.45f, 0.95f), Next(-0.05f, 0.7f)),
                    Color = new Color32(color.r, color.g, color.b, 255),
                    Release = Mathf.Lerp(Harden, LastRelease, Mathf.Clamp01(up * 0.88f + Next(0f, 0.12f))),
                    Phase = Next(0f, Mathf.PI * 2f),
                    Lag = Next(0f, 0.25f),
                    Shape = roll < 3 ? Page : roll < 6 ? Letters[random.Next(Letters.Length)] : null
                });
            }
        }

        // 가져온 그림은 코드로 읽을 수 없게 되어 있어(메모리 절약) 렌더 텍스처에 한 번 그려서 읽음. 그래픽카드가 없는 테스트에선 null
        private static Color32[] ReadPixels(Sprite sprite, out int width, out int height)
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
                    Quad(vh, home, d, d, Color.Lerp(piece.Color, Pale, harden * 0.55f)); // 아직 붙어 있음 — 하얗게 굳는 중
                    continue;
                }

                // 바람: 처음엔 확, 점점 느리게 + 살랑살랑
                float blown = 1f - Mathf.Exp(-1.9f * age);
                var at = home + piece.Drift * (size * blown)
                         + new Vector2(Mathf.Sin(age * 5f + piece.Phase), Mathf.Cos(age * 4f + piece.Phase)) * (size * 0.05f * blown);
                // 가운데로 소용돌이치며 빨려 들어감
                float pull = Mathf.Clamp01((time - Gather - piece.Lag) / (Gem - Gather - 0.25f));
                if (pull >= 1f) continue;
                float eased = pull * pull;
                at = Rotate(at, eased * 2.6f) * (1f - eased);

                float fresh = Mathf.Clamp01(1f - age / 0.25f); // 막 떨어진 조각은 밝게
                if (piece.Shape == null)
                {
                    float s = d * Mathf.Lerp(1f, 0.6f, pull);
                    Quad(vh, at, s, s, Color.Lerp(Color.Lerp(piece.Color, Pale, 0.25f + 0.5f * fresh), Memory, pull));
                    continue;
                }

                // 책장·글자: 점 여러 개짜리 그림이 팔랑팔랑 (가로 폭이 줄었다 늘었다)
                float grow = Mathf.Clamp01(age / 0.15f) * Mathf.Lerp(1f, 0.4f, pull) * d * ShapeSize;
                float flutter = Mathf.Lerp(0.3f, 1f, Mathf.Abs(Mathf.Cos(age * 4.5f + piece.Phase)));
                bool page = piece.Shape == Page;
                int rows = piece.Shape.Length, columns = piece.Shape[0].Length;
                for (int r = 0; r < rows; r++)
                for (int c = 0; c < columns; c++)
                {
                    char mark = piece.Shape[r][c];
                    if (mark == '.') continue;
                    var offset = new Vector2((c - (columns - 1) / 2f) * grow * flutter, ((rows - 1) / 2f - r) * grow);
                    Quad(vh, at + offset, grow * flutter, grow, Color.Lerp(mark == '-' ? PaperLine : page ? Paper : Letter, Memory, pull));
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
