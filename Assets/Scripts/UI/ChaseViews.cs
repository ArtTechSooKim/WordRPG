using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WordRPG.Game;

namespace WordRPG.UI
{
    // 쫓아오는 갉아먹지네 (#327 사용자: "그냥 이미지가 따라오는 게 아니라 지렁이가 땅을 파듯이 길 모양 따라서 길게, 다리가 움직이게"):
    // 머리가 지나간 자취를 마디 14개 + 꼬리가 그대로 따라감 · 다리는 간 거리만큼 넘김(마디마다 엇갈려 물결) · 땅속에 들어간 자리의 마디는 안 보임 →
    // 머리가 땅에 파고들면 몸이 한 마디씩 사라지고, 튀어나오면 한 마디씩 나옴.
    // #341 사용자 '너무 만만해보이네 … 진짜 공포스럽게': 타일과 같은 점 크기로 크게 새로 그림(몸 두께 1.8칸, 다리 끝까지 5칸) ·
    // 빨간 눈은 어둠 위에 늘 보임 · 빛에서 멀면 검은 윤곽만(Light) · 문제를 푸는 동안 몸을 일으킴(Loom) · 물러날 땐 온 길로(RetreatTo).
    // 그림 = Field/centipede_body.png · 땅(둔덕·구멍) = centipede_parts.png (Tools/make_centipede_art.py). 어떻게 움직이는지 = Game/ChaseProwl
    public class ChaseCentipede : MonoBehaviour
    {
        public const int Segments = 14;
        public const float Scale = 1f;                // 그림의 점 = 타일의 점 (16px = 1칸)
        public const float Spacing = 15f / 16f;       // 마디 사이 (칸) — 등딱지가 1칸 남짓이라 조금 겹침
        public const int PartMound = 0, PartHole = 2, PartBulge = 3, PartShadow = 5; // 땅 그림 (24px)
        private const int HeadOpen = 0, HeadShut = 2, Legs = 5, Tail = 10, Eyes = 12, EyeGlow = 13, Scratch = 14; // 몸 그림 (96px). 4·9 = 자는 머리·접은 다리 (#346부터 안 씀 — 자는 모습을 안 보여 줌)
        private const int LegFrameCount = 4;
        private const float LegStep = 0.3f;           // 다리 그림 한 장 = 이만큼 감 (칸)
        private const float SampleGap = 0.08f;        // 자취를 적는 간격
        public const float HeadBack = 1.3f;           // 머리 그림은 물어뜯는 자리(Head)보다 이만큼 뒤 — 길게 뻗은 턱이 광차를 덮지 않게 (칸)
        private const float SpareTrail = 6f;          // 물러날 때 꼬리가 짧아지지 않게 더 남겨 두는 자취 (칸)
        private const float TurnStep = 15f;           // 그림을 돌리는 단위 (도)
        private static readonly Color InTheDark = new Color(0.17f, 0.12f, 0.22f); // 빛이 안 닿는 마디 — 윤곽만

        private static Sprite[] parts, bodyParts;

        private SpriteRenderer head, tail, mound, eyes, glow;
        private readonly List<SpriteRenderer> body = new List<SpriteRenderer>();
        private readonly List<Vector3> trail = new List<Vector3>();  // [0] = 지금 머리, 뒤로 갈수록 오래된 자리
        private readonly List<bool> buried = new List<bool>();       // 그 자리를 지날 때 땅속이었는지
        private float travelled, chomp, clock;
        private int legFrame = -1, laidOut = -1;
        private Vector3 facing = Vector3.right;

