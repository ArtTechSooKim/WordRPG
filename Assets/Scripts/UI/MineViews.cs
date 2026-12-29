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

    // 광차에 탄 모습 (#328 사용자: '카트를 탄 게 아니라 카트 밑에 있어서 이상함 — 하반신을 자르고 머리만 카트 위에, 아라가 있으면 카트 두 개를 이어 붙이면 됨').
    // 광차 한 대 = 정렬 묶음(SortingGroup) 하나: 뒤판(광차 그림 전체) → 탄 사람(아래를 자른 그림, 머리·어깨) → 앞판(앞 테두리부터 아래 — 몸을 가림).
    // 앞 광차 = 레일역 광차(랜턴), 뒤 광차 = 무너진 갱도 광차 (동료가 따라다닐 때만). 진짜 주인공·동료 그림은 타는 동안 숨기고 화면(FieldScreen.Mine)이 여기 그림을 바꿈.
    // 위아래로 달리면 화면에서 아래쪽 광차를 앞에 그림. 그림은 아래 가운데 기준(16px = 1칸) — 칸 가운데를 넘기면 칸 아래 변에 놓음
    public class RidingCart : MonoBehaviour
    {
        public const int RimFromBottom = 12;  // 광차 그림의 앞 테두리 = 아래에서 12px (Cave_Station_prop·Cave_Minecart_prop 같음)
        public const int SeatKeep = 11;       // 탄 사람 그림(16px)에서 남기는 위쪽 줄 — 머리·얼굴이 보이게 (#328 시안 셋 중)
        public const int SeatSink = 2;        // 남긴 그림 아래 2px은 앞판 뒤로 (테두리 위로 9px)
        public const float SeatRise = (RimFromBottom - SeatSink + SeatKeep) / 16f - 1f; // 칸 가운데 → 서 있는 그림이라면 머리가 같은 높이인 자리 (말풍선·동료 자리)
        public const int Order = 10, FrontOrder = 11; // 화면에서 위쪽 광차 · 아래쪽 광차 (그늘 9 위, 지네 12 아래)

        private static readonly Dictionary<(Sprite, int), Sprite> Tops = new Dictionary<(Sprite, int), Sprite>();
        private static readonly Dictionary<Sprite, Sprite> Fronts = new Dictionary<Sprite, Sprite>();

        private class Car
        {
            public Transform Root;
            public UnityEngine.Rendering.SortingGroup Group;
            public SpriteRenderer Back, Rider, Front;
        }

        private Car lead, tail;

        public bool HasTail => tail != null;
        public Vector3 LeadBottom => lead.Root.position;
        public Sprite HeroSprite => lead.Rider.sprite;
        public Sprite MateSprite => tail != null ? tail.Rider.sprite : null;

        // 사람 그림의 위쪽 keep줄만 (아래 가운데 기준) — 광차 테두리·구멍 가장자리 뒤로 몸이 들어간 모습
        public static Sprite Top(Sprite body, int keep = SeatKeep)
        {
            if (body == null) return null;
            var rect = body.rect;
            keep = Mathf.Clamp(keep, 1, (int)rect.height);
            if (Tops.TryGetValue((body, keep), out var cached) && cached != null) return cached;
            var top = Sprite.Create(body.texture, new Rect(rect.x, rect.yMax - keep, rect.width, keep), new Vector2(0.5f, 0f), body.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            top.name = body.name + "_top" + keep;
            Tops[(body, keep)] = top;
            return top;
        }

        // 광차 그림의 앞판 = 앞 테두리부터 아래 (아래 가운데 기준)
        public static Sprite FrontOf(Sprite cart)
        {
            if (cart == null) return null;
            if (Fronts.TryGetValue(cart, out var cached) && cached != null) return cached;
            var rect = cart.rect;
            int rows = Mathf.Min(RimFromBottom, (int)rect.height);
            var front = Sprite.Create(cart.texture, new Rect(rect.x, rect.y, rect.width, rows), new Vector2(0.5f, 0f), cart.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            front.name = cart.name + "_front";
            Fronts[cart] = front;
            return front;
        }

        public static RidingCart Create(Transform parent, Sprite leadCart, Sprite tailCart, bool withTail)
        {
            var go = new GameObject("RidingCart");
            go.transform.SetParent(parent, false);
            var ride = go.AddComponent<RidingCart>();
            ride.lead = ride.MakeCar("Lead", leadCart);
            if (withTail) ride.tail = ride.MakeCar("Tail", tailCart != null ? tailCart : leadCart);
            return ride;
        }

        private Car MakeCar(string name, Sprite cart)
        {
            var root = new GameObject(name, typeof(UnityEngine.Rendering.SortingGroup));
            root.transform.SetParent(transform, false);
            var car = new Car { Root = root.transform, Group = root.GetComponent<UnityEngine.Rendering.SortingGroup>() };
            car.Group.sortingOrder = Order;
            car.Back = Layer(root.transform, "Back", cart, 0);
            car.Rider = Layer(root.transform, "Rider", null, 1);
            car.Front = Layer(root.transform, "Front", FrontOf(cart), 2);
            return car;
        }

        private static SpriteRenderer Layer(Transform parent, string name, Sprite sprite, int order)
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);
            var view = go.GetComponent<SpriteRenderer>();
            view.sprite = sprite;
            view.sortingOrder = order;
            return view;
        }

        // 칸 가운데 자리 (앞 광차 · 뒤 광차)
        public void Place(Vector3 leadCenter, Vector3 tailCenter)
        {
            PlaceCar(lead, leadCenter);
            if (tail == null) return;
            PlaceCar(tail, tailCenter);
            bool tailInFront = tail.Root.position.y < lead.Root.position.y - 0.01f; // 위에서 내려다보는 화면: 아래쪽이 앞
            tail.Group.sortingOrder = tailInFront ? FrontOrder : Order;
            lead.Group.sortingOrder = tailInFront ? Order : FrontOrder;
        }

        // 낭떠러지로 떨어짐 (#352): 작아지고(멀어짐) 두 대가 같이 돌며 어두워짐
        public void Tumble(Vector3 leadCenter, Vector3 tailCenter, float scale, float angle, float dark)
        {
            StandUp();
            transform.localScale = Vector3.one * scale;
            Place(leadCenter, leadCenter + (tailCenter - leadCenter) * scale);
            transform.RotateAround(leadCenter, Vector3.forward, angle);
            Tint(Color.Lerp(Color.white, Color.black, dark));
        }

        public void StandUp()
        {
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;
            Tint(Color.white);
        }

        private void Tint(Color color)
        {
            foreach (var car in new[] { lead, tail })
                if (car != null) car.Back.color = car.Rider.color = car.Front.color = color;
        }

        private static void PlaceCar(Car car, Vector3 center)
        {
            var bottom = center + new Vector3(0f, -0.5f * car.Root.lossyScale.y, 0f);
            car.Root.position = bottom;
            car.Rider.transform.position = bottom + new Vector3(0f, (RimFromBottom - SeatSink) / 16f * car.Root.lossyScale.y, 0f);
        }

        public void SetHero(Sprite body) => lead.Rider.sprite = Top(body);

        public void SetMate(Sprite body)
        {
            if (tail != null) tail.Rider.sprite = Top(body);
        }

        // 탄 사람의 자리 (진짜 주인공·동료 그림을 숨겨 두는 곳 — 말풍선이 보이는 머리에 붙게)
        public static Vector3 SeatOf(Vector3 center) => center + new Vector3(0f, SeatRise, 0f);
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
        private const float RopePixel = 5f;    // 위에서 잡고 있는 밧줄 그림 1px = 화면 5px (줄 굵기 2px = 10px)
        private const float RopeLength = 1400f;
        private static Texture2D ropeTexture;

        private RectTransform shaft, platform;
        private Image cage;
        private readonly List<RawImage> ropes = new List<RawImage>();
        private Sprite[] wheelFrames;
        private readonly List<Torch> torches = new List<Torch>();
        private float offset, wheelTurned;
        private int wheelShown;

        public int TorchesLit { get; private set; } // 테스트용
        public int WheelFrames { get; private set; } // 테스트용 — 바퀴 그림을 넘긴 수 (#326)
        public float RopeMoved { get; private set; } // 테스트용 — 밧줄 무늬가 흘러간 거리 (화면 px, #334)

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

            // 밧줄 둘 + 승강기 (주인공은 승강기 그림 뒤 — 난간이 다리를 가림).
            // 밧줄 = 꼬인 줄 무늬 (#334 사용자: '위에서 잡고 있는 갈색 줄도 움직여야') — 굴 천장에 매인 줄을 타고 내려가니 무늬가 벽과 같은 빠르기로 위로 흘러감
            foreach (float x in new[] { -70f, 70f })
            {
                var rope = new GameObject("Rope", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                rope.transform.SetParent(root, false);
                rope.texture = RopeTexture();
                rope.raycastTarget = false;
                rope.rectTransform.anchorMin = rope.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                rope.rectTransform.sizeDelta = new Vector2(2f * RopePixel, RopeLength);
                rope.rectTransform.anchoredPosition = new Vector2(x, 820f);
                view.ropes.Add(rope);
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
            float period = RopeTexture().height * RopePixel; // 무늬 한 벌 (화면 px)
            float v = -Mathf.Repeat(offset, period) / period; // uv가 줄면 무늬가 위로
            foreach (var rope in ropes) rope.uvRect = new Rect(0f, v, 1f, RopeLength / period);
            RopeMoved = offset;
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
        // 꼬인 밧줄 무늬 2×6px (위아래로 이어짐 — 굵은 줄 두 가닥이 비스듬히 감김). 색은 승강기 안 밧줄(ROPE)보다 한 톤 어둡게 — 어두운 굴 (은은하게)
        private static Texture2D RopeTexture()
        {
            if (ropeTexture != null) return ropeTexture;
            var hi = new Color32(160, 128, 84, 255);
            var mid = new Color32(126, 96, 60, 255);
            var lo = new Color32(88, 64, 40, 255);
            // 아래 줄부터: [왼, 오른]
            var rows = new[] { new[] { lo, mid }, new[] { mid, hi }, new[] { hi, hi }, new[] { hi, mid }, new[] { mid, lo }, new[] { lo, lo } };
            var pixels = new Color32[2 * rows.Length];
            for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < 2; x++)
                pixels[y * 2 + x] = rows[y][x];
            ropeTexture = new Texture2D(2, rows.Length, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapModeU = TextureWrapMode.Clamp, wrapModeV = TextureWrapMode.Repeat, name = "LiftRope" };
            ropeTexture.SetPixels32(pixels);
            ropeTexture.Apply();
            return ropeTexture;
        }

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
