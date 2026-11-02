using BigInteger = System.Numerics.BigInteger;
using ChaosDice.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static ChaosDice.ChaosDiceUGUIHelpers;

namespace ChaosDice
{
    internal sealed partial class TowerUpgradeScreen
    {
        private readonly ChaosDiceUiSkin skin;
        private readonly GameLoopManager manager;
        private readonly System.Func<GameObject> runPanelAccessor;
        private readonly System.Func<Transform> hostTransformAccessor;
        private readonly System.Func<string, Sprite> abilityIconSprite;

        private GameObject runPanel => runPanelAccessor?.Invoke();
        private Transform transform => hostTransformAccessor?.Invoke();

        internal TowerUpgradeScreen(
            ChaosDiceUiSkin skin,
            GameLoopManager manager,
            System.Func<GameObject> runPanelAccessor,
            System.Func<Transform> hostTransformAccessor,
            System.Func<string, Sprite> abilityIconSprite)
        {
            this.skin = skin;
            this.manager = manager;
            this.runPanelAccessor = runPanelAccessor;
            this.hostTransformAccessor = hostTransformAccessor;
            this.abilityIconSprite = abilityIconSprite;
        }

        private Sprite AbilityIconSprite(string key)
        {
            return abilityIconSprite?.Invoke(key);
        }

        private GameObject towerUpgradeSellRoot;
        private GameObject towerUpgradeSellBackdrop;
        private GameObject towerUpgradeSellButton;
        private TextMeshProUGUI towerUpgradeSellButtonText;
        private Image towerUpgradeSellPortraitBackground;
        private Image towerUpgradeSellPortrait;
        private TextMeshProUGUI towerUpgradeSellSubtitle;
        private TextMeshProUGUI towerUpgradeSellInvestedValue;
        private TextMeshProUGUI towerUpgradeSellRefundValue;
        private TextMeshProUGUI towerUpgradeSellLossValue;
        private TextMeshProUGUI towerUpgradeSellWarning;
        private GameObject towerUpgradeSellConfirmButton;

        private void EnsureTowerUpgradeSellUiForEditor(Transform sheet)
        {
            if (sheet == null) return;

            var quoting = FindChild(sheet, "Quoting");
            var summary = quoting != null ? FindChild(quoting.transform, "TowerSummarySection") : null;
            if (summary == null)
            {
                Debug.LogError("TowerUpgradeOverlay sell UI setup failed: Quoting/TowerSummarySection path is missing.");
                return;
            }

            var status = FindChild(summary.transform, "TowerStatus");
            var statusRect = status != null ? status.GetComponent<RectTransform>() : null;
            if (statusRect != null)
            {
                statusRect.sizeDelta = new Vector2(380f, statusRect.sizeDelta.y);
            }

            towerUpgradeSellButton = FindChild(summary.transform, "SellButton");
            if (towerUpgradeSellButton == null)
            {
                CreateTowerUpgradeSellButton(summary.transform);
            }
            else
            {
                var rect = towerUpgradeSellButton.GetComponent<RectTransform>();
                if (rect != null) Place(rect, 380f, -105f, 240f, 88f);
                var image = towerUpgradeSellButton.GetComponent<Image>();
                if (image != null) image.color = ChaosDiceUiPalette.BtnSecondary;
                var button = towerUpgradeSellButton.GetComponent<Button>() ?? towerUpgradeSellButton.AddComponent<Button>();
                button.targetGraphic = image;
                SetUiCommand(towerUpgradeSellButton, UiCommand.UpgradeSell);
                towerUpgradeSellButtonText = FindFirstLabel(towerUpgradeSellButton);
                if (towerUpgradeSellButtonText != null) towerUpgradeSellButtonText.color = ChaosDiceUiPalette.Ink;
            }

            towerUpgradeSellRoot = FindChild(sheet, "Selling");
            if (towerUpgradeSellRoot == null)
            {
                BuildSellRoot(sheet);
            }

            EnsureTowerUpgradeSellBackdrop();
            CacheTowerUpgradeSellReferences(sheet);

            var playField = FindChild(transform, "PlayField");
            var removeZone = playField != null ? FindChild(playField.transform, "REMOVE_ZONE") : FindChild(transform, "REMOVE_ZONE");
            if (removeZone != null) DestroyUiObject(removeZone);
        }

