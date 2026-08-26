using ChaosDice.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ChaosDice.ChaosDiceUGUIHelpers;

namespace ChaosDice
{
    /// <summary>
    /// 설정 오버레이 화면. ChaosDiceRuntimeUI가 소유하고 생성한다.
    /// MonoBehaviour가 아니다 — 씬에 컴포넌트를 추가하지 않는다.
    /// </summary>
    internal sealed class SettingsScreen
    {
        private readonly ChaosDiceUiSkin skin;
        private readonly GameLoopManager manager;
        private readonly GameObject settingsOverlayPanel;
        private readonly System.Action<int> onGameSpeedChanged;

        private const float SettingsViewportCenterY = -95f;
        private const float SettingsViewportHeight = 1730f;

        private Slider settingsBgmSlider;
        private Slider settingsSfxSlider;
        private TextMeshProUGUI settingsBgmValueText;
        private TextMeshProUGUI settingsSfxValueText;
        private TextMeshProUGUI settingsAccountStatusText;
        private TextMeshProUGUI settingsPauseRestrictionText;
        private Image settingsBgmIcon;
        private Image settingsSfxIcon;
        private Image settingsSpeedTabsBackground;
        private Image settingsMotionTrack;
        private TextMeshProUGUI settingsMotionStateText;
        private RectTransform settingsMotionStateRect;
        private Button settingsLogoutButton;
        private Button settingsResetButton;
        private GameObject settingsResetConfirmation;
        private bool settingsOpenedFromPause;
        private bool settingsReducedMotion;
        private int settingsGameSpeed = 1;
        private static readonly Color SettingsMotionOffColor = new Color32(0xCF, 0xC6, 0xB8, 0xFF);

        internal SettingsScreen(
            ChaosDiceUiSkin skin,
            GameLoopManager manager,
            GameObject settingsOverlayPanel,
            System.Action<int> onGameSpeedChanged)
        {
            this.skin = skin;
            this.manager = manager;
            this.settingsOverlayPanel = settingsOverlayPanel;
            this.onGameSpeedChanged = onGameSpeedChanged;
        }

        internal GameObject CreateSettingsOverlay(Transform parent)
        {
            var overlay = settingsOverlayPanel;
            overlay.GetComponent<Image>().raycastTarget = true;

            var bodyScroll = AddPixelPanel(overlay.transform, "SettingsBodyScroll", 0, SettingsViewportCenterY, 1080, SettingsViewportHeight, new Color(1f, 1f, 1f, 0f), null);
            var viewport = bodyScroll.GetComponent<RectTransform>();
            bodyScroll.AddComponent<RectMask2D>();
            var scrollRect = bodyScroll.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 42f;
            scrollRect.viewport = viewport;

            var contentObject = new GameObject("Content", typeof(RectTransform));
            contentObject.transform.SetParent(bodyScroll.transform, false);
            var content = contentObject.GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0.5f, 1f);
            content.anchorMax = new Vector2(0.5f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(1080f, SettingsViewportHeight);
            scrollRect.content = content;

            BuildSettingsBody(content);
            BuildSettingsHeader(overlay.transform);
            settingsResetConfirmation = CreateSettingsResetConfirmation(overlay.transform);
            settingsResetConfirmation.SetActive(false);
            overlay.SetActive(false);
            return overlay;
        }

        private void BuildSettingsHeader(Transform parent)
        {
            var header = AddPixelPanel(parent, "Header", 0, 865, 1080, 190, Color.white, skin != null ? skin.SettingsHeaderPanel : null);
            var back = AddPixelPanel(header.transform, "SETTINGS_BACK", -438, 0, 132, 132, Color.white, skin != null ? skin.SettingsBackButton : null);
            var backButton = back.AddComponent<Button>();
            backButton.targetGraphic = back.GetComponent<Image>();
            SetUiCommand(back, UiCommand.SettingsBack);
            AddPixelImage(header.transform, "TitlePawLeft", skin != null ? skin.ProfilePawIcon : null, -150, 0, 45, 45, new Color(0.78f, 0.56f, 0.25f), true);
            AddPixelText(header.transform, "Title", "설정", 0, 0, 280, 100, 64, InkText(), TextAlignmentOptions.Center);
            AddPixelImage(header.transform, "TitlePawRight", skin != null ? skin.ProfilePawIcon : null, 150, 0, 45, 45, new Color(0.78f, 0.56f, 0.25f), true);
        }

