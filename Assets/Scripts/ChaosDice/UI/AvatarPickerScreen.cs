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
