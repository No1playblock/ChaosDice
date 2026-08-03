using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using ChaosDice.UI;


namespace ChaosDice
{
    public sealed partial class ChaosDiceRuntimeUI
    {
        private readonly List<TextMeshProUGUI> lobbyChuruAmountLabels = new List<TextMeshProUGUI>(2);
        private readonly List<TextMeshProUGUI> lobbyChuruTimerLabels = new List<TextMeshProUGUI>(2);
        private readonly Dictionary<Button, string> churuReadyButtonLabels = new Dictionary<Button, string>();
        private readonly Dictionary<Button, Color> churuReadyButtonColors = new Dictionary<Button, Color>();
        private readonly Dictionary<Button, Color> churuReadyButtonLabelColors = new Dictionary<Button, Color>();


        private GameObject churuNapPopover;
        private TextMeshProUGUI churuNapTitle;
        private TextMeshProUGUI churuNapTimer;
        private bool churuUiReferencesCached;
        private bool churuNapPopoverShownThisSession;
        private float nextChuruUiTickAt;

        private void CacheChuruUiReferences()
        {
            if (canvas == null)
            {
                return;
            }

            if (!churuUiReferencesCached)
            {
                lobbyChuruAmountLabels.Clear();
                lobbyChuruTimerLabels.Clear();
                var markers = canvas.GetComponentsInChildren<RectTransform>(true);
                for (var i = 0; i < markers.Length; i++)
                {
                    var marker = markers[i];
                    if (marker == null)
                    {
                        continue;
                    }

                    List<TextMeshProUGUI> target;
                    if (marker.name == "LobbyChuruAmount")
                    {
                        target = lobbyChuruAmountLabels;
                    }
                    else if (marker.name == "LobbyChuruTimer")
                    {
                        target = lobbyChuruTimerLabels;
                    }
                    else
                    {
                        continue;
                    }

                    var label = FindAuthoredChuruLabel(marker);
                    if (label != null && !target.Contains(label))
                    {
                        target.Add(label);
                    }
                }

                churuUiReferencesCached = true;
            }

            churuNapPopover = FindChild(canvas.transform, "ChuruNapPopover");
            churuNapTitle = FindFirstLabel(FindChild(churuNapPopover != null ? churuNapPopover.transform : null, "NapTitle"));
            churuNapTimer = FindFirstLabel(FindChild(churuNapPopover != null ? churuNapPopover.transform : null, "NapTimer"));
        }

        private static TextMeshProUGUI FindAuthoredChuruLabel(RectTransform marker)
        {
            var label = marker.GetComponent<TextMeshProUGUI>();
            if (label == null)
            {
                label = marker.GetComponentInChildren<TextMeshProUGUI>(true);
            }

            if (label != null || marker.parent == null)
            {
                return label;
            }

            // The hand-authored main-lobby hierarchy uses an empty named marker followed by its TMP Label sibling.
            var siblingIndex = marker.GetSiblingIndex() + 1;
            if (siblingIndex >= marker.parent.childCount)
            {
                return null;
            }

            var sibling = marker.parent.GetChild(siblingIndex);
            return sibling.name == "Label" ? sibling.GetComponent<TextMeshProUGUI>() : null;
        }


        private void InvalidateChuruUiReferenceCache()
        {
            churuUiReferencesCached = false;
            CacheChuruUiReferences();
        }

        private void RefreshLobbyChuruAmountLabels()
        {
            CacheChuruUiReferences();
            var value = FormatChuruBalance(ChuruWallet.Balance);
            var seconds = ChuruWallet.SecondsToNextChuru();
            var timerValue = seconds >= 0 ? FormatChuruTimer(seconds) : string.Empty;

            for (var i = 0; i < lobbyChuruAmountLabels.Count; i++)
            {
                if (lobbyChuruAmountLabels[i] != null)
                {
                    lobbyChuruAmountLabels[i].text = value;
                }
            }

            for (var i = 0; i < lobbyChuruTimerLabels.Count; i++)
            {
                if (lobbyChuruTimerLabels[i] != null)
                {
                    lobbyChuruTimerLabels[i].text = timerValue;
                }
            }
        }

        private static string FormatChuruBalance(int balance)
        {
            return Mathf.Max(0, balance) + "/" + ChuruConfig.Max;
        }