        private void BuildSettingsBody(Transform content)
        {
            var offset = -SettingsViewportCenterY;
            AddSettingsSectionTitle(content, "AudioTitle", "오디오", 680 + offset);

            var audioCard = AddPixelPanel(content, "AudioCard", 0, 485 + offset, 960, 315, ChaosDiceUiPalette.PanelCream, skin != null ? skin.SettingsLegalRowPanel : null);
            settingsBgmSlider = CreateSettingsVolumeRow(audioCard.transform, "SettingsBgmSlider", "BGM", 78, SaveManager.LoadBgmVolume(), true);
            settingsSfxSlider = CreateSettingsVolumeRow(audioCard.transform, "SettingsSfxSlider", "효과음", -78, SaveManager.LoadSfxVolume(), false);

            AddSettingsSectionTitle(content, "GameplayTitle", "게임플레이", 260 + offset);
            var gameplayCard = AddPixelPanel(content, "GameplayCard", 0, 70 + offset, 960, 300, ChaosDiceUiPalette.PanelCream, skin != null ? skin.SettingsLegalRowPanel : null);
            BuildSettingsSpeedRow(gameplayCard.transform, 75);
            BuildSettingsMotionRow(gameplayCard.transform, -75);

            AddSettingsSectionTitle(content, "AccountTitle", "계정", -135 + offset);
            var accountCard = AddPixelPanel(content, "AccountCard", 0, -282 + offset, 960, 210, ChaosDiceUiPalette.PanelCream, skin != null ? skin.SettingsLegalRowPanel : null);
            AddPixelImage(accountCard.transform, "Portrait", skin != null ? skin.GetAvatarSprite(AvatarCatalog.DefaultAvatarId) : null, -380, 8, 145, 145, Color.white, true);
            AddPixelImage(accountCard.transform, "PortraitFrame", skin != null ? skin.ProfileImageCirclePanel : null, -380, 8, 160, 160, Color.white, true);
            settingsAccountStatusText = AddPixelText(accountCard.transform, "AccountStatus", "냥냥이 - 로그인됨", -95, 40, 440, 60, 39, InkText(), TextAlignmentOptions.Left);
            var logout = AddPixelPanel(accountCard.transform, "SETTINGS_LOGOUT", 168, -42, 590, 72, ChaosDiceUiPalette.BtnSecondary, skin != null ? skin.SettingsLogoutButton : null);
            settingsLogoutButton = logout.AddComponent<Button>();
            settingsLogoutButton.targetGraphic = logout.GetComponent<Image>();
            SetUiCommand(logout, UiCommand.SettingsLogout);
            AddPixelText(logout.transform, "Text", "로그아웃", 0, 0, 500, 54, 34, InkText(), TextAlignmentOptions.Center);

            AddSettingsLegalRow(content, "SETTINGS_TERMS", "서비스 이용약관", skin != null ? skin.SettingsTermsIcon : null, -442 + offset);
            AddSettingsLegalRow(content, "SETTINGS_PRIVACY", "개인정보 처리방침", skin != null ? skin.SettingsPrivacyIcon : null, -542 + offset);
            AddPixelText(content, "Version", SettingsVersionLabel(), 0, -624 + offset, 500, 50, 27, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Center);

            var resetPanel = AddPixelPanel(content, "DataResetPanel", 0, -790 + offset, 960, 240, Color.white, skin != null ? skin.SettingsDataResetPanel : null);
            AddPixelImage(resetPanel.transform, "Icon", skin != null ? skin.SettingsDataResetIcon : null, -390, 48, 86, 86, Color.white, true);
            AddPixelText(resetPanel.transform, "Title", "데이터 초기화", -80, 62, 500, 58, 38, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Left);
            AddPixelText(resetPanel.transform, "Description", "모든 진행 데이터가 영구 삭제됩니다", -40, 18, 580, 46, 25, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Left);
            var reset = AddPixelPanel(resetPanel.transform, "SETTINGS_RESET", 0, -70, 820, 82, ChaosDiceUiPalette.PanelCream, skin != null ? skin.SettingsDeleteAllButton : null);
            settingsResetButton = reset.AddComponent<Button>();
            settingsResetButton.targetGraphic = reset.GetComponent<Image>();
            SetUiCommand(reset, UiCommand.SettingsResetOpen);
            AddPixelText(reset.transform, "Text", "모든 데이터 삭제", 0, 0, 720, 60, 34, ChaosDiceUiPalette.Red, TextAlignmentOptions.Center);
            settingsPauseRestrictionText = AddPixelText(content, "PauseRestriction", "게임 중에는 계정 및 데이터 설정을 변경할 수 없습니다", 0, -928 + offset, 820, 44, 24, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Center);
            settingsPauseRestrictionText.gameObject.SetActive(false);
        }