        public bool Underground { get; set; }
        public bool ShowsMound { get; set; } = true;   // 땅속일 때 흙 불룩 — 벽 속을 지날 땐 끔 (#339 보스 낌새: 벽에서 나와 벽으로)
        public float EyesOpen { get; set; } = 1f;      // 0~1: 캄캄한 데서 눈이 스르르 뜨고 깜빡임 (#346 등장)
        public System.Func<Vector3, float> Light { get; set; } // 그 자리의 밝기 0~1 (없으면 늘 밝음) — 어두우면 윤곽과 눈만 (#341)
        public float Loom { get; set; }                // 0~1: 몸을 일으켜 다가듦 (머리와 앞 마디가 커짐 — 문제를 푸는 동안, #341)
        public float Rage { get; set; }                // 0~1: 가까울수록 턱을 빨리 딱딱거림 (#341)
        public Vector3 Head => trail.Count > 0 ? trail[0] : transform.position; // 턱 끝 = 물어뜯는 자리
        public Vector3 Facing => facing;
        public Transform HeadTransform => head != null ? head.transform : transform; // 말풍선 꼬리가 붙는 곳
        public int LegFrames { get; private set; }     // 다리 그림을 넘긴 수 (테스트용)
        public int VisibleSegments { get; private set; } // 땅 위로 보이는 마디 수 (테스트용)
        public bool EyesLit => eyes != null && eyes.gameObject.activeSelf; // 테스트용

        private static Sprite[] Slice(string name, int size)
        {
            var texture = Resources.Load<Texture2D>("Art/NinjaAdventure/Field/" + name);
            if (texture == null) return null;
            var sprites = new Sprite[texture.width / size];
            for (int i = 0; i < sprites.Length; i++)
                sprites[i] = Sprite.Create(texture, new Rect(i * size, 0, size, size), new Vector2(0.5f, 0.5f), 16, 0, SpriteMeshType.FullRect);
            return sprites;
        }

        // 땅 그림 (흙 둔덕·구멍·불룩한 땅·돌 그림자)
        public static Sprite Part(int index)
        {
            if (parts == null) parts = Slice("centipede_parts", 24);
            return parts != null && index < parts.Length ? parts[index] : null;
        }

        private static Sprite BodyPart(int index)
        {
            if (bodyParts == null) bodyParts = Slice("centipede_body", 96);
            return bodyParts != null && index < bodyParts.Length ? bodyParts[index] : null;
        }

        public static Sprite ScratchMark => BodyPart(Scratch); // 벽에 남는 발톱 자국

        // 머리 = head, 몸은 back 쪽으로 곧게 뻗은 채. 보스 방에서 자는 모습(#328 둘둘 만 채)은 #346부터 없음 — 나오기 전까지 안 보임
        public static ChaseCentipede Create(Transform parent, Vector3 head, Vector3 back, int sortingOrder)
        {
            var go = new GameObject("ChaseCentipede");
            go.transform.SetParent(parent, false);
            var centipede = go.AddComponent<ChaseCentipede>();
            centipede.Build(sortingOrder);
            centipede.Line(head, back);
            centipede.Layout();
            return centipede;
        }

        private SpriteRenderer Piece(string name, int order)
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * Scale;
            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sortingOrder = order;
            return renderer;
        }

        // 그리는 순서 (캄캄한 등장 장면에선 막(14) 아래, 쫓아올 땐 동굴 어둠 위). 눈은 늘 동굴 어둠(14) 위 —
        // 빛 밖에선 빨간 눈만 다가옴 (몬스터와 같은 규칙, 사용자 #112)
        public void SetOrder(int order)
        {
            foreach (var piece in body) piece.sortingOrder = order;
            head.sortingOrder = tail.sortingOrder = order;
            mound.sortingOrder = order - 1;
            eyes.sortingOrder = glow.sortingOrder = Mathf.Max(15, order + 1);
        }

        private void Build(int order)
        {
            head = Piece("Head", order);
            for (int i = 0; i < Segments; i++) body.Add(Piece("Segment" + i, order));
            tail = Piece("Tail", order);
            mound = Piece("Mound", order - 1);
            mound.transform.localScale = Vector3.one * 1.9f; // 24px 그림 — 몸만큼 크게
            mound.sprite = Part(PartMound);
            mound.gameObject.SetActive(false);
            glow = Piece("EyeGlow", order);
            glow.sprite = BodyPart(EyeGlow);
            eyes = Piece("Eyes", order);
            eyes.sprite = BodyPart(Eyes);
            SetOrder(order);
        }

