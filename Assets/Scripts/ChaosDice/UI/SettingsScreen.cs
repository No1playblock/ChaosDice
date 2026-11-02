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
                settingsAccountStatusText.text = AccountSessionEvents.IsRankEligible
                    ? AccountSessionEvents.Nickname + " - 로그인됨"
                    : AccountSessionEvents.IsAuthenticated ? "닉네임 설정이 필요해요" : "순위를 준비하는 중이에요";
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


    }
}