        private void AddSettingsSectionTitle(Transform parent, string name, string title, float y)
        {
            AddPixelImage(parent, name + "Left", skin != null ? skin.SettingsCategoryOrnamentLeft : null, -300, y, 330, 18, Color.white, false);
            AddPixelText(parent, name, title, 0, y, 280, 72, 48, InkText(), TextAlignmentOptions.Center);
            AddPixelImage(parent, name + "Right", skin != null ? skin.SettingsCategoryOrnamentRight : null, 300, y, 330, 18, Color.white, false);
        }

        private Slider CreateSettingsVolumeRow(Transform parent, string name, string label, float y, float value, bool bgm)
        {
            var iconSprite = bgm
                ? (value > 0.001f ? skin != null ? skin.SettingsBgmNormal : null : skin != null ? skin.SettingsBgmMuted : null)
                : (value > 0.66f ? skin != null ? skin.SettingsSfxTwoWaves : null : value > 0.001f ? skin != null ? skin.SettingsSfxOneWave : null : skin != null ? skin.SettingsSfxMuted : null);
            var icon = AddPixelImage(parent, bgm ? "SettingsBgmIcon" : "SettingsSfxIcon", iconSprite, -405, y + 12, 88, 88, Color.white, true);
            if (bgm)
            {
                settingsBgmIcon = icon;
            }
            else
            {
                settingsSfxIcon = icon;
            }

            AddPixelText(parent, name + "Label", label, -275, y + 34, 220, 60, 39, InkText(), TextAlignmentOptions.Left);
            var valueText = AddPixelText(parent, bgm ? "SettingsBgmValue" : "SettingsSfxValue", Mathf.RoundToInt(value * 100f) + "%", 370, y + 34, 150, 60, 36, InkText(), TextAlignmentOptions.Right);
            if (bgm)
            {
                settingsBgmValueText = valueText;
            }
            else
            {
                settingsSfxValueText = valueText;
            }

            var sliderObject = AddPixelPanel(parent, name, 90, y - 30, 690, 48, new Color(1f, 1f, 1f, 0f), null);
            var slider = sliderObject.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.direction = Slider.Direction.LeftToRight;

            var background = AddPixelImage(sliderObject.transform, "Background", skin != null ? skin.SettingsVolumeProgressEmpty : null, 0, 0, 690, 42, ChaosDiceUiPalette.BgWallSlot, false);
            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(sliderObject.transform, false);
            StretchWithOffsets(fillArea.GetComponent<RectTransform>(), 8, 8, 0, 0);
            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            Stretch(fill.GetComponent<RectTransform>());
            var fillImage = fill.GetComponent<Image>();
            fillImage.sprite = skin != null ? skin.SettingsVolumeProgressFull : null;
            fillImage.color = ChaosDiceUiPalette.HighlightSelect;
            fillImage.raycastTarget = false;

            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(sliderObject.transform, false);
            StretchWithOffsets(handleArea.GetComponent<RectTransform>(), 28, 28, 0, 0);
            var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(handleArea.transform, false);
            var handleRect = handle.GetComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(70, 70);
            var handleImage = handle.GetComponent<Image>();
            handleImage.sprite = skin != null ? skin.SettingsRoundIconPanel : null;
            handleImage.color = ChaosDiceUiPalette.PanelCream;
            AddPixelImage(handle.transform, "Paw", skin != null ? skin.ProfilePawIcon : null, 0, 0, 30, 30, ChaosDiceUiPalette.Ink, true);

            slider.targetGraphic = handleImage;
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handleRect;
            slider.value = value;
            if (bgm)
            {
                slider.onValueChanged.AddListener(SetSettingsBgmVolume);
            }
            else
            {
                slider.onValueChanged.AddListener(SetSettingsSfxVolume);
            }
            background.raycastTarget = false;
            return slider;
        }