        private void CreateTowerUpgradeSellButton(Transform summary)
        {
            towerUpgradeSellButton = MakePixelButton(
                summary,
                "SellButton",
                "\uD310\uB9E4 0",
                380f,
                -105f,
                240f,
                88f,
                ChaosDiceUiPalette.BtnSecondary,
                36,
                ChaosVisuals.CircleSprite,
                UiCommand.UpgradeSell).gameObject;
            var buttonImage = towerUpgradeSellButton.GetComponent<Image>();
            if (buttonImage != null) buttonImage.color = ChaosDiceUiPalette.BtnSecondary;
            AddBorder(towerUpgradeSellButton, ChaosDiceUiPalette.Ink, 4f);
            towerUpgradeSellButtonText = FindFirstLabel(towerUpgradeSellButton);
            if (towerUpgradeSellButtonText != null) towerUpgradeSellButtonText.color = ChaosDiceUiPalette.Ink;
        }

        private void EnsureTowerUpgradeSellBackdrop()
        {
            if (towerUpgradeOverlay == null) return;
            towerUpgradeSellBackdrop = FindChild(towerUpgradeOverlay.transform, "SellingBackdrop");
            if (towerUpgradeSellBackdrop == null)
            {
                towerUpgradeSellBackdrop = new GameObject(
                    "SellingBackdrop",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image),
                    typeof(Button));
                towerUpgradeSellBackdrop.transform.SetParent(towerUpgradeOverlay.transform, false);
                Stretch(towerUpgradeSellBackdrop.GetComponent<RectTransform>());
                var image = towerUpgradeSellBackdrop.GetComponent<Image>();
                image.color = Color.clear;
                image.raycastTarget = true;
                var button = towerUpgradeSellBackdrop.GetComponent<Button>();
                button.targetGraphic = image;
                button.transition = Selectable.Transition.None;
                SetUiCommand(towerUpgradeSellBackdrop, UiCommand.UpgradeSellCancel);
            }
            towerUpgradeSellBackdrop.transform.SetAsFirstSibling();
            towerUpgradeSellBackdrop.SetActive(false);
        }

