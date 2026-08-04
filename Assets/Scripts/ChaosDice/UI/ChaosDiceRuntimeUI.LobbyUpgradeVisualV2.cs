using ChaosDice.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice
{
    public sealed partial class ChaosDiceRuntimeUI
    {
        private const string MainLobbyVisualV2MarkerName = "_LobbyVisualV2";
        private const string CommanderRosterVisualV2MarkerName = "_CommanderRosterVisualV2";
        private const string CommanderDetailVisualV2MarkerName = "_CommanderDetailVisualV2";
        private const string LobbyNotificationBadgeName = "ProfileNotificationBadge";
        private const string LobbySelectedPointerName = "ActivePointer";
        private static readonly Color CommanderDetailSelectedTabColorV2 = new Color32(255, 246, 78, 255);

        private void EnsureMainLobbyVisualV2()
        {
            if (commanderPanel == null)
            {
                return;
            }

            var changed = EnsureVisualMarkerV2(commanderPanel.transform, MainLobbyVisualV2MarkerName);
            var topBar = FindChild(commanderPanel.transform, "TopResourceBar");
            topBar = topBar ?? FindChild(commanderPanel.transform, "TopNavBar");
            var bellSlot = FindChild(topBar != null ? topBar.transform : null, "SilverBellResourceSlot");
            changed |= RemoveTopResourceBarChromeV2(topBar);
            changed |= SetVisualImageColorV2(bellSlot, ChaosDiceUiPalette.PanelCream, true);
            changed |= SetVisualTextColorV2(FindChild(bellSlot != null ? bellSlot.transform : null, "LobbySilverBellAmount"), ChaosDiceUiPalette.TextBody);

            var currencyPlus = FindChild(bellSlot != null ? bellSlot.transform : null, "CurrencyPlus");
            if (currencyPlus != null)
            {
                DestroyUiObject(currencyPlus);
                changed = true;
            }

            changed |= SetVisualTextColorV2(FindChild(commanderPanel.transform, "CharacterName"), ChaosDiceUiPalette.TextBody);
            var styleBadge = FindChild(commanderPanel.transform, "CharacterStyleBadge");
            changed |= SetVisualImageColorV2(styleBadge, ChaosDiceUiPalette.BtnPrimaryCta, true);
            changed |= SetVisualTextColorV2(styleBadge, ChaosDiceUiPalette.TextBody);
            changed |= SetVisualTextColorV2(FindChild(commanderPanel.transform, "CharacterBestRecord"), ChaosDiceUiPalette.TextBody);
            changed |= SetVisualTextColorV2(FindChild(commanderPanel.transform, "CharacterImageFallback"), ChaosDiceUiPalette.TextBody);

            var glow = FindChild(commanderPanel.transform, "CharacterGlow");
            if (glow != null)
            {
                DestroyUiObject(glow);
                changed = true;
            }

            changed |= EnsureLobbyNotificationBadgeVisualV2(commanderPanel.transform);
            changed |= EnsureLobbyProfileChipSize(commanderPanel.transform);
            changed |= EnsureLobbyChuruChip(commanderPanel.transform);
            changed |= EnsureLobbySelectedPointerVisualV2(commanderPanel.transform);
            MarkLobbyVisualV2Dirty(changed);
        }

        private void EnsureCommanderRosterVisualV2()
        {
            if (commanderUpgradePanel == null
                || Application.isPlaying && !BalanceDatabaseBootstrap.IsLoaded)
            {
                return;
            }

            var changed = EnsureVisualMarkerV2(commanderUpgradePanel.transform, CommanderRosterVisualV2MarkerName);
            var background = commanderUpgradePanel.GetComponent<Image>();
            if (background != null)
            {
                // The yard sprite owns its painted detail; BG_Yard is the fallback when it is absent.
                var desired = background.sprite != null ? Color.white : ChaosDiceUiPalette.BgYard;
                changed |= SetVisualColorV2(background, desired);
            }

            var topBar = FindChild(commanderUpgradePanel.transform, "TopResourceBar");
            var bellSlot = FindChild(topBar != null ? topBar.transform : null, "SilverBellResourceSlot");
            changed |= RemoveTopResourceBarChromeV2(topBar);
            changed |= SetVisualImageColorV2(bellSlot, ChaosDiceUiPalette.PanelCream, true);
            changed |= SetVisualTextColorV2(FindChild(bellSlot != null ? bellSlot.transform : null, "LobbySilverBellAmount"), ChaosDiceUiPalette.TextBody);
            var currencyPlus = FindChild(bellSlot != null ? bellSlot.transform : null, "CurrencyPlus");
            if (currencyPlus != null)
            {
                DestroyUiObject(currencyPlus);
                changed = true;
            }

            var scroll = FindChild(commanderUpgradePanel.transform, "CommanderUpgradeScroll");
            var content = FindCommanderUpgradeContent(scroll != null ? scroll.transform : null);
            var commanders = GetCommanderProfiles();
            if (content != null && commanders != null)
            {

                for (var i = 0; i < content.childCount; i++)
                {
                    var card = content.GetChild(i).gameObject;
                    var command = card.GetComponent<UiCommandTag>();
                    if (command == null || command.Command != UiCommand.CommanderCard)
                    {
                        continue;
                    }

                    var commanderIndex = Mathf.Clamp(command.Param, 0, commanders.Length - 1);
                    var commander = commanders[commanderIndex];
                    changed |= SetVisualImageColorV2(card, ChaosDiceUiPalette.PanelCream, true);
                    var name = FindChild(card.transform, "Name");
                    changed |= SetVisualTextColorV2(name, ChaosDiceUiPalette.TextBody);
                    changed |= SetVisualFontSizeV2(name, 68f);

                    var subtitle = FindChild(card.transform, "FeatureTag");
                    var subtitleImage = subtitle != null ? subtitle.GetComponent<Image>() : null;
                    if (subtitleImage != null)
                    {
                        if (subtitleImage.sprite != null)
                        {
                            subtitleImage.sprite = null;
                            changed = true;
                        }

                        changed |= SetVisualColorV2(subtitleImage, Color.clear);
                    }
                    changed |= SetVisualTextColorV2(subtitle, ChaosDiceUiPalette.TextSecondary);
                    changed |= SetVisualFontSizeV2(subtitle, 22f);

                    var mastery = GetCommanderMasteryRankV2(commander);
                    var progress = FindFirstLabel(FindChild(card.transform, "ProgressText"));
                    var progressText = mastery + "/" + CommanderUpgradeV2MasteryMaxRank;
                    if (progress != null && progress.text != progressText)
                    {
                        progress.text = progressText;
                        changed = true;
                    }
                    changed |= SetVisualTextColorV2(FindChild(card.transform, "ProgressText"), ChaosDiceUiPalette.TextBody);
                    changed |= SetVisualFontSizeV2(FindChild(card.transform, "ProgressText"), 34f);

                    var badge = FindChild(card.transform, "UpgradeBadge");
                    if (badge != null)
                    {
                        changed |= SetVisualImageColorV2(badge, ChaosDiceUiPalette.BtnPrimaryCta, true);
                        var badgeText = FindChild(badge.transform, "Text");
                        if (badgeText == null)
                        {
                            AddPixelText(badge.transform, "Text", "↑강화", 0, 0, 64, 36, 20,
                                ChaosDiceUiPalette.TextBody, TextAlignmentOptions.Center);
                            changed = true;
                        }
                        changed |= SetVisualTextV2(badge, "Text", "↑강화");
                        changed |= SetVisualTextColorV2(badge, ChaosDiceUiPalette.TextBody);
                    }


                }
            }

            changed |= EnsureLobbySelectedPointerVisualV2(commanderUpgradePanel.transform);
            changed |= EnsureLobbyChuruChip(commanderUpgradePanel.transform);
            MarkLobbyVisualV2Dirty(changed);
        }

        private void EnsureCommanderDetailVisualV2()
        {
            if (commanderDetailUpgradeOverlayPanel == null
                || Application.isPlaying && !BalanceDatabaseBootstrap.IsLoaded)
            {
                return;
            }

            var changed = EnsureVisualMarkerV2(commanderDetailUpgradeOverlayPanel.transform, CommanderDetailVisualV2MarkerName);
            changed |= SetVisualColorV2(commanderDetailUpgradeOverlayPanel.GetComponent<Image>(), ChaosDiceUiPalette.Scrim);
            changed |= RemoveVisualOutlineV2(commanderDetailUpgradeOverlayPanel);
            var modal = FindChild(commanderDetailUpgradeOverlayPanel.transform, "DetailUpgradeModal");
            if (modal == null)
            {
                MarkLobbyVisualV2Dirty(changed);
                return;
            }

            changed |= SetVisualImageColorV2(modal, ChaosDiceUiPalette.PanelCream, true);
            var mastery = FindChild(modal.transform, "MasteryInfo");
            changed |= SetVisualImageColorV2(mastery, ChaosDiceUiPalette.PanelBrownDeep, true);
            changed |= SetVisualTextColorV2(mastery, ChaosDiceUiPalette.TextOnDark);
            var passiveRank = 0;
            var ultimateRank = 0;
            var profiles = GetCommanderProfiles();
            CommanderProfile commander = null;
            if (profiles != null && profiles.Length > 0)
            {
                commander = profiles[Mathf.Clamp(commanderDetailUpgradeIndex, 0, profiles.Length - 1)];
                passiveRank = GetCommanderTrackRankV2(commander, false);
                ultimateRank = GetCommanderTrackRankV2(commander, true);
            }

            var masteryValue = FindFirstLabel(FindChild(mastery != null ? mastery.transform : null, "Value"));
            var masteryText = (passiveRank + ultimateRank) + "/" + CommanderUpgradeV2MasteryMaxRank;
            if (masteryValue != null && masteryValue.text != masteryText)
            {
                masteryValue.text = masteryText;
                changed = true;
            }

            var tabs = FindChild(modal.transform, "TrackTabs");
            if (tabs != null)
            {
                var tabsImage = tabs.GetComponent<Image>();
                if (tabsImage != null)
                {
                    if (tabsImage.sprite != null)
                    {
                        tabsImage.sprite = null;
                        changed = true;
                    }
                    changed |= SetVisualColorV2(tabsImage, Color.clear);
                    if (tabsImage.raycastTarget)
                    {
                        tabsImage.raycastTarget = false;
                        changed = true;
                    }
                }

                var passive = FindChild(tabs.transform, "PASSIVE TAB");
                var ultimate = FindChild(tabs.transform, "ULTIMATE TAB");
                changed |= ApplyCommanderDetailTabVisualV2(passive, !commanderDetailUltimateTab);
                changed |= ApplyCommanderDetailTabVisualV2(ultimate, commanderDetailUltimateTab);
                changed |= UseSharedCommanderDetailTabSpriteV2(passive, ultimate);
                changed |= SetVisualTextV2(passive, "PassiveTabProgress", "강화 " + passiveRank + "/" + CommanderUpgradeV2TrackMaxRank);
                changed |= SetVisualTextV2(ultimate, "UltimateTabProgress", "강화 " + ultimateRank + "/" + CommanderUpgradeV2TrackMaxRank);
                if (commander != null)
                {
                    var passiveBadge = FindChild(passive != null ? passive.transform : null, "UpgradeBadge");
                    var passiveBadgeVisible = HasAffordableBranchV2(commander, false);
                    if (passiveBadge != null && passiveBadge.activeSelf != passiveBadgeVisible)
                    {
                        passiveBadge.SetActive(passiveBadgeVisible);
                        changed = true;
                    }

                    var ultimateBadge = FindChild(ultimate != null ? ultimate.transform : null, "UpgradeBadge");
                    var ultimateBadgeVisible = HasAffordableBranchV2(commander, true);
                    if (ultimateBadge != null && ultimateBadge.activeSelf != ultimateBadgeVisible)
                    {
                        ultimateBadge.SetActive(ultimateBadgeVisible);
                        changed = true;
                    }
                }
            }

            var charge = FindChild(modal.transform, "ChargeBadge");
            changed |= SetVisualImageColorV2(charge, ChaosDiceUiPalette.PanelBrownDeep, true);
            changed |= SetVisualTextColorV2(charge, ChaosDiceUiPalette.TextOnDark);
            if (charge != null && charge.activeSelf != commanderDetailUltimateTab)
            {
                charge.SetActive(commanderDetailUltimateTab);
                changed = true;
            }
            if (commander != null)
            {
                changed |= SetVisualTextV2(charge, "Text", commander.UltimateChargeDescription);
            }

            for (var i = 0; i < CommanderUpgradeV2BranchCount; i++)
            {
                var branch = FindChild(modal.transform, "BranchCard" + (char)('A' + i));
                if (branch == null)
                {
                    continue;
                }

                changed |= SetVisualImageColorV2(branch, ChaosDiceUiPalette.PanelSunken, true);
                changed |= SetVisualTextColorV2(FindChild(branch.transform, "Title"), ChaosDiceUiPalette.TextBody);
                var letterBadge = FindChild(branch.transform, "LetterBadge");
                if (letterBadge != null)
                {
                    DestroyUiObject(letterBadge);
                    changed = true;
                }

                var rank = GetDisplayedCommanderBranchRankV2(i);
                var description = FindChild(branch.transform, "Description");
                changed |= SetVisualTextColorV2(description,
                    rank == 0 ? ChaosDiceUiPalette.TextDisabled : ChaosDiceUiPalette.TextBody);

                var next = FindChild(branch.transform, "NextValue");
                var nextImage = next != null ? next.GetComponent<Image>() : null;
                if (nextImage != null)
                {
                    if (nextImage.sprite != null)
                    {
                        nextImage.sprite = null;
                        changed = true;
                    }
                    changed |= SetVisualColorV2(nextImage, Color.clear);
                }
                changed |= SetVisualTextColorV2(next, ChaosDiceUiPalette.Brown);
                var nextLabel = FindFirstLabel(FindChild(next != null ? next.transform : null, "Text"));
                if (nextLabel != null && nextLabel.text.Contains("->"))
                {
                    nextLabel.text = nextLabel.text.Replace("->", "→");
                    changed = true;
                }

                var upgrade = FindChild(branch.transform, "UPGRADE");
                changed |= SetVisualImageColorV2(upgrade, ChaosDiceUiPalette.BtnPrimaryCta, true);
                changed |= SetVisualTextColorV2(upgrade, ChaosDiceUiPalette.TextBody);
                changed |= EnsureCommanderUpgradeV2RankPipCount(branch.transform);
                SetCommanderUpgradeV2RankPips(branch.transform, rank);
            }

            var reset = FindChild(modal.transform, "TRACK RESET");
            changed |= SetVisualImageColorV2(reset, ChaosDiceUiPalette.PanelCream, true);
            changed |= SetVisualTextColorV2(reset, ChaosDiceUiPalette.TextBody);
            var resetHint = FindChild(modal.transform, "ResetHint");
            if (resetHint != null)
            {
                DestroyUiObject(resetHint);
                changed = true;
            }

            var resetConfirmation = FindChild(modal.transform, "TrackResetConfirmation");
            changed |= SetVisualColorV2(resetConfirmation != null ? resetConfirmation.GetComponent<Image>() : null, ChaosDiceUiPalette.Scrim);
            changed |= RemoveVisualOutlineV2(resetConfirmation);
            changed |= SetVisualImageColorV2(FindChild(resetConfirmation != null ? resetConfirmation.transform : null, "Panel"), ChaosDiceUiPalette.PanelCream, true);
            MarkLobbyVisualV2Dirty(changed);
        }

        private int GetDisplayedCommanderBranchRankV2(int branchIndex)
        {
            var profiles = GetCommanderProfiles();
            if (profiles == null || profiles.Length == 0)
            {
                return 0;
            }

            var commander = profiles[Mathf.Clamp(commanderDetailUpgradeIndex, 0, profiles.Length - 1)];
            return GetCommanderBranchRank(commander, CommanderBranchIdV2(commanderDetailUltimateTab, branchIndex));
        }

        private int GetCommanderMasteryRankV2(CommanderProfile commander)
        {
            return GetCommanderTrackRankV2(commander, false) + GetCommanderTrackRankV2(commander, true);
        }

        private bool EnsureCommanderUpgradeV2RankPipCount(Transform branch)
        {
            var pips = FindChild(branch, "Pips");
            if (pips == null)
            {
                return false;
            }

            var changed = false;
            for (var i = pips.transform.childCount - 1; i >= 0; i--)
            {
                var child = pips.transform.GetChild(i).gameObject;
                int level;
                if (child.name.StartsWith("Level") && int.TryParse(child.name.Substring("Level".Length), out level)
                    && level > CommanderUpgradeV2BranchMaxRank)
                {
                    DestroyUiObject(child);
                    changed = true;
                }
            }

            const float containerWidth = 182f;
            const float spacing = 8f;
            var pipSize = Mathf.Min(34f,
                (containerWidth - spacing * (CommanderUpgradeV2BranchMaxRank - 1)) / CommanderUpgradeV2BranchMaxRank);
            var totalWidth = pipSize * CommanderUpgradeV2BranchMaxRank + spacing * (CommanderUpgradeV2BranchMaxRank - 1);
            var startX = -totalWidth * 0.5f + pipSize * 0.5f;

            for (var level = 1; level <= CommanderUpgradeV2BranchMaxRank; level++)
            {
                var pip = FindChild(pips.transform, "Level" + level);
                if (pip == null)
                {
                    var image = AddPixelImage(pips.transform, "Level" + level,
                        skin != null ? skin.CommanderOverlayV2BranchPipOff : null,
                        0f, 0f, pipSize, pipSize, Color.white, false);
                    pip = image.gameObject;
                    changed = true;
                }

                var rect = pip.GetComponent<RectTransform>();
                var position = new Vector2(startX + (level - 1) * (pipSize + spacing), 0f);
                if (rect != null && (rect.anchoredPosition != position || rect.sizeDelta != new Vector2(pipSize, pipSize)))
                {
                    Place(rect, position.x, position.y, pipSize, pipSize);
                    changed = true;
                }
            }

            return changed;
        }

        private bool EnsureLobbyNotificationBadgeVisualV2(Transform lobby)
        {
            var profile = FindChild(lobby, "LobbyProfile");
            var portrait = FindChild(profile != null ? profile.transform : null, "ProfilePortrait");
            if (portrait == null)
            {
                return false;
            }

            var changed = false;
            var badge = FindChild(profile.transform, LobbyNotificationBadgeName);
            if (badge == null)
            {
                badge = AddPixelPanel(portrait.transform, LobbyNotificationBadgeName, 0, 0, 56, 56,
                    ChaosDiceUiPalette.NotifyBadge, skin != null ? skin.LeaderboardRequestBadgeRed : null);
                PlaceAnchored(badge.GetComponent<RectTransform>(), Vector2.one, Vector2.one, 8f, -8f, 56f, 56f);
                AddPixelText(badge.transform, "Count", string.Empty, 0, 0, 48, 48, 22,
                    ChaosDiceUiPalette.TextOnDark, TextAlignmentOptions.Center);
                changed = true;
            }

            changed |= SetVisualImageColorV2(badge, ChaosDiceUiPalette.NotifyBadge, true);
            changed |= SetVisualTextColorV2(badge, ChaosDiceUiPalette.TextOnDark);
            var count = Mathf.Max(0, socialRequestCount);
            var label = FindFirstLabel(FindChild(badge.transform, "Count"));
            var value = count > 9 ? "9+" : count.ToString();
            if (label != null && label.text != value)
            {
                label.text = value;
                changed = true;
            }

            var visible = count > 0;
            if (badge.activeSelf != visible)
            {
                badge.SetActive(visible);
                changed = true;
            }

            return changed;
        }

        private void RefreshMainLobbyNotificationBadgeVisualV2()
        {
            if (commanderPanel != null)
            {
                MarkLobbyVisualV2Dirty(EnsureLobbyNotificationBadgeVisualV2(commanderPanel.transform));
            }
        }

        private bool EnsureLobbySelectedPointerVisualV2(Transform screen)
        {
            var nav = FindChild(screen, "NavBottomBar");
            if (nav == null)
            {
                return false;
            }

            var selected = FindChild(nav.transform, "SelectedTab");
            if (selected == null)
            {
                return false;
            }

            var pointer = FindChild(selected.transform, LobbySelectedPointerName);
            if (pointer != null)
            {
                return SetVisualTextColorV2(pointer, ChaosDiceUiPalette.HighlightSelect);
            }

            var label = AddPixelText(selected.transform, LobbySelectedPointerName, "▲", 0, 126, 56, 42, 38,
                ChaosDiceUiPalette.HighlightSelect, TextAlignmentOptions.Center);
            label.raycastTarget = false;
            return true;
        }

        private bool ApplyCommanderDetailTabVisualV2(GameObject tab, bool active)
        {
            if (tab == null)
            {
                return false;
            }

            var changed = false;
            var image = tab.GetComponent<Image>();
            if (image == null)
            {
                image = tab.AddComponent<Image>();
                changed = true;
            }

            changed |= SetVisualColorV2(image,
                active ? CommanderDetailSelectedTabColorV2 : Color.white);
            changed |= RemoveVisualOutlineV2(tab);

            var badge = FindChild(tab.transform, "UpgradeBadge");
            if (badge != null)
            {
                changed |= SetVisualColorV2(badge.GetComponent<Image>(), ChaosDiceUiPalette.BtnPrimaryCta);
                changed |= SetVisualTextColorV2(badge, Color.white);
            }

            var frameName = tab.name == "PASSIVE TAB" ? "PassiveActiveFrame" : "UltimateActiveFrame";
            var frame = FindChild(tab.transform.parent, frameName);
            if (frame != null && frame.activeSelf)
            {
                frame.SetActive(false);
                changed = true;
            }

            return changed;
        }

        private static bool UseSharedCommanderDetailTabSpriteV2(GameObject passive, GameObject ultimate)
        {
            var passiveImage = passive != null ? passive.GetComponent<Image>() : null;
            var ultimateImage = ultimate != null ? ultimate.GetComponent<Image>() : null;
            if (passiveImage == null || ultimateImage == null)
            {
                return false;
            }

            var sharedSprite = passiveImage.sprite != null ? passiveImage.sprite : ultimateImage.sprite;
            if (sharedSprite == null)
            {
                return false;
            }

            var changed = false;
            if (passiveImage.sprite != sharedSprite)
            {
                passiveImage.sprite = sharedSprite;
                changed = true;
            }
            if (ultimateImage.sprite != sharedSprite)
            {
                ultimateImage.sprite = sharedSprite;
                changed = true;
            }

            return changed;
        }

        private static bool SetVisualImageColorV2(GameObject target, Color color, bool spriteOwnsOutline)
        {
            if (target == null)
            {
                return false;
            }

            var image = target.GetComponent<Image>();
            if (image == null)
            {
                image = target.AddComponent<Image>();
            }

            var changed = SetVisualColorV2(image, color);
            if (!spriteOwnsOutline || image.sprite == null)
            {
                changed |= EnsureVisualOutlineV2(target, true, 6f);
            }
            return changed;
        }

        private static bool SetVisualColorV2(Graphic graphic, Color color)
        {
            if (graphic == null || graphic.color == color)
            {
                return false;
            }

            graphic.color = color;
            return true;
        }

        private static bool SetVisualTextColorV2(GameObject target, Color color)
        {
            if (target == null)
            {
                return false;
            }

            var changed = false;
            var labels = target.GetComponentsInChildren<TMP_Text>(true);
            for (var i = 0; i < labels.Length; i++)
            {
                if (labels[i].color != color)
                {
                    labels[i].color = color;
                    changed = true;
                }
            }
            return changed;
        }

        private static bool SetVisualFontSizeV2(GameObject target, float fontSize)
        {
            if (target == null)
            {
                return false;
            }

            var changed = false;
            var labels = target.GetComponentsInChildren<TMP_Text>(true);
            for (var i = 0; i < labels.Length; i++)
            {
                if (!Mathf.Approximately(labels[i].fontSize, fontSize))
                {
                    labels[i].fontSize = fontSize;
                    changed = true;
                }
            }
            return changed;
        }

        private static bool SetVisualTextV2(GameObject root, string childName, string value)
        {
            var label = FindFirstLabel(FindChild(root != null ? root.transform : null, childName));
            if (label == null || label.text == value)
            {
                return false;
            }

            label.text = value;
            return true;
        }

        private bool RemoveTopResourceBarChromeV2(GameObject target)
        {
            if (target == null)
            {
                return false;
            }

            var changed = RemoveVisualOutlineV2(target);
            var image = target.GetComponent<Image>();
            if (image == null)
            {
                return changed;
            }

            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(image);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(image);
            }

            return true;
        }

        private bool RemoveVisualOutlineV2(GameObject target)
        {
            if (target == null)
            {
                return false;
            }

            var outline = target.GetComponent<Outline>();
            if (outline == null)
            {
                return false;
            }

            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(outline);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(outline);
            }
            return true;
        }

        private static bool EnsureVisualOutlineV2(GameObject target, bool enabled, float width)
        {
            if (target == null)
            {
                return false;
            }

            var changed = false;
            var outline = target.GetComponent<Outline>();
            if (outline == null)
            {
                outline = target.AddComponent<Outline>();
                changed = true;
            }

            var distance = new Vector2(width, -width);
            if (outline.enabled != enabled)
            {
                outline.enabled = enabled;
                changed = true;
            }
            if (outline.effectColor != ChaosDiceUiPalette.Ink)
            {
                outline.effectColor = ChaosDiceUiPalette.Ink;
                changed = true;
            }
            if (outline.effectDistance != distance)
            {
                outline.effectDistance = distance;
                changed = true;
            }
            if (outline.useGraphicAlpha)
            {
                outline.useGraphicAlpha = false;
                changed = true;
            }
            return changed;
        }

        private static bool EnsureVisualMarkerV2(Transform root, string markerName)
        {
            if (root == null || root.Find(markerName) != null)
            {
                return false;
            }

            var marker = new GameObject(markerName);
            marker.transform.SetParent(root, false);
            marker.SetActive(false);
            return true;
        }

        private void MarkLobbyVisualV2Dirty(bool changed)
        {
#if UNITY_EDITOR
            if (changed && !Application.isPlaying)
            {
                UnityEditor.EditorUtility.SetDirty(this);
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
            }
#endif
        }
    }
}
