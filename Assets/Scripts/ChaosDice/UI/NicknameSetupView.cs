using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ChaosDice
{
    public static class NicknameSetupText
    {
        // String keys stay separate from rendering for a future localization table.
        public static string Get(string key)
        {
            switch (key)
            {
                case "title": return "닉네임을 정해주세요";
                case "description": return "게임에서 사용할 이름이에요.";
                case "input_placeholder": return "2~12자";
                case "policy": return "현재 버전에서는 설정 후 변경할 수 없어요.";
                case "submit": return "게임 시작";
                case "retry": return "다시 시도";
                case "saving": return "저장 중…";
                case "checking": return "계정 확인 중…";
                case "short": return "닉네임은 2자 이상 입력해 주세요.";
                case "invalid": return "닉네임은 줄바꿈 없이 2~12자로 입력해 주세요.";
                case "rejected": return "이 닉네임은 사용할 수 없어요. 다른 이름을 입력해 주세요.";
                case "connection": return "저장하지 못했어요. 다시 시도해 주세요.";
                default: return string.Empty;
            }
        }
    }

    public sealed class NicknameSetupView : MonoBehaviour
    {
        [SerializeField] private GameObject overlay;
        [SerializeField] private TMP_InputField input;
        [SerializeField] private TMP_Text counter;
        [SerializeField] private TMP_Text hint;
        [SerializeField] private TMP_Text buttonLabel;
        [SerializeField] private TMP_Text progress;
        [SerializeField] private Button submit;
        [SerializeField] private RectTransform safeViewport;
        [SerializeField] private RectTransform scrollingContent;
        [SerializeField] private ScrollRect scroll;
        private InitialNicknameFlow flow;
        private Rect lastAvailable;
        private bool subscribed;

        public void Bind(InitialNicknameFlow value)
        {
            Unsubscribe();
            flow = value;
            Subscribe();
            input.SetTextWithoutNotify(flow.Input);
            Refresh();
        }
        private void Awake()
        {
            if (input == null || submit == null) { Debug.LogError("[NicknameSetup] Missing authored input/button references."); enabled = false; return; }
            input.onValueChanged.AddListener(Edit);
            submit.onClick.AddListener(Submit);
        }
        private void OnEnable() => Subscribe();
        private void OnDisable() => Unsubscribe();
        private void OnDestroy()
        {
            if (input != null) input.onValueChanged.RemoveListener(Edit);
            if (submit != null) submit.onClick.RemoveListener(Submit);
        }
        private void Subscribe()
        {
            if (flow == null || subscribed) return;
            flow.Changed += Refresh;
            subscribed = true;
        }
        private void Unsubscribe()
        {
            if (flow != null && subscribed) flow.Changed -= Refresh;
            subscribed = false;
        }
        private void Edit(string value) => flow?.Edit(value);
        private void Submit()
        {
            if (flow == null) return;
            if (flow.State == NicknameSetupState.ReadFailed) flow.Read();
            else flow.Submit();
        }
        private void Refresh()
        {
            if (flow == null) return;
            // Wait for the server read before showing the setup form. Existing accounts
            // briefly pass through Checking on every automatic sign-in.
            bool showSetup = flow.BlocksAccountEntry && flow.State != NicknameSetupState.Checking;
            overlay.SetActive(showSetup);
            if (!showSetup) return;
            transform.SetAsLastSibling();
            bool readFailed = flow.State == NicknameSetupState.ReadFailed;
            input.interactable = !flow.Busy && !readFailed;
            counter.text = flow.Input.Trim().Length + "/12";
            submit.interactable = readFailed || flow.CanSubmit;
            buttonLabel.text = NicknameSetupText.Get(readFailed ? "retry" : "submit");
            progress.gameObject.SetActive(flow.Busy);
            progress.text = NicknameSetupText.Get(flow.State == NicknameSetupState.Checking ? "checking" : "saving");
            string key = flow.State == NicknameSetupState.Rejected ? "rejected" :
                flow.State == NicknameSetupState.SaveFailed || readFailed ? "connection" :
                InitialNicknameFlow.IsValid(flow.Input) ? "" : flow.Input.Trim().Length < 2 ? "short" : "invalid";
            hint.text = NicknameSetupText.Get(key);
            if (input.text != flow.Input) input.SetTextWithoutNotify(flow.Input);
        }
        private void Update()
        {
            flow?.Tick(Time.unscaledDeltaTime);
            if (overlay == null || !overlay.activeSelf) return;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                input.DeactivateInputField();
                if (input.touchScreenKeyboard != null) input.touchScreenKeyboard.active = false;
            }
            ApplyKeyboardViewport();
        }

        // Only this dedicated adaptive wrapper is code-owned. Authored card/child rects are never changed.
        private void ApplyKeyboardViewport()
        {
            var available = Screen.safeArea;
            if (TouchScreenKeyboard.visible)
            {
                float keyboardTop = TouchScreenKeyboard.area.yMax;
                if (keyboardTop <= 0) keyboardTop = Screen.height * 0.45f;
                float top = available.yMax;
                available.yMin = Mathf.Min(top - 1, Mathf.Max(available.yMin, keyboardTop));
            }
            if (available == lastAvailable) return;
            lastAvailable = available;
            safeViewport.anchorMin = new Vector2(available.xMin / Screen.width, available.yMin / Screen.height);
            safeViewport.anchorMax = new Vector2(available.xMax / Screen.width, available.yMax / Screen.height);
            safeViewport.offsetMin = safeViewport.offsetMax = Vector2.zero;
            Canvas.ForceUpdateCanvases();
            float scale = Mathf.Min(1f, safeViewport.rect.width * 0.9f / 900f);
            float fit = safeViewport.rect.height * 0.84f / 840f;
            scale = Mathf.Min(scale, Mathf.Max(0.8f, fit));
            scrollingContent.localScale = Vector3.one * scale;
            bool overflow = 840f * scale > safeViewport.rect.height;
            scroll.vertical = overflow;
            scrollingContent.anchoredPosition = Vector2.zero;
            if (overflow) scroll.verticalNormalizedPosition = 1f;
        }
    }
}
