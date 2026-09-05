using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class TowerUpgradeUxDirectiveTests
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";
        private const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;
        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;

[Test]
        public void T1_ZeroUpgradeAxesUseDefinitionValues()
        {
            var method = typeof(TowerUpgradeScreen).GetMethod("AxisValues", PrivateStatic);
            Assert.That(method, Is.Not.Null);
            foreach (var data in Definitions())
            {
                var tower = new TowerInstance { Faction = data.Faction, Upgrade = new UpgradeState() };
                var values = (float[])method.Invoke(null, new object[] { tower, data, tower.Upgrade });
                Assert.That(values[(int)AxisKind.D], Is.EqualTo(data.AttackType == TowerAttackType.AreaDoT ? data.DotTickDamage : data.Damage).Within(0.001f));
                var interval = data.AttackType == TowerAttackType.AreaDoT ? data.RedeployInterval : data.FireInterval;
                Assert.That(values[(int)AxisKind.S], Is.EqualTo(1f / interval).Within(0.001f));
                Assert.That(values[(int)AxisKind.R], Is.EqualTo(data.Range).Within(0.001f));
                var expectedX = data.Faction == TowerFaction.Alley ? data.CritChance
                    : data.Faction == TowerFaction.Sniper ? data.BasePierceCount : data.DotDuration;
                Assert.That(values[(int)AxisKind.M], Is.EqualTo(expectedX).Within(0.001f));
            }
        }

[Test]
        public void T2_FactionAxisLabelsAreDistinct()
        {
            var method = typeof(TowerUpgradeScreen).GetMethod("AxisName", PrivateStatic);
            Assert.That(method, Is.Not.Null);
            var defs = Definitions();
            foreach (var definition in defs)
            {
                Assert.That(method.Invoke(null, new object[] { AxisKind.M, definition }), Is.EqualTo(definition.UniqueAxisName));
            }
            Assert.That(defs.Select(definition => definition.UniqueAxisName).Distinct().Count(), Is.EqualTo(defs.Length));
        }

[TestCase(0.10f, 10f, 1.90f, 0.05f)]
        [TestCase(1.11f, 10f, 19.60f, 0.50f)]
        public void T3_StackedCriticalMatchesF8Average(float chance, float multiplier, float expected, float tolerance)
        {
            var sum = 0f;
            const int shots = 10000;
            for (var i = 0; i < shots; i++)
            {
                var stratifiedRandom = (i + 0.5f) / shots;
                sum += UpgradeTuning.CriticalDamageMultiplier(chance, multiplier, stratifiedRandom);
            }
            Assert.That(sum / shots, Is.EqualTo(expected).Within(tolerance));
        }

[Test]
        public void T4_PierceCountGrowsWithoutSingleTargetRehits()
        {
            var baseState = new UpgradeState();
            var upgraded = new UpgradeState { MGain = 4.84f };
            Assert.That(UpgradeTuning.SniperPierceCount(2, baseState), Is.EqualTo(2));
            Assert.That(UpgradeTuning.SniperPierceCount(2, upgraded), Is.EqualTo(10));
        }

