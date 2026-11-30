using System;
using UnityEngine;
using UnityEngine.UI;

namespace WordRPG.UI
{
    // 확인 창 (Figma 'Dialog'): 뒤를 어둡게 덮고 아이콘·제목·설명 + [취소] [확인].
    // 되돌릴 수 없는 일(저장 데이터 지우기, 처음부터)이나 물어볼 일(보스를 이긴 뒤 시작 지점으로 돌아갈지)에 쓴다.
    // 알리기만 하는 창(업데이트 안내 #115)은 ShowNotice — [확인] 하나가 가로로 꽉. 둘 중 하나 고르기(#294 상처약을 누구에게)는 ShowChoice
    public class ConfirmDialog
    {
        public GameObject Root { get; private set; }
        public bool IsOpen => Root != null && Root.activeSelf;
        public string TitleText => title.text;     // 테스트용
        public string MessageText => message.text;
        public bool HasCancel => cancel.gameObject.activeSelf;

        private Image icon;
        private Text title, message, confirmLabel, cancelLabel;
        private Button confirm, cancel;
        private Button scrim;     // 고르기 창(ShowChoice)에서만: 바깥을 누르면 닫힘 (#294)
        private Action onConfirm;
        private Action onCancel;  // 고르기 창의 왼쪽 버튼 (보통 창은 null — 그냥 닫힘)

        public static ConfirmDialog Create(Transform parent)
        {
            var dialog = new ConfirmDialog();
            var root = UiKit.Panel("ConfirmDialog", parent, Palette.Scrim); // 뒤쪽 버튼을 막는다
            dialog.Root = root.gameObject;
            dialog.scrim = root.gameObject.AddComponent<Button>();
            dialog.scrim.transition = Selectable.Transition.None;
            dialog.scrim.interactable = false;
            dialog.scrim.onClick.AddListener(dialog.Hide);

            var panel = UiKit.RoundPanel("Panel", root.transform, Palette.PanelLight, UiKit.RadiusLg, 0.067f, 0.355f, 0.933f, 0.645f);
            var blocker = panel.gameObject.AddComponent<Button>(); // 창 안을 눌러도 바깥 누름으로 치지 않게
            blocker.transition = Selectable.Transition.None;
            dialog.icon = UiKit.IconImage("Icon", panel.transform, null, 0.42f, 0.76f, 0.58f, 0.94f);
            dialog.title = UiKit.Display(UiKit.Label("Title", panel.transform, "", 52, Palette.Bad, 0.04f, 0.58f, 0.96f, 0.75f,
                TextAnchor.MiddleCenter, FontStyle.Normal, true, 28));
            dialog.message = UiKit.Label("Message", panel.transform, "", 34, Palette.Text, 0.06f, 0.29f, 0.94f, 0.58f,
                TextAnchor.MiddleCenter, FontStyle.Normal, true, 22);

            dialog.cancel = UiKit.MakeButton("DialogCancelButton", panel.transform, "취소", Palette.Neutral, 42, 0.05f, 0.07f, 0.485f, 0.25f);
            dialog.cancel.onClick.AddListener(dialog.OnCancel);
            dialog.cancelLabel = UiKit.LabelOf(dialog.cancel);
            dialog.confirm = UiKit.MakeButton("DialogConfirmButton", panel.transform, "", Palette.Confirm, 42, 0.515f, 0.07f, 0.95f, 0.25f);
            dialog.confirmLabel = UiKit.LabelOf(dialog.confirm);
            dialog.confirm.onClick.AddListener(dialog.OnConfirm);

            dialog.Root.SetActive(false);
            return dialog;
        }

        // danger = 빨간 제목·버튼 (되돌릴 수 없음)
        public void Show(string titleText, string messageText, string confirmText, bool danger, Action confirmed,
            string iconName = "trash", string cancelText = "취소")
        {
            UiKit.SetColor(cancel, Palette.Neutral);
            title.text = titleText;
            cancelLabel.text = cancelText;
            title.color = danger ? Palette.Bad : Palette.Gold;
            message.text = messageText;
            confirmLabel.text = confirmText;
            UiKit.SetColor(confirm, danger ? Palette.Confirm : Palette.Button);
            SetSingleButton(false);
            Open(iconName, confirmed);
        }

        // 둘 중 하나 고르기 (#294 상처약을 누구에게): 두 버튼 모두 고르는 버튼, 그만두려면 창 바깥이나 뒤로가기
        public void ShowChoice(string titleText, string messageText, string leftText, Action left, string rightText, Action right,
            string iconName = "skill_heal")
        {
            title.text = titleText;
            title.color = Palette.Gold;
            message.text = messageText;
            cancelLabel.text = leftText;
            confirmLabel.text = rightText;
            UiKit.SetColor(cancel, Palette.Heal);
            UiKit.SetColor(confirm, Palette.Heal);
            SetSingleButton(false);
            Open(iconName, right);
            onCancel = left;
            scrim.interactable = true;
        }

        // 알리기만 하는 창: 금색 제목 + [확인] 하나 (Figma '타이틀 — 업데이트 안내 (#115)')
        public void ShowNotice(string titleText, string messageText, string confirmText = "확인", string iconName = "star_full", Action closed = null)
        {
            title.text = titleText;
            title.color = Palette.Gold;
            message.text = messageText;
            confirmLabel.text = confirmText;
            UiKit.SetColor(confirm, Palette.Button);
            SetSingleButton(true);
            Open(iconName, closed);
        }

        private void SetSingleButton(bool single)
        {
            cancel.gameObject.SetActive(!single);
            var rt = (RectTransform)confirm.transform;
            rt.anchorMin = new Vector2(single ? 0.05f : 0.515f, rt.anchorMin.y);
        }

        private void Open(string iconName, Action confirmed)
        {
            var sprite = UiKit.Icon(iconName);
            icon.sprite = sprite;
            icon.enabled = sprite != null;
            onConfirm = confirmed;
            Root.transform.SetAsLastSibling();
            Root.SetActive(true);
        }

        public void Hide()
        {
            onConfirm = null;
            onCancel = null;
            scrim.interactable = false;
            Root.SetActive(false);
        }

        private void OnCancel()
        {
            var action = onCancel;
            Hide();
            action?.Invoke();
        }

        private void OnConfirm()
        {
            var action = onConfirm;
            Hide();
            action?.Invoke();
        }
    }
}