        // 몸을 곧게: 머리에서 back 방향으로 (땅속이면 안 보임 — 벽을 뚫고 나올 때)
        public void Line(Vector3 headAt, Vector3 back, bool underground = false)
        {
            trail.Clear();
            buried.Clear();
            var dir = back.sqrMagnitude > 1e-6f ? back.normalized : Vector3.left;
            float length = (Segments + 3) * Spacing + SpareTrail;
            for (float d = 0f; d <= length; d += SampleGap)
            {
                trail.Add(headAt + dir * d);
                buried.Add(underground && d > 0.01f);
            }
            facing = -dir;
            Underground = false;
        }

        // 머리를 옮김 — 자취가 늘어나고 몸이 따라옴
        public void MoveTo(Vector3 headAt)
        {
            if (trail.Count == 0)
            {
                trail.Add(headAt);
                buried.Add(Underground);
            }
            var delta = headAt - trail[0];
            float step = delta.magnitude;
            if (step > 1e-4f)
            {
                travelled += step;
                if (step > 0.02f) facing = delta / step;
                int pieces = Mathf.Max(1, Mathf.CeilToInt(step / SampleGap));
                var from = trail[0];
                for (int i = 1; i <= pieces; i++)
                {
                    trail.Insert(0, Vector3.Lerp(from, headAt, (float)i / pieces));
                    buried.Insert(0, Underground);
                }
                Trim();
            }
            Layout();
        }

        // 뒷걸음 (#341): 온 자취를 되짚어 target에 가장 가까운 곳까지 물러남 — 머리는 앞을 본 채 (천장이 무너져 움찔할 때·달려들었다 처질 때)
        public void RetreatTo(Vector3 target)
        {
            while (trail.Count > 3 && (trail[1] - target).sqrMagnitude <= (trail[0] - target).sqrMagnitude)
            {
                travelled -= (trail[0] - trail[1]).magnitude;
                trail.RemoveAt(0);
                buried.RemoveAt(0);
            }
            var forward = trail[0] - trail[Mathf.Min(trail.Count - 1, 4)];
            if (forward.sqrMagnitude > 1e-6f) facing = forward.normalized;
            Layout();
        }

        private void Trim()
        {
            float need = (Segments + 3) * Spacing + SpareTrail, d = 0f;
            for (int i = 1; i < trail.Count; i++)
            {
                d += (trail[i] - trail[i - 1]).magnitude;
                if (d > need)
                {
                    int keep = i + 1;
                    trail.RemoveRange(keep, trail.Count - keep);
                    buried.RemoveRange(keep, buried.Count - keep);
                    return;
                }
            }
        }

        // 자취 위 머리에서 거리 d인 자리 · 그곳이 땅속인지 · 머리 쪽 방향
        private (Vector3 at, bool under, Vector3 dir) Along(float d)
        {
            float walked = 0f;
            for (int i = 1; i < trail.Count; i++)
            {
                var a = trail[i - 1];
                var b = trail[i];
                float length = (b - a).magnitude;
                if (walked + length >= d && length > 1e-5f)
                {
                    float k = (d - walked) / length;
                    return (Vector3.Lerp(a, b, k), k < 0.5f ? buried[i - 1] : buried[i], (a - b) / length);
                }
                walked += length;
            }
            var last = trail.Count > 0 ? trail[trail.Count - 1] : transform.position;
            var dir = trail.Count > 1 ? (trail[trail.Count - 2] - last).normalized : facing;
            return (last - dir * (d - walked), trail.Count > 0 && buried[buried.Count - 1], dir);
        }

        // 마디 방향 = 앞뒤 반 칸을 이은 방향 (자취가 꺾인 곳에서 홱 돌지 않게)
        private Vector3 DirectionAt(float d)
        {
            var delta = Along(Mathf.Max(0f, d - 0.45f)).at - Along(d + 0.45f).at;
            return delta.sqrMagnitude > 1e-6f ? delta.normalized : Along(d).dir;
        }

