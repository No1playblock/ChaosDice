using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using ChaosDice.UI;

namespace ChaosDice.Tests
{
    public sealed class UpgradeCardAugmentLinkTests
    {
        private const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;

        [TestCase(3, AxisKind.D, false, false, "+20%", "+26%")]
        [TestCase(4, AxisKind.D, false, false, "+20%", "+30%")]
        [TestCase(5, AxisKind.D, false, false, "+20%", "+36%")]
        [TestCase(3, AxisKind.D, true, false, "+25%", "+33%")]
        [TestCase(4, AxisKind.D, true, false, "+25%", "+38%")]
        [TestCase(5, AxisKind.D, true, false, "+25%", "+45%")]
        [TestCase(3, AxisKind.R, true, false, "+92%", "+119%")]
        [TestCase(4, AxisKind.R, true, false, "+92%", "+137%")]
        [TestCase(5, AxisKind.R, true, false, "+92%", "+165%")]
        [TestCase(3, AxisKind.M, false, true, "+10%p", "+13%p")]
        [TestCase(4, AxisKind.M, false, true, "+10%p", "+15%p")]
        [TestCase(5, AxisKind.M, false, true, "+10%p", "+18%p")]
        [TestCase(3, AxisKind.M, true, true, "+10%p", "+13%p")]
        [TestCase(4, AxisKind.M, true, true, "+10%p", "+15%p")]
        [TestCase(5, AxisKind.M, true, true, "+10%p", "+18%p")]
        public void AmplifiedGain_KeepsEachLabelWithItsValueAndUnit(
            int matching, AxisKind axis, bool tradeoff, bool alleyCrit, string prior, string applied)
        {
            var ledger = new AugmentPreparationLedger();
            ledger.ReserveMatching(matching);
            var option = new UpgradeOption
            {
                Kind = tradeoff ? UpgradeCardKind.Tradeoff : UpgradeCardKind.Pure,
                GainAxis = axis,
                GainAmount = ledger.AmplifyGain(UpgradeTuning.CardGainRatio(axis, tradeoff), true)
            };
            var method = typeof(TowerUpgradeScreen).GetMethod("FormatComparedCardGain", PrivateStatic);
            Assert.That(method, Is.Not.Null);
            Assert.That((string)method.Invoke(null, new object[] { option, alleyCrit }),
                Is.EqualTo("기본 " + prior + "\u2028적용 " + applied));
            Assert.That(ledger.MatchingReservation, Is.EqualTo(matching));
        }

        [Test]
        public void UpgradeCopy_PutsActualValuesBeforeRatio_AndDropsLegacyLabel()
        {
            var text = FormatOption(new UpgradeOption
            {
                GainAxis = AxisKind.D,
                LossAxis = AxisKind.None,
                GainAmount = UpgradeTuning.TierScale
            });

            var beforeIndex = text.IndexOf("3", System.StringComparison.Ordinal);
            var afterIndex = text.IndexOf("5", beforeIndex + 1, System.StringComparison.Ordinal);
            var ratioIndex = text.IndexOf("+69%", System.StringComparison.Ordinal);
            Assert.That(beforeIndex, Is.GreaterThanOrEqualTo(0));
            Assert.That(afterIndex, Is.GreaterThan(beforeIndex));
            Assert.That(ratioIndex, Is.GreaterThan(afterIndex));
            StringAssert.DoesNotContain("실제 값", text);
        }

        [Test]
        public void UpgradeCopy_UsesAsciiArrowAlongsideStructuredValueImages()
        {
            var text = FormatOption(new UpgradeOption
            {
                GainAxis = AxisKind.D,
                LossAxis = AxisKind.None,
                GainAmount = UpgradeTuning.TierScale
            });

            StringAssert.DoesNotContain("→", text);
            var source = TestSourceReader.Ui("TowerUpgradeAssets");
            StringAssert.Contains("towerUpgradeChoiceGainValueArrows", source);
            StringAssert.Contains("towerUpgradeChoiceLossValueArrows", source);
            StringAssert.Contains("->", text);
        }

        [Test]
        public void UpgradeCopy_UsesPaletteGainAndLossColors_WithoutWeakeningLossRow()
        {
            var pure = FormatOption(new UpgradeOption
            {
                GainAxis = AxisKind.D,
                LossAxis = AxisKind.None,
                GainAmount = UpgradeTuning.TierScale
            });
            var tradeoff = FormatOption(new UpgradeOption
            {
                GainAxis = AxisKind.D,
                LossAxis = AxisKind.R,
                GainAmount = UpgradeTuning.TradeoffGain
            });
            var positiveHex = ColorUtility.ToHtmlStringRGB(ChaosDiceUiPalette.BtnPositive);
            var redHex = ColorUtility.ToHtmlStringRGB(ChaosDiceUiPalette.Red);

            StringAssert.Contains("<color=#" + positiveHex + ">", pure);
            StringAssert.Contains("<color=#" + redHex + ">Loss", tradeoff);
            var lossRow = tradeoff.Substring(tradeoff.IndexOf("Loss", System.StringComparison.Ordinal));
            StringAssert.DoesNotContain(ColorUtility.ToHtmlStringRGB(ChaosDiceUiPalette.TextDisabled), lossRow);
            StringAssert.DoesNotContain(ColorUtility.ToHtmlStringRGB(ChaosDiceUiPalette.TextSecondary), lossRow);

            var source = TestSourceReader.Ui("TowerUpgradeOverlay");
            StringAssert.Contains("ColorUtility.ToHtmlStringRGB(ChaosDiceUiPalette.BtnPositive)", source);
            StringAssert.Contains("ColorUtility.ToHtmlStringRGB(ChaosDiceUiPalette.Red)", source);
            StringAssert.DoesNotContain("#5BA85A", source);
            StringAssert.DoesNotContain("#D82000", source);
        }

