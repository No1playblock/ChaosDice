using System;
using System.Linq;
using ChaosDice.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ChaosDice.ChaosDiceUiKit;

namespace ChaosDice
{
    public sealed partial class ChaosDiceRuntimeUI
    {
        private const bool SocialFriendFeaturesEnabled = false;

        private static readonly string[] SocialRelationshipObjectNames =
        {
            "ADD FRIEND",
            "REQUEST SENT",
            "FRIEND STATUS"
        };

        private static readonly string[] ProfileStatRowNames =
        {
            "BestWaveRow",
            "TotalPlayRow",
            "CumulativeKillsRow",
            "YachuCountRow"
        };

        private void RetrofitSocialVisuals()
        {
            RetrofitSettingsVisuals();
            RetrofitLeaderboardVisuals();
            RetrofitProfileVisuals();
        }

        private void RetrofitSettingsVisuals()
        {
            if (settingsOverlayPanel == null)
            {
                return;
            }

            var root = settingsOverlayPanel.transform;
            SetSocialImage(root.gameObject, ChaosDiceUiPalette.BgYard);

            foreach (var cardName in new[] { "AudioCard", "GameplayCard", "AccountCard" })
            {
                SetSocialImage(FindChild(root, cardName), ChaosDiceUiPalette.PanelCream);
            }

            var logout = FindChild(root, "SETTINGS_LOGOUT");
            SetSocialImage(logout, ChaosDiceUiPalette.BtnSecondary);
            SetSocialText(logout, ChaosDiceUiPalette.TextBody);

            var version = FindChild(root, "Version");
            SetSocialText(version, ChaosDiceUiPalette.TextSecondary);
            var versionLabel = FindFirstLabel(version);
            if (versionLabel != null)
            {
                versionLabel.text = SettingsVersionLabel();
            }

            var resetPanel = FindChild(root, "DataResetPanel");
            SetSocialText(FindChild(resetPanel != null ? resetPanel.transform : null, "Title"), ChaosDiceUiPalette.TextBody);
            SetSocialText(FindChild(resetPanel != null ? resetPanel.transform : null, "Description"), ChaosDiceUiPalette.TextSecondary);
            var reset = FindChild(resetPanel != null ? resetPanel.transform : null, "SETTINGS_RESET");
            SetSocialImage(reset, ChaosDiceUiPalette.PanelCream);
            SetSocialText(reset, ChaosDiceUiPalette.Red);
            EnsureSocialOutline(reset, ChaosDiceUiPalette.Red, 6f);
            SetSocialText(FindChild(root, "PauseRestriction"), ChaosDiceUiPalette.TextSecondary);

            RetrofitSettingsSlider(root, "SettingsBgmSlider");
            RetrofitSettingsSlider(root, "SettingsSfxSlider");

            var speedBackground = FindChild(root, "SpeedTabsBackground");
            SetSocialImage(speedBackground, ChaosDiceUiPalette.PanelSunken);
            var speedSelection = FindChild(root, "SettingsSpeedSelection");
            SetSocialImage(speedSelection, ChaosDiceUiPalette.HighlightSelect);
            SetSocialText(FindChild(root, "Speed1Label"), ChaosDiceUiPalette.TextBody);
            SetSocialText(FindChild(root, "Speed2Label"), ChaosDiceUiPalette.TextBody);
            SetSocialText(FindChild(root, "MotionDescription"), ChaosDiceUiPalette.TextSecondary);

            var motionTrack = FindChild(root, "SETTINGS_MOTION_TOGGLE");
            SetSocialImage(motionTrack, settingsReducedMotion ? ChaosDiceUiPalette.BtnPositive : ChaosDiceUiPalette.BgWallSlot);
            var motionKnob = FindChild(root, "SettingsMotionKnob");
            SetSocialImage(motionKnob, ChaosDiceUiPalette.PanelCream);

            var confirmation = FindChild(root, "SettingsResetConfirmation");
            SetSocialImage(confirmation, ChaosDiceUiPalette.Scrim);
            var confirmationPanel = FindChild(confirmation != null ? confirmation.transform : null, "Panel");
            SetSocialImage(confirmationPanel, ChaosDiceUiPalette.PanelCream);
            SetSocialText(FindChild(confirmationPanel != null ? confirmationPanel.transform : null, "Title"), ChaosDiceUiPalette.TextBody);

            DisableTransparentStructuralImages(root, confirmation);
            MakeSocialImagesOpaque(root, confirmation);
        }