        private static Quaternion Turn(Vector3 dir)
        {
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            return Quaternion.Euler(0f, 0f, Mathf.Round(angle / TurnStep) * TurnStep);
        }

        private Color Shade(Vector3 at) => Light == null ? Color.white : Color.Lerp(InTheDark, Color.white, Mathf.Clamp01(Light(at)));

        // 가만히 있어도 (대사·문제 동안) 더듬이와 턱은 움직임
        private void LateUpdate()
        {
            if (laidOut != Time.frameCount) Layout();
        }

        private void Layout()
        {
            if (head == null) return;
            laidOut = Time.frameCount;
            float dt = Time.unscaledDeltaTime;
            clock += dt;
            chomp += dt * Mathf.Lerp(1f, 2.6f, Mathf.Clamp01(Rage));
            // 머리: 턱을 벌렸다 다물고, 더듬이가 까딱
            var (headAt, headUnder, _) = Along(HeadBack);
            var headTurn = Turn(DirectionAt(HeadBack));
            float loom = Mathf.Clamp01(Loom);
            bool jawOpen = loom > 0.5f ? chomp % 0.5f < 0.4f : chomp % 0.45f < 0.24f; // 몸을 일으키면 활짝 벌린 채
            head.transform.position = headAt;
            head.transform.rotation = headTurn;
            head.transform.localScale = Vector3.one * Scale * (1f + 0.35f * loom);
            head.sprite = BodyPart((jawOpen ? HeadOpen : HeadShut) + (clock % 0.4f < 0.2f ? 0 : 1));
            head.color = Shade(headAt);
            head.gameObject.SetActive(!headUnder);
            float open = Mathf.Clamp01(EyesOpen);
            bool lit = !headUnder && open > 0.01f;
            eyes.gameObject.SetActive(lit);
            glow.gameObject.SetActive(lit);
            if (lit)
            {
                eyes.transform.SetPositionAndRotation(headAt + new Vector3(0f, 0f, -0.002f), headTurn);
                glow.transform.SetPositionAndRotation(headAt + new Vector3(0f, 0f, -0.001f), headTurn);
                eyes.transform.localScale = head.transform.localScale;
                glow.transform.localScale = head.transform.localScale * (1f + 0.12f * Mathf.Sin(clock * 9f));
                eyes.color = new Color(1f, 1f, 1f, open);
                glow.color = new Color(1f, 1f, 1f, open) * new Color(1f, 1f, 1f, 0.1f + 0.16f * Mathf.Max(loom, Mathf.Clamp01(Rage))); // Linear라 옅게 — 진하면 머리가 빨간 덩어리로 보임
            }
            mound.gameObject.SetActive(Underground && ShowsMound);
            if (Underground && ShowsMound)
            {
                mound.transform.position = Head;
                mound.sprite = Part(PartMound + (Mathf.FloorToInt(travelled / 0.4f) & 1));
            }
            // 마디: 머리에서 가까운 것이 위 (z가 작을수록 앞)
            int frame = Mathf.FloorToInt(travelled / LegStep);
            if (frame != legFrame)
            {
                legFrame = frame;
                LegFrames++;
            }
            int visible = 0;
            for (int i = 0; i < body.Count; i++)
            {
                float d = HeadBack + (i + 1) * Spacing;
                var (at, under, _) = Along(d);
                var segment = body[i];
                segment.transform.position = at + new Vector3(0f, 0f, (i + 1) * 0.01f);
                segment.transform.rotation = Turn(DirectionAt(d));
                segment.transform.localScale = Vector3.one * Scale * (1f + 0.35f * loom * Mathf.Clamp01(1f - (i + 1) / 5f));
                segment.sprite = BodyPart(Legs + ((frame + i) % LegFrameCount + LegFrameCount) % LegFrameCount);
                segment.color = Shade(at);
                segment.gameObject.SetActive(!under);
                if (!under) visible++;
            }
            float tailD = HeadBack + (body.Count + 1) * Spacing - Spacing * 0.2f;
            var (tailAt, tailUnder, _) = Along(tailD);
            tail.transform.position = tailAt + new Vector3(0f, 0f, (body.Count + 1) * 0.01f);
            tail.transform.rotation = Turn(DirectionAt(tailD));
            tail.sprite = BodyPart(Tail + (clock % 0.5f < 0.25f ? 0 : 1));
            tail.color = Shade(tailAt);
            tail.gameObject.SetActive(!tailUnder);
            VisibleSegments = visible;
        }

