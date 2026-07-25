using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice
{
    public sealed partial class ChaosDiceRuntimeUI
    {
        private const int DrawLevelMin = 1;
        private const float DrawLevelStepperSlideDuration = 0.25f;
        private const float DrawLevelStepperSlideDistance = 86f;

        private GameObject drawLevelStepperCollapsed;
        private GameObject drawLevelStepperPopover;
        private TextMeshProUGUI drawLevelValueText;
        private TextMeshProUGUI drawCostText;
        private Button drawLevelMinusButton;
        private Button drawLevelPlusButton;
        private Button drawLevelStepperCollapsedButton;
        private RectTransform drawLevelStepperRect;
        private RectTransform drawLevelStepperPopoverRect;
        private Coroutine drawLevelStepperAnimation;
        private Vector2 drawLevelStepperCollapsedPosition;
        private Vector2 drawLevelStepperExpandedPosition;
        private bool drawLevelStepperPositionsCached;
        private int drawTargetLevel = DrawLevelMin;
        private bool drawLevelStepperExpanded;

        private void AddDrawLevelStepper(Transform drawButton)
        {
            if (drawButton == null || FindChild(drawButton, "DrawLevelStepper") != null)
            {
                return;
            }

            var stepper = CreatePanel("DrawLevelStepper", drawButton, new Color(0f, 0f, 0f, 0f));
            var stepperRect = stepper.GetComponent<RectTransform>();
            stepperRect.anchorMin = new Vector2(0.5f, 1f);
            stepperRect.anchorMax = new Vector2(0.5f, 1f);
            stepperRect.pivot = new Vector2(0.5f, 0f);
            stepperRect.anchoredPosition = Vector2.zero;
            stepperRect.sizeDelta = new Vector2(340f, 110f);

            drawLevelStepperPopover = AddPixelPanel(stepper.transform, "Popover", 0f, 0f, 340f, 110f, Color.white, skin != null ? skin.InGameHudStepperPanelArrowDown : null);
            var popoverRect = drawLevelStepperPopover.GetComponent<RectTransform>();
            popoverRect.anchorMin = new Vector2(0.5f, 0f);
            popoverRect.anchorMax = new Vector2(0.5f, 0f);
            popoverRect.pivot = new Vector2(0.5f, 0f);
            popoverRect.anchoredPosition = Vector2.zero;

            MakePixelButton(drawLevelStepperPopover.transform, "DRAW_STEPPER_TOGGLE", string.Empty, 0f, 36f, 72f, 48f, new Color(1f, 1f, 1f, 0f), 1f, null, UiCommand.DrawStepperToggle);
            AddPixelText(drawLevelStepperPopover.transform, "DrawLevelLabel", "Lv", -135f, -18f, 48f, 56f, 26f, CreamText(), TextAlignmentOptions.Center);
            var minus = MakePixelButton(drawLevelStepperPopover.transform, "DRAW_LEVEL_MINUS", string.Empty, -57f, -18f, 70f, 70f, Color.white, 1f, skin != null ? skin.InGameHudStepperButtonMinus : null, UiCommand.DrawLevelStep, -1);
            drawLevelMinusButton = minus.GetComponent<Button>();
            drawLevelValueText = AddPixelText(drawLevelStepperPopover.transform, "DrawLevelValue", "1", 21f, -18f, 72f, 72f, 34f, CreamText(), TextAlignmentOptions.Center);
            var plus = MakePixelButton(drawLevelStepperPopover.transform, "DRAW_LEVEL_PLUS", string.Empty, 99f, -18f, 70f, 70f, Color.white, 1f, skin != null ? skin.InGameHudStepperButtonPlus : null, UiCommand.DrawLevelStep, 1);
            drawLevelPlusButton = plus.GetComponent<Button>();

            drawLevelStepperCollapsed = new GameObject("PopOverImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            drawLevelStepperCollapsed.transform.SetParent(stepper.transform, false);
            var collapsedRect = drawLevelStepperCollapsed.GetComponent<RectTransform>();
            collapsedRect.anchorMin = Vector2.zero;
            collapsedRect.anchorMax = Vector2.one;
            collapsedRect.pivot = new Vector2(0.5f, 0.5f);
            collapsedRect.anchoredPosition = Vector2.zero;
            collapsedRect.sizeDelta = Vector2.zero;
            var collapsedImage = drawLevelStepperCollapsed.GetComponent<Image>();
            collapsedImage.sprite = skin != null ? skin.InGameHudStepperPanelArrowUp : null;
            collapsedImage.color = Color.white;
            collapsedImage.preserveAspect = false;
            collapsedImage.raycastTarget = false;

            var collapsedButtonObject = new GameObject("Button", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            collapsedButtonObject.transform.SetParent(drawLevelStepperCollapsed.transform, false);
            var collapsedButtonRect = collapsedButtonObject.GetComponent<RectTransform>();
            collapsedButtonRect.anchorMin = new Vector2(0.5f, 0.5f);
            collapsedButtonRect.anchorMax = new Vector2(0.5f, 0.5f);
            collapsedButtonRect.pivot = new Vector2(0.5f, 0.5f);
            collapsedButtonRect.anchoredPosition = new Vector2(0f, 57.4261f);
            collapsedButtonRect.sizeDelta = new Vector2(160f, 49.2522f);
            var collapsedButtonImage = collapsedButtonObject.GetComponent<Image>();
            collapsedButtonImage.color = new Color(1f, 1f, 1f, 0.001f);
            collapsedButtonImage.raycastTarget = true;
            drawLevelStepperCollapsedButton = collapsedButtonObject.GetComponent<Button>();
            drawLevelStepperCollapsedButton.targetGraphic = collapsedButtonImage;

            CacheDrawLevelStepperPositions(stepperRect);
            drawLevelStepperPopoverRect = popoverRect;
            drawLevelStepperPopover.SetActive(false);
        }

        private void CacheDrawLevelStepperReferences()
        {
            var runRoot = runPanel != null ? runPanel.transform : null;
            var stepper = FindChild(runRoot, "DrawLevelStepper");
            if (stepper != null)
            {
                // DrawLevelStepper intentionally stays behind Buttons. At its collapsed
                // position only the top arrow protrudes above the action bar.
                var buttons = FindChild(runRoot, "Buttons");
                if (buttons != null && buttons.transform.parent == stepper.transform.parent
                    && stepper.transform.GetSiblingIndex() > buttons.transform.GetSiblingIndex())
                {
                    stepper.transform.SetSiblingIndex(buttons.transform.GetSiblingIndex());
                }

                var stepperImage = stepper.GetComponent<Image>();
                if (stepperImage != null)
                {
                    stepperImage.raycastTarget = false;
                }

                CacheDrawLevelStepperPositions(stepper.GetComponent<RectTransform>());
            }

            drawLevelStepperCollapsed = FindChild(stepper != null ? stepper.transform : null, "PopOverImage")
                ?? FindChild(stepper != null ? stepper.transform : null, "PopOverBtn")
                ?? FindChild(stepper != null ? stepper.transform : null, "DRAW_STEPPER_TOGGLE");
            drawLevelStepperPopover = FindChild(stepper != null ? stepper.transform : null, "Popover");
            drawLevelStepperPopoverRect = drawLevelStepperPopover != null ? drawLevelStepperPopover.GetComponent<RectTransform>() : null;
            if (drawLevelStepperCollapsed != null)
            {
                var collapsedImage = drawLevelStepperCollapsed.GetComponent<Image>();
                var collapsedButtonObject = FindChild(drawLevelStepperCollapsed.transform, "Button");
                if (collapsedButtonObject != null)
                {
                    if (collapsedImage != null)
                    {
                        collapsedImage.raycastTarget = false;
                    }

                    var buttonGraphic = collapsedButtonObject.GetComponent<Image>();
                    if (buttonGraphic == null)
                    {
                        buttonGraphic = collapsedButtonObject.AddComponent<Image>();
                    }

                    buttonGraphic.color = new Color(1f, 1f, 1f, 0.001f);
                    buttonGraphic.raycastTarget = true;
                    drawLevelStepperCollapsedButton = collapsedButtonObject.GetComponent<Button>();
                    if (drawLevelStepperCollapsedButton == null)
                    {
                        drawLevelStepperCollapsedButton = collapsedButtonObject.AddComponent<Button>();
                    }

                    drawLevelStepperCollapsedButton.targetGraphic = buttonGraphic;
                    SetUiCommand(collapsedButtonObject, UiCommand.DrawStepperToggle);
                }
                else
                {
                    drawLevelStepperCollapsedButton = drawLevelStepperCollapsed.GetComponent<Button>();
                    if (drawLevelStepperCollapsedButton == null)
                    {
                        drawLevelStepperCollapsedButton = drawLevelStepperCollapsed.AddComponent<Button>();
                    }

                    drawLevelStepperCollapsedButton.targetGraphic = drawLevelStepperCollapsed.GetComponent<Graphic>();
                    SetUiCommand(drawLevelStepperCollapsed, UiCommand.DrawStepperToggle);
                }

                drawLevelStepperCollapsed.transform.SetAsLastSibling();
            }

            drawLevelValueText = FindFirstLabel(FindChild(stepper != null ? stepper.transform : null, "DrawLevelValue"));
            var minus = FindChild(stepper != null ? stepper.transform : null, "DRAW_LEVEL_MINUS");
            drawLevelMinusButton = minus != null ? minus.GetComponent<Button>() : null;
            var plus = FindChild(stepper != null ? stepper.transform : null, "DRAW_LEVEL_PLUS");
            drawLevelPlusButton = plus != null ? plus.GetComponent<Button>() : null;
            drawCostText = FindFirstLabel(FindChild(runRoot, "DrawCostText"));
        }

        private void CacheDrawLevelStepperPositions(RectTransform stepperRect)
        {
            drawLevelStepperRect = stepperRect;
            if (drawLevelStepperRect == null || drawLevelStepperPositionsCached)
            {
                return;
            }

            drawLevelStepperCollapsedPosition = drawLevelStepperRect.anchoredPosition;
            drawLevelStepperExpandedPosition = drawLevelStepperCollapsedPosition + Vector2.up * DrawLevelStepperSlideDistance;
            drawLevelStepperPositionsCached = true;
        }

        private void ToggleDrawLevelStepper()
        {
            drawLevelStepperExpanded = !drawLevelStepperExpanded;
            if (!Application.isPlaying || !isActiveAndEnabled)
            {
                ApplyDrawLevelStepperVisibility();
                return;
            }

            if (drawLevelStepperAnimation != null)
            {
                StopCoroutine(drawLevelStepperAnimation);
            }

            drawLevelStepperAnimation = StartCoroutine(AnimateDrawLevelStepper(drawLevelStepperExpanded));
        }

        private void ApplyDrawLevelStepperVisibility()
        {
            if (drawLevelStepperAnimation != null)
            {
                return;
            }

            if (drawLevelStepperCollapsed != null)
            {
                drawLevelStepperCollapsed.SetActive(!drawLevelStepperExpanded);
            }

            if (drawLevelStepperPopover != null)
            {
                drawLevelStepperPopover.SetActive(drawLevelStepperExpanded);
            }

            if (drawLevelStepperRect != null && drawLevelStepperPositionsCached)
            {
                drawLevelStepperRect.anchoredPosition = drawLevelStepperExpanded
                    ? drawLevelStepperExpandedPosition
                    : drawLevelStepperCollapsedPosition;
            }

            if (drawLevelStepperPopoverRect != null)
            {
                drawLevelStepperPopoverRect.anchoredPosition = Vector2.zero;
            }
        }

        private IEnumerator AnimateDrawLevelStepper(bool expand)
        {
            if (drawLevelStepperCollapsed == null || drawLevelStepperPopover == null
                || drawLevelStepperRect == null || !drawLevelStepperPositionsCached)
            {
                drawLevelStepperAnimation = null;
                ApplyDrawLevelStepperVisibility();
                yield break;
            }

            if (expand)
            {
                drawLevelStepperCollapsed.SetActive(false);
                drawLevelStepperPopover.SetActive(true);
            }

            var startPosition = drawLevelStepperRect.anchoredPosition;
            var targetPosition = expand ? drawLevelStepperExpandedPosition : drawLevelStepperCollapsedPosition;
            var elapsed = 0f;
            while (elapsed < DrawLevelStepperSlideDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                var normalized = Mathf.Clamp01(elapsed / DrawLevelStepperSlideDuration);
                var eased = normalized * normalized * (3f - 2f * normalized);
                drawLevelStepperRect.anchoredPosition = Vector2.LerpUnclamped(startPosition, targetPosition, eased);
                yield return null;
            }

            drawLevelStepperRect.anchoredPosition = targetPosition;
            if (!expand)
            {
                drawLevelStepperPopover.SetActive(false);
                drawLevelStepperCollapsed.SetActive(true);
            }

            drawLevelStepperAnimation = null;
        }

        private void ChangeDrawTargetLevel(int delta)
        {
            var maxAffordableLevel = manager != null ? manager.GetMaxAffordableTowerRollLevel() : DrawLevelMin;
            drawTargetLevel = Mathf.Clamp(drawTargetLevel + delta, DrawLevelMin, maxAffordableLevel);
            RefreshDrawLevelStepper();
        }

        private void RollTowerAtSelectedLevel()
        {
            if (manager != null)
            {
                GameLoopRequestBus.RequestRollTowerAtLevel(drawTargetLevel);
            }
        }

        private void RefreshDrawLevelStepper()
        {
            if (manager == null || manager.Economy == null)
            {
                return;
            }

            var maxAffordableLevel = manager.GetMaxAffordableTowerRollLevel();
            drawTargetLevel = Mathf.Clamp(drawTargetLevel, DrawLevelMin, maxAffordableLevel);
            if (drawLevelValueText != null)
            {
                drawLevelValueText.text = drawTargetLevel.ToString();
            }

            if (drawCostText != null)
            {
                drawCostText.text = manager.GetTowerRollCostForLevel(drawTargetLevel).ToString();
            }

            if (drawLevelMinusButton != null)
            {
                drawLevelMinusButton.interactable = drawTargetLevel > DrawLevelMin;
            }

            if (drawLevelPlusButton != null)
            {
                drawLevelPlusButton.interactable = drawTargetLevel < maxAffordableLevel;
            }

            ApplyDrawLevelStepperVisibility();
        }
    }
}
