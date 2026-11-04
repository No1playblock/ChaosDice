using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ChaosDice.UI;
using static ChaosDice.ChaosDiceUGUIHelpers;

namespace ChaosDice
{
    internal sealed partial class TowerUpgradeScreen
    {
        private static string TowerBranchIconKey(int branchId) => TowerBranchPresentation.IconKey(branchId);

        internal const string TowerUpgradeUxVersionMarker = "TowerUpgradeUx_2026_08_04_v5";
        private const float UpgradeSheetCenterY = -344f;
        private static readonly AxisKind[] QuotingAxisOrder =
        {
            AxisKind.D, AxisKind.S, AxisKind.R, AxisKind.M
        };

        private readonly GameObject[] towerUpgradeCards = new GameObject[3];
        private readonly TextMeshProUGUI[] towerUpgradeCardTexts = new TextMeshProUGUI[3];
        private readonly GameObject[] towerUpgradeBranchCards = new GameObject[2];
        private readonly TextMeshProUGUI[] towerUpgradeBranchTexts = new TextMeshProUGUI[2];
        private readonly TextMeshProUGUI[] towerUpgradeAxisLabels = new TextMeshProUGUI[4];
        private readonly TextMeshProUGUI[] towerUpgradeAxisValues = new TextMeshProUGUI[4];
        private readonly Image[] towerUpgradeAxisIcons = new Image[4];
        private readonly RectTransform[] towerUpgradeAxisFills = new RectTransform[4];
        private readonly GameObject[] towerUpgradeRailCells = new GameObject[SlotLayout.Count];
        private readonly TextMeshProUGUI[] towerUpgradeRailLevelLabels = new TextMeshProUGUI[SlotLayout.Count];
        private readonly Image[] towerUpgradeBranchIllustrations = new Image[2];
        private readonly Image[] towerUpgradeChoiceIllustrations = new Image[3];
        private readonly Image[] towerUpgradeChoiceMinusIcons = new Image[3];
        private readonly TextMeshProUGUI[] towerUpgradeChoiceRankTexts = new TextMeshProUGUI[3];

        private GameObject towerUpgradeOverlay;
        private GameObject towerUpgradeQuoteRoot;
        private GameObject towerUpgradeBranchRoot;
        private GameObject towerUpgradeChoiceRoot;
        private GameObject boardFullIndicator;
        private TextMeshProUGUI towerUpgradeTitle;
        private TextMeshProUGUI towerUpgradeStatus;
        private TextMeshProUGUI towerUpgradeTier;
        private TextMeshProUGUI towerUpgradePath;
        private Image towerUpgradePortraitBackground;
        private Image towerUpgradePortrait;

        private TextMeshProUGUI towerUpgradeAxisNote;
        private TextMeshProUGUI towerUpgradeWarning;
        private TextMeshProUGUI towerUpgradePaidCaption;
        private TextMeshProUGUI towerUpgradeChoicePaidCaption;
        private GameObject towerUpgradeCloseButton;
        private Image towerUpgradeBranchPortrait;
        private Image towerUpgradeChoicePortrait;
        private TextMeshProUGUI towerUpgradeBranchHeaderTitle;
        private TextMeshProUGUI towerUpgradeBranchHeaderStatus;
        private TextMeshProUGUI towerUpgradeChoiceHeaderTitle;
        private TextMeshProUGUI towerUpgradeChoiceHeaderStatus;

        // Card display copy uses C# escapes for Korean text.
        // Gameplay data remains separate from display copy.
        private static readonly string[] BranchNames =
        {
            "\uB450 \uBC1C \uC0AC\uACA9", "\uC138 \uBC1C \uC0AC\uACA9", "\uBD84\uD560 \uC0AC\uACA9",
            "\uC9D1\uC911 \uC0AC\uACA9", "\uC9D1\uC911 \uC720\uC9C0", "\uCD9C\uD608",
            "\uC815\uB82C \uAD00\uD1B5", "\uC30D\uC120 \uAD00\uD1B5", "\uB204\uC801 \uAD00\uD1B5",
            "\uAD00\uD1B5 \uD3ED\uBC1C", "\uC5F0\uC1C4 \uD3ED\uBC1C", "\uBC94\uC704 \uD3ED\uBC1C",
            "\uB048\uB048\uD55C \uC7A5\uD310", "\uC18D\uBC15", "\uC18C\uC6A9\uB3CC\uC774",
            "\uB3C5\uC131 \uD655\uC0B0", "\uC5ED\uBCD1", "\uB18D\uCD95 \uB3C5\uC18C"
        };


