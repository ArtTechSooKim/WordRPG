using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using WordRPG.Battle;
using WordRPG.Monsters;

namespace WordRPG.UI
{
    // 전투 화면의 카드 1장 (주인공/적 몬스터 공용) — Figma 'Monster Card'.
    // 둥근 카드 + 그림 칸(몬스터 그림이 있으면 그림, 없으면 이름 첫 글자) + 이름 + HP 바 + 보호막 태그
    public class UnitView
    {
        public RectTransform Root { get; private set; }
        public BattleUnit Unit { get; private set; }
        public Button Button { get; private set; }
        public string HpCaption { get; set; } // 비어 있지 않으면 'HP a/b' 대신 이 글자 (수련 허수아비: '누적 피해 n')

        private Image frame;
        private Image art;
        private Image artSprite;
        private Text initial;
        private Text title;
        private RectTransform hpFill;
        private Image hpFillImage;
        private Text hpText;
        private GameObject shieldTag;
        private Text shieldText;
        private int shieldTurns; // 보호막이 남은 상대 차례 수 (#294 — 태그에 '12·2턴')
        private Image shieldAura;
        private Color shieldColor = new Color(0.6f, 0.85f, 1f);
        private Color baseColor;
        private CanvasGroup cardGroup; // 카드 모습만 (효과 그림은 Root 아래라 같이 흐려지지 않음)

        public bool Vanished { get; private set; } // 쓰러진 적 — 카드가 사라짐 (#320)
        public float CardAlpha => cardGroup.alpha; // 테스트용

        // HP 막대 채움의 오른쪽 끝 (회복 때 차오르는 빛이 따라감 — #137)
        public Vector3 HpEdgeWorld => hpFill.TransformPoint(new Vector3(hpFill.rect.xMax, hpFill.rect.center.y, 0f));

        public static UnitView Create(Transform parent, string name, float minX, float minY, float maxX, float maxY)
        {
            var view = new UnitView();
            view.Root = UiKit.Rect(name, parent, minX, minY, maxX, maxY);
            UiKit.Pad(view.Root, 10);

            // 투명하지만 터치는 받는 바닥 (대상 선택용)
            var touch = view.Root.gameObject.AddComponent<Image>();
            touch.color = new Color(0, 0, 0, 0.01f);
            view.Button = view.Root.gameObject.AddComponent<Button>();
            view.Button.targetGraphic = touch;
            view.Button.transition = Selectable.Transition.None;
            view.Button.interactable = false;

            var card = UiKit.RoundPanel("Card", view.Root, Palette.Panel, UiKit.RadiusLg);
            card.raycastTarget = false;
            view.cardGroup = card.gameObject.AddComponent<CanvasGroup>();

            view.art = UiKit.RoundPanel("Art", card.transform, Palette.PanelLight, UiKit.RadiusMd, 0.06f, 0.42f, 0.94f, 0.95f);
            view.art.raycastTarget = false;
            view.initial = UiKit.Display(UiKit.Label("Initial", view.art.transform, "", 96, Palette.Text, 0, 0, 1, 1,
                TextAnchor.MiddleCenter, FontStyle.Normal, true, 30));
            view.artSprite = UiKit.IconImage("Sprite", view.art.transform, null, 0.1f, 0.08f, 0.9f, 0.92f);
            view.artSprite.gameObject.AddComponent<IdleBob>();

            view.title = UiKit.Display(UiKit.Label("Title", card.transform, "", 40, Palette.Text, 0.04f, 0.26f, 0.96f, 0.41f,
                TextAnchor.MiddleCenter, FontStyle.Normal, true, 18));

            var hpBack = UiKit.Pill(UiKit.Panel("HpBack", card.transform, Palette.Track, 0.08f, 0.185f, 0.92f, 0.24f));
            hpBack.raycastTarget = false;
            view.hpFillImage = UiKit.Pill(UiKit.Panel("HpFill", hpBack.transform, Palette.Good));
            view.hpFillImage.raycastTarget = false;
            view.hpFill = view.hpFillImage.rectTransform;

            view.hpText = UiKit.Label("HpText", card.transform, "", 26, Palette.TextDim, 0, 0.03f, 1, 0.17f,
                TextAnchor.MiddleCenter, FontStyle.Normal, true, 16);

            // 보호막 태그 (그림 칸 오른쪽 위): 방패 + 양 · 남은 턴 (#294 — 보호막마다 지속 턴이 다름)
            var tag = UiKit.Pill(UiKit.Panel("ShieldTag", card.transform, Palette.Guard, 0.4f, 0.82f, 0.95f, 0.93f));
            tag.raycastTarget = false;
            UiKit.IconImage("Icon", tag.transform, UiKit.Icon("skill_guard"), 0.06f, 0.15f, 0.27f, 0.85f);
            view.shieldText = UiKit.Display(UiKit.Label("Value", tag.transform, "", 30, Palette.Text, 0.27f, 0, 0.96f, 1,
                TextAnchor.MiddleCenter, FontStyle.Normal, true, 14));
            view.shieldTag = tag.gameObject;
            view.shieldTag.SetActive(false);

            // 보호막이 남아 있는 동안 카드 둘레의 테두리 (#137 — 숨 쉬듯 밝아졌다 어두워짐, BattleScreen이 PulseShield로)
            view.shieldAura = UiKit.Outline(UiKit.Panel("ShieldAura", card.transform, Color.clear, -0.025f, -0.025f, 1.025f, 1.025f),
                UiKit.RadiusLg, 6);
            view.shieldAura.raycastTarget = false;
            view.shieldAura.gameObject.SetActive(false);

            // 차례(금색)·대상(파랑) 표시 테두리
            view.frame = UiKit.Outline(UiKit.Panel("Frame", view.Root, Color.clear), UiKit.RadiusLg, 6);
            view.frame.raycastTarget = false;
            return view;
        }