        [Test]
        public void StructuredUpgradeCard_UsesPaletteColorsForLiveValues()
        {
            var source = TestSourceReader.Ui("TowerUpgradeOverlay");

            StringAssert.Contains(
                "towerUpgradeChoiceGainValueBeforeTexts[i].color = ChaosDiceUiPalette.TextSecondary",
                source);
            StringAssert.Contains(
                "towerUpgradeChoiceGainValueAfterTexts[i].color = ChaosDiceUiPalette.BtnPositive",
                source);
            StringAssert.Contains(
                "towerUpgradeChoiceLossValueAfterTexts[i].color = ChaosDiceUiPalette.Red",
                source);
            StringAssert.Contains(
                "towerUpgradeChoiceLossValueArrows[i].color = ChaosDiceUiPalette.TextSecondary",
                source);
        }

        [Test]
        public void RangePreview_ShowsTwoCirclesOnlyForRangeAxis_AndCloseClearsIt()
        {
            WithBoard((board, pool, root) =>
            {
                var range = new UpgradeOption
                {
                    GainAxis = AxisKind.R,
                    LossAxis = AxisKind.None,
                    GainAmount = UpgradeTuning.TierScale
                };
                board.ShowUpgradeRangePreview(
                    range,
                    ChaosDiceUiPalette.BtnPositive,
                    ChaosDiceUiPalette.Red);

                Assert.That(CountActiveRangeMasks(root), Is.EqualTo(2));

                var attack = new UpgradeOption
                {
                    GainAxis = AxisKind.D,
                    LossAxis = AxisKind.None,
                    GainAmount = UpgradeTuning.TierScale
                };
                board.ShowUpgradeRangePreview(
                    attack,
                    ChaosDiceUiPalette.BtnPositive,
                    ChaosDiceUiPalette.Red);

                Assert.That(CountActiveRangeMasks(root), Is.EqualTo(1));

                board.HideUpgradeRangePreview();
                Assert.That(CountActiveRangeMasks(root), Is.Zero);
            });
        }

        [Test]
        public void RangeLossPreview_IsSmallerRedAndUsesConfiguredAlpha()
        {
            WithBoard((board, pool, root) =>
            {
                var option = new UpgradeOption
                {
                    GainAxis = AxisKind.D,
                    LossAxis = AxisKind.R,
                    GainAmount = UpgradeTuning.TradeoffGain
                };
                board.ShowUpgradeRangePreview(
                    option,
                    ChaosDiceUiPalette.BtnPositive,
                    ChaosDiceUiPalette.Red);

                var currentDisc = root.Find("TowerRangeMask/TowerRangeDisc") as RectTransform;
                var previewDisc = root.Find("TowerUpgradeRangePreviewMask/TowerUpgradeRangePreviewDisc") as RectTransform;
                var firstDot = previewDisc != null && previewDisc.childCount > 0
                    ? previewDisc.GetChild(0).GetComponent<UnityEngine.UI.Image>()
                    : null;
                Assert.That(currentDisc, Is.Not.Null);
                Assert.That(previewDisc, Is.Not.Null);
                Assert.That(previewDisc.sizeDelta.x, Is.LessThan(currentDisc.sizeDelta.x));
                Assert.That(firstDot, Is.Not.Null);
                Assert.That(firstDot.color.r, Is.EqualTo(ChaosDiceUiPalette.Red.r).Within(0.001f));
                Assert.That(firstDot.color.g, Is.EqualTo(ChaosDiceUiPalette.Red.g).Within(0.001f));
                Assert.That(firstDot.color.b, Is.EqualTo(ChaosDiceUiPalette.Red.b).Within(0.001f));
                Assert.That(firstDot.color.a, Is.EqualTo(ObjectPoolManager.RANGE_PREVIEW_ALPHA).Within(0.001f));
            });
        }

        [Test]
        public void RangePreview_DoesNotRewriteSceneOwnedDragPreviewFlag()
        {
            var source = System.IO.File.ReadAllText(
                System.IO.Path.Combine(Application.dataPath, "Scripts/ChaosDice/Core/BoardSystem.cs"));
            StringAssert.Contains("private bool showTowerRangePreview;", source);
            StringAssert.DoesNotContain("showTowerRangePreview = true", source);
        }