        private void RetrofitSettingsSlider(Transform root, string sliderName)
        {
            var slider = FindChild(root, sliderName);
            if (slider == null)
            {
                return;
            }

            SetSocialImage(FindChild(slider.transform, "Background"), ChaosDiceUiPalette.BgWallSlot);
            SetSocialImage(FindChild(slider.transform, "Fill"), ChaosDiceUiPalette.HighlightSelect);
            SetSocialImage(FindChild(slider.transform, "Handle"), ChaosDiceUiPalette.PanelCream);
            SetSocialImage(FindChild(slider.transform, "Paw"), ChaosDiceUiPalette.Ink);
        }

        private void RetrofitLeaderboardVisuals()
        {
            if (leaderboardPanel == null)
            {
                return;
            }

            var root = leaderboardPanel.transform;
            var backdrop = FindChild(root, "LeaderboardBackdropDim");
            SetSocialImage(backdrop, ChaosDiceUiPalette.Scrim);
            SetSocialImage(FindChild(root, "PawLeft"), ChaosDiceUiPalette.FrameWood);
            SetSocialImage(FindChild(root, "PawRight"), ChaosDiceUiPalette.FrameWood);
            SetSocialText(FindChild(root, "LeaderboardTitle"), ChaosDiceUiPalette.TextBody);
            SetSocialText(FindChild(root, "PageDots"), ChaosDiceUiPalette.TextSecondary);
            SetSocialText(FindChild(root, "RankRule"), ChaosDiceUiPalette.TextSecondary);
            SetSocialImage(FindDirectChild(root, "RankRulePawLeft"), ChaosDiceUiPalette.Ink);
            SetSocialImage(FindDirectChild(root, "RankRulePawRight"), ChaosDiceUiPalette.Ink);

            var addFriend = FindDirectChild(root, "ADD FRIEND");
            ConfigureDisabledSocialEntry(addFriend);
            var requests = FindDirectChild(root, "REQUESTS");
            ConfigureDisabledSocialEntry(requests);
            SetSocialImage(FindChild(requests != null ? requests.transform : null, "EnvelopeIcon"), ChaosDiceUiPalette.TextDisabled);
            SetSocialText(FindChild(requests != null ? requests.transform : null, "Text"), ChaosDiceUiPalette.TextDisabled);
            SetSocialActive(FindChild(requests != null ? requests.transform : null, "Badge"), false);
            SetSocialActive(FindChild(requests != null ? requests.transform : null, "BadgeCount"), false);

            var tabs = FindChild(root, "TabSelector");
            SetSocialImage(tabs, ChaosDiceUiPalette.PanelSunken);
            ConfigureLeaderboardScopeTab(FindChild(tabs != null ? tabs.transform : null, "ALL"), true);
            ConfigureLeaderboardScopeTab(FindChild(tabs != null ? tabs.transform : null, "FRIENDS"), false);
            leaderboardShowingFriends = false;

            HideLeaderboardRelationshipChips(root);
            RetrofitLeaderboardMedals(root);
            RetrofitLeaderboardPlayerPortrait(root);
            RetrofitLeaderboardBottomNav(root);

            DisableTransparentStructuralImages(root, backdrop);
            MakeSocialImagesOpaque(root, backdrop);
        }

        private void EnsureLeaderboardHeaderIcon(GameObject parent, string name, Sprite sprite)
        {
            if (parent == null)
            {
                return;
            }

            var icon = FindChild(parent.transform, name);
            if (icon == null)
            {
                icon = AddPixelImage(parent.transform, name, sprite, 0, 0, 64, 64, ChaosDiceUiPalette.TextDisabled, true).gameObject;
            }

            var image = icon.GetComponent<Image>();
            if (image != null)
            {
                image.sprite = sprite;
                image.preserveAspect = true;
                image.raycastTarget = false;
                image.color = ChaosDiceUiPalette.TextDisabled;
            }
        }

        private void RetrofitLeaderboardPlayerPortrait(Transform root)
        {
            var myRank = FindChild(root, "MyRankRow");
            var portraitObject = FindChild(myRank != null ? myRank.transform : null, "PortraitImage");
            var portrait = portraitObject != null ? portraitObject.GetComponent<Image>() : null;
            if (portrait == null)
            {
                return;
            }

            var sprite = skin != null ? skin.LeaderboardPlayerPortrait : null;
            if (sprite == null && skin != null)
            {
                sprite = skin.GetCommanderPortraitSprite(0);
            }

            portrait.sprite = sprite;
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;
            portrait.color = Color.white;
        }

