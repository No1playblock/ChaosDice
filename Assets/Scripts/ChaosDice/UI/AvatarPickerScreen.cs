using TMPro;
using ChaosDice.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static ChaosDice.ChaosDiceUGUIHelpers;

namespace ChaosDice
{
    internal sealed class AvatarPickerScreen
    {
        private readonly System.Func<ChaosDiceUiSkin> skinAccessor;
        private readonly System.Func<GameObject> profileOverlayPanelAccessor;
        private readonly System.Func<GameObject> commanderPanelAccessor;
        private readonly System.Func<GameObject> leaderboardPanelAccessor;
        private readonly System.Func<GameObject> settingsOverlayPanelAccessor;

        internal AvatarPickerScreen(
            System.Func<ChaosDiceUiSkin> skinAccessor,
            System.Func<GameObject> profileOverlayPanelAccessor,
            System.Func<GameObject> commanderPanelAccessor,
            System.Func<GameObject> leaderboardPanelAccessor,
            System.Func<GameObject> settingsOverlayPanelAccessor)
        {
            this.skinAccessor = skinAccessor ?? throw new System.ArgumentNullException(nameof(skinAccessor));
            this.profileOverlayPanelAccessor = profileOverlayPanelAccessor ?? throw new System.ArgumentNullException(nameof(profileOverlayPanelAccessor));
            this.commanderPanelAccessor = commanderPanelAccessor ?? throw new System.ArgumentNullException(nameof(commanderPanelAccessor));
            this.leaderboardPanelAccessor = leaderboardPanelAccessor ?? throw new System.ArgumentNullException(nameof(leaderboardPanelAccessor));
            this.settingsOverlayPanelAccessor = settingsOverlayPanelAccessor ?? throw new System.ArgumentNullException(nameof(settingsOverlayPanelAccessor));
        }

        private ChaosDiceUiSkin skin => skinAccessor();
        private GameObject profileOverlayPanel => profileOverlayPanelAccessor();
        private GameObject commanderPanel => commanderPanelAccessor();
        private GameObject leaderboardPanel => leaderboardPanelAccessor();
        private GameObject settingsOverlayPanel => settingsOverlayPanelAccessor();

        // 씬에 이 이름으로 베이크되어 있으므로 이름을 바꾸지 않는다.
        private const string ProfileAvatarObjectName = "AvatarCatCaptain";
        private GameObject avatarPickerPanel;

        internal GameObject AvatarPickerPanel
        {
            get => avatarPickerPanel;
            set => avatarPickerPanel = value;
        }

        private string avatarPickerPendingId;

