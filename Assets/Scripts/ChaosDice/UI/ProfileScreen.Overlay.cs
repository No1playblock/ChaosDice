using System.Globalization;
using ChaosDice.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static ChaosDice.ChaosDiceUGUIHelpers;

namespace ChaosDice
{
    internal sealed partial class ProfileScreen
    {
        private readonly System.Func<ChaosDiceUiSkin> skinAccessor;
        private readonly System.Func<GameLoopManager> managerAccessor;
        private readonly System.Func<Canvas> canvasAccessor;
        private GameObject profileOverlayPanel;
        private readonly System.Func<GameObject> inGameProfileOverlayPanelAccessor;
        private readonly System.Action<GameObject> inGameProfileOverlayPanelSetter;
        private readonly System.Func<GameObject> diceOverlayPanelAccessor;
        private readonly System.Func<GameObject> rulePanelAccessor;
        private readonly System.Func<GameObject> avatarPickerPanelAccessor;
        private readonly System.Func<GameObject> settingsOverlayPanelAccessor;
        private readonly System.Func<int> selectedCommanderIndexAccessor;
        private readonly System.Func<CombatHud> combatHudAccessor;
        private readonly System.Func<string, Sprite> augmentFamilySprite;
        private readonly System.Action bindButtonActions;
        private readonly System.Action<GameObject> configureDisabledSocialEntry;
        private readonly System.Func<string, Transform, GameObject> createDimOverlay;
        private readonly System.Func<RuleTier, string> getRuleTierName;
        private readonly System.Func<SynergyTag, string> getRuleSynergyTagDisplayName;
        private readonly System.Action hideMockupOverlays;
        private readonly System.Action initializeCombatHud;
        private readonly System.Action refreshAvatarSurfaces;

        internal ProfileScreen(
            System.Func<ChaosDiceUiSkin> skinAccessor,
            System.Func<GameLoopManager> managerAccessor,
            System.Func<Canvas> canvasAccessor,
            System.Func<GameObject> inGameProfileOverlayPanelAccessor,
            System.Action<GameObject> inGameProfileOverlayPanelSetter,
            System.Func<GameObject> diceOverlayPanelAccessor,
            System.Func<GameObject> rulePanelAccessor,
            System.Func<GameObject> avatarPickerPanelAccessor,
            System.Func<GameObject> settingsOverlayPanelAccessor,
            System.Func<int> selectedCommanderIndexAccessor,
            System.Func<CombatHud> combatHudAccessor,
            System.Func<string, Sprite> augmentFamilySprite,
            System.Action bindButtonActions,
            System.Action<GameObject> configureDisabledSocialEntry,
            System.Func<string, Transform, GameObject> createDimOverlay,
            System.Func<RuleTier, string> getRuleTierName,
            System.Func<SynergyTag, string> getRuleSynergyTagDisplayName,
            System.Action hideMockupOverlays,
            System.Action initializeCombatHud,
            System.Action refreshAvatarSurfaces)
        {
            this.skinAccessor = skinAccessor ?? throw new System.ArgumentNullException(nameof(skinAccessor));
            this.managerAccessor = managerAccessor ?? throw new System.ArgumentNullException(nameof(managerAccessor));
            this.canvasAccessor = canvasAccessor ?? throw new System.ArgumentNullException(nameof(canvasAccessor));
            this.inGameProfileOverlayPanelAccessor = inGameProfileOverlayPanelAccessor ?? throw new System.ArgumentNullException(nameof(inGameProfileOverlayPanelAccessor));
            this.inGameProfileOverlayPanelSetter = inGameProfileOverlayPanelSetter ?? throw new System.ArgumentNullException(nameof(inGameProfileOverlayPanelSetter));
            this.diceOverlayPanelAccessor = diceOverlayPanelAccessor ?? throw new System.ArgumentNullException(nameof(diceOverlayPanelAccessor));
            this.rulePanelAccessor = rulePanelAccessor ?? throw new System.ArgumentNullException(nameof(rulePanelAccessor));
            this.avatarPickerPanelAccessor = avatarPickerPanelAccessor ?? throw new System.ArgumentNullException(nameof(avatarPickerPanelAccessor));
            this.settingsOverlayPanelAccessor = settingsOverlayPanelAccessor ?? throw new System.ArgumentNullException(nameof(settingsOverlayPanelAccessor));
            this.selectedCommanderIndexAccessor = selectedCommanderIndexAccessor ?? throw new System.ArgumentNullException(nameof(selectedCommanderIndexAccessor));
            this.combatHudAccessor = combatHudAccessor ?? throw new System.ArgumentNullException(nameof(combatHudAccessor));
            this.augmentFamilySprite = augmentFamilySprite ?? throw new System.ArgumentNullException(nameof(augmentFamilySprite));
            this.bindButtonActions = bindButtonActions ?? throw new System.ArgumentNullException(nameof(bindButtonActions));
            this.configureDisabledSocialEntry = configureDisabledSocialEntry ?? throw new System.ArgumentNullException(nameof(configureDisabledSocialEntry));
            this.createDimOverlay = createDimOverlay ?? throw new System.ArgumentNullException(nameof(createDimOverlay));
            this.getRuleTierName = getRuleTierName ?? throw new System.ArgumentNullException(nameof(getRuleTierName));
            this.getRuleSynergyTagDisplayName = getRuleSynergyTagDisplayName ?? throw new System.ArgumentNullException(nameof(getRuleSynergyTagDisplayName));
            this.hideMockupOverlays = hideMockupOverlays ?? throw new System.ArgumentNullException(nameof(hideMockupOverlays));
            this.initializeCombatHud = initializeCombatHud ?? throw new System.ArgumentNullException(nameof(initializeCombatHud));
            this.refreshAvatarSurfaces = refreshAvatarSurfaces ?? throw new System.ArgumentNullException(nameof(refreshAvatarSurfaces));
        }