[Test]
        public void T5_WitchDurationIncreasesConcurrentFieldsWithoutCap()
        {
            var doubled = new UpgradeState { MGain = 2f };
            Assert.That(UpgradeTuning.WitchDuration(3f, doubled), Is.EqualTo(6f).Within(0.001f));
            Assert.That(UpgradeTuning.WitchConcurrentFieldCount(3f, 2.5f, doubled), Is.EqualTo(3));
            var veryLong = new UpgradeState { MGain = 100f };
            Assert.That(UpgradeTuning.WitchConcurrentFieldCount(3f, 2.5f, veryLong), Is.GreaterThan(32));
        }

        [Test]
        public void T6_T7_T9_T10_RetrofitBuildsCurrentQuotingHierarchy()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitTowerUpgradeOverlayForEditor");
            var overlay = Find(runtime.transform, "TowerUpgradeOverlay");
            var sheet = Find(overlay.transform, "TowerUpgradeSheet").GetComponent<RectTransform>();
            Assert.That(sheet.sizeDelta, Is.EqualTo(new Vector2(1080f, 1232f)));
            Assert.That(sheet.anchoredPosition.y, Is.EqualTo(-344f).Within(0.01f));
            Assert.That(FindOptional(overlay.transform, "TowerUpgradeUx_2026_08_04_v5"), Is.Not.Null);
            Assert.That(overlay.GetComponentsInChildren<Transform>(true).Count(t => t.name.StartsWith("UpgradeCard_", StringComparison.Ordinal)), Is.Zero);

            var quoting = Find(sheet, "Quoting");
            var expectedSections = new[]
            {
                "ChromeSection",
                "TowerSummarySection",
                "AxisSection",
                "BoardRailSection",
                "ActionSection"
            };
            CollectionAssert.AreEqual(
                expectedSections,
                Enumerable.Range(0, quoting.transform.childCount)
                    .Select(i => quoting.transform.GetChild(i).name)
                    .ToArray());
            foreach (var sectionName in expectedSections)
            {
                var section = quoting.transform.Find(sectionName);
                Assert.That(section, Is.Not.Null, sectionName);
                Assert.That(section.GetComponent<Graphic>(), Is.Null, sectionName);
                var sectionRect = section.GetComponent<RectTransform>();
                Assert.That(sectionRect.rect.width, Is.GreaterThan(0f), sectionName);
                Assert.That(sectionRect.rect.height, Is.GreaterThan(0f), sectionName);
            }

            Assert.That(Find(quoting.transform, "DragHandle").transform.parent.name, Is.EqualTo("ChromeSection"));
            Assert.That(Find(quoting.transform, "UPGRADE_CLOSE").transform.parent.name, Is.EqualTo("ChromeSection"));
            foreach (var name in new[] { "TowerPortrait", "FactionName", "TowerStatus", "TierBadge", "PathChip" })
                Assert.That(Find(quoting.transform, name).transform.parent.name, Is.EqualTo("TowerSummarySection"), name);
            for (var i = 0; i < 4; i++)
            {
                foreach (var prefix in new[] { "AxisIcon_", "AxisLabel_", "AxisTrack_", "AxisValue_" })
                    Assert.That(Find(quoting.transform, prefix + i).transform.parent.name, Is.EqualTo("Axis_" + i), prefix + i);
            }
            Assert.That(Find(quoting.transform, "AxisNote").transform.parent.name, Is.EqualTo("AxisSection"));
            Assert.That(Find(quoting.transform, "PriceBox").transform.parent.name, Is.EqualTo("AxisSection"));
            Assert.That(Find(quoting.transform, "RailCaption").transform.parent.name, Is.EqualTo("BoardRailSection"));
            Assert.That(Find(quoting.transform, "UPGRADE_PAY").transform.parent.name, Is.EqualTo("ActionSection"));

            var cells = Enumerable.Range(0, 6).Select(i => Find(quoting.transform, "RailCell_" + i)).ToArray();
            Assert.That(cells.Length, Is.EqualTo(6));
            for (var i = 0; i < cells.Length; i++)
            {
                var cell = cells[i];
                Assert.That(cell.transform.parent.name, Is.EqualTo("BoardRailSection"));
                Assert.That(FindOptional(cell.transform, "Portrait"), Is.Not.Null);
                Assert.That(FindOptional(cell.transform, "Tier"), Is.Not.Null);
                Assert.That(FindOptional(cell.transform, "Price"), Is.Not.Null);
                Assert.That(FindOptional(cell.transform, "SlotLabel"), Is.Null);

                // 2026-08-30 개정: 레일 셀은 표시 전용이 아니라 보드 슬롯 선택 버튼이다.
                // UiCommands.cs 가 UpgradeRailSlot 을 처리하고 TowerUpgradeScreen 이 셀에 심는다.
                Assert.That(cell.GetComponent<Button>(), Is.Not.Null, "RailCell_" + i);
                var slotTag = cell.GetComponent<UiCommandTag>();
                Assert.That(slotTag, Is.Not.Null, "RailCell_" + i);
                Assert.That(slotTag.Command, Is.EqualTo(UiCommand.UpgradeRailSlot), "RailCell_" + i);
                Assert.That(slotTag.Param, Is.EqualTo(i), "RailCell_" + i);
                Assert.That(cell.GetComponent<Image>().raycastTarget, Is.True, "RailCell_" + i);
            }

            var railY = cells[0].GetComponent<RectTransform>().anchoredPosition.y;
            var ctaY = Find(quoting.transform, "UPGRADE_PAY").GetComponent<RectTransform>().anchoredPosition.y;
            Assert.That(ctaY, Is.LessThan(railY));

            AssertRect(Find(quoting.transform, "TowerSummarySection"), 0f, 456.7526f, 1080f, 318.4948f);
            AssertRect(Find(quoting.transform, "AxisSection"), 0f, 99.946f, 1080f, 395.1179f);
            AssertRect(Find(quoting.transform, "BoardRailSection"), 0f, -249.37f, 1080f, 303.52f);
            AssertRect(Find(quoting.transform, "PriceBox"), 324f, 0.054f, 352f, 379.118f);
            AssertRect(Find(quoting.transform, "Axis_0"), -186f, 152.5f, 612f, 56.119f);
            AssertRect(cells[0], -420f, -31f, 160f, 209.52f);
            // 2026-08-31: Quoting 은 씬 소유다. 레일 셀 6개의 Portrait x 는 모두 -24.1 로 재배치됐고
            // 코드의 -31.9668f 는 도달 불가 경로(AddBoardUpgradeUi 서브트리)에만 남아 있다.
            AssertRect(Find(cells[0].transform, "Portrait"), -24.1f, 27.1962f, 86.0664f, 113.1276f);

            foreach (var stateName in new[] { "BranchSelecting", "Presenting" })
            {
                var state = Find(sheet, stateName);
                Assert.That(FindOptional(state.transform, "UPGRADE_CLOSE"), Is.Null);
                Assert.That(FindOptional(state.transform, "Close"), Is.Null);
            }
        }


        [Test]
        public void T15_SheetHeightMatches20260804Mockup()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitTowerUpgradeOverlayForEditor");
            var sheet = Find(Find(runtime.transform, "TowerUpgradeOverlay").transform, "TowerUpgradeSheet")
                .GetComponent<RectTransform>();
            Assert.That(sheet.rect.height, Is.EqualTo(1232f).Within(0.01f));
            Assert.That(sheet.anchoredPosition.y + sheet.rect.height * 0.5f, Is.EqualTo(272f).Within(0.01f));
        }

        [Test]
        public void T16_AxisFillWidthConstantMatchesTrackWidth()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitTowerUpgradeOverlayForEditor");
            var track = Find(runtime.transform, "AxisTrack_0").GetComponent<RectTransform>();
            var fill = Find(track, "Fill").GetComponent<RectTransform>();
            var method = typeof(TowerUpgradeScreen).GetMethod("SetAxisFill", PrivateStatic);
            Assert.That(method, Is.Not.Null);
            method.Invoke(null, new object[] { fill, 1f });
            Assert.That(fill.sizeDelta.x, Is.EqualTo(286f).Within(0.01f));
            Assert.That(fill.sizeDelta.x, Is.EqualTo(track.rect.width).Within(0.01f));
        }

        [Test]
        public void T17_SlicedImagesHavePixelsPerUnitMultiplierSet()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitTowerUpgradeOverlayForEditor");
            foreach (var name in new[] { "PriceBox", "UPGRADE_PAY", "RailCell_0", "AxisTrack_0", "TierBadge" })
            {
                var image = Find(runtime.transform, name).GetComponent<Image>();
                Assert.That(image.type, Is.EqualTo(Image.Type.Sliced), name);
                Assert.That(image.pixelsPerUnitMultiplier, Is.GreaterThan(1f), name);
            }
        }

        [Test]
        public void T18_RailTierTextDoesNotUseDecorativeGlyph()
        {
            var source = TestSourceReader.Ui("TowerUpgradeOverlay");
            StringAssert.Contains("tierLabel.text = $\"{occupant.Tier}\";", source);
            StringAssert.DoesNotContain("tierLabel.text = $\"◈", source);
        }

