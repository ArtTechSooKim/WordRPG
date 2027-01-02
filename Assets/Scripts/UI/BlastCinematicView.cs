using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WordRPG.Field;
using WordRPG.Heroes;

namespace WordRPG.UI
{
    // 지네의 최후 시네마틱 (#357 사용자: 폭탄 셋에 불을 붙인 뒤 '폭발을 뒤로하고 광차로 탈출하며 지네 죽는 거 보여주는' 장면).
    // 영상 파일이 아니라 게임 안에서 그림(BlastPainter) — 고른 주인공 모습과 함께 다니는 동료가 그대로 나오고 앱 크기가 늘지 않음.
    // 여기는 화면에 올리기 · 소리 맞추기 · [건너뛰기]. 검은 화면으로 끝나고, 치우는 건 부른 쪽 (FieldScreen.DeepWin)
    public class BlastCinematicView : MonoBehaviour
    {
        private const float FramesPerSecond = 24f; // 도트 애니메이션답게 · 폰에서 가볍게
        private const float BarHeight = 0.075f;    // 위아래 검은 띠

        private BlastPainter painter;
        private Texture2D texture;
        private bool skipped;

        public float Time01 { get; private set; }  // 테스트용 — 얼마나 지났는지 0~1
        public int Frames { get; private set; }    // 테스트용 — 그린 장 수

        public static BlastCinematicView Create(Transform parent, CompanionData companion)
        {
            var go = new GameObject("BlastCinematic", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 39; // 어두워지는 막(40) 바로 아래
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var view = go.AddComponent<BlastCinematicView>();
            view.painter = new BlastPainter(
                Read(UiKit.ArtSprite("NinjaAdventure/Field/centipede_face")), Read(UiKit.ArtSprite("NinjaAdventure/Field/centipede_face_eyes")),
                Read(UiKit.ArtSprite("NinjaAdventure/Tiles/Cave_Station_prop")), Read(UiKit.ArtSprite("NinjaAdventure/Tiles/Cave_Minecart_prop")),
                Read(UiKit.ArtSprite("NinjaAdventure/Items/skilldoc_wordmite")),
                Read(PlayerArt.Get(Direction.Down, 0)), Read(PlayerArt.Get(Direction.Up, 0)),
                companion != null ? Read(new CharacterSheet($"Art/NinjaAdventure/Companions/{companion.CompanionId}_sheet").Get(Direction.Down, 0)) : null);

            var root = UiKit.Stretch("Root", go.transform);
            UiKit.Panel("Back", root, Color.black); // 터치도 막음
            view.texture = new Texture2D(BlastPainter.Width, BlastPainter.Height, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "blast_cinematic" };
            var picture = new GameObject("Picture", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage), typeof(AspectRatioFitter));
            picture.transform.SetParent(root, false);
            var raw = picture.GetComponent<RawImage>();
            raw.texture = view.texture;
            raw.raycastTarget = false;
            var fitter = picture.GetComponent<AspectRatioFitter>(); // 어떤 화면이든 빈틈 없이 (넘치는 쪽은 잘림)
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = BlastPainter.Width / (float)BlastPainter.Height;
            UiKit.Panel("TopBar", root, Color.black, 0f, 1f - BarHeight, 1f, 1f).raycastTarget = false;
            UiKit.Panel("BottomBar", root, Color.black, 0f, 0f, 1f, BarHeight).raycastTarget = false;
            var skip = UiKit.MakeButton("BlastSkipButton", root, "건너뛰기", new Color(0f, 0f, 0f, 0.45f), 40, 0.74f, 0.87f, 0.96f, 0.91f);
            UiKit.Pill((Image)skip.targetGraphic);
            UiKit.Outline(UiKit.Panel("Edge", skip.transform, new Color(1f, 1f, 1f, 0.5f)), UiKit.RadiusLg, 3).raycastTarget = false;
            skip.onClick.AddListener(view.Skip);
            view.Draw(0f);
            return view;
        }