        private void BuildSellRoot(Transform sheet)
        {
            towerUpgradeSellRoot = AddPixelPanel(sheet, "Selling", 0f, 0f, 1080f, 1232f, Color.clear, null);
            towerUpgradeSellRoot.GetComponent<Image>().raycastTarget = false;
            var root = towerUpgradeSellRoot.transform;

            var handle = AddPixelPanel(root, "StateDragHandle", 0f, 580f, 160f, 20f, ChaosDiceUiPalette.BtnSecondary, ChaosVisuals.CircleSprite);
            handle.GetComponent<Image>().raycastTarget = false;

            var portraitRoot = AddPixelPanel(root, "TowerPortrait", -415f, 499f, 170f, 170f, ChaosDiceUiPalette.PanelSunken, ChaosVisuals.CircleSprite);
            portraitRoot.GetComponent<Image>().raycastTarget = false;
            AddBorder(portraitRoot, ChaosDiceUiPalette.Ink, 6f);
            towerUpgradeSellPortraitBackground = portraitRoot.GetComponent<Image>();
            towerUpgradeSellPortrait = AddPixelImage(portraitRoot.transform, "PortraitImage", null, 0f, 0f, 150f, 150f, Color.white, true);
            towerUpgradeSellPortrait.raycastTarget = false;
            towerUpgradeSellPortrait.gameObject.SetActive(false);

            AddPixelText(root, "SheetTitle", "SELL THIS TOWER?", 40f, 515f, 620f, 60f, 56, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Left);
            towerUpgradeSellSubtitle = AddPixelText(root, "SheetSubtitle", string.Empty, -120f, 451f, 300f, 44f, 36, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Left);

            var summary = AddPixelPanel(root, "SellSummary", 0f, 138f, 760f, 384f, ChaosDiceUiPalette.PanelSunken, null);
            summary.GetComponent<Image>().raycastTarget = false;
            AddBorder(summary, ChaosDiceUiPalette.Ink, 6f);
            towerUpgradeSellInvestedValue = AddTowerUpgradeSellSummaryRow(summary.transform, "Row_Invested", "INVESTED", 130f);
            towerUpgradeSellRefundValue = AddTowerUpgradeSellSummaryRow(summary.transform, "Row_Refund", "REFUND", 30f);
            var divider = AddPixelPanel(summary.transform, "Divider", 0f, -26f, 712f, 3f, ChaosDiceUiPalette.Ink, null);
            divider.GetComponent<Image>().raycastTarget = false;
            towerUpgradeSellLossValue = AddTowerUpgradeSellSummaryRow(summary.transform, "Row_Loss", "LOSS", -82f);
            var lossLabel = FindFirstLabel(FindChild(FindChild(summary.transform, "Row_Loss").transform, "Label"));
            if (lossLabel != null) lossLabel.color = ChaosDiceUiPalette.TextSecondary;
            if (towerUpgradeSellLossValue != null) towerUpgradeSellLossValue.color = ChaosDiceUiPalette.TextSecondary;

            towerUpgradeSellWarning = AddPixelText(root, "SellWarning", "UPGRADE TIERS AND BRANCHES WILL BE LOST", 0f, -115f, 1000f, 34f, 28, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Center);
            var cancel = MakePixelButton(root, "Btn_CancelSell", "CANCEL", -260f, -493f, 480f, 160f, ChaosDiceUiPalette.BtnSecondary, 64, null, UiCommand.UpgradeSellCancel).gameObject;
            var cancelText = FindFirstLabel(cancel);
            if (cancelText != null) cancelText.color = ChaosDiceUiPalette.Ink;
            towerUpgradeSellConfirmButton = MakePixelButton(root, "Btn_ConfirmSell", "CONFIRM SELL", 260f, -493f, 480f, 160f, ChaosDiceUiPalette.Red, 64, null, UiCommand.UpgradeSellConfirm).gameObject;
            var confirmText = FindFirstLabel(towerUpgradeSellConfirmButton);
            if (confirmText != null) confirmText.color = ChaosDiceUiPalette.TextOnDark;
            towerUpgradeSellRoot.SetActive(false);
        }

        private TextMeshProUGUI AddTowerUpgradeSellSummaryRow(Transform parent, string name, string label, float y)
        {
            var row = AddPixelPanel(parent, name, 0f, y, 712f, 100f, Color.clear, null);
            row.GetComponent<Image>().raycastTarget = false;
            AddPixelText(row.transform, "Label", label, -202f, 0f, 260f, 72f, 40, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Left);
            var coin = AddPixelImage(
                row.transform,
                "Coin",
                skin != null && skin.TowerUpgradeCoin != null ? skin.TowerUpgradeCoin : skin != null ? skin.InGameHudGoldIcon : null,
                172f,
                0f,
                44f,
                44f,
                Color.white,
                true);
            coin.raycastTarget = false;
            coin.gameObject.SetActive(coin.sprite != null);
            return AddPixelText(row.transform, "Value", string.Empty, 262f, 0f, 140f, 72f, 44, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Right);
        }

