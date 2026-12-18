using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WordRPG.Battle;
using WordRPG.Monsters;

namespace WordRPG.UI
{
    // 전투 > 파묻두더지 (#310 사용자 — GDD 9-18): 땅굴(보스 카드가 땅속으로 · 그동안 고를 수 없음) · 눈부심 · 어둠 ·
    // 흙뿌리기(화면이 얼룩덜룩 — 다음 문제에 답할 때까지 그대로, 답하면 서서히 사라짐 #323) · 구멍에서 두더지 동료.
    // 규칙은 BattleEngine (ArenaDark · IsHidden · 사건 Burrowed·Dazzled·Adapted·Groping·DirtThrown·Missed)
    public partial class BattleScreen
    {
        private const float BuriedAlpha = 0.22f;  // 땅속 보스 카드 (흐릿하게 — 어디 있는지는 보이게)
        private const float DirtAlpha = 0.93f;    // 흙 얼룩 (Linear 색공간 — 진하게)
        private const float DirtFadeSeconds = 0.6f; // 답한 뒤 흙이 사라지는 시간
        // 반딧돌을 다 밝히고도 졌을 때 (어둠 조언 대신)
        private const string BurrowLitHint = "파묻두더지가 땅속에 숨으면 보호막·회복으로 버티고, 두더지 동료는 광역 공격으로 한 번에 쓸어 버리자";

        private bool arenaDark;          // 깜깜한 곳에서 싸움 (그 지역 반딧돌을 다 밝히지 않음) — BeginBattle
        private Image dirt;              // 흙뿌리기 얼룩 한 장 (화면 전체, 누르기는 통과)
        private Texture2D dirtTexture;
        private bool dirtPending;        // 흙이 튄 채 — 다음 문제에 답하면 서서히 사라짐
        private Coroutine dirtFade;
        private readonly System.Random dirtRng = new System.Random(); // 얼룩 모양 (전투 규칙의 rng와 따로)

        public bool DirtVisible => dirt != null && dirt.gameObject.activeSelf; // 테스트용
        public int DirtThrows { get; private set; }

        // 전투를 시작할 때: 어두우면 아군이 잘 안 보인다고 알림 (#310 사용자: "(플레이어 이름)과 아라는 어두워서 잘 안보인다!")
        private void AnnounceArena()
        {
            ClearDirt();
            if (engine == null || !engine.PartyBlinded) return;
            var names = new List<string>();
            foreach (var member in engine.Party)
                if (!member.IsDefeated) names.Add(member.DisplayName);
            string who = names.Count >= 2
                ? $"{UiKit.WithJosa(names[0], "과", "와")} {UiKit.WithJosa(names[1], "은", "는")}"
                : UiKit.WithJosa(names.Count > 0 ? names[0] : "주인공", "은", "는");
            Log($"{who} 어두워서 잘 안 보인다!");
            Cue("어둠");
            GimmickHits++;
        }

        // 땅굴을 팠다 — 다음 차례까지 땅속 (때릴 수 없음)
        private float ShowBurrowed(BattleEvent e)
        {
            Cue($"땅굴 {e.Actor.DisplayName}");
            Log($"{UiKit.WithJosa(e.Actor.DisplayName, "은", "는")} 땅굴을 팠다!");
            Float(e.Actor, "땅굴을 팠다!", Palette.Gold, 48);
            Sound.Play(Sfx.MoleDig);
            PlayFx(e.Actor, Fx.Smoke, 1.4f, 1.3f, new Color(0.75f, 0.6f, 0.4f));
            GimmickHits++;
            SetBuried(e.Actor, true);
            return 0.9f;
        }

        // 땅굴 공격으로 나옴 (사건 SkillUsed — 땅굴 기술): 카드가 쑥 올라옴
        private void Unbury(BattleUnit unit) => SetBuried(unit, false);