        private void BuildSettingsSpeedRow(Transform parent, float y)
        {
            AddPixelImage(parent, "BattleSpeedIcon", skin != null ? skin.SettingsBattleSpeedIcon : null, -405, y, 88, 88, Color.white, true);
            AddPixelText(parent, "BattleSpeedLabel", "전투 배속", -250, y, 250, 70, 40, InkText(), TextAlignmentOptions.Left);
            settingsSpeedTabsBackground = AddPixelImage(parent, "SpeedTabsBackground", skin != null ? skin.SettingsTabUnselectedDouble : null, 240, y, 430, 80, Color.white, false);
            MakeTransparentSettingsButton(parent, "SETTINGS_SPEED_1", 132, y, 215, 90);
            MakeTransparentSettingsButton(parent, "SETTINGS_SPEED_2", 348, y, 215, 90);
            AddPixelText(parent, "Speed1Label", "1x", 132, y, 150, 62, 38, InkText(), TextAlignmentOptions.Center);
            AddPixelText(parent, "Speed2Label", "2x", 348, y, 150, 62, 38, InkText(), TextAlignmentOptions.Center);
        }

        private void BuildSettingsMotionRow(Transform parent, float y)
        {
            AddPixelImage(parent, "MotionIcon", skin != null ? skin.SettingsMotionReductionIcon : null, -405, y, 88, 88, Color.white, true);
            AddPixelText(parent, "MotionLabel", "모션 감소", -250, y + 18, 250, 58, 40, InkText(), TextAlignmentOptions.Left);
            AddPixelText(parent, "MotionDescription", "강한 연출을 줄입니다", -215, y - 28, 320, 42, 25, ChaosDiceUiPalette.TextSecondary, TextAlignmentOptions.Left);
            var toggle = AddPixelPanel(parent, "SETTINGS_MOTION_TOGGLE", 350, y, 170, 76, SettingsMotionOffColor, skin != null ? skin.SettingsToggleTrackOff : null);
            var toggleButton = toggle.AddComponent<Button>();
            toggleButton.targetGraphic = toggle.GetComponent<Image>();
            SetUiCommand(toggle, UiCommand.SettingsMotionToggle);
            settingsMotionTrack = toggle.GetComponent<Image>();
            settingsMotionStateText = AddPixelText(toggle.transform, "Text (TMP)", "OFF", 43.6f, 0, 100, 58, 35, InkText(), TextAlignmentOptions.Center);
            settingsMotionStateRect = settingsMotionStateText.rectTransform;
        }

