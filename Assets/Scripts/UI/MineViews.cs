using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace WordRPG.UI
{
    // 벽 횃불 't' (#324 광산): 꺼짐 / 켜짐 그림 — 켜지면 불꽃이 너울거림. 그림 = Field/torch_off·torch_lit (가로로 이은 정사각 칸, Tools/make_mine_art.py).
    // 언제 켜지는지는 규칙 Torches.IsLit (탐험 기록), 빛은 CaveLight
    public class FieldTorch : MonoBehaviour
    {
        private const float FramesPerSecond = 7f;
        private static readonly Dictionary<string, Sprite[]> Cache = new Dictionary<string, Sprite[]>();

        private SpriteRenderer body;
        private Sprite[] frames;
        private float phase;

        public bool Lit { get; private set; }

        // 가로로 이은 정사각 칸 시트 → 칸들 (16px = 1칸, 가운데 기준). 없으면 null
        public static Sprite[] Frames(bool lit)
        {
            string key = lit ? "torch_lit" : "torch_off";
            if (Cache.TryGetValue(key, out var cached)) return cached;
            var texture = Resources.Load<Texture2D>("Art/NinjaAdventure/Field/" + key);
            Sprite[] result = null;
            if (texture != null && texture.height > 0)
            {
                int size = texture.height, count = Mathf.Max(1, texture.width / size);
                result = new Sprite[count];
                for (int i = 0; i < count; i++)
                    result[i] = Sprite.Create(texture, new Rect(i * size, 0, size, size), new Vector2(0.5f, 0.5f), 16, 0, SpriteMeshType.FullRect);
            }
            Cache[key] = result;
            return result;
        }

        public static FieldTorch Create(Transform parent, Vector3 position, bool lit, int sortingOrder)
        {
            var go = new GameObject("Torch", typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var torch = go.AddComponent<FieldTorch>();
            torch.body = go.GetComponent<SpriteRenderer>();
            torch.body.sortingOrder = sortingOrder;
            torch.phase = Random.value * 3f; // 횃불마다 너울거리는 때가 다르게 (그림만 — 규칙과 무관)
            torch.SetLit(lit);
            return torch;
        }

        public void SetLit(bool lit)
        {
            Lit = lit;
            frames = Frames(lit) ?? Frames(false);
            body.sprite = frames != null && frames.Length > 0 ? frames[0] : null;
        }

        private void Update()
        {
            if (!Lit || frames == null || frames.Length < 2) return;
            phase += Time.unscaledDeltaTime * FramesPerSecond;
            body.sprite = frames[(int)phase % frames.Length];
        }
    }

    // 돌아가는 도르래 승강기 (#326 사용자: '도르래의 원 모양이 실제로 돌아가고 줄도 왼쪽은 내려가고 오른쪽은 올라가면'):
    // Field/lift_turn = 32×40 여섯 장 (Tools/make_mine_art.py lift_turn_sheet). 앞으로 넘기면 바퀴가 시계 반대로 돌고 왼쪽 줄은 내려가고 오른쪽 줄은 올라감 = 내려감,
    // 거꾸로 넘기면 올라감. 0번 장 = 필드 칸 그림(Tiles/Cave_Lift_prop)과 같음 — 멈추면 그대로 이어짐
    public static class LiftArt
    {
        public const int FrameWidth = 32, FrameHeight = 40;
        public const float FramesPerSecond = 10f; // 다 돌 때 빠르기 (장/초)
        private static Sprite[] frames;

        // 필드 큰 그림과 같은 기준 (아래 가운데, 16px = 1칸). 그림이 없으면 null
        public static Sprite[] Frames()
        {
            if (frames != null) return frames.Length > 0 ? frames : null;
            var texture = Resources.Load<Texture2D>("Art/NinjaAdventure/Field/lift_turn");
            if (texture == null || texture.width < FrameWidth)
            {
                frames = new Sprite[0];
                return null;
            }
            int count = texture.width / FrameWidth;
            frames = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                frames[i] = Sprite.Create(texture, new Rect(i * FrameWidth, 0, FrameWidth, FrameHeight), new Vector2(0.5f, 0f), 16, 0, SpriteMeshType.FullRect);
                frames[i].name = "lift_turn_" + i;
            }
            return frames;
        }

        // 돌아간 양(장 수 — 소수) → 보일 장. down = false면 거꾸로 (바퀴가 시계 방향 · 왼쪽 줄이 올라감)
        public static int Index(float turned, int count, bool down)
        {
            if (count <= 0) return 0;
            int step = ((int)Mathf.Floor(turned) % count + count) % count;
            return down ? step : (count - step) % count;
        }
    }

    // 도르래 승강기로 내려가는 연출 (#324 사용자): 화면 가득 흙·돌 벽이 위로 흘러가고, 승강기 위 주인공 양옆으로 횃불이 한 쌍씩 '화르륵' 켜짐 (약 4초).
    // FieldScreen.RideLift가 어둡게 → 이 화면 → 어둡게로 감쌈. 그림 = Field/lift_shaft(흙벽 32px 무늬) · lift_platform(승강기) · torch_off/lit
    // 승강기 위 도르래 바퀴가 내려가는 빠르기에 맞춰 돌고 밧줄이 움직임 (#326 — LiftArt, 천천히 출발 → 빨라짐 → 천천히 멈춤)
    public class LiftCutsceneView : MonoBehaviour
    {
        private const float Seconds = 4f;
        private const float Speed = 620f;      // 벽이 흘러가는 빠르기 (화면 px/초, 1080×1920 기준)
        private const float TileSize = 192f;   // 흙벽 무늬 한 장 (32px × 6)
        private const float TorchGap = 640f;   // 횃불 쌍 사이 (세로)
        private const float TorchX = 380f;     // 가운데에서 횃불까지 (가로)
        private const int TorchPairs = 4;
        private const float IgniteY = -260f;   // 횃불이 이 높이(가운데 기준)를 지나며 켜짐 — 주인공 발치쯤
        private static Sprite glowSprite;

        private const float WheelSpin = 1.4f;  // 다 내려갈 때 바퀴 빠르기 = LiftArt.FramesPerSecond × 이 값 (필드보다 조금 빠르게)

        private RectTransform shaft, platform;
        private Image cage;
        private Sprite[] wheelFrames;
        private readonly List<Torch> torches = new List<Torch>();
        private float offset, wheelTurned;
        private int wheelShown;

        public int TorchesLit { get; private set; } // 테스트용
        public int WheelFrames { get; private set; } // 테스트용 — 바퀴 그림을 넘긴 수 (#326)

        private class Torch
        {
            public RectTransform Rect;
            public Image Image, Glow;
            public float BaseY;
            public bool Lit, Left;
            public float Phase;
        }

        public static LiftCutsceneView Create(Transform parent, Sprite hero)
        {
            var go = new GameObject("LiftCutscene", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 39; // 길 열림 연출의 어둠(40) 바로 아래 — 그 어둠으로 들어가고 나옴
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var view = go.AddComponent<LiftCutsceneView>();
            var root = UiKit.Stretch("Root", go.transform);
            UiKit.Panel("Back", root, new Color(0.04f, 0.03f, 0.03f, 1f)); // 터치도 막음

            // 흙·돌 벽: 무늬를 바둑판으로 깔고 통째로 위로 밀며 한 장 크기마다 되감음
            view.shaft = new GameObject("Shaft", typeof(RectTransform)).GetComponent<RectTransform>();
            view.shaft.SetParent(root, false);
            view.shaft.anchorMin = view.shaft.anchorMax = new Vector2(0.5f, 0.5f);
            view.shaft.sizeDelta = Vector2.zero;
            var wall = LoadSprite("Art/NinjaAdventure/Field/lift_shaft", new Vector2(0.5f, 0.5f));
            int columns = Mathf.CeilToInt(2400f / TileSize) + 1, rows = Mathf.CeilToInt(2400f / TileSize) + 2; // 화면이 더 길어도 (최대 2400px) 빈틈 없게
            for (int c = 0; c < columns; c++)
            for (int r = 0; r < rows; r++)
            {
                var tile = Picture("Wall", view.shaft, wall, new Vector2(TileSize, TileSize));
                tile.rectTransform.anchoredPosition = new Vector2((c - columns / 2) * TileSize, (r - rows / 2) * TileSize);
                tile.color = new Color(0.42f, 0.38f, 0.36f, 1f); // 어두운 굴 — 횃불 빛이 더 밝게 보이게
            }

            // 횃불 쌍: 아래에서 올라오며 주인공 발치를 지날 때 켜짐
            var off = FieldTorch.Frames(false);
            for (int i = 0; i < TorchPairs; i++)
            for (int side = 0; side < 2; side++)
            {
                var torch = new Torch { BaseY = -1250f - i * TorchGap, Left = side == 0, Phase = i * 0.7f + side * 0.3f };
                torch.Glow = Picture("Glow", root, GlowSprite(), new Vector2(420f, 420f));
                torch.Glow.color = new Color(1f, 0.6f, 0.25f, 0.5f);
                torch.Glow.gameObject.SetActive(false);
                torch.Image = Picture("Torch", root, off != null ? off[0] : null, new Vector2(112f, 112f));
                torch.Rect = torch.Image.rectTransform;
                view.torches.Add(torch);
            }

            // 밧줄 둘 + 승강기 (주인공은 승강기 그림 뒤 — 난간이 다리를 가림)
            foreach (float x in new[] { -70f, 70f })
            {
                var rope = UiKit.Panel("Rope", root, new Color(0.45f, 0.33f, 0.2f, 1f));
                rope.raycastTarget = false;
                rope.rectTransform.anchorMin = rope.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                rope.rectTransform.sizeDelta = new Vector2(10f, 1400f);
                rope.rectTransform.anchoredPosition = new Vector2(x, 820f);
            }
            view.platform = new GameObject("Platform", typeof(RectTransform)).GetComponent<RectTransform>();
            view.platform.SetParent(root, false);
            view.platform.anchorMin = view.platform.anchorMax = new Vector2(0.5f, 0.5f);
            view.platform.sizeDelta = Vector2.zero;
            if (hero != null)
            {
                var heroImage = Picture("Hero", view.platform, hero, hero.rect.size * 7f);
                heroImage.rectTransform.anchoredPosition = new Vector2(0f, -10f);
            }
            view.wheelFrames = LiftArt.Frames();
            var still = view.wheelFrames != null ? view.wheelFrames[0] : LoadSprite("Art/NinjaAdventure/Field/lift_platform", new Vector2(0.5f, 0.5f));
            view.cage = Picture("Lift", view.platform, still, new Vector2(32f, 40f) * 8f);
            view.cage.rectTransform.anchoredPosition = new Vector2(0f, 20f);
            return view;
        }

        public IEnumerator Play(float animationScale)
        {
            float scale = Mathf.Max(0.01f, animationScale);
            float duration = Seconds * scale;
            Sound.Play(Sfx.LiftCreak);
            bool creaked = false;
            for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
            {
                float k = t / duration;
                // 천천히 출발 → 내려감 → 천천히 멈춤
                float ease = Mathf.Clamp01(Mathf.Min(k * 5f, (1f - k) * 4f + 0.25f));
                offset += Speed * ease * Time.unscaledDeltaTime / scale;
                wheelTurned += LiftArt.FramesPerSecond * WheelSpin * ease * Time.unscaledDeltaTime / scale;
                Step(t / scale);
                if (!creaked && k > 0.55f)
                {
                    creaked = true;
                    Sound.Play(Sfx.LiftCreak);
                }
                yield return null;
            }
        }

        private void Step(float time)
        {
            shaft.anchoredPosition = new Vector2(0f, Mathf.Repeat(offset, TileSize));
            platform.anchoredPosition = new Vector2(0f, Mathf.Sin(time * 9f) * 4f); // 밧줄에 매달려 살짝 흔들림
            if (wheelFrames != null)
            {
                int index = LiftArt.Index(wheelTurned, wheelFrames.Length, true);
                if (index != wheelShown)
                {
                    wheelShown = index;
                    cage.sprite = wheelFrames[index];
                    WheelFrames++;
                }
            }
            var lit = FieldTorch.Frames(true);
            var off = FieldTorch.Frames(false);
            foreach (var torch in torches)
            {
                float y = torch.BaseY + offset;
                if (y > 1200f) // 화면 위로 지나감 → 맨 아래로 되감고 다시 꺼진 채로
                {
                    torch.BaseY -= TorchPairs * TorchGap;
                    y = torch.BaseY + offset;
                    torch.Lit = false;
                    torch.Glow.gameObject.SetActive(false);
                    if (off != null) torch.Image.sprite = off[0];
                }
                var position = new Vector2(torch.Left ? -TorchX : TorchX, y);
                torch.Rect.anchoredPosition = position;
                torch.Glow.rectTransform.anchoredPosition = position;
                if (!torch.Lit && y > IgniteY)
                {
                    torch.Lit = true;
                    TorchesLit++;
                    torch.Glow.gameObject.SetActive(true);
                    if (torch.Left) Sound.Play(Sfx.TorchIgnite); // 한 쌍에 한 번
                }
                if (torch.Lit && lit != null && lit.Length > 0)
                {
                    torch.Phase += Time.unscaledDeltaTime * 7f;
                    torch.Image.sprite = lit[(int)torch.Phase % lit.Length];
                    float flicker = 0.42f + Mathf.PerlinNoise(torch.Phase * 0.6f, torch.Left ? 0f : 5f) * 0.16f;
                    torch.Glow.color = new Color(1f, 0.6f, 0.25f, flicker);
                }
            }
        }

        private static Image Picture(string name, Transform parent, Sprite sprite, Vector2 size)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.raycastTarget = false;
            image.sprite = sprite;
            image.enabled = sprite != null;
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            return image;
        }

        private static Sprite LoadSprite(string path, Vector2 pivot)
        {
            var texture = Resources.Load<Texture2D>(path);
            return texture != null ? Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), pivot, 16, 0, SpriteMeshType.FullRect) : null;
        }

        // 횃불 둘레의 따뜻한 빛 (가운데가 밝고 가장자리로 사라지는 원) — 코드로 한 번만
        private static Sprite GlowSprite()
        {
            if (glowSprite != null) return glowSprite;
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f, size / 2f)) / (size / 2f);
                float a = Mathf.Clamp01(1f - d);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
            texture.Apply();
            glowSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            return glowSprite;
        }
    }
}