        private void SetBuried(BattleUnit unit, bool buried)
        {
            if (unit == null || !viewOf.TryGetValue(unit, out var view)) return;
            var group = view.Root.GetComponent<CanvasGroup>();
            if (group == null) group = view.Root.gameObject.AddComponent<CanvasGroup>();
            StartCoroutine(BuryRoutine(view.Root, group, buried));
        }

        private IEnumerator BuryRoutine(RectTransform card, CanvasGroup group, bool buried)
        {
            float from = group.alpha, to = buried ? BuriedAlpha : 1f;
            float duration = 0.3f * animationScale;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float k = t / duration;
                group.alpha = Mathf.Lerp(from, to, k);
                card.localScale = new Vector3(1f, buried ? Mathf.Lerp(1f, 0.86f, k) : Mathf.Lerp(0.86f, 1.06f, k), 1f);
                yield return null;
            }
            group.alpha = to;
            card.localScale = Vector3.one;
        }

        // 눈이 부시다 — 이어지는 공격이 아무나 맞음
        private float ShowDazzled(BattleEvent e)
        {
            Cue($"눈부심 {e.Actor.DisplayName}");
            Log($"{UiKit.WithJosa(e.Actor.DisplayName, "은", "는")} 눈이 부시다!");
            Float(e.Actor, "눈이 부시다!", Palette.Gold, 48);
            Sound.Play(Sfx.SkillLight);
            PlayFx(e.Actor, Fx.Sparkle, 1.2f, 1.4f, new Color(1f, 0.95f, 0.6f));
            GimmickHits++;
            return 0.8f;
        }

        private float ShowAdapted(BattleEvent e)
        {
            Cue($"적응 {e.Actor.DisplayName}");
            Log($"{UiKit.WithJosa(e.Actor.DisplayName, "은", "는")} 밝기에 적응했다!");
            Float(e.Actor, "밝기에 적응했다", Palette.TextDim, 38);
            return 0.6f;
        }

        // 어두워서 잘 안 보인다 — 고른 대상 대신 아무나 (자기 편·자기 자신일 수도)
        private float ShowGroping(BattleEvent e)
        {
            Cue($"헛손질 {e.Actor.DisplayName} → {e.Target.DisplayName}");
            bool friendly = e.Target.IsPlayerSide;
            Log(friendly
                ? $"어두워서 잘 안 보인다! {UiKit.WithJosa(e.Target.DisplayName, "을", "를")} 때리고 말았다"
                : $"어두워서 잘 안 보인다! {UiKit.WithJosa(e.Target.DisplayName, "을", "를")} 향해 휘둘렀다");
            Float(e.Actor, "어두워서 잘 안 보인다!", Palette.TextDim, 40);
            Sound.Play(Sfx.Flee, 0.8f); // 휙
            GimmickHits++;
            return 0.7f;
        }

        // 흙뿌리기: 화면에 흙이 튐 → 다음 문제에 답하면 서서히 사라짐
        private float ShowDirtThrown(BattleEvent e)
        {
            Cue($"흙 {e.Actor.DisplayName}");
            Log("화면에 흙이 잔뜩 튀었다!");
            Sound.Play(Sfx.MoleDig, 1.15f);
            GimmickHits++;
            DirtThrows++;
            SplashDirt();
            return 0.6f;
        }

        private float ShowMissed(BattleEvent e)
        {
            Cue($"닿지 않음 {e.Actor.DisplayName}");
            Log("땅속에 숨어 있어서 닿지 않는다!");
            Float(e.Actor, "닿지 않는다!", Palette.TextDim, 40);
            Sound.Play(Sfx.Fail);
            return 0.6f;
        }

        // 구멍에서 두더지 동료 (사건 MinionsGrown — 땅굴 기믹)
        private bool IsMoleBoss(BattleUnit unit) =>
            unit != null && unit.Monster != null && unit.Monster.Species.Gimmick == BossGimmick.Burrow;

