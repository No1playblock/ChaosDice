using ChaosDice.UI;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ChaosDice.ChaosDiceUiKit;

namespace ChaosDice
{
    public sealed partial class ChaosDiceRuntimeUI
    {

        private void OpenMockupDiceOverlay()
        {
            var gold = GetAvailableGold();
            SelectDiceStake(gold >= 320 ? 320 : Mathf.Min(gold, 20));
            RollDicePreview();
            SetVisible(mockupDiceOverlayPanel, true);
        }

        private void ConfirmMockupDiceOverlay()
        {
            if (manager != null)
            {
                ShowGamble(GameLoopRequestBus.RequestGamble(selectedDiceStake));
            }

            SetVisible(mockupDiceOverlayPanel, false);
        }

        private void SelectDiceStake(int stake)
        {
            var gold = GetAvailableGold();
            selectedDiceStake = Mathf.Clamp(stake, 1, Mathf.Max(1, gold));
            SetFirstLabelText("BetAmount", $"\uBCA0\uD305  {selectedDiceStake}");
            SetFirstLabelText("Gold", $"\uBCF4\uC720 \uACE8\uB4DC: {gold:N0}");
            SetFirstLabelText("Expected", $"\uC608\uC0C1 \uC815\uC0B0: {selectedDiceStake:N0} x 1.0 = {selectedDiceStake:N0} (+/-0)");
        }

        private void RollDicePreview()
        {
            if (mockupDiceOverlayPanel == null || skin == null)
            {
                return;
            }

            var strip = FindChild(mockupDiceOverlayPanel.transform, "DiceStrip");
            if (strip == null)
            {
                return;
            }

            var images = strip.GetComponentsInChildren<Image>(true);
            for (var i = 0; i < images.Length; i++)
            {
                var face = Random.Range(1, 7);
                images[i].sprite = skin.GetDiceSprite(face, i == 0 || i == 3);
                images[i].color = Color.white;
                images[i].enabled = images[i].sprite != null;
            }
        }

        private GameObject CreateDiceOverlayMockup(Transform parent)
        {
            var overlay = CreateDimOverlay("MockupDiceOverlay", parent);
            var card = CreateCreamCard("DiceCard", overlay.transform, new Vector2(0.10f, 0.08f), new Vector2(0.90f, 0.93f));
            AddAnchoredLabel(card.transform, "Title", "야추 타임!", new Vector2(0.16f, 0.90f), new Vector2(0.84f, 0.99f), 54, TextAlignmentOptions.Center, InkText());
            MakeMockupButton(card.transform, "CLOSE", "X", new Vector2(0.86f, 0.90f), new Vector2(0.96f, 0.99f), OrangeButton(), UiCommand.CloseOverlay);
            AddAnchoredLabel(card.transform, "StepBet", "1. 베팅액 선택", new Vector2(0.08f, 0.82f), new Vector2(0.92f, 0.88f), 32, TextAlignmentOptions.Center, InkText());
            AddAnchoredLabel(card.transform, "Gold", "보유 골드: 100", new Vector2(0.18f, 0.76f), new Vector2(0.82f, 0.82f), 26, TextAlignmentOptions.Center, InkText());
            MakeMockupButton(card.transform, "MIN", "최소", new Vector2(0.16f, 0.70f), new Vector2(0.38f, 0.76f), CreamButton(), UiCommand.StakeMin);
            MakeMockupButton(card.transform, "HALF", "1/2", new Vector2(0.40f, 0.70f), new Vector2(0.60f, 0.76f), CreamButton(), UiCommand.StakeHalf);
            MakeMockupButton(card.transform, "ALLIN", "올인", new Vector2(0.62f, 0.70f), new Vector2(0.84f, 0.76f), OrangeButton(), UiCommand.StakeAll);
            AddAnchoredLabel(card.transform, "BetAmount", "베팅  320", new Vector2(0.28f, 0.62f), new Vector2(0.72f, 0.69f), 34, TextAlignmentOptions.Center, InkText());
            AddAnchoredLabel(card.transform, "StepDice", "2. 주사위 굴리기 (무료 2회)", new Vector2(0.08f, 0.56f), new Vector2(0.92f, 0.62f), 32, TextAlignmentOptions.Center, InkText());
            AddDiceStrip(card.transform);
            AddPayoutTable(card.transform);
            AddAnchoredLabel(card.transform, "Expected", "예상 정산: 320 x 1.0 = 320 (+/-0)", new Vector2(0.10f, 0.14f), new Vector2(0.90f, 0.20f), 27, TextAlignmentOptions.Center, new Color(0.28f, 0.49f, 0.19f));
            MakeMockupButton(card.transform, "ROLL", "굴리기 (2)", new Vector2(0.08f, 0.03f), new Vector2(0.48f, 0.12f), new Color(0.12f, 0.53f, 0.86f, 1f), UiCommand.DiceRollPreview);
            MakeMockupButton(card.transform, "ROLL CONFIRM", "확정", new Vector2(0.52f, 0.03f), new Vector2(0.92f, 0.12f), GreenButton(), UiCommand.DiceConfirmMockup);
            return overlay;
        }

        private void AddDiceStrip(Transform parent)
        {
            var strip = CreatePanel("DiceStrip", parent, new Color(0f, 0f, 0f, 0f));
            Anchor(strip.GetComponent<RectTransform>(), new Vector2(0.08f, 0.47f), new Vector2(0.92f, 0.55f));
            var layout = strip.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 14;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            var faces = new[] { 4, 1, 5, 3, 2 };
            for (var i = 0; i < faces.Length; i++)
            {
                var image = AddIcon(strip.transform, $"Dice{faces[i]}", skin != null ? skin.GetDiceSprite(faces[i], i == 0 || i == 3) : null, 88);
                image.color = image.sprite != null ? Color.white : new Color(1f, 0.82f, 0.34f, 1f);
            }
        }

        private void AddPayoutTable(Transform parent)
        {
            var table = CreatePanel("PayoutTable", parent, new Color(1f, 0.95f, 0.84f, 0.78f));
            Anchor(table.GetComponent<RectTransform>(), new Vector2(0.12f, 0.22f), new Vector2(0.88f, 0.45f));
            var layout = table.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 10, 10);
            layout.spacing = 0;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = true;
            layout.childControlHeight = true;
            var rows = new[] { "야추!     x4.0", "스트레이트 x2.2", "포카인드  x1.5", "풀 하우스 x1.1", "트리플    x0.4", "투 페어   x0.2", "원 페어   x0.1", "꽝        x0" };
            foreach (var row in rows)
            {
                AddInkLabel(table.transform, row, 20, TextAlignmentOptions.Center).GetComponent<LayoutElement>().preferredHeight = 35;
            }
        }
    }
}