        private void CacheTowerUpgradeSellReferences(Transform sheet)
        {
            if (sheet == null) return;
            towerUpgradeSellRoot = FindChild(sheet, "Selling");
            towerUpgradeSellBackdrop = towerUpgradeOverlay != null ? FindChild(towerUpgradeOverlay.transform, "SellingBackdrop") : null;

            var quoting = FindChild(sheet, "Quoting");
            towerUpgradeSellButton = quoting != null ? FindChild(quoting.transform, "SellButton") : null;
            towerUpgradeSellButtonText = towerUpgradeSellButton != null ? FindFirstLabel(towerUpgradeSellButton) : null;
            if (towerUpgradeSellRoot == null) return;

            var portraitRoot = FindChild(towerUpgradeSellRoot.transform, "TowerPortrait");
            towerUpgradeSellPortraitBackground = portraitRoot != null ? portraitRoot.GetComponent<Image>() : null;
            towerUpgradeSellPortrait = portraitRoot != null ? FindChild(portraitRoot.transform, "PortraitImage")?.GetComponent<Image>() : null;
            towerUpgradeSellSubtitle = FindFirstLabel(FindChild(towerUpgradeSellRoot.transform, "SheetSubtitle"));
            towerUpgradeSellInvestedValue = FindFirstLabel(FindChild(towerUpgradeSellRoot.transform, "Row_Invested") != null
                ? FindChild(FindChild(towerUpgradeSellRoot.transform, "Row_Invested").transform, "Value")
                : null);
            towerUpgradeSellRefundValue = FindFirstLabel(FindChild(towerUpgradeSellRoot.transform, "Row_Refund") != null
                ? FindChild(FindChild(towerUpgradeSellRoot.transform, "Row_Refund").transform, "Value")
                : null);
            towerUpgradeSellLossValue = FindFirstLabel(FindChild(towerUpgradeSellRoot.transform, "Row_Loss") != null
                ? FindChild(FindChild(towerUpgradeSellRoot.transform, "Row_Loss").transform, "Value")
                : null);
            towerUpgradeSellWarning = FindFirstLabel(FindChild(towerUpgradeSellRoot.transform, "SellWarning"));
            towerUpgradeSellConfirmButton = FindChild(towerUpgradeSellRoot.transform, "Btn_ConfirmSell");
        }

        private void RefreshUpgradeSell(TowerInstance tower, TowerDefinition definition)
                {
                    var invested = BigInteger.Max(0, tower.TotalInvested);
                    manager.GetTowerRollCost();
                    var refund = manager.Board.GetSellRefund(tower);
                    var loss = BigInteger.Max(0, invested - refund);

                    var confirmButton = towerUpgradeSellConfirmButton != null
                        ? towerUpgradeSellConfirmButton.GetComponent<Button>()
                        : null;
                    if (confirmButton != null) confirmButton.interactable = true;

                    if (towerUpgradeSellSubtitle != null) towerUpgradeSellSubtitle.text = $"Slot {tower.Slot + 1} - Tier {tower.Tier}";
                    if (towerUpgradeSellInvestedValue != null) towerUpgradeSellInvestedValue.text = $"{invested:N0}";
                    if (towerUpgradeSellRefundValue != null) towerUpgradeSellRefundValue.text = $"{refund:N0}";
                    if (towerUpgradeSellLossValue != null) towerUpgradeSellLossValue.text = $"-{loss:N0}";
                    if (towerUpgradeSellWarning != null) towerUpgradeSellWarning.text = "Upgrade tiers and selected branches cannot be undone";

                    if (towerUpgradeSellPortraitBackground != null)
                    {
                        towerUpgradeSellPortraitBackground.color = new Color(definition.Color.r, definition.Color.g, definition.Color.b, 1f);
                    }
                    if (towerUpgradeSellPortrait != null)
                    {
                        var portraitSprite = GetTowerUpgradePortrait(tower.Faction);
                        towerUpgradeSellPortrait.sprite = portraitSprite;
                        towerUpgradeSellPortrait.color = Color.white;
                        towerUpgradeSellPortrait.gameObject.SetActive(portraitSprite != null);
                    }
                }

        private void RefreshTowerUpgradeSellQuote(TowerInstance tower)
        {
            if (towerUpgradeSellButton == null || towerUpgradeSellButtonText == null) return;
            towerUpgradeSellButton.SetActive(true);
            manager.GetTowerRollCost();
            towerUpgradeSellButtonText.text = FormatSellQuote(manager.Board.GetSellRefund(tower));
            var button = towerUpgradeSellButton.GetComponent<Button>();
            if (button != null) button.interactable = true;
        }

        internal void UpdateTowerUpgradeSellInput()
        {
            if (manager == null || manager.Upgrades == null || manager.Upgrades.Phase != UpgradePhase.Selling) return;
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                GameLoopRequestBus.RequestUpgradeSellCancel();
            }
        }
    }
}