        private static readonly string[] BranchEffects =
        {
            "\uD0C4\uD658\uC774 2\uBC1C\uB85C \uB098\uB258\uC5B4 \uAC01\uAC01 \uD53C\uD574\uB7C9 100%\uB85C \uC801\uC911\uD569\uB2C8\uB2E4",
            "\uD0C4\uD658\uC774 3\uBC1C\uB85C \uB098\uB258\uC5B4 \uAC01\uAC01 \uD53C\uD574\uB7C9 67%\uB85C \uC801\uC911\uD569\uB2C8\uB2E4 (\uCD1D \uD53C\uD574\uB7C9 \uC608\uC0B0 2\uBC30)",
            "\uB450 \uBC88\uC9F8 \uBD84\uC5F4\uD0C4\uC740 \uB2E4\uB978 \uC801\uC744 \uB178\uB9BD\uB2C8\uB2E4",
            "\uD55C \uC801\uC744 \uC5F0\uC18D\uC73C\uB85C \uB9DE\uD788\uBA74 \uC704\uB825\uC774 \uC911\uCCA9\uB418\uACE0, \uB300\uC0C1\uC774 \uBC14\uB00C\uBA74 \uCD08\uAE30\uD654\uB429\uB2C8\uB2E4",
            "\uB300\uC0C1\uC774 \uBC14\uB00C\uC5B4\uB3C4 \uC911\uCCA9\uC774 \uC720\uC9C0\uB429\uB2C8\uB2E4",
            "\uC911\uCCA9\uC774 \uAE30\uC900\uCE58\uC5D0 \uB3C4\uB2EC\uD558\uBA74 \uCD9C\uD608\uC744 \uB0A8\uAE41\uB2C8\uB2E4",
            "\uAC00\uC7A5 \uB9CE\uC740 \uC801\uC744 \uAD00\uD1B5\uD558\uB294 \uAC01\uB3C4\uB85C \uC870\uC900\uD569\uB2C8\uB2E4",
            "\uCD5C\uC801 \uAC01\uB3C4\uC758 \uAD00\uD1B5\uC120\uC744 2\uAC1C \uB3D9\uC2DC\uC5D0 \uBC1C\uC0AC\uD569\uB2C8\uB2E4",
            "\uB4A4\uCABD\uC5D0 \uC788\uB294 \uC801\uC77C\uC218\uB85D \uB354 \uD070 \uD53C\uD574\uB97C \uBC1B\uC2B5\uB2C8\uB2E4",
            "\uAD00\uD1B5\uC120 \uB05D\uC5D0\uC11C \uC791\uC740 \uD3ED\uBC1C\uC774 \uC77C\uC5B4\uB0A9\uB2C8\uB2E4",
            "\uC801\uC744 \uCC98\uCE58\uD558\uBA74 \uAC19\uC740 \uC704\uCE58\uC5D0\uC11C \uD3ED\uBC1C\uC774 \uBC18\uBCF5\uB429\uB2C8\uB2E4 (\uCD5C\uB300 2\uD68C)",
            "\uD3ED\uBC1C \uBC94\uC704\uAC00 2\uBC30\uAC00 \uB429\uB2C8\uB2E4",
            "\uC7A5\uD310 \uC548\uC758 \uC801\uC740 \uB290\uB824\uC9C0\uACE0, \uAC00\uC7A5 \uAC15\uD55C \uAC10\uC18D \uD6A8\uACFC\uB9CC \uC801\uC6A9\uB429\uB2C8\uB2E4",
            "\uC774 \uD3EC\uD0D1\uC758 \uC7A5\uD310\uC774 \uACB9\uCE60\uC218\uB85D \uAC10\uC18D\uC774 \uAC15\uD574\uC838 \uC801\uC744 \uBA48\uCDB0 \uC138\uC6C1\uB2C8\uB2E4",
            "\uC801\uC744 \uB290\uB9AC\uAC8C \uD558\uB294 \uB300\uC2E0 \uC7A5\uD310 \uC911\uC2EC\uC73C\uB85C \uB04C\uC5B4\uB2F9\uAE41\uB2C8\uB2E4",
            "\uC801\uC774 \uC8FD\uC73C\uBA74 \uD2F1 \uD53C\uD574\uB7C9\uC774 \uC808\uBC18\uC778 \uC791\uC740 \uC7A5\uD310\uC744 \uC0DD\uC131\uD569\uB2C8\uB2E4",
            "\uC791\uC740 \uC7A5\uD310\uB3C4 \uB2E4\uC2DC \uC7A5\uD310\uC744 \uC0DD\uC131\uD569\uB2C8\uB2E4 (\uCD5C\uB300 3\uC138\uB300)",
            "\uC791\uC740 \uC7A5\uD310\uB3C4 \uC6D0\uBCF8 \uC7A5\uD310\uACFC \uAC19\uC740 \uC8FC\uAE30\uB85C \uD53C\uD574\uB97C \uC90D\uB2C8\uB2E4"
        };

        private static readonly string[] BranchVisuals =
        {
            "\uB450 \uBC1C \uBC1C\uC0AC",
            "\uC138 \uBC1C \uBC1C\uC0AC",
            "\uBE44\uD589 \uC911 \uD0C4\uD658\uC774 \uB450 \uAC08\uB798\uB85C \uB098\uB269\uB2C8\uB2E4",
            "\uD55C \uC801\uC744 \uBD99\uC7A1\uC744\uC218\uB85D \uD53C\uD574 \uC22B\uC790\uAC00 \uCEE4\uC9D1\uB2C8\uB2E4",
            "\uB300\uC0C1\uC774 \uBC14\uB00C\uC5B4\uB3C4 \uD654\uB825\uC774 \uC720\uC9C0\uB429\uB2C8\uB2E4",
            "\uAE01\uD78C \uC790\uB9AC\uC5D0 \uC9C0\uC18D \uD53C\uD574\uB97C \uC90D\uB2C8\uB2E4",
            "\uD0C4\uD658\uC774 \uC801\uC758 \uC774\uB3D9 \uACBD\uB85C\uB97C \uB530\uB77C\uAC11\uB2C8\uB2E4",
            "\uAD00\uD1B5 \uD0C4\uD658\uC774 \uB450 \uAC08\uB798\uB85C \uB098\uB269\uB2C8\uB2E4",
            "\uB4A4\uCABD \uC801\uC77C\uC218\uB85D \uB354 \uD070 \uD3ED\uBC1C \uD53C\uD574\uB97C \uBC1B\uC2B5\uB2C8\uB2E4",
            "\uAD00\uD1B5\uC120 \uB05D\uC5D0\uC11C \uD3ED\uBC1C\uD569\uB2C8\uB2E4",
            "\uAD00\uD1B5\uC120 \uB05D\uC5D0\uC11C \uC5F0\uC1C4 \uD3ED\uBC1C\uD569\uB2C8\uB2E4",
            "\uD070 \uD3ED\uBC1C",
            "\uC7A5\uD310 \uC548\uC758 \uC801\uC774 \uB290\uB824\uC9D1\uB2C8\uB2E4",
            "\uACB9\uCE5C \uC7A5\uD310\uC774 \uC801\uC744 \uC18D\uBC15\uD574 \uBA48\uCDB0 \uC138\uC6C1\uB2C8\uB2E4",
            "\uC801\uC744 \uC7A5\uD310 \uC911\uC2EC\uC73C\uB85C \uB04C\uC5B4\uB2F9\uAE41\uB2C8\uB2E4",
            "\uC7A5\uD310\uC774 \uD655\uC0B0\uB429\uB2C8\uB2E4",
            "\uD655\uC0B0\uC774 \uC774\uC5B4\uC9D1\uB2C8\uB2E4",
            "\uD655\uC0B0\uB41C \uC7A5\uD310\uC758 \uD53C\uD574\uAC00 \uC9D1\uC911\uB429\uB2C8\uB2E4"
        };