        private void ConfigureLeaderboardScopeTab(GameObject tab, bool selected)
        {
            if (tab == null)
            {
                return;
            }

            var image = tab.GetComponent<Image>();
            if (image == null)
            {
                image = tab.AddComponent<Image>();
            }

            image.color = selected ? ChaosDiceUiPalette.HighlightSelect : ChaosDiceUiPalette.BtnDisabled;
            image.raycastTarget = selected;
            var button = tab.GetComponent<Button>();
            if (button != null)
            {
                button.targetGraphic = image;
                button.interactable = selected;
            }

            SetSocialText(tab, selected ? ChaosDiceUiPalette.TextBody : ChaosDiceUiPalette.TextDisabled);
        }

        private void ConfigureDisabledSocialEntry(GameObject target)
        {
            if (target == null)
            {
                return;
            }

            SetSocialImage(target, ChaosDiceUiPalette.BtnDisabled);
            SetSocialText(target, ChaosDiceUiPalette.TextDisabled);
            var button = target.GetComponent<Button>();
            if (button != null)
            {
                button.interactable = false;
            }
        }

        private void HideLeaderboardRelationshipChips(Transform root)
        {
            var topAdd = FindDirectChild(root, "ADD FRIEND");
            var topRequests = FindDirectChild(root, "REQUESTS");
            foreach (var item in root.GetComponentsInChildren<Transform>(true))
            {
                if (!SocialRelationshipObjectNames.Contains(item.name))
                {
                    continue;
                }

                if (item.gameObject == topAdd || item.gameObject == topRequests)
                {
                    continue;
                }

                item.gameObject.SetActive(false);
            }
        }

        private void RetrofitLeaderboardMedals(Transform root)
        {
            for (var rank = 1; rank <= 3; rank++)
            {
                var row = FindChild(root, "Rank" + rank);
                var badge = FindChild(row != null ? row.transform : null, "RankBadge");
                SetSocialImage(badge, Color.white);
            }
        }

        private void RetrofitLeaderboardBottomNav(Transform root)
        {
            var nav = FindChild(root, "NavBottomBar");
            if (nav == null)
            {
                nav = FindChild(root, "BottomNav");
            }

            SetSocialImage(nav, ChaosDiceUiPalette.PanelCream);
            foreach (var tabName in new[] { "COMMANDERS", "LOBBY", "RANK" })
            {
                var tab = FindChild(nav != null ? nav.transform : null, tabName);
                var selected = tabName == "RANK";
                SetSocialImage(tab, selected ? ChaosDiceUiPalette.HighlightSelect : ChaosDiceUiPalette.PanelSunken);
                SetSocialText(FindChild(tab != null ? tab.transform : null, "Text"), ChaosDiceUiPalette.TextBody);
            }

            var selectedTab = FindChild(nav != null ? nav.transform : null, "SelectedTab");
            if (selectedTab != null)
            {
                var selectedImage = selectedTab.GetComponent<Image>();
                if (selectedImage == null)
                {
                    selectedImage = selectedTab.AddComponent<Image>();
                }

                selectedImage.sprite = skin != null ? skin.MainLobbyV4NavSelectedTab : null;
                selectedImage.type = selectedImage.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
                selectedImage.preserveAspect = false;
                selectedImage.raycastTarget = false;

                SetSocialImage(selectedTab, ChaosDiceUiPalette.HighlightSelect);
                selectedImage.enabled = false;
            }

            var pointer = FindChild(selectedTab != null ? selectedTab.transform : null, LobbySelectedPointerName);
            SetSocialText(pointer, ChaosDiceUiPalette.HighlightSelect);
        }