        private void AddSettingsLegalRow(Transform parent, string commandName, string label, Sprite icon, float y)
        {
            var row = AddPixelPanel(parent, commandName, 0, y, 960, 84, Color.white, skin != null ? skin.SettingsLegalRowPanel : null);
            var button = row.AddComponent<Button>();
            button.targetGraphic = row.GetComponent<Image>();
            SetUiCommand(row, commandName == "SETTINGS_TERMS" ? UiCommand.SettingsTerms : UiCommand.SettingsPrivacy);
            AddPixelImage(row.transform, "Icon", icon, -408, 0, 62, 62, Color.white, true);
            AddPixelText(row.transform, "Text", label, -110, 0, 560, 62, 34, InkText(), TextAlignmentOptions.Left);
            AddPixelText(row.transform, "Arrow", "›", 415, 0, 60, 70, 58, InkText(), TextAlignmentOptions.Center);
        }

        private void MakeTransparentSettingsButton(Transform parent, string name, float x, float y, float width, float height)
        {
            var hit = AddPixelPanel(parent, name, x, y, width, height, new Color(1f, 1f, 1f, 0f), null);
            var button = hit.AddComponent<Button>();
            button.targetGraphic = hit.GetComponent<Image>();
            SetUiCommand(hit, UiCommand.SettingsSpeed, name == "SETTINGS_SPEED_2" ? 2 : 1);
        }