        private ChaosDiceUiSkin skin => skinAccessor();
        private GameLoopManager manager => managerAccessor();
        private Canvas canvas => canvasAccessor();

        internal GameObject ProfileOverlayPanel
        {
            get => profileOverlayPanel;
            set => profileOverlayPanel = value;
        }

        private GameObject inGameProfileOverlayPanel
        {
            get => inGameProfileOverlayPanelAccessor();
            set => inGameProfileOverlayPanelSetter(value);
        }
        private GameObject diceOverlayPanel => diceOverlayPanelAccessor();
        private GameObject rulePanel => rulePanelAccessor();
        private GameObject avatarPickerPanel => avatarPickerPanelAccessor();
        private GameObject settingsOverlayPanel => settingsOverlayPanelAccessor();
        private int selectedCommanderIndex => selectedCommanderIndexAccessor();
        private CombatHud combatHud => combatHudAccessor();

        private Sprite AugmentFamilySprite(string iconId) => augmentFamilySprite(iconId);
        private void BindButtonActions() => bindButtonActions();
        private void ConfigureDisabledSocialEntry(GameObject target) => configureDisabledSocialEntry(target);
        private GameObject CreateDimOverlay(string name, Transform parent) => createDimOverlay(name, parent);
        private string GetRuleTierName(RuleTier tier) => getRuleTierName(tier);
        private string GetRuleSynergyTagDisplayName(SynergyTag tag) => getRuleSynergyTagDisplayName(tag);
        private void HideMockupOverlays() => hideMockupOverlays();
        private void InitializeCombatHud() => initializeCombatHud();
        private void RefreshAvatarSurfaces() => refreshAvatarSurfaces();

        private CommanderProfile[] GetCommanderProfiles() => CommanderQueries.GetCommanderProfiles(manager);
        private int GetCommanderTrackRankV2(CommanderProfile commander, bool ultimate) =>
            CommanderQueries.GetCommanderTrackRankV2(manager, commander, ultimate);

        private static string ProfileDisplayName()
        {
            return AccountSessionEvents.IsRankEligible ? AccountSessionEvents.Nickname : "\uAC8C\uC2A4\uD2B8";
        }

        private static string FormatProfileNumber(System.Numerics.BigInteger value)
        {
            return System.Numerics.BigInteger.Max(0, value).ToString("N0", CultureInfo.InvariantCulture);
        }