        public void Bind(BattleUnit unit)
        {
            Unit = unit;
            HpCaption = null;
            string name = unit.DisplayName;
            initial.text = name.Length > 0 ? name.Substring(0, 1) : "?";
            title.text = $"{name}  Lv{unit.Level}";

            // 그림: 적은 몬스터 그림, 주인공은 초상(없으면 필드 주인공 정면). 그림이 없으면 첫 글자
            Sprite sprite;
            if (unit.Monster != null)
            {
                baseColor = UiKit.ArtColor(unit.Monster.Species);
                sprite = unit.Monster.Species.Sprite;
            }
            else
            {
                baseColor = Palette.PanelLight;
                sprite = unit.Hero != null ? UiKit.HeroPortrait(unit.Hero.Data)
                    : unit.Companion != null ? UiKit.CompanionPortrait(unit.Companion.Data) : null;
            }
            artSprite.sprite = sprite;
            artSprite.enabled = sprite != null;
            initial.enabled = sprite == null;

            SetFrame(null);
            Sync(unit.Hp, unit.Shield, unit.ShieldTurnsLeft);
        }

        // 화면에 보이는 HP/보호막을 갱신. 전투 로직은 한 번에 끝나지만 연출은 사건 순서대로 보여주기 위해 값을 따로 받는다.
        // turns = 보호막이 남은 턴 (#294, 음수면 그대로 둠)
        public void Sync(int hp, int shield, int turns = -1)
        {
            if (turns >= 0) shieldTurns = turns;
            int maxHp = Math.Max(1, Unit.MaxHp);
            float ratio = Mathf.Clamp01((float)hp / maxHp);
            hpFill.anchorMax = new Vector2(ratio, 1);
            hpFillImage.enabled = ratio > 0f;
            hpFillImage.color = ratio > 0.5f ? Palette.Good : ratio > 0.25f ? Palette.Gold : Palette.Bad;
            hpText.text = HpCaption ?? $"HP {hp}/{maxHp}";
            shieldTag.SetActive(shield > 0);
            shieldText.text = shieldTurns > 0 ? $"{shield}·{shieldTurns}턴" : shield.ToString();
            shieldAura.gameObject.SetActive(shield > 0);

            bool fainted = hp <= 0;
            art.color = fainted ? new Color(0.22f, 0.22f, 0.26f) : baseColor;
            initial.color = fainted ? new Color(1, 1, 1, 0.25f) : new Color(1, 1, 1, 0.92f);
            artSprite.color = fainted ? new Color(0.35f, 0.35f, 0.35f, 0.6f) : Color.white;
        }

        // 보호막 테두리 색 = 마지막에 받은 보호막 기술의 빛 색 (물방울 = 하늘, 책 = 금빛 …)
        public void SetShieldColor(Color color) => shieldColor = color;
        public Color ShieldColor => shieldColor;
        public string ShieldLabel => shieldTag.activeSelf ? shieldText.text : ""; // 테스트용 ('12·2턴')

        public void PulseShield(float time)
        {
            if (!shieldAura.gameObject.activeSelf) return;
            shieldAura.color = new Color(shieldColor.r, shieldColor.g, shieldColor.b, 0.55f + 0.3f * Mathf.Sin(time * 3.2f));
        }

        public void SetFrame(Color? color)
        {
            frame.color = Vanished ? Color.clear : color ?? Color.clear;
        }

        public void SetSelectable(bool selectable, Action onClick = null)
        {
            Button.onClick.RemoveAllListeners();
            if (onClick != null) Button.onClick.AddListener(() => onClick());
            Button.interactable = selectable && !Vanished;
        }

        // 카드의 그림을 부서지는 조각으로 바꿈 (#354 — 카드 틀은 Vanish로 따로 사라짐)
        public BossCrumble Crumble(BossGimmick gimmick)
        {
            var crumble = BossCrumble.Create(Root, artSprite, gimmick);
            artSprite.enabled = false;
            return crumble;
        }

        // 쓰러진 적의 카드가 서서히 사라짐 (#320 사용자: HP 0인 꼬마두더지 카드가 그대로 남아 있었음). 자리는 비워 둠 — 다른 카드가 움직이지 않게
        public IEnumerator Vanish(float seconds)
        {
            Vanished = true;
            SetFrame(null);
            SetSelectable(false);
            float from = cardGroup.alpha;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                if (cardGroup == null) yield break;
                cardGroup.alpha = Mathf.Lerp(from, 0f, t / seconds);
                yield return null;
            }
            if (cardGroup != null) cardGroup.alpha = 0f;
        }
    }
}