        internal void CacheBoardUpgradeUiOnly()
        {
            if (runPanel == null) return;
            var field = FindChild(runPanel.transform, "PlayField");
            if (field == null) return;


            boardFullIndicator = FindChild(field.transform, "BoardFullIndicator");

            towerUpgradeOverlay = FindChild(runPanel.transform, "TowerUpgradeOverlay");
            if (towerUpgradeOverlay != null)
            {
                CacheTowerUpgradeOverlayReferences();
            }
        }









        internal void RetrofitTowerUpgradeOverlayForEditor()
        {
            // The editor command can run before runtime lifecycle caching has populated runPanel.
            // Resolve the existing overlay directly and keep this lookup path read-only.
            towerUpgradeOverlay = FindChild(transform, "TowerUpgradeOverlay");
            if (towerUpgradeOverlay == null)
            {
                Debug.LogError("TowerUpgradeOverlay setup failed: overlay is missing.");
                return;
            }

            var sheet = FindChild(towerUpgradeOverlay.transform, "TowerUpgradeSheet");
            var branch = sheet != null ? FindChild(sheet.transform, "BranchSelecting") : null;
            var presenting = sheet != null ? FindChild(sheet.transform, "Presenting") : null;
            if (sheet == null || branch == null || presenting == null)
            {
                Debug.LogError("TowerUpgradeOverlay setup failed: BranchSelecting or Presenting path is missing.");
                return;
            }

            // Human-triggered editor path only. This directive owns only Quoting/Selling;
            // BranchSelecting and Presenting remain untouched user-authored state.
            EnsureTowerUpgradeSellUiForEditor(sheet.transform);
            CacheTowerUpgradeOverlayReferences();
        }



        private static Transform EnsureTowerUpgradeQuotingSection(Transform quoting, string sectionName)
        {
            if (quoting == null)
            {
                return null;
            }

            var existing = quoting.Find(sectionName);
            var section = existing != null
                ? existing
                : new GameObject(sectionName, typeof(RectTransform)).transform;
            if (section.parent != quoting)
            {
                section.SetParent(quoting, false);
            }

            var rect = section.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
            return section;
        }


        private void CacheTowerUpgradeOverlayReferences()
        {
            if (towerUpgradeOverlay == null) return;
            var sheet = FindChild(towerUpgradeOverlay.transform, "TowerUpgradeSheet");
            if (sheet == null) return;
            towerUpgradeQuoteRoot = FindChild(sheet.transform, "Quoting");
            towerUpgradeBranchRoot = FindChild(sheet.transform, "BranchSelecting");
            towerUpgradeChoiceRoot = FindChild(sheet.transform, "Presenting");
            CacheTowerUpgradeSellReferences(sheet.transform);
            if (towerUpgradeQuoteRoot != null)
            {
                towerUpgradeTitle = FindFirstLabel(FindChild(towerUpgradeQuoteRoot.transform, "FactionName"));
                towerUpgradeStatus = FindFirstLabel(FindChild(towerUpgradeQuoteRoot.transform, "TowerStatus"));
                towerUpgradeTier = FindFirstLabel(FindChild(towerUpgradeQuoteRoot.transform, "TierBadge"));
                towerUpgradePath = FindFirstLabel(FindChild(towerUpgradeQuoteRoot.transform, "PathChip"));
                CacheSelectedBranches(towerUpgradeQuoteRoot.transform);
                towerUpgradeCloseButton = FindChild(towerUpgradeQuoteRoot.transform, "UPGRADE_CLOSE");
                var portraitRoot = FindChild(towerUpgradeQuoteRoot.transform, "TowerPortrait");
                towerUpgradePortraitBackground = portraitRoot != null ? portraitRoot.GetComponent<Image>() : null;
                towerUpgradePortrait = portraitRoot != null ? FindChild(portraitRoot.transform, "PortraitImage")?.GetComponent<Image>() : null;

                towerUpgradeAxisNote = FindFirstLabel(FindChild(towerUpgradeQuoteRoot.transform, "AxisNote"));
                for (var i = 0; i < QuotingAxisOrder.Length; i++)
                {
                    towerUpgradeAxisIcons[i] = FindChild(towerUpgradeQuoteRoot.transform, "AxisIcon_" + i)?.GetComponent<Image>();
                    towerUpgradeAxisLabels[i] = FindFirstLabel(FindChild(towerUpgradeQuoteRoot.transform, "AxisLabel_" + i));
                    towerUpgradeAxisValues[i] = FindFirstLabel(FindChild(towerUpgradeQuoteRoot.transform, "AxisValue_" + i));
                    var track = FindChild(towerUpgradeQuoteRoot.transform, "AxisTrack_" + i);
                    towerUpgradeAxisFills[i] = track != null ? FindChild(track.transform, "Fill")?.GetComponent<RectTransform>() : null;
                }
                for (var i = 0; i < SlotLayout.Count; i++)
                {
                    towerUpgradeRailCells[i] = FindChild(towerUpgradeQuoteRoot.transform, "RailCell_" + i);
                    towerUpgradeRailPortraits[i] = towerUpgradeRailCells[i] != null ? FindChild(towerUpgradeRailCells[i].transform, "Portrait")?.GetComponent<Image>() : null;
                    towerUpgradeRailLevelLabels[i] = towerUpgradeRailCells[i] != null ? FindFirstLabel(FindChild(towerUpgradeRailCells[i].transform, "Level")) : null;
                }
            }
            if (towerUpgradeBranchRoot != null)
            {
                towerUpgradeWarning = FindFirstLabel(FindChild(towerUpgradeBranchRoot.transform, "Warning"));
                towerUpgradePaidCaption = FindFirstLabel(FindChild(towerUpgradeBranchRoot.transform, "PaidCaption"));
                for (var i = 0; i < 2; i++)
                {
                    towerUpgradeBranchCards[i] = FindChild(towerUpgradeBranchRoot.transform, "BranchCard_" + i);
                    towerUpgradeBranchTexts[i] = towerUpgradeBranchCards[i] != null ? FindFirstLabel(FindChild(towerUpgradeBranchCards[i].transform, "Text")) : null;
                }
            }
            if (towerUpgradeChoiceRoot != null)
            {
                towerUpgradeChoicePaidCaption = FindFirstLabel(FindChild(towerUpgradeChoiceRoot.transform, "PaidCaption"));
                for (var i = 0; i < 3; i++)
                {
                    towerUpgradeCards[i] = FindChild(towerUpgradeChoiceRoot.transform, "ChoiceCard_" + i);
                    towerUpgradeCardTexts[i] = towerUpgradeCards[i] != null ? FindFirstLabel(FindChild(towerUpgradeCards[i].transform, "Text")) : null;
                }
            }
            CacheTowerUpgradeBranchPresentingAssetReferences();

        }