        private static string FormatChuruTimer(int seconds)
        {
            seconds = Mathf.Max(0, seconds);
            return string.Format("△ {0}:{1:00}", seconds / 60, seconds % 60);
        }

        private void UpdateChuruUi()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            if (churuNapPopover != null
                && churuNapPopover.activeInHierarchy
                && Keyboard.current != null
                && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                HideChuruNapPopover();
            }

            var mainLobbyVisible = commanderPanel != null && commanderPanel.activeInHierarchy;
            var commanderUpgradeVisible = commanderUpgradePanel != null && commanderUpgradePanel.activeInHierarchy;
            if ((!mainLobbyVisible && !commanderUpgradeVisible)
                || Time.unscaledTime < nextChuruUiTickAt)
            {
                return;
            }

            nextChuruUiTickAt = Time.unscaledTime + 1f;
            if (ChuruWallet.SecondsToNextChuru() <= 0 && ChuruWallet.NextRegenAt.HasValue)
            {
                ChuruWallet.Settle();
            }

            RefreshLobbyChuruAmountLabels();
        }

        private void CacheChuruReadyButtonState(Button button)
        {
            if (button == null)
            {
                return;
            }

            if (!churuReadyButtonColors.ContainsKey(button))
            {
                churuReadyButtonColors.Add(
                    button,
                    button.targetGraphic != null ? button.targetGraphic.color : Color.white);
            }

            if (!churuReadyButtonLabels.ContainsKey(button))
            {
                var label = FindFirstLabel(button.gameObject);
                churuReadyButtonLabels.Add(button, label != null ? label.text : string.Empty);
            }

            if (!churuReadyButtonLabelColors.ContainsKey(button))
            {
                var label = FindFirstLabel(button.gameObject);
                churuReadyButtonLabelColors.Add(button, label != null ? label.color : Color.white);
            }

        }

        private void RefreshChuruStartButtonVisuals()
        {
            var index = (int)UiCommand.StartRun;
            if (index <= 0 || index >= buttonsByCommand.Length)
            {
                return;
            }

            var buttons = buttonsByCommand[index];
            if (buttons == null)
            {
                return;
            }

            var canStart = ChuruWallet.Balance >= ChuruConfig.RunCost;
            for (var i = 0; i < buttons.Count; i++)
            {
                var button = buttons[i];
                if (button == null)
                {
                    continue;
                }

                CacheChuruReadyButtonState(button);
                button.interactable = true;
                if (button.targetGraphic != null)
                {
                    button.targetGraphic.color = canStart
                        ? churuReadyButtonColors[button]
                        : ChaosDiceUiPalette.BtnDisabled;
                }

                var label = FindFirstLabel(button.gameObject);
                if (label != null)
                {
                    label.text = canStart ? churuReadyButtonLabels[button] : "회복 중";
                    label.color = canStart ? churuReadyButtonLabelColors[button] : ChaosDiceUiPalette.TextDisabled;
                }
            }
        }
        private void BindChuruNapPopoverActions()
        {
            CacheChuruUiReferences();
            if (churuNapPopover == null)
            {
                return;
            }

            var background = churuNapPopover.GetComponent<Button>();
            if (background != null)
            {
                background.onClick.RemoveAllListeners();
                background.onClick.AddListener(HideChuruNapPopover);
            }
        }

        private void ShowChuruNapPopover()
        {
            if (churuNapPopoverShownThisSession)
            {
                return;
            }

            CacheChuruUiReferences();
            if (churuNapPopover == null)
            {
                return;
            }

            churuNapPopoverShownThisSession = true;
            var profiles = GetCommanderProfiles();
            var commanderNameValue = profiles != null && profiles.Length > 0
                ? profiles[Mathf.Clamp(selectedCommanderIndex, 0, profiles.Length - 1)].DisplayName
                : "커맨더";
            if (churuNapTitle != null)
            {
                churuNapTitle.text = commanderNameValue + "이가 낮잠 자는 중";
            }

            var seconds = ChuruWallet.SecondsToNextChuru();
            var minutes = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(0, seconds) / 60f));
            if (churuNapTimer != null)
            {
                churuNapTimer.text = minutes + "분 후 일어나요";
            }

            churuNapPopover.SetActive(true);
            churuNapPopover.transform.SetAsLastSibling();
        }

        private void HideChuruNapPopover()
        {
            if (churuNapPopover != null)
            {
                churuNapPopover.SetActive(false);
            }
        }
    }
}