[Test]
        public void T6b_RevisedPriceCurveKeepsOverflowGuard()
        {
            Assert.That(UpgradeTuning.BaseUpgradeCost, Is.EqualTo(55));
            CollectionAssert.AreEqual(
                new[] { 55, 93, 157, 266, 450, 762 },
                Enumerable.Range(1, 6).Select(UpgradeTuning.UpgradeCost).ToArray());
            var source = TestSourceReader.Ui("TowerUpgradeOverlay");
            StringAssert.Contains("nextPrice >= 10000", source);
            StringAssert.Contains("hideCoinForOverflow", source);
            StringAssert.Contains("FormatRailPrice", source);
        }

[Test]
        public void T8_CardCopyUsesOnlyFixedPercentVocabulary()
        {
            var method = typeof(TowerUpgradeScreen).GetMethod("FormatUpgradeOption", PrivateStatic);
            Assert.That(method, Is.Not.Null);
            var tower = new TowerInstance { Faction = TowerFaction.Sniper, Upgrade = new UpgradeState() };
            var definition = Definitions().Single(item => item.Faction == TowerFaction.Sniper);
            for (var tier = 0; tier <= 5; tier++)
            {
                tower.Tier = tier;
                var pure = new UpgradeOption { GainAxis = AxisKind.D, LossAxis = AxisKind.None, GainAmount = 1.2f };
                var trade = new UpgradeOption { GainAxis = AxisKind.S, LossAxis = AxisKind.D, GainAmount = 1.49f };
                var pureText = (string)method.Invoke(null, new object[] { pure, tower, definition });
                var tradeText = (string)method.Invoke(null, new object[] { trade, tower, definition });
                StringAssert.Contains("+69%", pureText);
                StringAssert.DoesNotContain("+120%", pureText);
                StringAssert.Contains("+92%", tradeText);
                StringAssert.Contains("-15%", tradeText);
                StringAssert.DoesNotContain("+149%", tradeText);
            }
        }

        [Test]
        public void T19_QuoteRefreshPreservesSceneOwnedUpgradeButtonImage()
        {
            var source = TestSourceReader.Ui("TowerUpgradeAssets");
            var methodStart = source.IndexOf("private void RefreshTowerUpgradeAssetQuote", StringComparison.Ordinal);
            var methodEnd = source.IndexOf("private void RefreshTowerUpgradeAssetBranches", methodStart, StringComparison.Ordinal);

            Assert.That(methodStart, Is.GreaterThanOrEqualTo(0));
            Assert.That(methodEnd, Is.GreaterThan(methodStart));
            var methodSource = source.Substring(methodStart, methodEnd - methodStart);
            StringAssert.DoesNotContain("payImage.sprite", methodSource);
            StringAssert.DoesNotContain("payImage.type", methodSource);
        }

        [Test]
        public void T20_SelectedRailCellUsesSelectedImageWithoutOutline()
        {
            var runtime = OpenRuntime();
            var sceneSkin = runtime.GetComponent<ChaosDiceUiSkin>();
            Assert.That(sceneSkin, Is.Not.Null);
            Assert.That(UnityEditor.AssetDatabase.GetAssetPath(sceneSkin.TowerUpgradeRailNormal),
                Is.EqualTo("Assets/Art/UIAssets/towerUpgrade/9-sliced/cell_price_normal_9slice_160x210.png"));
            Assert.That(UnityEditor.AssetDatabase.GetAssetPath(sceneSkin.TowerUpgradeRailSelected),
                Is.EqualTo("Assets/Art/UIAssets/towerUpgrade/9-sliced/cell_price_selected_9slice_160x210.png"));

            var assetSource = TestSourceReader.Ui("TowerUpgradeAssets");
            StringAssert.Contains("var cellSprite = selected ? skin.TowerUpgradeRailSelected : skin.TowerUpgradeRailNormal;", assetSource);
            StringAssert.Contains("cellImage.sprite = cellSprite;", assetSource);
            StringAssert.Contains("towerUpgradeRailCells[i].transform.localScale = selected ? Vector3.one * 1.06f : Vector3.one;", assetSource);

            StringAssert.DoesNotContain("towerUpgradeRailOutlines", assetSource);

            var overlaySource = TestSourceReader.Ui("TowerUpgradeOverlay");
            StringAssert.DoesNotContain("cell.AddComponent<Outline>()", overlaySource);

            var skinSource = TestSourceReader.Ui("Skin");
            StringAssert.Contains("towerUpgrade/9-sliced/cell_price_selected_9slice_160x210.png", skinSource);
        }

        private static TowerDefinition[] Definitions()
        {
            return new[]
            {
                new TowerDefinition { Faction = TowerFaction.Alley, Damage = 6f, FireInterval = 1f, Range = 3f, AttackType = TowerAttackType.Single, CritChance = 0.10f, CritMult = 10f, BeamPathMult = 1f, UniqueAxis = TowerUniqueAxis.Crit, UniqueAxisName = "치명타", UniqueAxisNote = "크리가 자주 터진다.", UniqueAxisUnit = "%" },
                new TowerDefinition { Faction = TowerFaction.Sniper, Damage = 11f, FireInterval = 2.5f, Range = 3f, AttackType = TowerAttackType.PierceLine, BasePierceCount = 2, BeamPathMult = 1f, UniqueAxis = TowerUniqueAxis.Pierce, UniqueAxisName = "관통 수", UniqueAxisNote = "한 발로 더 많은 적을 꿰뚫는다.", UniqueAxisUnit = "명" },
                new TowerDefinition { Faction = TowerFaction.Witch, DotTickDamage = 3f, DotDuration = 3f, RedeployInterval = 2.5f, Range = 3f, AttackType = TowerAttackType.AreaDoT, BeamPathMult = 1f, UniqueAxis = TowerUniqueAxis.Duration, UniqueAxisName = "지속시간", UniqueAxisNote = "장판이 오래 남는다.", UniqueAxisUnit = "초" }
            };
        }

        private static ChaosDiceRuntimeUI OpenRuntime()
        {
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != ScenePath)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            return scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<ChaosDiceRuntimeUI>(true))
                .Single();
        }

        private static void AssertRect(GameObject target, float x, float y, float width, float height)
        {
            var rect = target.GetComponent<RectTransform>();
            Assert.That(rect.anchoredPosition.x, Is.EqualTo(x).Within(0.01f), target.name + " x");
            Assert.That(rect.anchoredPosition.y, Is.EqualTo(y).Within(0.01f), target.name + " y");
            Assert.That(rect.rect.width, Is.EqualTo(width).Within(0.01f), target.name + " width");
            Assert.That(rect.rect.height, Is.EqualTo(height).Within(0.01f), target.name + " height");
        }
        private static void Invoke(ChaosDiceRuntimeUI runtime, string methodName)
        {
            var method = typeof(ChaosDiceRuntimeUI).GetMethod(methodName, PrivateInstance);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(runtime, null);
        }

        private static GameObject Find(Transform root, string name)
        {
            var result = FindOptional(root, name);
            Assert.That(result, Is.Not.Null, name);
            return result;
        }

        private static GameObject FindOptional(Transform root, string name)
        {
            return root.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(item => item.name == name)
                ?.gameObject;
        }