        private GameObject CreateAvatarPickerSheet(Transform parent)
        {
            var overlay = AddPixelPanel(parent, "AvatarPickerOverlay", 0f, 0f, 1080f, 1920f, Color.clear, null);
            ConfigureLayerCanvas(overlay, 53, true);

            var dim = AddPixelPanel(overlay.transform, "AVATAR PICKER DIM", 0f, 0f, 1080f, 1920f, new Color(0.01f, 0.01f, 0.02f, 0.55f), null);
            var dimButton = dim.AddComponent<Button>();
            dimButton.targetGraphic = dim.GetComponent<Image>();
            SetUiCommand(dim, UiCommand.CloseAvatarPicker);

            var sheet = AddPixelPanel(overlay.transform, "AvatarPickerSheet", 0f, -249.5f, 980f, 1421f, ChaosDiceUiPalette.PanelCream, null);
            var sheetImage = sheet.GetComponent<Image>();
            if (sheetImage != null)
            {
                sheetImage.raycastTarget = true;
            }

            var handle = AddPixelPanel(sheet.transform, "GrabHandle", 0f, 675f, 140f, 12f, ChaosDiceUiPalette.BtnSecondary, null);
            handle.GetComponent<Image>().raycastTarget = false;

            var title = AddPixelText(sheet.transform, "Title", "아바타 고르기", 0f, 590f, 620f, 96f, 64f, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            title.raycastTarget = false;

            var close = AddPixelPanel(sheet.transform, "AVATAR PICKER CLOSE", 410f, 590f, 104f, 104f, Color.clear, null);
            var closeButton = close.AddComponent<Button>();
            closeButton.targetGraphic = close.GetComponent<Image>();
            SetUiCommand(close, UiCommand.CloseAvatarPicker);
            var closeLabel = AddPixelText(close.transform, "Icon", "×", 0f, 0f, 88f, 88f, 64f, ChaosDiceUiPalette.Ink, TextAlignmentOptions.Center);
            closeLabel.raycastTarget = false;

            var gridScroll = AddPixelPanel(sheet.transform, "GridScroll", 0f, 35f, 900f, 960f, Color.clear, null);
            var viewport = gridScroll.GetComponent<RectTransform>();
            gridScroll.AddComponent<RectMask2D>();
            var scrollRect = gridScroll.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 42f;
            scrollRect.viewport = viewport;

            var contentObject = new GameObject("GridContent", typeof(RectTransform));
            contentObject.transform.SetParent(gridScroll.transform, false);
            var content = contentObject.GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0.5f, 1f);
            content.anchorMax = new Vector2(0.5f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            scrollRect.content = content;

            var visibleCell = 0;
            for (var catalogIndex = 0; catalogIndex < AvatarCatalog.Entries.Count; catalogIndex++)
            {
                var entry = AvatarCatalog.Entries[catalogIndex];
                var sprite = skin != null ? skin.GetAvatarSprite(entry.Id) : null;
                if (!AvatarCatalog.IsSelectable(entry.Id) || sprite == null)
                {
                    continue;
                }

                CreateAvatarCell(content, catalogIndex, visibleCell, sprite);
                visibleCell++;
            }

            var rows = Mathf.Max(1, Mathf.CeilToInt(visibleCell / 3f));
            content.sizeDelta = new Vector2(900f, Mathf.Max(960f, rows * 292f - 32f));

            var apply = AddPixelPanel(sheet.transform, "AVATAR APPLY", 0f, -610f, 760f, 120f, ChaosDiceUiPalette.BtnPositive, null);
            var applyButton = apply.AddComponent<Button>();
            applyButton.targetGraphic = apply.GetComponent<Image>();
            SetUiCommand(apply, UiCommand.AvatarApply);
            var applyLabel = AddPixelText(apply.transform, "Label", "적용하기", 0f, 0f, 680f, 88f, 46f, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            applyLabel.raycastTarget = false;

            overlay.SetActive(false);
            return overlay;
        }

        private void CreateAvatarCell(RectTransform content, int catalogIndex, int visibleCell, Sprite sprite)
        {
            const float cellSize = 260f;
            const float gap = 32f;
            var column = visibleCell % 3;
            var row = visibleCell / 3;
            var x = (column - 1) * (cellSize + gap);
            var y = -(cellSize * 0.5f + row * (cellSize + gap));

            var cell = AddPixelPanel(content, "AvatarCell_" + catalogIndex, x, y, cellSize, cellSize, ChaosDiceUiPalette.PanelCream, null);
            var cellRect = cell.GetComponent<RectTransform>();
            cellRect.anchorMin = new Vector2(0.5f, 1f);
            cellRect.anchorMax = new Vector2(0.5f, 1f);
            cellRect.pivot = new Vector2(0.5f, 0.5f);
            cellRect.anchoredPosition = new Vector2(x, y);

            var outline = cell.AddComponent<Outline>();
            outline.effectColor = ChaosDiceUiPalette.Ink;
            outline.effectDistance = new Vector2(6f, -6f);
            outline.useGraphicAlpha = false;

            var button = cell.AddComponent<Button>();
            button.targetGraphic = cell.GetComponent<Image>();
            SetUiCommand(cell, UiCommand.AvatarSelect, catalogIndex);

            var portrait = AddPixelImage(cell.transform, "Portrait", sprite, 0f, 20f, 200f, 200f, Color.white, true);
            portrait.raycastTarget = false;
            var label = AddPixelText(cell.transform, "Label", AvatarCatalog.Entries[catalogIndex].DisplayName, 0f, -101f, 220f, 44f, 30f, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            label.raycastTarget = false;

            var check = AddPixelPanel(cell.transform, "SelectedCheck", 91f, 91f, 64f, 64f, ChaosDiceUiPalette.HighlightSelect, skin != null ? skin.SettingsRoundIconPanel : null);
            check.GetComponent<Image>().raycastTarget = false;
            var checkLabel = AddPixelText(check.transform, "Check", "✓", 0f, 0f, 52f, 52f, 38f, ChaosDiceUiPalette.Ink, TextAlignmentOptions.Center);
            checkLabel.raycastTarget = false;
            check.SetActive(false);
        }

        private void EnsureAvatarTapTarget()
        {
            if (profileOverlayPanel == null)
            {
                return;
            }

            var identitySection = FindChild(profileOverlayPanel.transform, "IdentitySection");
            if (identitySection == null || FindChild(identitySection.transform, "AVATAR TAP") != null)
            {
                return;
            }

            var source = FindChild(identitySection.transform, "AvatarBackplate")
                ?? FindChild(identitySection.transform, ProfileAvatarObjectName);
            var sourceRect = source != null ? source.GetComponent<RectTransform>() : null;
            if (sourceRect == null)
            {
                Debug.LogError("ChaosDiceRuntimeUI: 아바타 클릭 영역의 기준 RectTransform을 찾지 못했습니다.");
                return;
            }

            var avatarTap = AddPixelPanel(identitySection.transform, "AVATAR TAP", 0f, 0f, 1f, 1f, Color.clear, null);
            var tapRect = avatarTap.GetComponent<RectTransform>();
            tapRect.anchorMin = sourceRect.anchorMin;
            tapRect.anchorMax = sourceRect.anchorMax;
            tapRect.pivot = sourceRect.pivot;
            tapRect.anchoredPosition = sourceRect.anchoredPosition;
            tapRect.sizeDelta = sourceRect.sizeDelta;
            tapRect.localRotation = sourceRect.localRotation;
            tapRect.localScale = sourceRect.localScale;
            tapRect.SetAsLastSibling();

            var avatarTapButton = avatarTap.AddComponent<Button>();
            avatarTapButton.targetGraphic = avatarTap.GetComponent<Image>();
            SetUiCommand(avatarTap, UiCommand.OpenAvatarPicker);
        }

        internal void OpenAvatarPicker()
        {
            avatarPickerPendingId = SaveManager.LoadAvatarId();
            if (avatarPickerPanel == null)
            {
                Debug.LogError("ChaosDiceRuntimeUI: 씬에 베이크된 AvatarPickerOverlay를 찾지 못했습니다.");
                return;
            }

            RefreshAvatarPicker();
            SetVisible(avatarPickerPanel, true);
        }

        internal void SelectAvatarCell(int index)
        {
            if (index < 0 || index >= AvatarCatalog.Entries.Count)
            {
                return;
            }

            var candidate = AvatarCatalog.Entries[index];
            if (!AvatarCatalog.IsSelectable(candidate.Id) || skin == null || skin.GetAvatarSprite(candidate.Id) == null)
            {
                return;
            }

            avatarPickerPendingId = candidate.Id;
            RefreshAvatarPicker();
        }

        private void RefreshAvatarPicker()
        {
            if (avatarPickerPanel == null)
            {
                return;
            }

            for (var i = 0; i < AvatarCatalog.Entries.Count; i++)
            {
                var cell = FindChild(avatarPickerPanel.transform, "AvatarCell_" + i);
                if (cell == null)
                {
                    continue;
                }

                var selected = AvatarCatalog.Entries[i].Id == avatarPickerPendingId;
                SetVisible(FindChild(cell.transform, "SelectedFrame"), selected);
                SetVisible(FindChild(cell.transform, "SelectedCheck"), selected);
            }

            var apply = FindChild(avatarPickerPanel.transform, "AVATAR APPLY");
            var applyButton = apply != null ? apply.GetComponent<Button>() : null;
            var changed = !string.IsNullOrEmpty(avatarPickerPendingId)
                && avatarPickerPendingId != SaveManager.LoadAvatarId();
            if (applyButton != null)
            {
                applyButton.interactable = changed;
            }

            var label = FindFirstLabel(apply);
            if (label != null)
            {
                label.color = changed ? ChaosDiceUiPalette.TextBody : ChaosDiceUiPalette.TextDisabled;
            }
        }

        internal void ApplyAvatarSelection()
        {
            if (!AvatarCatalog.IsSelectable(avatarPickerPendingId))
            {
                return;
            }

            SaveManager.SaveAvatarId(avatarPickerPendingId);
            RefreshAvatarSurfaces();
            SetVisible(avatarPickerPanel, false);
        }

        internal void CloseAvatarPicker()
        {
            SetVisible(avatarPickerPanel, false);
        }

        internal void UpdateAvatarPickerInput()
        {
            if (avatarPickerPanel != null && avatarPickerPanel.activeInHierarchy
                && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                CloseAvatarPicker();
            }
        }

        internal void RefreshAvatarSurfaces()
        {
            var sprite = skin != null ? skin.GetAvatarSprite(SaveManager.LoadAvatarId()) : null;
            if (sprite == null)
            {
                return;
            }

            var identitySection = FindChild(profileOverlayPanel != null ? profileOverlayPanel.transform : null, "IdentitySection");
            ApplyAvatarSprite(FindChild(identitySection != null ? identitySection.transform : null, ProfileAvatarObjectName), sprite);

            var lobbyProfile = FindChild(commanderPanel != null ? commanderPanel.transform : null, "LobbyProfile");
            ApplyAvatarSprite(FindChild(lobbyProfile != null ? lobbyProfile.transform : null, "ProfilePortrait"), sprite);

            var myRankRow = FindChild(leaderboardPanel != null ? leaderboardPanel.transform : null, "MyRankRow");
            var portraitFrame = FindChild(myRankRow != null ? myRankRow.transform : null, "PortraitFrame");
            ApplyAvatarSprite(FindChild(portraitFrame != null ? portraitFrame.transform : null, "PortraitImage"), sprite);

            var accountCard = FindChild(settingsOverlayPanel != null ? settingsOverlayPanel.transform : null, "AccountCard");
            ApplyAvatarSprite(FindChild(accountCard != null ? accountCard.transform : null, "Portrait"), sprite);
        }

        private static void ApplyAvatarSprite(GameObject target, Sprite sprite)
        {
            var image = target != null ? target.GetComponent<Image>() : null;
            if (image == null)
            {
                return;
            }

            image.sprite = sprite;
            image.color = Color.white;
            image.preserveAspect = true;
        }
    }
}