        // 그림 한 장의 점들 (시트에서 자른 그림이면 그 칸만). 그래픽카드가 없는 테스트에선 null → 그 그림만 빠짐
        private static PixelArt Read(Sprite sprite)
        {
            var all = BossCrumble.ReadPixels(sprite, out int sheetWidth, out _);
            if (all == null) return null;
            var rect = sprite.rect;
            int width = (int)rect.width, height = (int)rect.height;
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = all[((int)rect.y + y) * sheetWidth + (int)rect.x + x];
            return new PixelArt(pixels, width, height);
        }

        public void Skip() => skipped = true;

        private void Draw(float time)
        {
            painter.Paint(time);
            texture.SetPixels32(painter.Screen);
            texture.Apply(false);
            Frames++;
        }

        public IEnumerator Play(float animationScale)
        {
            float scale = Mathf.Max(0.01f, animationScale);
            const float escape = BlastPainter.EscapeAt, death = BlastPainter.DeathAt, leap = BlastPainter.LeapAt;
            // 소리 표 (초 순서대로)
            var cues = new List<(float at, System.Action play)>
            {
                (0f, () =>
                {
                    Sound.StopRolling();
                    Sound.Hush(escape * scale); // 음악이 뚝 — 도화선 소리만. 폭발과 함께 음악이 돌아옴
                    Sound.PlayLoop(Sfx.FuseHiss);
                }),
                (BlastPainter.BombLands[0], () => Sound.Play(Sfx.LadderStep)),
                (BlastPainter.BombLands[1], () => Sound.Play(Sfx.LadderStep)),
                (BlastPainter.BombLands[2], () => Sound.Play(Sfx.LadderStep)),
                (1.0f, () => Sound.Play(Sfx.Heartbeat)),
                (1.15f, () => Sound.Play(Sfx.CentipedeHiss)),
                (1.5f, () => Sound.Play(Sfx.Heartbeat)),
                (escape, () =>
                {
                    Sound.StopLoop();
                    Sound.Play(Sfx.TunnelBlast);
                    Sound.PlayRolling(Sfx.CartRoll);
                    Haptics.Vibrate();
                }),
                (escape + 1.5f, () => Sound.Play(Sfx.CentipedeRoar)),
                (death - 0.5f, () => Sound.Play(Sfx.FallWhoosh)), // 덮쳐 옴
                (death, () =>
                {
                    Sound.StopRolling();
                    Sound.Play(Sfx.CentipedeScreech);
                    Haptics.Vibrate();
                }),
                (death + 0.6f, () => Sound.Play(Sfx.SkillLetters)), // 낱말이 풀려남
                (death + 1.1f, () => Sound.Play(Sfx.CaveIn)),
                (leap, () =>
                {
                    Sound.Play(Sfx.WordmiteBang);
                    Sound.PlayRolling(Sfx.CartRoll);
                }),
                (leap + BlastPainter.HopAt, () => Sound.Play(Sfx.Flee)),
                (leap + BlastPainter.HopAt + 0.55f, () => Sound.Play(Sfx.CartRumble))
            };
            int next = 0;
            float time = 0f, shown = -1f;
            while (time < BlastPainter.End && !skipped)
            {
                while (next < cues.Count && time >= cues[next].at) cues[next++].play();
                if (time - shown >= 1f / FramesPerSecond)
                {
                    shown = time;
                    Draw(time);
                }
                Time01 = time / BlastPainter.End;
                yield return null;
                time += Mathf.Min(0.1f, Time.unscaledDeltaTime) / scale; // 끊겨도 장면을 건너뛰지 않게
            }
            Draw(BlastPainter.End); // 검은 화면
            Time01 = 1f;
            Sound.StopLoop();
            Sound.StopRolling();
        }

        private void OnDestroy()
        {
            if (texture != null) Destroy(texture);
        }
    }
}