        internal void RefreshBoardUpgradeUi()
        {
            if (manager == null || manager.Board == null) return;
            if (boardFullIndicator != null) boardFullIndicator.SetActive(manager.Board.IsFull);

            var upgrades = manager.Upgrades;
            if (towerUpgradeOverlay == null || upgrades == null) return;
            var visible = upgrades.Phase != UpgradePhase.Idle;
            towerUpgradeOverlay.SetActive(visible);
            manager.Board.SetUpgradePresentationOccluded(visible);
            if (!visible)
            {
                manager.Board.HideUpgradeRangePreview();
                return;
            }
            var tower = manager.Board.GetTowerAtSlot(upgrades.SelectedSlot);
            var draft = upgrades.Phase == UpgradePhase.DraftPresenting;
            var definition = tower != null ? manager.Board.GetDefinition(tower) : null;
            if (!draft && (tower == null || definition == null)) return;
            if (draft) RefreshDraftHeader(upgrades);
            else RefreshUpgradeHeader(tower, definition);

            var quoting = upgrades.Phase == UpgradePhase.Quoting;
            var branching = upgrades.Phase == UpgradePhase.BranchSelecting;
            var presenting = upgrades.Phase == UpgradePhase.Presenting || upgrades.IsGift || draft;
            var selling = upgrades.Phase == UpgradePhase.Selling;
            if (towerUpgradeQuoteRoot != null) towerUpgradeQuoteRoot.SetActive(quoting);
            if (towerUpgradeBranchRoot != null) towerUpgradeBranchRoot.SetActive(branching);
            if (towerUpgradeChoiceRoot != null) towerUpgradeChoiceRoot.SetActive(presenting);
            if (towerUpgradeSellRoot != null) towerUpgradeSellRoot.SetActive(selling);
            if (towerUpgradeSellBackdrop != null) towerUpgradeSellBackdrop.SetActive(selling);
            if (towerUpgradeCloseButton != null) towerUpgradeCloseButton.SetActive(quoting);
            if (!presenting) manager.Board.HideUpgradeRangePreview();
            if (quoting) RefreshUpgradeQuote(tower, definition, upgrades);
            else if (branching) RefreshUpgradeBranches(tower, definition, upgrades);
            else if (presenting) RefreshUpgradeChoices(tower, definition, upgrades);
            else if (selling) RefreshUpgradeSell(tower, definition);
            RefreshAugmentUpgradePresentation(tower, upgrades);
        }

        private void RefreshDraftHeader(TowerUpgradeSystem upgrades)
        {
            if (towerUpgradeTitle != null) towerUpgradeTitle.text = "\uCE74\uB4DC \uC120\uD0DD";
            if (towerUpgradeStatus != null) towerUpgradeStatus.text = "\uC18C\uD658 \uB610\uB294 \uAC15\uD654 \uCE74\uB4DC 1\uC7A5\uC744 \uC120\uD0DD\uD558\uC138\uC694";
            if (towerUpgradeTier != null) towerUpgradeTier.text = $"{upgrades.PaidCost:N0}\uACE8\uB4DC \uC9C0\uBD88 \uC644\uB8CC";
            if (towerUpgradePath != null) towerUpgradePath.text = "\uC6E8\uC774\uBE0C \uCE74\uB4DC";
            if (towerUpgradeChoiceHeaderTitle != null) towerUpgradeChoiceHeaderTitle.text = "\uCE74\uB4DC 1\uC7A5 \uC120\uD0DD";
            if (towerUpgradeChoiceHeaderStatus != null) towerUpgradeChoiceHeaderStatus.text = "\uC18C\uD658 \uB610\uB294 \uAC15\uD654";
            SetTowerUpgradePortrait(towerUpgradeChoicePortrait, null);
            if (towerUpgradePortrait != null)
            {
                towerUpgradePortrait.sprite = null;
                towerUpgradePortrait.gameObject.SetActive(false);
            }
            if (towerUpgradePortraitBackground != null)
            {
                towerUpgradePortraitBackground.color = ChaosDiceUiPalette.PanelCream;
            }
        }

        private void RefreshUpgradeHeader(TowerInstance tower, TowerDefinition definition)
        {
            towerUpgradeTitle.text = FactionName(tower.Faction, definition);
            towerUpgradeStatus.text = $"\uC2AC\uB86F {tower.Slot + 1} - {AttackTypeShort(definition.AttackType)}";
            towerUpgradeTier.text = tower.Tier <= 0 ? "\uAE30\uBCF8" : $"\uD2F0\uC5B4 {tower.Tier}";
            RefreshSelectedBranches(tower);
            var pathChip = towerUpgradePath.transform.parent.GetComponent<Image>();
            if (pathChip != null)
            {
                pathChip.color = ChaosDiceUiPalette.PanelCream;
            }

            if (towerUpgradePortraitBackground != null)
            {
                towerUpgradePortraitBackground.color = new Color(definition.Color.r, definition.Color.g, definition.Color.b, 1f);
            }
            if (towerUpgradePortrait != null)
            {
                var portraitSprite = GetTowerUpgradePortrait(tower.Faction);
                towerUpgradePortrait.sprite = portraitSprite;
                towerUpgradePortrait.color = Color.white;
                towerUpgradePortrait.gameObject.SetActive(portraitSprite != null);
            }
            RefreshTowerUpgradeAssetHeader(tower, definition);
        }