        private void SplashDirt()
        {
            if (dirt == null)
            {
                dirt = UiKit.Panel("Dirt", root, Color.white);
                dirt.raycastTarget = false; // 버튼은 그대로 누를 수 있게
            }
            if (dirtFade != null) StopCoroutine(dirtFade);
            dirtFade = null;
            if (dirtTexture != null) Destroy(dirtTexture);
            dirtTexture = DirtTexture(dirtRng);
            dirt.sprite = Sprite.Create(dirtTexture, new Rect(0, 0, dirtTexture.width, dirtTexture.height), new Vector2(0.5f, 0.5f));
            dirt.color = new Color(1f, 1f, 1f, DirtAlpha);
            dirt.transform.SetAsLastSibling();
            dirt.gameObject.SetActive(true);
            dirtPending = true;
        }

        // 문제가 뜰 때 (AskQuestion): 튄 흙은 문제 창 위에 그대로 (#310 사용자: 마리오카트 먹물처럼)
        private void RaiseDirtOnQuestion()
        {
            if (dirtPending && dirt != null) dirt.transform.SetAsLastSibling();
        }

        // 단어 하나에 답하면 (맞힘·틀림·시간 초과) 서서히 사라짐 (#323 사용자: 예전엔 크리티컬 시간의 반에 사라져서 너무 금방)
        private void FadeDirtAfterAnswer()
        {
            if (!dirtPending || dirt == null) return;
            dirtPending = false;
            dirtFade = StartCoroutine(FadeDirt(DirtFadeSeconds));
        }

        private IEnumerator FadeDirt(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float k = t / seconds;
                dirt.color = new Color(1f, 1f, 1f, DirtAlpha * (1f - k * k)); // 처음엔 천천히, 끝에 빨리
                yield return null;
            }
            dirtFade = null;
            ClearDirt();
        }

        private void ClearDirt()
        {
            dirtPending = false;
            if (dirtFade != null) StopCoroutine(dirtFade);
            dirtFade = null;
            if (dirt != null) dirt.gameObject.SetActive(false);
        }

        // 흙 얼룩 그림 (도트 — 90×160, Point): 덩어리 몇 개 + 튄 방울. 화면을 다 덮지 않고 군데군데 (#310 사용자: 처음부터 다 가리지는 않게)
        private static Texture2D DirtTexture(System.Random rng)
        {
            const int w = 90, h = 160;
            var pixels = new Color32[w * h];
            var mud = new Color32(72, 50, 30, 255);
            var dark = new Color32(48, 33, 20, 255);
            void Blob(float cx, float cy, float r)
            {
                int x0 = Mathf.Max(0, (int)(cx - r - 2)), x1 = Mathf.Min(w - 1, (int)(cx + r + 2));
                int y0 = Mathf.Max(0, (int)(cy - r - 2)), y1 = Mathf.Min(h - 1, (int)(cy + r + 2));
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float dx = x - cx, dy = y - cy;
                    float wobble = 1f + 0.18f * Mathf.Sin(Mathf.Atan2(dy, dx) * 5f + cx);
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / (r * wobble);
                    if (d <= 1f) pixels[y * w + x] = d > 0.78f ? dark : mud;
                }
            }
            int blobs = 7 + rng.Next(3);
            for (int i = 0; i < blobs; i++)
            {
                float cx = (float)rng.NextDouble() * w, cy = 18f + (float)rng.NextDouble() * (h - 36f);
                float r = 9f + (float)rng.NextDouble() * 11f;
                Blob(cx, cy, r);
                int drops = 3 + rng.Next(4); // 둘레로 튄 방울
                for (int j = 0; j < drops; j++)
                {
                    float angle = (float)(rng.NextDouble() * Mathf.PI * 2f), dist = r * (1.2f + (float)rng.NextDouble() * 0.9f);
                    Blob(cx + Mathf.Cos(angle) * dist, cy + Mathf.Sin(angle) * dist, 1.5f + (float)rng.NextDouble() * 2.5f);
                }
            }
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }
    }
}