[Test]
        public void B_T1_BranchAndPresentingRootsUse1232Height()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitTowerUpgradeOverlayForEditor");
            var sheet = Find(Find(runtime.transform, "TowerUpgradeOverlay").transform, "TowerUpgradeSheet");
            Assert.That(Find(sheet.transform, "BranchSelecting").GetComponent<RectTransform>().sizeDelta.y, Is.EqualTo(1232f).Within(0.01f));
            Assert.That(Find(sheet.transform, "Presenting").GetComponent<RectTransform>().sizeDelta.y, Is.EqualTo(1232f).Within(0.01f));
        }

[Test]
        public void B_T2_BranchCardsRemainWholeCardButtons()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitTowerUpgradeOverlayForEditor");
            var branch = Find(runtime.transform, "BranchSelecting");
            for (var i = 0; i < 2; i++)
            {
                var card = Find(branch.transform, "BranchCard_" + i);
                Assert.That(card.GetComponent<Button>(), Is.Not.Null, card.name);
            }
        }

[Test]
        public void B_T3_SelectBarsAreRemovedAndBranchCardsUseUpgradeCardCommand()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitTowerUpgradeOverlayForEditor");
            var branch = Find(runtime.transform, "BranchSelecting");
            for (var i = 0; i < 2; i++)
            {
                var card = Find(branch.transform, "BranchCard_" + i);
                Assert.That(FindOptional(card.transform, "SelectButtonVisual"), Is.Null, card.name);
                var tag = card.GetComponent<UiCommandTag>();
                Assert.That(tag, Is.Not.Null);
                Assert.That(tag.Command, Is.EqualTo(UiCommand.UpgradeCard));
                Assert.That(tag.Param, Is.EqualTo(i));
            }
        }

        [Test]
        public void B_T4_PresentingCardsRemainWholeCardButtons()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitTowerUpgradeOverlayForEditor");
            var presenting = Find(runtime.transform, "Presenting");
            for (var i = 0; i < 3; i++)
                Assert.That(Find(presenting.transform, "ChoiceCard_" + i).GetComponent<Button>(), Is.Not.Null);
        }

        [Test]
        public void B_T5_TradeoffSlashAndLossMinusAreRemoved()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitTowerUpgradeOverlayForEditor");
            var presenting = Find(runtime.transform, "Presenting");
            Assert.That(FindOptional(presenting.transform, "TradeoffSlash"), Is.Null);
            Assert.That(FindOptional(presenting.transform, "LossMinus"), Is.Null);
        }

        [Test]
        public void B_T6_EachPresentingCardHasDivider()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitTowerUpgradeOverlayForEditor");
            var presenting = Find(runtime.transform, "Presenting");
            for (var i = 0; i < 3; i++)
                Assert.That(FindOptional(Find(presenting.transform, "ChoiceCard_" + i).transform, "Divider"), Is.Not.Null);
        }

        [Test]
        public void B_T7_EachPresentingCardHasPurePairAndLossIllustrations()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitTowerUpgradeOverlayForEditor");
            var presenting = Find(runtime.transform, "Presenting");
            for (var i = 0; i < 3; i++)
            {
                var card = Find(presenting.transform, "ChoiceCard_" + i);
                foreach (var name in new[] { "GainIllustration_Pure", "GainIllustration_Pair", "LossIllustration" })
                    Assert.That(FindOptional(card.transform, name), Is.Not.Null, card.name + "/" + name);
            }
        }

        [Test]
        public void B_T8_GainValueRowUsesFourStableCells()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitTowerUpgradeOverlayForEditor");
            var presenting = Find(runtime.transform, "Presenting");
            for (var i = 0; i < 3; i++)
            {
                var card = Find(presenting.transform, "ChoiceCard_" + i);
                foreach (var name in new[] { "GainValueIcon", "GainValueBefore", "GainValueArrow", "GainValueAfter" })
                    Assert.That(FindOptional(card.transform, name), Is.Not.Null, card.name + "/" + name);
            }
        }

        [Test]
        public void B_T9_DescriptionAndGainValueUseSameTypographyTier()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitTowerUpgradeOverlayForEditor");
            var presenting = Find(runtime.transform, "Presenting");
            for (var i = 0; i < 3; i++)
            {
                var card = Find(presenting.transform, "ChoiceCard_" + i);
                var description = Find(card.transform, "Description").GetComponentInChildren<TextMeshProUGUI>(true);
                var gainBefore = Find(card.transform, "GainValueBefore").GetComponentInChildren<TextMeshProUGUI>(true);
                Assert.That(description, Is.Not.Null, card.name + "/Description");
                Assert.That(gainBefore, Is.Not.Null, card.name + "/GainValueBefore");
                Assert.That(description.fontSize, Is.EqualTo(gainBefore.fontSize), card.name);
            }
        }

        [Test]
        public void B_T10_StateTierBadgesHaveNoChipBackground()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitTowerUpgradeOverlayForEditor");
            foreach (var stateName in new[] { "BranchSelecting", "Presenting" })
            {
                var badge = Find(Find(runtime.transform, stateName).transform, "StateTierBadge").GetComponent<Image>();
                Assert.That(badge.sprite == null || badge.color.a == 0f, Is.True, stateName);
            }
        }

        [Test]
        public void B_T11_SecondRetrofitDoesNotRewriteBranchCardTransform()
        {
            var runtime = OpenRuntime();
            Invoke(runtime, "RetrofitTowerUpgradeOverlayForEditor");
            var card = Find(Find(runtime.transform, "BranchSelecting").transform, "BranchCard_0").GetComponent<RectTransform>();
            var firstPosition = card.anchoredPosition;
            var firstSize = card.sizeDelta;

            Invoke(runtime, "RetrofitTowerUpgradeOverlayForEditor");

            Assert.That(card.anchoredPosition, Is.EqualTo(firstPosition));
            Assert.That(card.sizeDelta, Is.EqualTo(firstSize));
        }

[Test]
        public void B_T12_RankCountsGainPicksOnlyAndUsesUnambiguousCopy()
        {
            var state = new UpgradeState();
            state.AddGain(AxisKind.D, 0.2f);
            state.AddGain(AxisKind.D, 0.2f);
            state.AddGain(AxisKind.D, 0.2f);
            state.AddCut(AxisKind.D);
            state.AddCut(AxisKind.D);

            var rankMethod = typeof(TowerUpgradeScreen).GetMethod("AxisChoiceRank", PrivateStatic);
            Assert.That(rankMethod, Is.Not.Null);
            Assert.That(rankMethod.Invoke(null, new object[] { state, AxisKind.D }), Is.EqualTo(3));

            var copy = $"누적 {state.DPicks}회";
            Assert.That(copy, Is.EqualTo("누적 3회"));
            Assert.That(copy, Does.Not.Contain("번째"));
            Assert.That(copy, Does.Not.Contain("×"));

            var lossOnly = new UpgradeState();
            lossOnly.AddCut(AxisKind.D);
            lossOnly.AddCut(AxisKind.D);
            Assert.That(rankMethod.Invoke(null, new object[] { lossOnly, AxisKind.D }), Is.EqualTo(0));
        }

}
}