        [Test]
        public void RangePreviewRelay_UpdatesImmediatelyForPointerAndSelection()
        {
            var card = new GameObject("ChoiceCard", typeof(RectTransform));
            try
            {
                var relay = card.AddComponent<TowerUpgradeRangePreviewRelay>();
                var states = new System.Collections.Generic.List<string>();
                relay.Configure(2, (index, focused) => states.Add(index + ":" + focused));

                relay.OnPointerEnter(null);
                relay.OnPointerExit(null);
                relay.OnSelect(null);
                relay.OnDeselect(null);

                CollectionAssert.AreEqual(
                    new[] { "2:True", "2:False", "2:True", "2:False" },
                    states);
            }
            finally
            {
                Object.DestroyImmediate(card);
            }
        }

        [Test]
        public void RuleIconGlowDuration_UsesReadableFlashFloor()
        {
            Assert.That(CombatRuleFeedback.RULE_ICON_GLOW_DURATION, Is.EqualTo(0.5f));
            Assert.That(
                CombatRuleFeedback.RuleIconGlowDuration(1),
                Is.EqualTo(ObjectPoolManager.ReadableDuration(
                    CombatRuleFeedback.RULE_ICON_GLOW_DURATION,
                    ObjectPoolManager.MIN_READABLE_FLASH,
                    1)));
            Assert.That(
                CombatRuleFeedback.RuleIconGlowDuration(4),
                Is.EqualTo(ObjectPoolManager.ReadableDuration(
                    CombatRuleFeedback.RULE_ICON_GLOW_DURATION,
                    ObjectPoolManager.MIN_READABLE_FLASH,
                    4)));
        }

        [Test]
        public void RuleTrigger_GlowsMatchingIcon_AndFallsBackWithoutOpeningRoster()
        {
            var source = System.IO.File.ReadAllText(
                System.IO.Path.Combine(Application.dataPath, "Scripts/ChaosDice/UI/CombatRuleFeedback.cs"));

            StringAssert.Contains("GameCueBus.Emit(CueKind.RuleTrigger, Vector2.zero, variant: rule.RuleId)", source);
            StringAssert.Contains("GlowTriggeredRuleIcon(rule)", source);
            StringAssert.Contains("FindActiveRuleIcon(rule)", source);
            StringAssert.Contains("PulseProfile(0f)", source);
            StringAssert.Contains("RULE_TRIGGER_TOAST_DURATION", source);
            StringAssert.DoesNotContain("OpenInGameProfile", source);
        }

        private static int CountActiveRangeMasks(RectTransform root)
        {
            var count = 0;
            for (var i = 0; i < root.childCount; i++)
            {
                var child = root.GetChild(i);
                if (child.gameObject.activeSelf
                    && (child.name == "TowerRangeMask"
                        || child.name == "TowerUpgradeRangePreviewMask"))
                {
                    count++;
                }
            }

            return count;
        }

        private static void WithBoard(System.Action<BoardSystem, ObjectPoolManager, RectTransform> assertion)
        {
            var rootObject = new GameObject("UiRoot", typeof(RectTransform));
            var poolObject = new GameObject("Pool");
            var boardObject = new GameObject("Board");
            try
            {
                var root = rootObject.GetComponent<RectTransform>();
                root.sizeDelta = new Vector2(1080f, 1920f);
                var pool = poolObject.AddComponent<ObjectPoolManager>();
                var setRoot = typeof(ObjectPoolManager).GetMethod(
                    "SetUiRootForTest",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(setRoot, Is.Not.Null);
                setRoot.Invoke(pool, new object[] { root });

                var board = boardObject.AddComponent<BoardSystem>();
                board.Configure(new[]
                {
                    new TowerDefinition { Faction = TowerFaction.Alley, Range = 3.42f, Damage = 3f, FireInterval = 1f },
                    new TowerDefinition { Faction = TowerFaction.Sniper, Range = 3.42f, Damage = 3f, FireInterval = 1f },
                    new TowerDefinition { Faction = TowerFaction.Witch, Range = 3.42f, Damage = 3f, FireInterval = 1f }
                }, pool);
                Assert.That(board.RollRandomTower(), Is.True);
                Assert.That(board.TryBeginUpgrade(board.Towers[0].Slot), Is.True);

                assertion(board, pool, root);
            }
            finally
            {
                Object.DestroyImmediate(boardObject);
                Object.DestroyImmediate(poolObject);
                Object.DestroyImmediate(rootObject);
            }
        }


        private static string FormatOption(UpgradeOption option)
        {
            var method = typeof(TowerUpgradeScreen).GetMethod("FormatUpgradeOption", PrivateStatic);
            Assert.That(method, Is.Not.Null);
            var tower = new TowerInstance
            {
                Faction = TowerFaction.Alley,
                Upgrade = new UpgradeState()
            };
            var definition = new TowerDefinition
            {
                Faction = TowerFaction.Alley,
                Damage = 3f,
                Range = 3.42f,
                FireInterval = 1f
            };
            return (string)method.Invoke(null, new object[] { option, tower, definition });
        }
    }
}