        private GameObject CreateSettingsResetConfirmation(Transform parent)
        {
            var dim = AddPixelPanel(parent, "SettingsResetConfirmation", 0, 0, 1080, 1920, ChaosDiceUiPalette.Scrim, null);
            var panel = AddPixelPanel(dim.transform, "Panel", 0, 0, 820, 430, ChaosDiceUiPalette.PanelCream, skin != null ? skin.SettingsDataResetPanel : null);
            AddPixelText(panel.transform, "Title", "모든 데이터를 삭제할까요?", 0, 112, 700, 70, 44, ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
            AddPixelText(panel.transform, "Body", "초기화 범위와 서버 연동 정책이 확정되지 않아\n현재 빌드에서는 데이터가 삭제되지 않습니다.", 0, 25, 690, 100, 28, InkText(), TextAlignmentOptions.Center);
            var cancel = MakePixelButton(panel.transform, "SETTINGS_RESET_CANCEL", "취소", -180, -120, 300, 82, CreamButton(), 32, skin != null ? skin.SettingsLogoutButton : null, UiCommand.SettingsResetClose);
            var confirm = MakePixelButton(panel.transform, "SETTINGS_RESET_CONFIRM", "확인", 180, -120, 300, 82, OrangeButton(), 32, skin != null ? skin.SettingsDeleteAllButton : null, UiCommand.SettingsResetClose);
            cancel.navigation = new Navigation { mode = Navigation.Mode.None };
            confirm.navigation = new Navigation { mode = Navigation.Mode.None };
            return dim;
        }

        internal void CacheSettingsOverlayReferences()
        {
            if (settingsOverlayPanel == null)
            {
                return;
            }

            settingsBgmSlider = FindChild(settingsOverlayPanel.transform, "SettingsBgmSlider")?.GetComponent<Slider>();
            settingsSfxSlider = FindChild(settingsOverlayPanel.transform, "SettingsSfxSlider")?.GetComponent<Slider>();
            settingsBgmValueText = FindFirstLabel(FindChild(settingsOverlayPanel.transform, "SettingsBgmValue"));
            settingsSfxValueText = FindFirstLabel(FindChild(settingsOverlayPanel.transform, "SettingsSfxValue"));
            settingsAccountStatusText = FindFirstLabel(FindChild(settingsOverlayPanel.transform, "AccountStatus"));
            settingsPauseRestrictionText = FindFirstLabel(FindChild(settingsOverlayPanel.transform, "PauseRestriction"));
            settingsBgmIcon = FindChild(settingsOverlayPanel.transform, "SettingsBgmIcon")?.GetComponent<Image>();
            settingsSfxIcon = FindChild(settingsOverlayPanel.transform, "SettingsSfxIcon")?.GetComponent<Image>();
            settingsSpeedTabsBackground = FindChild(settingsOverlayPanel.transform, "SpeedTabsBackground")?.GetComponent<Image>();
            var motionToggle = FindChild(settingsOverlayPanel.transform, "SETTINGS_MOTION_TOGGLE");
            settingsMotionTrack = motionToggle?.GetComponent<Image>();
            settingsMotionStateText = FindFirstLabel(FindChild(motionToggle != null ? motionToggle.transform : null, "Text (TMP)"))
                ?? FindFirstLabel(FindChild(settingsOverlayPanel.transform, "MotionState"));
            settingsMotionStateRect = settingsMotionStateText != null ? settingsMotionStateText.rectTransform : null;
            settingsLogoutButton = FindChild(settingsOverlayPanel.transform, "SETTINGS_LOGOUT")?.GetComponent<Button>();
            settingsResetButton = FindChild(settingsOverlayPanel.transform, "SETTINGS_RESET")?.GetComponent<Button>();
            settingsResetConfirmation = FindChild(settingsOverlayPanel.transform, "SettingsResetConfirmation");
        }

        internal void BindSettingsOverlayActions()
        {
            if (settingsBgmSlider != null)
            {
                settingsBgmSlider.onValueChanged.RemoveAllListeners();
                settingsBgmSlider.onValueChanged.AddListener(SetSettingsBgmVolume);
            }

            if (settingsSfxSlider != null)
            {
                settingsSfxSlider.onValueChanged.RemoveAllListeners();
                settingsSfxSlider.onValueChanged.AddListener(SetSettingsSfxVolume);
            }
        }

        internal void OpenSettingsOverlay(bool fromPause)
        {
            settingsOpenedFromPause = fromPause;
            CacheSettingsOverlayReferences();
            BindSettingsOverlayActions();
            settingsGameSpeed = manager != null ? manager.GameSpeed : SaveManager.LoadGameSpeed();
            settingsReducedMotion = SaveManager.LoadReducedMotion();
            if (settingsBgmSlider != null)
            {
                settingsBgmSlider.SetValueWithoutNotify(SaveManager.LoadBgmVolume());
            }

            if (settingsSfxSlider != null)
            {
                settingsSfxSlider.SetValueWithoutNotify(SaveManager.LoadSfxVolume());
            }

            RefreshSettingsOverlayState();
            if (settingsOverlayPanel != null)
            {
                settingsOverlayPanel.SetActive(true);
            }
        }

        internal void CloseSettingsOverlay()
        {
            CloseSettingsResetConfirmation();
            SetVisible(settingsOverlayPanel, false);
        }

        private void SetSettingsBgmVolume(float value)
        {
            SaveManager.SaveBgmVolume(value);
            var audioSystem = Object.FindFirstObjectByType<AudioSystem>();
            if (audioSystem != null)
            {
                audioSystem.SetBgmVolume(value);
            }
            RefreshSettingsVolumeState();
        }

        private void SetSettingsSfxVolume(float value)
        {
            SaveManager.SaveSfxVolume(value);
            var audioSystem = Object.FindFirstObjectByType<AudioSystem>();
            if (audioSystem != null)
            {
                audioSystem.SetSfxVolume(value);
            }
            RefreshSettingsVolumeState();
        }

        internal void SetSettingsGameSpeed(int value)
        {
            settingsGameSpeed = value >= 2 ? 2 : 1;
            if (manager != null)
            {
                GameLoopRequestBus.RequestGameSpeed(settingsGameSpeed);
            }
            else
            {
                SaveManager.SaveGameSpeed(settingsGameSpeed);
            }

            RefreshGameSpeedUi();
        }

        internal void ToggleSettingsReducedMotion()
        {
            settingsReducedMotion = !settingsReducedMotion;
            SaveManager.SaveReducedMotion(settingsReducedMotion);
            RefreshSettingsOverlayState();
        }

        internal void LogoutFromSettings()
        {
            if (settingsOpenedFromPause)
            {
                return;
            }

            SaveManager.SaveGpgsSignedIn(false);
            RefreshSettingsOverlayState();
        }

        internal void OpenSettingsResetConfirmation()
        {
            if (!settingsOpenedFromPause)
            {
                SetVisible(settingsResetConfirmation, true);
            }
        }

        internal void CloseSettingsResetConfirmation()
        {
            SetVisible(settingsResetConfirmation, false);
        }

        private void RefreshSettingsOverlayState()
        {
            RefreshSettingsVolumeState();
            RefreshGameSpeedUi();
            RefreshSettingsMotionState();

            if (settingsLogoutButton != null)
            {
                settingsLogoutButton.interactable = !settingsOpenedFromPause;
            }

            if (settingsResetButton != null)
            {
                settingsResetButton.interactable = !settingsOpenedFromPause;
            }

            if (settingsPauseRestrictionText != null)
            {
                settingsPauseRestrictionText.gameObject.SetActive(settingsOpenedFromPause);
            }

            if (settingsAccountStatusText != null)
            {
                settingsAccountStatusText.text = SaveManager.LoadGpgsSignedIn() ? "냥냥이 - 로그인됨" : "냥냥이 - 로그인되지 않음";
            }
        }

        internal int CurrentGameSpeed()
        {
            var currentSpeed = manager != null ? manager.GameSpeed : settingsGameSpeed;
            return currentSpeed >= 2 ? 2 : 1;
        }

        private void RefreshGameSpeedUi()
        {
            settingsGameSpeed = CurrentGameSpeed();
            onGameSpeedChanged?.Invoke(settingsGameSpeed);

            if (settingsSpeedTabsBackground != null && skin != null)
            {
                settingsSpeedTabsBackground.sprite = settingsGameSpeed >= 2
                    ? skin.SettingsTabSelected
                    : skin.SettingsTabUnselectedDouble;
                settingsSpeedTabsBackground.color = Color.white;
            }
        }

        private void RefreshSettingsMotionState()
        {
            if (settingsMotionTrack != null)
            {
                settingsMotionTrack.sprite = settingsReducedMotion
                    ? skin != null ? skin.SettingsToggleTrackOn : null
                    : skin != null ? skin.SettingsToggleTrackOff : null;
                settingsMotionTrack.color = settingsReducedMotion ? Color.white : SettingsMotionOffColor;
            }

            if (settingsMotionStateText != null)
            {
                settingsMotionStateText.text = settingsReducedMotion ? "ON" : "OFF";
            }

            if (settingsMotionStateRect != null)
            {
                var position = settingsMotionStateRect.anchoredPosition;
                position.x = settingsReducedMotion ? -41f : 43.6f;
                settingsMotionStateRect.anchoredPosition = position;
            }
        }

        private void RefreshSettingsVolumeState()
        {
            var bgm = settingsBgmSlider != null ? settingsBgmSlider.value : SaveManager.LoadBgmVolume();
            var sfx = settingsSfxSlider != null ? settingsSfxSlider.value : SaveManager.LoadSfxVolume();
            if (settingsBgmValueText != null)
            {
                settingsBgmValueText.text = Mathf.RoundToInt(bgm * 100f) + "%";
            }

            if (settingsSfxValueText != null)
            {
                settingsSfxValueText.text = Mathf.RoundToInt(sfx * 100f) + "%";
            }

            if (settingsBgmIcon != null && skin != null)
            {
                settingsBgmIcon.sprite = bgm > 0.001f ? skin.SettingsBgmNormal : skin.SettingsBgmMuted;
            }

            if (settingsSfxIcon != null && skin != null)
            {
                settingsSfxIcon.sprite = sfx > 0.66f ? skin.SettingsSfxTwoWaves : sfx > 0.001f ? skin.SettingsSfxOneWave : skin.SettingsSfxMuted;
            }
        }


        private static void StretchWithOffsets(RectTransform rect, float left, float right, float bottom, float top)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }
    }
}