        private void RefreshUpgradeQuote(TowerInstance tower, TowerDefinition definition, TowerUpgradeSystem upgrades)
                {
                    var values = AxisValues(tower, definition, tower.Upgrade);
                    for (var i = 0; i < QuotingAxisOrder.Length; i++)
                    {
                        var axis = QuotingAxisOrder[i];
                        towerUpgradeAxisLabels[i].text = AxisName(axis, definition);
                        towerUpgradeAxisValues[i].text = FormatAxisValue(axis, definition, values[(int)axis]);
                        // Bars describe the same baseline as the first number, before augments.
                        SetAxisFill(towerUpgradeAxisFills[i], AxisMultiplier(tower.Upgrade.CreateFeedbackBaseline(), axis) / 10f);
                        var iconSprite = TowerUpgradeAxisIcon(axis, tower.Faction);
                        if (towerUpgradeAxisIcons[i] != null)
                        {
                            towerUpgradeAxisIcons[i].sprite = iconSprite;
                            towerUpgradeAxisIcons[i].color = Color.white;
                            towerUpgradeAxisIcons[i].gameObject.SetActive(iconSprite != null);
                        }
                    }
                    var feedback = TowerStatFeedback.Read(tower, definition, manager.Rules, Time.time);
                    if (towerUpgradeAxisNote != null) towerUpgradeAxisNote.text = FormatIndependentStats(feedback, definition.UniqueAxis)
                        + "\n" + RuleNumericFeedback.ReadTower(tower,manager.Rules);
                    for (var index = 0; index < QuotingAxisOrder.Length; index++)
                    {
                        var axis = QuotingAxisOrder[index];
                        if (axis == AxisKind.D) towerUpgradeAxisValues[index].text = feedback.Damage.Format();
                        if (axis == AxisKind.S) towerUpgradeAxisValues[index].text = feedback.Speed.Format("/s");
                        if (axis == AxisKind.R) towerUpgradeAxisValues[index].text = feedback.Range.Format();
                        if (axis == AxisKind.M && definition.UniqueAxis == TowerUniqueAxis.Crit) towerUpgradeAxisValues[index].text = feedback.CritChance.Format("%");
                        if (axis == AxisKind.M && definition.UniqueAxis == TowerUniqueAxis.Pierce) towerUpgradeAxisValues[index].text = feedback.Pierce.Format();
                        if (axis == AxisKind.M && definition.AttackType == TowerAttackType.AreaDoT) towerUpgradeAxisValues[index].text = feedback.Duration.Format("s");
                    }



                    RefreshTowerUpgradeSellQuote(tower);

                    for (var i = 0; i < SlotLayout.Count; i++)
                    {
                        var occupant = manager.Board.GetTowerAtSlot(i);
                        var hasTower = occupant != null;
                        var selected = hasTower && i == upgrades.SelectedSlot;
                        var levelLabel = towerUpgradeRailLevelLabels[i];
                        var portrait = towerUpgradeRailPortraits[i];

                        if (!hasTower)
                        {
                            if (portrait != null) portrait.gameObject.SetActive(false);
                            if (levelLabel != null)
                            {
                                levelLabel.gameObject.SetActive(true);
                                levelLabel.text = "\uBE44\uC5B4 \uC788\uC74C";
                                levelLabel.color = ChaosDiceUiPalette.TextDisabled;
                            }
                            continue;
                        }

                        if (levelLabel != null)
                        {
                            levelLabel.gameObject.SetActive(true);
                            levelLabel.text = FormatRailLevel(occupant);
                            levelLabel.color = selected ? ChaosDiceUiPalette.TextBody : ChaosDiceUiPalette.TextSecondary;
                        }

                        if (portrait != null)
                        {
                            var sprite = GetTowerUpgradePortrait(occupant.Faction);
                            portrait.sprite = sprite;
                            portrait.color = Color.white;
                            portrait.gameObject.SetActive(sprite != null);
                        }
                    }

                    RefreshTowerUpgradeAssetQuote(upgrades.SelectedSlot);
                }

        private Sprite GetTowerUpgradePortrait(TowerFaction faction)
        {
            Sprite portrait = null;
            if (skin != null)
            {
                switch (faction)
                {
                    case TowerFaction.Alley:
                        portrait = skin.TowerUpgradePortraitAlley;
                        break;
                    case TowerFaction.Sniper:
                        portrait = skin.TowerUpgradePortraitSniper;
                        break;
                    case TowerFaction.Witch:
                        portrait = skin.TowerUpgradePortraitWitch;
                        break;
                }
            }

            return portrait != null
                ? portrait
                : manager != null && manager.ObjectPool != null
                    ? manager.ObjectPool.GetTowerIdleSprite(faction)
                    : null;
        }

        internal static string FormatRailLevel(TowerInstance tower) =>
            tower != null ? $"Lv.{Mathf.Max(0, tower.Tier) + 1}" : string.Empty;

        private void RefreshUpgradeBranches(TowerInstance tower, TowerDefinition definition, TowerUpgradeSystem upgrades)
        {
            if (tower == null || upgrades == null || upgrades.PaidCost <= 0)
            {
                Debug.LogError("TowerUpgradeOverlay BranchSelecting refresh failed: payment data is missing.");
                return;
            }
            if (towerUpgradePaidCaption == null)
            {
                Debug.LogError("TowerUpgradeOverlay BranchSelecting refresh failed: PaidCaption is missing.");
                return;
            }

            towerUpgradePaidCaption.text = $"{upgrades.PaidCost:N0}\uACE8\uB4DC\uB97C \uC9C0\uBD88\uD588\uC2B5\uB2C8\uB2E4. \uCE74\uB4DC \uD558\uB098\uB97C \uC120\uD0DD\uD558\uBA74 \uB2EB\uD799\uB2C8\uB2E4";
            for (var i = 0; i < towerUpgradeBranchCards.Length; i++)
            {
                var option = upgrades.Options[i];
                if (towerUpgradeBranchCards[i] != null) towerUpgradeBranchCards[i].SetActive(option != null);
            }
            RefreshTowerUpgradeAssetBranches(tower, upgrades);
        }

