using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using ChaosDice.UI;
using static ChaosDice.ChaosDiceUGUIHelpers;


namespace ChaosDice
{
    /// <summary>
    /// 츄르 재화 UI(로비 칩·낮잠 팝오버·시작 버튼 상태).
    /// ChaosDiceRuntimeUI가 소유·생성한다. MonoBehaviour가 아니다.
    /// </summary>
    internal sealed class ChuruScreen
    {
        private readonly ChaosDiceUiSkin skin;
        private readonly Canvas canvas;
        private readonly System.Func<bool> isChuruUiVisible;
        private readonly System.Func<string> currentCommanderName;
        private readonly System.Action<bool> applyStartButtonState;

        private readonly List<TextMeshProUGUI> lobbyChuruAmountLabels = new List<TextMeshProUGUI>(2);
        private readonly List<TextMeshProUGUI> lobbyChuruTimerLabels = new List<TextMeshProUGUI>(2);


        private GameObject churuNapPopover;
        private TextMeshProUGUI churuNapTitle;
        private TextMeshProUGUI churuNapTimer;
        private bool churuUiReferencesCached;
        private bool churuNapPopoverShownThisSession;
        private float nextChuruUiTickAt;

        internal ChuruScreen(
            ChaosDiceUiSkin skin,
            Canvas canvas,
            System.Func<bool> isChuruUiVisible,
            System.Func<string> currentCommanderName,
            System.Action<bool> applyStartButtonState)
        {
            this.skin = skin;
            this.canvas = canvas;
            this.isChuruUiVisible = isChuruUiVisible;
            this.currentCommanderName = currentCommanderName;
            this.applyStartButtonState = applyStartButtonState;
        }

        internal void CacheChuruUiReferences()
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


        internal void InvalidateChuruUiReferenceCache()
        {
            churuUiReferencesCached = false;
            CacheChuruUiReferences();
        }

        internal void RefreshLobbyChuruAmountLabels()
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
            return string.Format("{0}:{1:00}", seconds / 60, seconds % 60);
        }

        internal void UpdateChuruUi()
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

            if (!isChuruUiVisible() || Time.unscaledTime < nextChuruUiTickAt)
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

        internal void RefreshChuruStartButtonVisuals()
        {
            var canStart = ChuruWallet.Balance >= ChuruConfig.RunCost;
            applyStartButtonState(canStart);
        }
        internal void BindChuruNapPopoverActions()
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

        internal void ShowChuruNapPopover()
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
            var commanderNameValue = currentCommanderName();
            if (churuNapTitle != null)
            {
                churuNapTitle.text = commanderNameValue + SubjectParticle(commanderNameValue) + " 낮잠 자는 중";
            }

            var seconds = ChuruWallet.SecondsToNextChuru();
            var minutes = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(0, seconds) / 60f));
            if (churuNapTimer != null)
            {
                churuNapTimer.text = minutes + "분 후 일어나요";
            }

            churuNapPopover.SetActive(true);
        }

        internal void HideChuruNapPopover()
        {
            if (churuNapPopover != null)
            {
                churuNapPopover.SetActive(false);
            }
        }

        private GameObject FindLobbyTopBar(Transform screenRoot)
        {
            return FindChild(screenRoot, "TopResourceBar") ?? FindChild(screenRoot, "TopNavBar");
        }

        private void ConfigureLobbyChuruChip(GameObject slot)
        {
            if (slot == null)
            {
                return;
            }

            Place(slot.GetComponent<RectTransform>(), -120f, 0f, 240f, 92f);
            var background = slot.GetComponent<Image>();
            if (background != null)
            {
                background.sprite = null;
                background.color = Color.clear;
                background.raycastTarget = false;
            }

            var iconObject = FindChild(slot.transform, "ChuruIcon");
            if (iconObject != null)
            {
                Place(iconObject.GetComponent<RectTransform>(), -78f, 14f, 48f, 48f);
                var icon = iconObject.GetComponent<Image>();
                if (icon != null)
                {
                    icon.sprite = skin != null ? skin.IconChuru : null;
                    icon.color = Color.white;
                    icon.preserveAspect = true;
                    icon.raycastTarget = false;
                    iconObject.SetActive(icon.sprite != null);
                }
            }

            ConfigureLobbyChuruText(
                FindChild(slot.transform, "LobbyChuruAmount"),
                26f,
                14f,
                150f,
                44f,
                30f,
                ChaosDiceUiPalette.TextBody);
            ConfigureLobbyChuruText(
                FindChild(slot.transform, "LobbyChuruTimer"),
                0f,
                -28f,
                200f,
                30f,
                22f,
                ChaosDiceUiPalette.TextSecondary);
        }

        private static void ConfigureLobbyChuruText(
            GameObject holder,
            float x,
            float y,
            float width,
            float height,
            float fontSize,
            Color color)
        {
            if (holder == null)
            {
                return;
            }

            Place(holder.GetComponent<RectTransform>(), x, y, width, height);
            var label = FindFirstLabel(holder);
            if (label != null)
            {
                label.fontSize = fontSize;
                label.fontSizeMax = fontSize;
                label.color = color;
                label.alignment = TextAlignmentOptions.Center;
                label.raycastTarget = false;
            }

            var holderGraphic = holder.GetComponent<Graphic>();
            if (holderGraphic != null)
            {
                holderGraphic.raycastTarget = false;
            }
        }

        private static bool SetProfileElementGeometry(
            Transform profile,
            string objectName,
            float x,
            float y,
            float width,
            float height)
        {
            var target = FindChild(profile, objectName);
            var rect = target != null ? target.GetComponent<RectTransform>() : null;
            if (rect == null)
            {
                return false;
            }

            var position = new Vector2(x, y);
            var size = new Vector2(width, height);
            if (rect.anchoredPosition == position && rect.sizeDelta == size)
            {
                return false;
            }

            Place(rect, x, y, width, height);
            return true;
        }
    }
}
