using System.Collections.Generic;
using UnityEngine;

namespace WordRPG.UI
{
    // 쫓아오는 갉아먹지네 (#327 사용자: "그냥 이미지가 따라오는 게 아니라 지렁이가 땅을 파듯이 길 모양 따라서 길게, 다리가 움직이게"):
    // 머리가 지나간 자취를 마디 12개 + 꼬리가 그대로 따라감 · 다리는 간 거리만큼 넘김(마디마다 엇갈려 물결) · 땅속에 들어간 자리의 마디는 안 보임 →
    // 머리가 땅에 파고들면 몸이 한 마디씩 사라지고, 튀어나오면 한 마디씩 나옴. 그림 = Field/centipede_parts.png (Tools/make_centipede_art.py)
    public class ChaseCentipede : MonoBehaviour
    {
        public const int Segments = 12;
        public const float Scale = 1.6f;              // 24px 칸(1.5칸) × 이 배율 — 몸 두께 약 1.2칸
        public const float Spacing = 0.85f;           // 마디 사이 (칸)
        public const int PartHeadOpen = 0, PartHeadShut = 1, PartLegs = 2, PartTail = 5, PartMound = 6, PartHole = 8, PartBulge = 9, PartShadow = 11;
        private const float LegStep = 0.32f;          // 다리 그림 한 장 = 이만큼 감 (칸)
        private const float SampleGap = 0.08f;        // 자취를 적는 간격
        private const int Size = 24;

        private static Sprite[] parts;

        private SpriteRenderer head, tail, mound;
        private readonly List<SpriteRenderer> body = new List<SpriteRenderer>();
        private readonly List<Vector3> trail = new List<Vector3>();  // [0] = 지금 머리, 뒤로 갈수록 오래된 자리
        private readonly List<bool> buried = new List<bool>();       // 그 자리를 지날 때 땅속이었는지
        private float travelled, chomp;
        private int legFrame = -1;
        private Vector3 facing = Vector3.right;

        public bool Underground { get; set; }
        public bool ShowsMound { get; set; } = true;   // 땅속일 때 흙 불룩 — 벽 속을 지날 땐 끔 (#339 보스 낌새: 벽에서 나와 벽으로)
        public bool Sleeping { get; private set; }     // 보스 방에서 자는 중 — 입을 다묾 (#328)
        public Vector3 Head => trail.Count > 0 ? trail[0] : transform.position;
        public Transform HeadTransform => head != null ? head.transform : transform; // 말풍선 꼬리가 붙는 곳
        public int LegFrames { get; private set; }     // 다리 그림을 넘긴 수 (테스트용)
        public int VisibleSegments { get; private set; } // 땅 위로 보이는 마디 수 (테스트용)

        public static Sprite[] Parts()
        {
            if (parts != null) return parts;
            var texture = Resources.Load<Texture2D>("Art/NinjaAdventure/Field/centipede_parts");
            if (texture == null) return null;
            int count = texture.width / Size;
            parts = new Sprite[count];
            for (int i = 0; i < count; i++)
                parts[i] = Sprite.Create(texture, new Rect(i * Size, 0, Size, Size), new Vector2(0.5f, 0.5f), 16);
            return parts;
        }

        public static Sprite Part(int index)
        {
            var all = Parts();
            return all != null && index < all.Length ? all[index] : null;
        }

        // 머리 = head, 몸은 back 쪽으로 곧게 뻗은 채 (coil = head를 가운데로 둘둘 만 채 — 자던 모습. sleeping = 입을 다문 채)
        // #328 사용자 '처음(말 걸기 전) 지네와 쫓아올 때 지네 크기가 다름' → 보스 방에서 자는 모습도 이 마디 지네 (FieldScreen.DrawBigBoss)
        public static ChaseCentipede Create(Transform parent, Vector3 head, Vector3 back, int sortingOrder, bool coil = false, bool sleeping = false)
        {
            var go = new GameObject("ChaseCentipede");
            go.transform.SetParent(parent, false);
            var centipede = go.AddComponent<ChaseCentipede>();
            centipede.Sleeping = sleeping;
            centipede.Build(sortingOrder);
            if (coil) centipede.Coil(head);
            else centipede.Line(head, back);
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

        private void Build(int order)
        {
            head = Piece("Head", order);
            head.sprite = Part(PartHeadOpen);
            for (int i = 0; i < Segments; i++)
            {
                var segment = Piece("Segment" + i, order);
                segment.sprite = Part(PartLegs + i % 3);
                body.Add(segment);
            }
            tail = Piece("Tail", order);
            tail.sprite = Part(PartTail);
            mound = Piece("Mound", order - 1);
            mound.sprite = Part(PartMound);
            mound.gameObject.SetActive(false);
        }

        // 몸을 곧게: 머리에서 back 방향으로 (땅속이면 안 보임 — 벽을 뚫고 나올 때)
        public void Line(Vector3 headAt, Vector3 back, bool underground = false)
        {
            trail.Clear();
            buried.Clear();
            var dir = back.sqrMagnitude > 1e-6f ? back.normalized : Vector3.left;
            float length = (Segments + 2) * Spacing;
            for (float d = 0f; d <= length; d += SampleGap)
            {
                trail.Add(headAt + dir * d);
                buried.Add(underground && d > 0.01f);
            }
            facing = -dir;
            Underground = false;
        }

        // 둘둘 만 채 (보스 방에서 자던 모습): 머리가 바깥 끝
        private void Coil(Vector3 center)
        {
            trail.Clear();
            buried.Clear();
            float length = (Segments + 2) * Spacing, d = 0f;
            Vector3 last = Vector3.zero;
            for (float a = 0f; d < length; a += 0.05f)
            {
                float r = Mathf.Max(0.35f, 1.7f - a * 0.12f);
                var p = center + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.8f, 0f);
                if (trail.Count > 0) d += (p - last).magnitude;
                trail.Add(p);
                buried.Add(false);
                last = p;
            }
            facing = trail.Count > 1 ? (trail[0] - trail[1]).normalized : Vector3.right;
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

        private void Trim()
        {
            float need = (Segments + 3) * Spacing, d = 0f;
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

        // 도트 그림이 너무 흐트러지지 않게 45°씩만 돌림
        private static Quaternion Turn(Vector3 dir)
        {
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            return Quaternion.Euler(0f, 0f, Mathf.Round(angle / 45f) * 45f);
        }

        private void Layout()
        {
            if (head == null) return;
            // 머리
            head.transform.position = Head;
            head.transform.rotation = Turn(facing);
            head.gameObject.SetActive(!Underground);
            chomp += Time.unscaledDeltaTime;
            head.sprite = Part(!Sleeping && chomp % 0.3f < 0.15f ? PartHeadOpen : PartHeadShut);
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
                var (at, under, dir) = Along((i + 1) * Spacing);
                var segment = body[i];
                segment.transform.position = at + new Vector3(0f, 0f, (i + 1) * 0.001f);
                segment.transform.rotation = Turn(dir);
                segment.sprite = Part(PartLegs + Mathf.Abs(frame + i) % 3);
                segment.gameObject.SetActive(!under);
                if (!under) visible++;
            }
            var (tailAt, tailUnder, tailDir) = Along((body.Count + 1) * Spacing - Spacing * 0.2f);
            tail.transform.position = tailAt + new Vector3(0f, 0f, (body.Count + 1) * 0.001f);
            tail.transform.rotation = Turn(tailDir);
            tail.gameObject.SetActive(!tailUnder);
            VisibleSegments = visible;
        }

        public void SetVisible(bool visible) => gameObject.SetActive(visible);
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