        private void RefreshUpgradeChoices(TowerInstance tower, TowerDefinition definition, TowerUpgradeSystem upgrades)
        {
            if (upgrades != null && upgrades.IsDraft)
            {
                RefreshDraftChoices(upgrades);
                return;
            }

            if (tower == null || definition == null || upgrades == null || (!upgrades.IsGift && upgrades.PaidCost <= 0))
            {
                Debug.LogError("TowerUpgradeOverlay Presenting refresh failed: payment or tower data is missing.");
                return;
            }
            if (towerUpgradeChoicePaidCaption == null)
            {
                Debug.LogError("TowerUpgradeOverlay Presenting refresh failed: PaidCaption is missing.");
                return;
            }

            towerUpgradeChoicePaidCaption.text = $"{upgrades.PaidCost:N0}\uACE8\uB4DC\uB97C \uC9C0\uBD88\uD588\uC2B5\uB2C8\uB2E4. \uB2E4\uC2DC \uBF51\uC744 \uC218 \uC5C6\uC2B5\uB2C8\uB2E4";
            for (var i = 0; i < towerUpgradeCards.Length; i++)
            {
                var option = upgrades.Options[i];
                if (towerUpgradeCards[i] != null) towerUpgradeCards[i].SetActive(option != null);
            }
            BindUpgradeRangePreviewEvents();
            manager.Board.ShowUpgradeRangePreview(
                FindPreviewUpgradeOption(upgrades),
                ChaosDiceUiPalette.BtnPositive,
                ChaosDiceUiPalette.Red);
            RefreshTowerUpgradeAssetChoices(tower, definition, upgrades);
            ApplyTowerUpgradeChoiceSemanticColors(upgrades, definition);

        }

        private void RefreshDraftChoices(TowerUpgradeSystem upgrades)
        {
            if (upgrades == null || upgrades.PaidCost <= 0 || towerUpgradeChoicePaidCaption == null)
            {
                return;
            }

            towerUpgradeChoicePaidCaption.text = $"{upgrades.PaidCost:N0}\uACE8\uB4DC\uB97C \uC9C0\uBD88\uD588\uC2B5\uB2C8\uB2E4. \uCE74\uB4DC \uD55C \uC7A5\uC744 \uC120\uD0DD\uD558\uC138\uC694";
            manager.Board.HideUpgradeRangePreview();
            for (var i = 0; i < towerUpgradeCards.Length; i++)
            {
                var option = upgrades.Options[i];
                if (towerUpgradeCards[i] != null) towerUpgradeCards[i].SetActive(option != null);
                if (option == null) continue;

                if (towerUpgradeCardTexts[i] != null)
                {
                    towerUpgradeCardTexts[i].text = DraftOptionText(option);
                }
            }

            RefreshTowerUpgradeAssetDraftChoices(upgrades);
        }

        private string DraftOptionText(UpgradeOption option)
        {
            if (option == null) return string.Empty;
            if (option.IsSummon)
            {
                var summonDefinition = manager != null && manager.Board != null
                    ? manager.Board.GetDefinition(option.SummonFaction)
                    : null;
                var factionName = FactionName(option.SummonFaction, summonDefinition);
                var slot = option.TargetSlot >= 0 ? $"\uC2AC\uB86F {option.TargetSlot + 1}" : "\uC2AC\uB86F \uACB0\uC815 \uC804";
                return $"<b>\uC18C\uD658 - {slot}</b>\n{factionName}\n\uBE48 \uC2AC\uB86F\uC5D0 \uC18C\uD658\n\n\uC774 \uCE74\uB4DC\uB97C \uC120\uD0DD\uD558\uC138\uC694";
            }

            var target = manager != null && manager.Board != null && option.TargetSlot >= 0
                ? manager.Board.GetTowerAtSlot(option.TargetSlot)
                : null;
            if (target == null || (option.TargetTowerId > 0 && target.Id != option.TargetTowerId))
            {
                return $"<b>\uAC15\uD654 - \uC2AC\uB86F {Mathf.Max(0, option.TargetSlot) + 1}</b>\n\uB300\uC0C1 \uD3EC\uD0D1\uC774 \uBC14\uB00C\uC5B4 \uC120\uD0DD\uD560 \uC218 \uC5C6\uC2B5\uB2C8\uB2E4";
            }

            var definition = manager.Board.GetDefinition(target);
            var targetHeader = $"<b>\uAC15\uD654 - \uC2AC\uB86F {target.Slot + 1}</b>\n{FactionName(target.Faction, definition)}";
            if (option.Kind == UpgradeCardKind.Branch)
            {
                var branchId = Mathf.Clamp(option.BranchId, 0, BranchNames.Length - 1);
                return $"{targetHeader}\n{BranchNames[branchId]}\n{BranchEffects[branchId]}\n\n\uC774 \uCE74\uB4DC\uB97C \uC120\uD0DD\uD558\uC138\uC694";
            }

            return $"{targetHeader}\n{FormatUpgradeOption(option, target, definition)}";
        }

        private static string DraftFactionName(TowerFaction faction)
        {
            switch (faction)
            {
                case TowerFaction.Alley: return "\uACE8\uBAA9 \uAE38\uB0E5\uC774";
                case TowerFaction.Sniper: return "\uCE74\uB4DC \uB9C8\uC220\uC0AC \uACE0\uC591\uC774";
                default: return "\uD751\uBB18 \uC8FC\uC220\uB2E8";
            }
        }

        private static string AxisLabel(AxisKind axis)
        {
            switch (axis)
            {
                case AxisKind.D: return "\uACF5\uACA9\uB825";
                case AxisKind.S: return "\uACF5\uACA9 \uC18D\uB3C4";
                case AxisKind.M: return "\uD2B9\uC218 \uB2A5\uB825";
                case AxisKind.R: return "\uC0AC\uAC70\uB9AC";
                default: return "-";
            }
        }

        private void BindUpgradeRangePreviewEvents()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            for (var i = 0; i < towerUpgradeCards.Length; i++)
            {
                var card = towerUpgradeCards[i];
                if (card == null)
                {
                    continue;
                }

                var relay = card.GetComponent<TowerUpgradeRangePreviewRelay>();
                if (relay == null)
                {
                    relay = card.AddComponent<TowerUpgradeRangePreviewRelay>();
                }

                relay.Configure(i, HandleUpgradeRangePreviewFocusChanged);
            }
        }

        private void HandleUpgradeRangePreviewFocusChanged(int optionIndex, bool focused)
        {
            var upgrades = manager != null ? manager.Upgrades : null;
            if (upgrades == null || (upgrades.Phase != UpgradePhase.Presenting && !upgrades.IsGift) || manager.Board == null)
            {
                return;
            }

            var option = focused && optionIndex >= 0 && optionIndex < upgrades.Options.Length
                ? upgrades.Options[optionIndex]
                : null;
            manager.Board.ShowUpgradeRangePreview(
                option,
                ChaosDiceUiPalette.BtnPositive,
                ChaosDiceUiPalette.Red);
        }