        public void SetVisible(bool visible) => gameObject.SetActive(visible);
    }

    // 지네가 다가오는 느낌 (#341 사용자 '진짜 공포스럽게'): 가까울수록 화면 가장자리가 검붉게 조여 오고 심장박동이 빨라짐.
    // 화면을 누르는 건 막지 않음. 가까움 = ChaseProwl.Dread(화면에 보이는 거리)
    public class ChaseDread : MonoBehaviour
    {
        private const int TextureSize = 64;
        private static Sprite sprite;
        private Image edge;
        private float level, target, pulse, beatLeft;

        public float Level => level;
        public int Beats { get; private set; } // 테스트용

        public static ChaseDread Create(RectTransform parent)
        {
            var image = UiKit.IconImage("ChaseDread", parent, EdgeSprite(), 0f, 0f, 1f, 1f);
            image.preserveAspect = false;
            image.raycastTarget = false;
            image.color = Color.clear;
            var dread = image.gameObject.AddComponent<ChaseDread>();
            dread.edge = image;
            return dread;
        }

        // 화면에 보이는 거리 (칸). 멀면 스르르 풀림
        public void Set(float seenGap) => target = ChaseProwl.Dread(seenGap);

        public void Calm() => target = 0f;

        public void ToFront() => transform.SetAsLastSibling(); // 문제 창 위에서도 가장자리가 조여 옴

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            level = Mathf.MoveTowards(level, target, dt * 2.5f);
            pulse = Mathf.MoveTowards(pulse, 0f, dt * 2.8f);
            if (level > 0.04f)
            {
                beatLeft -= dt;
                if (beatLeft <= 0f)
                {
                    beatLeft = ChaseProwl.BeatSeconds(level);
                    pulse = 1f;
                    Beats++;
                    Sound.PlaySoft(Sfx.Heartbeat, Mathf.Lerp(0.45f, 1f, level));
                }
            }
            else beatLeft = 0f;
            edge.color = new Color(0.3f, 0f, 0.012f, level * (0.2f + 0.24f * pulse)); // Linear라 옅게 — 글자와 버튼을 가리지 않게
        }

        private static Sprite EdgeSprite()
        {
            if (sprite != null) return sprite;
            var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "chase_dread" };
            var pixels = new Color32[TextureSize * TextureSize];
            for (int y = 0; y < TextureSize; y++)
            for (int x = 0; x < TextureSize; x++)
            {
                float dx = (x + 0.5f) / TextureSize * 2f - 1f, dy = (y + 0.5f) / TextureSize * 2f - 1f;
                float r = Mathf.Pow(Mathf.Pow(Mathf.Abs(dx), 3f) + Mathf.Pow(Mathf.Abs(dy), 3f), 1f / 3f); // 둥근 네모 — 가운데는 그대로
                pixels[y * TextureSize + x] = new Color32(255, 255, 255, (byte)(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.74f, 1.12f, r)) * 255));
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            sprite = Sprite.Create(texture, new Rect(0, 0, TextureSize, TextureSize), new Vector2(0.5f, 0.5f), TextureSize);
            return sprite;
        }
    }

    // 지네 얼굴 클로즈업 (#341): 깨어날 때 = 캄캄해짐 → 빨간 눈만 뜸 → 얼굴이 덮치며 포효 / 잡힐 때 = 얼굴이 확 덮치고 턱이 콱 → 검게.
    // 그림 = Field/centipede_face(_eyes).png (72점, 투구 머리를 살짝 아래에서 올려다봄 — 배 없이 얼굴과 턱만 #342, Tools/make_centipede_face.py). 화면 전체를 덮음 (HUD 위, 어두워지는 막 40 바로 아래)
    public class CentipedeFace : MonoBehaviour
    {
        private static readonly Color Black = new Color32(6, 2, 5, 255); // 그림의 바탕색과 같음 — 네모 테두리가 안 보이게
        private const float EyesSize = 740f, FaceSize = 1000f, BiteSize = 1600f; // 그림 한 변 (화면 가로 1080). 깨어날 땐 뿔 끝까지 다 보이고, 잡힐 땐 턱이 화면을 삼킴
        private Image dark, face, eyes;

        public static CentipedeFace Create(Transform parent)
        {
            var go = new GameObject("CentipedeFace", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 39;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;
            var view = go.AddComponent<CentipedeFace>();
            var root = UiKit.Stretch("Root", go.transform);
            view.dark = UiKit.Panel("Dark", root, Color.clear);
            view.face = view.Picture("Face", root, "centipede_face");
            view.eyes = view.Picture("Eyes", root, "centipede_face_eyes");
            return view;
        }

        // 가운데에서 다가옴 — 커질수록 벌린 턱(그림 아래쪽 0.42)이 화면 가운데로
        private Image Picture(string name, RectTransform root, string file)
        {
            var image = UiKit.IconImage(name, root, UiKit.ArtSprite("NinjaAdventure/Field/" + file), 0.5f, 0.5f, 0.5f, 0.5f);
            image.rectTransform.pivot = new Vector2(0.5f, 0.42f);
            image.raycastTarget = false;
            image.color = Color.clear;
            return image;
        }

        private void Pose(float size, Vector2 jitter)
        {
            foreach (var image in new[] { face, eyes })
            {
                image.rectTransform.sizeDelta = Vector2.one * size;
                image.rectTransform.anchoredPosition = jitter;
            }
        }

        private static Vector2 Jitter(float t, float strength) => new Vector2(Mathf.Sin(t * 91f), Mathf.Cos(t * 73f)) * strength;

        // 나타남: 이미 캄캄한 화면(Blackout)에서 눈이 뜸 → 덮치며 포효 → 걷힘 (#346부터 어두워지는 건 부르는 쪽 — 횃불이 꺼질 때)
        public IEnumerator Rise(float scale)
        {
            Pose(EyesSize, Vector2.zero);
            dark.color = Black;
            Sound.Play(Sfx.Heartbeat);
            bool second = false;
            float open = 0.9f * scale; // 눈은 필드에서 이미 봤으니 짧게 (예전 1.25초)
            for (float t = 0f; t < open; t += Time.unscaledDeltaTime)
            {
                float k = t / open;
                if (!second && k > 0.55f)
                {
                    second = true;
                    Sound.Play(Sfx.Heartbeat);
                    Sound.Play(Sfx.CentipedeSkitter);
                }
                eyes.color = new Color(1f, 1f, 1f, Mathf.Clamp01((k - 0.25f) / 0.4f)); // 어둠 속에서 눈이 뜸
                Pose(Mathf.Lerp(EyesSize * 0.86f, EyesSize, k), Vector2.zero);         // 아주 천천히 다가옴
                yield return null;
            }
            Sound.Play(Sfx.CentipedeRoar);
            Haptics.Vibrate();
            face.color = Color.white;
            float lunge = 0.13f * scale;
            for (float t = 0f; t < lunge; t += Time.unscaledDeltaTime)
            {
                Pose(Mathf.Lerp(EyesSize, FaceSize, t / lunge), Vector2.zero);
                yield return null;
            }
            float hold = 1.05f * scale;
            for (float t = 0f; t < hold; t += Time.unscaledDeltaTime)
            {
                float k = t / hold;
                Pose(FaceSize * (1f + 0.07f * k), Jitter(t / scale, 26f * (1f - k)));
                yield return null;
            }
            face.color = eyes.color = Color.clear;
            for (float t = 0f; t < 0.22f * scale; t += Time.unscaledDeltaTime)
            {
                dark.color = new Color(Black.r, Black.g, Black.b, 1f - t / (0.22f * scale));
                yield return null;
            }
            Destroy(gameObject);
        }

        // 잡힘: '크아아악!' 확 덮침 → 턱이 콱 → 검은 화면 (부른 쪽이 어두워지는 막을 덮은 뒤 치움)
        public IEnumerator Bite(float scale)
        {
            dark.color = Black; // 벌린 입 속도 새까맣게
            face.color = eyes.color = Color.white;
            Sound.Play(Sfx.CentipedeScreech); // 얼굴과 같은 순간에 (#352 — 예전엔 턱이 닫히는 작은 소리뿐)
            float lunge = 0.16f * scale;
            for (float t = 0f; t < lunge; t += Time.unscaledDeltaTime)
            {
                float k = t / lunge;
                Pose(Mathf.Lerp(EyesSize, BiteSize, k * k), Vector2.zero);
                yield return null;
            }
            Sound.Play(Sfx.CentipedeBite);
            Haptics.Vibrate();
            float hold = 0.5f * scale; // 괴성이 가장 큰 동안(0.6초) 얼굴이 보이게 (#352, 예전 0.3)
            for (float t = 0f; t < hold; t += Time.unscaledDeltaTime)
            {
                Pose(BiteSize, Jitter(t / scale, 34f * (1f - t / hold)));
                yield return null;
            }
            face.color = eyes.color = Color.clear;
            dark.color = Black;
        }
    }

    // 캄캄 (#346 보스 등장 — 횃불이 훅 꺼짐): 카메라를 따라다니는 까만 막 한 장. 동굴 어둠(14)과 같은 층이라 지네의 빨간 눈(15·16)만 그 위로 보임.
    // 말풍선·버튼(HUD)은 그대로
    public class Blackout : MonoBehaviour
    {
        private Camera cam;
        private SpriteRenderer view;

        public float Alpha { get; private set; }

        public static Blackout Create(Transform parent, Camera camera)
        {
            var go = new GameObject("Blackout", typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);
            var blackout = go.AddComponent<Blackout>();
            blackout.cam = camera;
            blackout.view = go.GetComponent<SpriteRenderer>();
            blackout.view.sprite = DustFall.Dot();
            blackout.view.sortingOrder = 14;
            blackout.Set(0f);
            return blackout;
        }

        public void Set(float alpha)
        {
            Alpha = Mathf.Clamp01(alpha);
            view.color = new Color32(6, 6, 12, (byte)Mathf.RoundToInt(Alpha * 255f)); // 동굴 어둠과 같은 색
            Follow();
        }

        private void LateUpdate() => Follow();

        private void Follow()
        {
            if (cam == null) return;
            float height = cam.orthographicSize * 2f;
            transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, -0.01f);
            transform.localScale = new Vector3(height * cam.aspect + 2f, height + 2f, 1f) * 16f; // 점 하나 = 1/16칸
        }
    }

    // 천장에서 떨어지는 돌가루 (#346 — 보스가 머리 위 벽 속에 있음): 작은 알갱이 몇 개가 떨어져 바닥에서 사라짐. 어둠(14) 아래라 빛 안에서만 보임
    public class DustFall : MonoBehaviour
    {
        private static Sprite dot;
        private static readonly Color[] Colors =
            { new Color32(146, 146, 150, 255), new Color32(104, 104, 110, 255), new Color32(143, 117, 101, 255) }; // 돌·바닥 색 (은은하게)

        private class Grain
        {
            public SpriteRenderer View;
            public float Ground, Height, Delay, Fall;
        }

        private readonly List<Grain> grains = new List<Grain>();
        private float clock, speed;

        // 한 점(1/16칸)짜리 하얀 네모
        public static Sprite Dot()
        {
            if (dot != null) return dot;
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "dot" };
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            dot = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 16);
            return dot;
        }

        public static DustFall Create(Transform parent, Vector3 ground, int count, float scale)
        {
            var go = new GameObject("DustFall");
            go.transform.SetParent(parent, false);
            go.transform.position = ground;
            var fall = go.AddComponent<DustFall>();
            fall.speed = 1f / Mathf.Max(0.01f, scale);
            for (int i = 0; i < count; i++)
            {
                var piece = new GameObject("Grain", typeof(SpriteRenderer));
                piece.transform.SetParent(go.transform, false);
                piece.transform.localScale = Vector3.one * (Random.value < 0.35f ? 2f : 1f);
                var view = piece.GetComponent<SpriteRenderer>();
                view.sprite = Dot();
                view.color = Colors[Random.Range(0, Colors.Length)];
                view.sortingOrder = 13;
                var grain = new Grain { View = view, Ground = Random.Range(-0.35f, 0.35f), Height = Random.Range(3f, 4.2f), Delay = Random.Range(0f, 0.35f), Fall = Random.Range(0.45f, 0.6f) };
                piece.transform.localPosition = new Vector3(Random.Range(-0.7f, 0.7f), grain.Ground + grain.Height, 0f);
                fall.grains.Add(grain);
            }
            return fall;
        }

        private void Update()
        {
            clock += Time.unscaledDeltaTime * speed;
            bool any = false;
            foreach (var grain in grains)
            {
                float t = Mathf.Max(0f, clock - grain.Delay), k = Mathf.Clamp01(t / grain.Fall);
                var at = grain.View.transform.localPosition;
                grain.View.transform.localPosition = new Vector3(at.x, grain.Ground + grain.Height * (1f - k * k), 0f); // 점점 빠르게
                float left = 1f - Mathf.Clamp01((t - grain.Fall) / 0.4f);
                var color = grain.View.color;
                grain.View.color = new Color(color.r, color.g, color.b, left);
                any |= left > 0f;
            }
            if (!any) Destroy(gameObject);
        }
    }

    // 추격 동안 바깥쪽 배경이 어두워짐 (#327 사용자 '보스전에서는 배경이 더 어두워졌으면'): 카메라를 따라다니는 가장자리 그늘 한 장.
    // 바닥·벽(0~5)만 덮고 주인공·광차·지네(10~)는 그대로 — 동굴 어둠(14)과 따로
    public class ChaseGloom : MonoBehaviour
    {
        private const int TextureSize = 64;
        private static Sprite sprite;
        private Camera cam;
        private SpriteRenderer view;
        private float strength, target;

        public float Strength => strength;

        public static ChaseGloom Create(Transform parent, Camera camera, float strength)
        {
            var go = new GameObject("ChaseGloom", typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);
            var gloom = go.AddComponent<ChaseGloom>();
            gloom.cam = camera;
            gloom.view = go.GetComponent<SpriteRenderer>();
            gloom.view.sprite = Sprite();
            gloom.view.sortingOrder = 9;
            gloom.target = strength;
            gloom.strength = 0f;
            gloom.Apply();
            return gloom;
        }

        public void FadeTo(float value) => target = Mathf.Clamp01(value);

        private static Sprite Sprite()
        {
            if (sprite != null) return sprite;
            var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var pixels = new Color32[TextureSize * TextureSize];
            for (int y = 0; y < TextureSize; y++)
            for (int x = 0; x < TextureSize; x++)
            {
                float dx = (x + 0.5f) / TextureSize * 2f - 1f, dy = (y + 0.5f) / TextureSize * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 0.95f, r));
                pixels[y * TextureSize + x] = new Color32(0, 0, 0, (byte)(a * 255));
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            sprite = UnityEngine.Sprite.Create(texture, new Rect(0, 0, TextureSize, TextureSize), new Vector2(0.5f, 0.5f), TextureSize);
            return sprite;
        }

        private void LateUpdate()
        {
            strength = Mathf.MoveTowards(strength, target, Time.unscaledDeltaTime * 1.5f);
            Apply();
        }

        private void Apply()
        {
            if (cam == null || view == null) return;
            float height = cam.orthographicSize * 2f, width = height * cam.aspect;
            var at = cam.transform.position;
            transform.position = new Vector3(at.x, at.y, 0f);
            transform.localScale = new Vector3(width * 1.35f, height * 1.05f, 1f);
            view.color = new Color(1f, 1f, 1f, strength);
        }
    }
}