        internal void RefreshProfileOverlay()
        {
            if (profileOverlayPanel == null)
            {
                return;
            }

            var root = profileOverlayPanel.transform;
            var recordSystem = Object.FindFirstObjectByType<PlayRecordSystem>();
            var record = recordSystem != null ? recordSystem.GetPlayRecord() : SaveManager.LoadPlayRecord();

            SetProfileText(root, "Name", ProfileDisplayName(), ChaosDiceUiPalette.TextBody);
            SetProfileStatValue(root, "BestWaveRow", FormatProfileNumber(SaveManager.LoadHighScore()));
            SetProfileStatValue(root, "TotalPlayRow", FormatProfileNumber(record.TotalRuns) + "\uD310");
            SetProfileStatValue(root, "CumulativeKillsRow", FormatProfileNumber(record.TotalKills));
            SetProfileStatValue(root, "YachuCountRow", FormatProfileNumber(record.YachtCount) + "\uD68C");

            var commandBindingsChanged = false;
            var editName = FindChild(root, "EDIT NAME");
            DisableProfileAction(editName, false, ref commandBindingsChanged);
            editName?.SetActive(false);

            var friendCodeSection = FindChild(root, "FriendCodeSection");
            DisableProfileAction(FindChild(friendCodeSection != null ? friendCodeSection.transform : null, "COPY"), true, ref commandBindingsChanged);
            DisableProfileAction(FindChild(friendCodeSection != null ? friendCodeSection.transform : null, "SHARE"), true, ref commandBindingsChanged);
            SetProfileText(friendCodeSection != null ? friendCodeSection.transform : null, "FriendCode", "\uC900\uBE44 \uC911", ChaosDiceUiPalette.TextDisabled);
            SetProfileText(friendCodeSection != null ? friendCodeSection.transform : null, "FriendCodeLabel", "\uCE5C\uAD6C \uCF54\uB4DC \u00B7 \uB2E4\uC74C \uC5C5\uB370\uC774\uD2B8\uC5D0 \uC5F4\uB824\uC694", ChaosDiceUiPalette.TextSecondary);

            var menuSection = FindChild(root, "MenuSection");
            var mailbox = FindChild(menuSection != null ? menuSection.transform : null, "MAILBOX");
            DisableProfileAction(mailbox, true, ref commandBindingsChanged);
            SetProfileActive(mailbox, "NotificationBadge", false);
            SetProfileActive(mailbox, "NotificationCount", false);
            SetProfileActive(FindChild(root, "IdentitySection"), "NameFriendCodeDivider", false);
            SetProfileActive(menuSection, "MailboxSettingsDivider", false);
            friendCodeSection?.SetActive(false);
            mailbox?.SetActive(false);

            var rootImage = profileOverlayPanel.GetComponent<Image>();
            if (rootImage != null)
            {
                rootImage.raycastTarget = true;
            }

            var card = FindChild(root, "ProfileCard");
            var cardImage = card != null ? card.GetComponent<Image>() : null;
            if (cardImage != null)
            {
                cardImage.raycastTarget = true;
            }

            var rootButton = profileOverlayPanel.GetComponent<Button>();
            if (rootButton == null)
            {
                rootButton = profileOverlayPanel.AddComponent<Button>();
                rootButton.targetGraphic = rootImage;
                commandBindingsChanged = true;
            }

            var rootTag = profileOverlayPanel.GetComponent<UiCommandTag>();
            if (rootTag == null)
            {
                rootTag = profileOverlayPanel.AddComponent<UiCommandTag>();
                commandBindingsChanged = true;
            }

            if (rootTag.Command != UiCommand.CloseOverlay)
            {
                rootTag.Command = UiCommand.CloseOverlay;
                commandBindingsChanged = true;
            }

            RefreshAvatarSurfaces();

            if (commandBindingsChanged)
            {
                BindButtonActions();
            }
        }

        private static void SetProfileStatValue(Transform root, string rowName, string value)
        {
            var row = FindChild(root, rowName);
            var valueText = FindFirstLabel(FindChild(row != null ? row.transform : null, "Value"));
            if (valueText != null)
            {
                valueText.text = value;
            }
        }

        private static void SetProfileText(Transform root, string objectName, string value, Color color)
        {
            var label = FindFirstLabel(FindChild(root, objectName));
            if (label != null)
            {
                label.text = value;
                label.color = color;
            }
        }

        private void DisableProfileAction(GameObject target, bool clearExistingCommand, ref bool commandBindingsChanged)
        {
            if (target == null)
            {
                return;
            }

            ConfigureDisabledSocialEntry(target);
            var button = target.GetComponent<Button>();
            if (button != null)
            {
                button.interactable = false;
            }

            if (!clearExistingCommand)
            {
                return;
            }

            var tag = target.GetComponent<UiCommandTag>();
            if (tag != null && tag.Command != UiCommand.None)
            {
                tag.Command = UiCommand.None;
                commandBindingsChanged = true;
            }
        }

        private static void SetProfileActive(GameObject parent, string childName, bool active)
        {
            var child = FindChild(parent != null ? parent.transform : null, childName);
            if (child != null)
            {
                child.SetActive(active);
            }
        }

        internal void UpdateProfileOverlayInput()
        {
            if (profileOverlayPanel != null && profileOverlayPanel.activeInHierarchy
                && (settingsOverlayPanel == null || !settingsOverlayPanel.activeInHierarchy)
                && (avatarPickerPanel == null || !avatarPickerPanel.activeInHierarchy)
                && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                HideMockupOverlays();
            }
        }
    }
}