        private void ApplyTowerUpgradeChoiceSemanticColors(
            TowerUpgradeSystem upgrades,
            TowerDefinition definition)
        {
            if (upgrades == null || definition == null)
            {
                return;
            }

            var gainHex = ColorUtility.ToHtmlStringRGB(ChaosDiceUiPalette.UpgradeGainText);
            var lossHex = ColorUtility.ToHtmlStringRGB(ChaosDiceUiPalette.UpgradeLossText);
            var cutPercent = Mathf.RoundToInt((1f - UpgradeTuning.TradeoffCut) * 100f);
            for (var i = 0; i < towerUpgradeCards.Length; i++)
            {
                var option = upgrades.Options[i];
                if (option == null)
                {
                    continue;
                }

                if (towerUpgradeChoiceDescriptionTexts[i] != null)
                {
                    var gainPercent = Mathf.RoundToInt((option.GainAmount - 1f) * 100f);
                    var gainAmount = FormatComparedCardGain(option,definition.Faction==TowerFaction.Alley&&option.GainAxis==AxisKind.M);
                    var gainSeparator = gainAmount.Contains("\u2028") ? "\u2028" : " ";
                    var gainLine = $"<color=#{gainHex}>{AxisName(option.GainAxis, definition)} \uAC15\uD654{gainSeparator}<b>{gainAmount}</b></color>";
                    var lossLine = option.HasLoss
                        ? $"\n<color=#{lossHex}>{AxisName(option.LossAxis, definition)} \uAC10\uC18C <b>-{cutPercent}%</b></color>"
                        : string.Empty;
                    towerUpgradeChoiceDescriptionTexts[i].text = $"{gainLine}{lossLine}";
                }

                if (towerUpgradeChoiceGainValueBeforeTexts[i] != null)
                    towerUpgradeChoiceGainValueBeforeTexts[i].color = ChaosDiceUiPalette.TextSecondary;
                if (towerUpgradeChoiceGainValueAfterTexts[i] != null)
                    towerUpgradeChoiceGainValueAfterTexts[i].color = ChaosDiceUiPalette.UpgradeGainText;
                SetTowerUpgradeChoiceValueArrowSecondary(towerUpgradeChoiceGainValueArrows[i]);

                if (!option.HasLoss)
                {
                    continue;
                }

                if (towerUpgradeChoiceLossValueBeforeTexts[i] != null)
                    towerUpgradeChoiceLossValueBeforeTexts[i].color = ChaosDiceUiPalette.TextSecondary;
                if (towerUpgradeChoiceLossValueAfterTexts[i] != null)
                    towerUpgradeChoiceLossValueAfterTexts[i].color = ChaosDiceUiPalette.UpgradeLossText;
                SetTowerUpgradeChoiceValueArrowSecondary(towerUpgradeChoiceLossValueArrows[i]);
            }
        }

        private UpgradeOption FindPreviewUpgradeOption(TowerUpgradeSystem upgrades)
        {
            if (upgrades == null) return null;

            var selected = UnityEngine.EventSystems.EventSystem.current != null
                ? UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject
                : null;
            if (selected != null)
            {
                for (var i = 0; i < towerUpgradeCards.Length; i++)
                {
                    var card = towerUpgradeCards[i];
                    if (card != null
                        && (selected == card || selected.transform.IsChildOf(card.transform)))
                    {
                        return upgrades.Options[i];
                    }
                }
            }

            for (var i = 0; i < towerUpgradeCards.Length; i++)
            {
                var option = upgrades.Options[i];
                if (BoardSystem.UpgradeOptionAffectsRange(option))
                {
                    return option;
                }
            }

            return null;
        }


        private static string FormatUpgradeOption(UpgradeOption option, TowerInstance tower, TowerDefinition definition)
        {
            var before = AxisValue(tower, definition, tower.Upgrade, option.GainAxis);
            var preview = CopyUpgradeState(tower.Upgrade);
            preview.ApplyCardGain(option, tower.Faction);
            if (option.HasLoss) preview.AddCut(option.LossAxis);
            var after = AxisValue(tower, definition, preview, option.GainAxis);
            var cutPercent = Mathf.RoundToInt((1f - UpgradeTuning.TradeoffCut) * 100f);
            var secondaryHex = ColorUtility.ToHtmlStringRGB(ChaosDiceUiPalette.TextSecondary);
            var gainHex = ColorUtility.ToHtmlStringRGB(ChaosDiceUiPalette.UpgradeGainText);
            var lossHex = ColorUtility.ToHtmlStringRGB(ChaosDiceUiPalette.UpgradeLossText);
            var gainLabel = $"<color=#{gainHex}>{AxisName(option.GainAxis, definition)} \uAC15\uD654</color>";
            var ratio = FormatComparedCardGain(option,definition.Faction==TowerFaction.Alley&&option.GainAxis==AxisKind.M);
            var gainValues =
                $"<size=125%><color=#{secondaryHex}>{FormatAxisValue(option.GainAxis, definition, before)}</color> " +
                $"<color=#{secondaryHex}>-></color> <color=#{gainHex}>{FormatAxisValue(option.GainAxis, definition, after)}</color></size>";
            var loss = string.Empty;
            if (option.HasLoss)
            {
                var lossBefore = AxisValue(tower, definition, tower.Upgrade, option.LossAxis);
                var lossAfter = AxisValue(tower, definition, preview, option.LossAxis);
                loss = $"\n<color=#{lossHex}>\uAC10\uC18C {AxisName(option.LossAxis, definition)}</color> " +
                       $"<color=#{secondaryHex}>{FormatAxisValue(option.LossAxis, definition, lossBefore)} -></color> " +
                       $"<color=#{lossHex}>{FormatAxisValue(option.LossAxis, definition, lossAfter)}  -{cutPercent}%</color>";
            }

            return $"{gainLabel}\n{gainValues}\n<color=#{gainHex}><b>{ratio}</b></color>{loss}\n\n" +
                   "\uC774 \uCE74\uB4DC\uB97C \uC120\uD0DD\uD558\uC138\uC694";
        }