        private void RetrofitProfileVisuals()
        {
            if (profileOverlayPanel == null)
            {
                return;
            }

            var root = profileOverlayPanel.transform;
            SetSocialImage(root.gameObject, ChaosDiceUiPalette.Scrim);
            var card = FindChild(root, "ProfileCard");
            SetSocialImage(card, ChaosDiceUiPalette.PanelCream);

            var close = FindChild(card != null ? card.transform : null, "CLOSE");
            SetSocialImage(close, ChaosDiceUiPalette.PanelCream);
            SetSocialText(close, ChaosDiceUiPalette.Ink);

            var edit = FindChild(card != null ? card.transform : null, "EDIT NAME");
            ConfigureDisabledSocialEntry(edit);

            SetSocialText(FindChild(card != null ? card.transform : null, "FriendCodeLabel"), ChaosDiceUiPalette.TextSecondary);
            var friendCode = FindChild(card != null ? card.transform : null, "FriendCodeSection");
            SetSocialImage(friendCode, ChaosDiceUiPalette.PanelSunken);
            SetSocialText(FindChild(friendCode != null ? friendCode.transform : null, "FriendCode"), ChaosDiceUiPalette.TextDisabled);
            foreach (var commandName in new[] { "COPY", "SHARE" })
            {
                ConfigureDisabledSocialEntry(FindChild(friendCode != null ? friendCode.transform : null, commandName));
            }

            foreach (var rowName in ProfileStatRowNames)
            {
                var row = FindChild(card != null ? card.transform : null, rowName);
                SetSocialImage(row, ChaosDiceUiPalette.PanelSunken);
                SetSocialImage(FindChild(row != null ? row.transform : null, "Icon"), ChaosDiceUiPalette.PanelBrownDeep);
                SetSocialText(row, ChaosDiceUiPalette.TextBody);
                SetSocialActive(row, true);
            }

            var settings = FindChild(card != null ? card.transform : null, "SETTINGS");
            SetSocialImage(settings, ChaosDiceUiPalette.PanelSunken);
            SetSocialImage(FindChild(settings != null ? settings.transform : null, "Icon"), ChaosDiceUiPalette.Ink);
            SetSocialText(settings, ChaosDiceUiPalette.TextBody);

            var mailbox = FindChild(card != null ? card.transform : null, "MAILBOX");
            SetSocialImage(mailbox, ChaosDiceUiPalette.PanelSunken);
            SetSocialImage(FindChild(mailbox != null ? mailbox.transform : null, "Icon"), ChaosDiceUiPalette.Ink);
            SetSocialText(mailbox, ChaosDiceUiPalette.TextBody);
            ConfigureDisabledSocialEntry(mailbox);


            DisableTransparentStructuralImages(root, root.gameObject);
            MakeSocialImagesOpaque(root, root.gameObject);
        }

        private void ShowSocialFeatureNotice()
        {
            var label = FindFirstLabel(FindChild(leaderboardPanel != null ? leaderboardPanel.transform : null, "RankRule"));
            if (label != null)
            {
                label.text = "친구 기능은 다음 업데이트에 열려요";
                label.color = ChaosDiceUiPalette.TextSecondary;
            }
        }

        private static string SettingsVersionLabel()
        {
            var version = string.IsNullOrWhiteSpace(Application.version) ? "0.0.0" : Application.version;
#if UNITY_EDITOR
            var build = UnityEditor.PlayerSettings.Android.bundleVersionCode.ToString();
#else
            var build = string.IsNullOrWhiteSpace(Application.buildGUID)
                ? "0"
                : Application.buildGUID.Substring(0, Mathf.Min(8, Application.buildGUID.Length));
#endif
            return "v" + version + " (build " + build + ")";
        }

        private static GameObject FindDirectChild(Transform parent, string name)
        {
            if (parent == null)
            {
                return null;
            }

            for (var i = 0; i < parent.childCount; i++)
            {
                var child = parent.GetChild(i);
                if (child.name == name)
                {
                    return child.gameObject;
                }
            }

            return null;
        }

        private static void SetSocialImage(GameObject target, Color color)
        {
            if (target == null)
            {
                return;
            }

            var image = target.GetComponent<Image>();
            if (image == null)
            {
                return;
            }

            image.enabled = true;
            image.color = color;
        }

        private static void SetSocialText(GameObject target, Color color)
        {
            if (target == null)
            {
                return;
            }

            foreach (var text in target.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                text.color = color;
            }
        }

        private static void SetSocialActive(GameObject target, bool active)
        {
            if (target != null && target.activeSelf != active)
            {
                target.SetActive(active);
            }
        }

        private static void EnsureSocialOutline(GameObject target, Color color, float width)
        {
            if (target == null)
            {
                return;
            }

            var outline = target.GetComponent<Outline>();
            if (outline == null)
            {
                outline = target.AddComponent<Outline>();
            }

            outline.effectColor = color;
            outline.effectDistance = new Vector2(width, -width);
            outline.useGraphicAlpha = true;
        }

        private static void DisableTransparentStructuralImages(Transform root, GameObject dimRoot)
        {
            if (root == null)
            {
                return;
            }

            foreach (var image in root.GetComponentsInChildren<Image>(true))
            {
                if (image.gameObject == dimRoot)
                {
                    continue;
                }

                if (image.sprite == null && image.color.a <= 0.001f)
                {
                    image.enabled = false;
                }
            }
        }

        private static void MakeSocialImagesOpaque(Transform root, GameObject dimRoot)
        {
            if (root == null)
            {
                return;
            }

            foreach (var image in root.GetComponentsInChildren<Image>(true))
            {
                if (!image.enabled || image.gameObject == dimRoot)
                {
                    continue;
                }

                var color = image.color;
                color.a = 1f;
                image.color = color;
            }
        }
    }
}