        private static UpgradeState CopyUpgradeState(UpgradeState value)
        {
            return value.Copy();
        }

        private static float[] AxisValues(TowerInstance tower, TowerDefinition definition, UpgradeState state)
        {
            return new[]
            {
                AxisValue(tower, definition, state, AxisKind.D),
                AxisValue(tower, definition, state, AxisKind.S),
                AxisValue(tower, definition, state, AxisKind.M),
                AxisValue(tower, definition, state, AxisKind.R)
            };
        }

        private static float AxisValue(TowerInstance tower, TowerDefinition definition, UpgradeState state, AxisKind axis)
        {
            switch (axis)
            {
                case AxisKind.D:
                    return (definition.AttackType == TowerAttackType.AreaDoT ? definition.DotTickDamage : definition.Damage) * state.DMult;
                case AxisKind.S:
                    var interval = definition.AttackType == TowerAttackType.AreaDoT ? definition.RedeployInterval : definition.FireInterval;
                    return 1f / UpgradeTuning.AttackInterval(interval, state);
                case AxisKind.M:
                    switch (definition.UniqueAxis)
                    {
                        case TowerUniqueAxis.Crit:
                            return UpgradeTuning.CritChance(definition.CritChance, state);
                        case TowerUniqueAxis.Pierce:
                            return UpgradeTuning.SniperPierceCount(definition.BasePierceCount, state);
                        default:
                            return UpgradeTuning.WitchDuration(definition.DotDuration, state);
                    }
                case AxisKind.R:
                    return UpgradeTuning.TowerRange(definition.Range, state);
                default:
                    return 0f;
            }
        }

        private static float AxisMultiplier(UpgradeState state, AxisKind axis)
        {
            switch (axis)
            {
                case AxisKind.D: return state.DMult;
                case AxisKind.S: return state.SMult;
                case AxisKind.M: return state.MMult;
                case AxisKind.R: return state.RMult;
                default: return 1f;
            }
        }

        private static string AxisNote(TowerDefinition definition)
        {
            switch (definition?.UniqueAxis ?? TowerUniqueAxis.Duration)
            {
                case TowerUniqueAxis.Crit: return "\uACE0\uC720 \uB2A5\uB825: \uCE58\uBA85\uD0C0 \uD655\uB960";
                case TowerUniqueAxis.Pierce: return "\uACE0\uC720 \uB2A5\uB825: \uAD00\uD1B5 \uB300\uC0C1 \uC218";
                default: return "\uACE0\uC720 \uB2A5\uB825: \uC7A5\uD310 \uC9C0\uC18D \uC2DC\uAC04";
            }
        }
        private static void SetAxisFill(RectTransform fill, float normalized)
        {
            if (fill == null) return;
            var track = fill.parent as RectTransform;
            if (track != null) fill.sizeDelta = new Vector2(track.rect.width * Mathf.Clamp01(normalized), 0f);
        }

        private static string FormatAxisValue(AxisKind axis, TowerDefinition definition, float value)
        {
            if (axis == AxisKind.D) return Mathf.RoundToInt(value).ToString();
            if (axis == AxisKind.S) return $"{value:0.00}";
            if (axis == AxisKind.R) return $"{value:0.0}";
            return FormatUniqueAxisValue(definition, value) + CardAxisUnit(definition);
        }

        private static string FormatTowerUpgradeCardAxisValue(AxisKind axis, TowerDefinition definition, float value)
        {
            if (axis == AxisKind.D) return Mathf.RoundToInt(value).ToString();
            if (axis == AxisKind.S) return $"{value:0.00}";
            if (axis == AxisKind.R) return $"{value:0.0}";
            return FormatUniqueAxisValue(definition, value);
        }

        private static string FormatUniqueAxisValue(TowerDefinition definition, float value)
        {
            switch (definition?.UniqueAxis ?? TowerUniqueAxis.Duration)
            {
                case TowerUniqueAxis.Crit: return $"{value * 100f:0.0}";
                case TowerUniqueAxis.Pierce: return Mathf.RoundToInt(value).ToString();
                default: return $"{value:0.0}";
            }
        }

        private static string AxisName(AxisKind axis, TowerDefinition definition)
        {
            switch (axis)
            {
                case AxisKind.D: return "\uACF5\uACA9\uB825";
                case AxisKind.S: return "\uACF5\uACA9 \uC18D\uB3C4";
                case AxisKind.R: return "\uC0AC\uAC70\uB9AC";
                case AxisKind.M: return UniqueAxisName(definition);
                default: return "-";
            }
        }

        private static string FactionName(TowerFaction faction, TowerDefinition definition)
        {
            if (definition != null && !string.IsNullOrWhiteSpace(definition.DisplayName))
            {
                return definition.DisplayName;
            }
            switch (faction)
            {
                case TowerFaction.Alley: return "\uACE8\uBAA9 \uAE38\uB0E5\uC774";
                case TowerFaction.Sniper: return "\uCE74\uB4DC \uB9C8\uC220\uC0AC \uACE0\uC591\uC774";
                default: return "\uD751\uBB18 \uC8FC\uC220\uB2E8";
            }
        }

        private static string UniqueAxisName(TowerDefinition definition)
        {
            switch (definition?.UniqueAxis ?? TowerUniqueAxis.Duration)
            {
                case TowerUniqueAxis.Crit: return "\uCE58\uBA85\uD0C0 \uD655\uB960";
                case TowerUniqueAxis.Pierce: return "\uAD00\uD1B5 \uB300\uC0C1 \uC218";
                default: return "\uC9C0\uC18D \uC2DC\uAC04";
            }
        }

        private static string CardAxisUnit(TowerDefinition definition)
        {
            switch (definition?.UniqueAxis ?? TowerUniqueAxis.Duration)
            {
                case TowerUniqueAxis.Crit: return "%";
                case TowerUniqueAxis.Pierce: return "\uBA85";
                default: return "\uCD08";
            }
        }


        private static string AttackTypeShort(TowerAttackType attackType)
        {
            return attackType == TowerAttackType.Single ? "\uB2E8\uC77C" : attackType == TowerAttackType.PierceLine ? "\uAD00\uD1B5" : "\uC7A5\uD310";
        }

    }
}
