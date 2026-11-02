using System.Reflection;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class TowerStatusReadabilityTests
    {
        [TestCase(5f, 5f, "5")]
        [TestCase(5f, 7.5f, "5 <color=#4DA3FF>+2.5</color>")]
        [TestCase(5f, 4f, "5 <color=#4DA3FF>-1</color>")]
        [TestCase(1.77f, 1.77f, "1.77")]
        public void ContributionShowsOnlyBaselineAndBlueDelta(float baseline, float total, string expected)
        {
            var formatted = new StatContribution(baseline, total).Format();
            Assert.That(formatted, Is.EqualTo(expected));
            Assert.That(System.Text.RegularExpressions.Regex.Replace(formatted, "<[^>]+>", ""), Does.Not.Contain("="));
        }

        [Test]
        public void UnitsSurviveWithoutTotal()
        {
            Assert.That(new StatContribution(5f, 7.5f).Format("%"),
                Is.EqualTo("5 <color=#4DA3FF>+2.5</color>%"));
        }

        [Test]
        public void ZeroOneTwoBranchesAreReadFromSelectedInstance()
        {
            var tower = new TowerInstance { Id = 4, Slot = 1, Faction = TowerFaction.Alley };
            Assert.That(TowerUpgradeScreen.SelectedBranchIds(tower), Is.Empty);
            tower.Upgrade.Branch1 = 0;
            CollectionAssert.AreEqual(new[] { 0 }, TowerUpgradeScreen.SelectedBranchIds(tower));
            tower.Upgrade.Branch2 = 3;
            CollectionAssert.AreEqual(new[] { 0, 3 }, TowerUpgradeScreen.SelectedBranchIds(tower));
            Assert.That(tower.Id, Is.EqualTo(4));
            Assert.That(tower.Slot, Is.EqualTo(1));
        }

        [Test]
        public void SwitchingSameFactionSlotsRefreshesNamesIconsAndEmptyState()
        {
            var root = new GameObject("Quote");
            var selected = new GameObject("PriceBox"); selected.transform.SetParent(root.transform);
            var empty = new GameObject("Empty"); empty.transform.SetParent(selected.transform);
            var texture = new Texture2D(2, 2);
            var sprite = Sprite.Create(texture, new Rect(0, 0, 2, 2), Vector2.zero);
            try
            {
                for (var i = 0; i < 2; i++)
                {
                    var row = new GameObject("Branch_" + i); row.transform.SetParent(selected.transform);
                    var label = new GameObject("Name", typeof(RectTransform), typeof(TextMeshProUGUI)); label.transform.SetParent(row.transform);
                    var icon = new GameObject("Icon", typeof(RectTransform), typeof(UnityEngine.UI.Image)); icon.transform.SetParent(row.transform);
                }
                string lastKey = null;
                var screen = new TowerUpgradeScreen(null, null, null, null, key => { lastKey = key; return sprite; });
                Invoke(screen, "CacheSelectedBranches", root.transform);
                var first = new TowerInstance { Id = 10, Slot = 0, Faction = TowerFaction.Alley };
                var second = new TowerInstance { Id = 11, Slot = 1, Faction = TowerFaction.Alley };
                first.Upgrade.Branch1 = 0; first.Upgrade.Branch2 = 3;
                second.Upgrade.Branch1 = 1;
                Invoke(screen, "RefreshSelectedBranches", first);
                Assert.That(selected.transform.Find("Branch_1").gameObject.activeSelf, Is.True);
                Assert.That(lastKey, Is.EqualTo("twr_branch_alley_b"));
                Invoke(screen, "RefreshSelectedBranches", second);
                Assert.That(selected.transform.Find("Branch_0/Name").GetComponent<TMP_Text>().text, Is.EqualTo("세 발 사격"));
                Assert.That(lastKey, Is.EqualTo("twr_branch_alley_c"));
                Assert.That(selected.transform.Find("Branch_0/Icon").GetComponent<UnityEngine.UI.Image>().sprite, Is.SameAs(sprite));
                Assert.That(selected.transform.Find("Branch_1").gameObject.activeSelf, Is.False);
                second.Upgrade.Branch1 = -1;
                Invoke(screen, "RefreshSelectedBranches", second);
                Assert.That(empty.activeSelf, Is.False);
                Assert.That(selected.activeSelf, Is.False);
                Assert.That(selected.transform.Find("Branch_0").gameObject.activeSelf, Is.False);
                CollectionAssert.AreEqual(new[] { 0, 3 }, TowerUpgradeScreen.SelectedBranchIds(first));
                Invoke(screen, "RefreshSelectedBranches", first);
                Assert.That(selected.activeSelf, Is.True);
                Assert.That(selected.transform.Find("Branch_1").gameObject.activeSelf, Is.True);
            }
            finally { Object.DestroyImmediate(root); Object.DestroyImmediate(sprite); Object.DestroyImmediate(texture); }
        }

        private static void Invoke(object target, string method, object arg) =>
            target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, new[] { arg });

        [Test]
        public void SavedPanelHasReadableBranchesAndNoTruncatedStatText()
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenPreviewScene("Assets/Scenes/SampleScene.unity");
            try
            {
                var quote = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<RectTransform>(true))
                    .Single(x => x.name == "Quoting");
                var selected = quote.GetComponentsInChildren<RectTransform>(true).Single(x => x.name == "PriceBox");
                Assert.That(selected.gameObject.activeSelf, Is.True);
                Assert.That(selected.Find("Empty"), Is.Null);
                for (var i = 0; i < 2; i++)
                {
                    var row = selected.Find("Branch_" + i);
                    var text = row.Find("Name").GetComponent<TMP_Text>();
                    Assert.That(text.fontSize, Is.InRange(42f, 46f));
                    Assert.That(row.Find("Icon").GetComponent<RectTransform>().rect.width, Is.GreaterThanOrEqualTo(52f));
                    text.text = i == 0 ? "두 발 사격" : "집중 사격";
                    AssertTextFits(text);
                }
                for (var i = 0; i < 4; i++)
                {
                    var value = quote.GetComponentsInChildren<RectTransform>(true).Single(x => x.name == "AxisValue_" + i);
                    var text = value.GetComponentInChildren<TMP_Text>(true);
                    text.text = new StatContribution(5f, 7.5f).Format();
                    AssertTextFits(text);
                }
                Assert.That(quote.GetComponentsInChildren<Transform>(true).Single(x => x.name == "PathChip").gameObject.activeSelf, Is.False);
                var note = quote.GetComponentsInChildren<Transform>(true).Single(x => x.name == "AxisNote");
                Assert.That(note.gameObject.activeSelf, Is.True);
                var noteText = note.GetComponentInChildren<TMP_Text>(true);
                noteText.text = "치명타 10% / 치명 피해 2 <color=#4DA3FF>+0.5</color>x";
                AssertTextFits(noteText);
                Assert.That(quote.GetComponentsInChildren<Transform>(true).Any(x => x.name == "BranchChip"), Is.False);
                Assert.That(quote.GetComponentsInChildren<Transform>(true).Any(x => x.name == "UPGRADE_PAY"), Is.False);
                Assert.That(quote.GetComponentsInChildren<UiCommandTag>(true).Any(x => x.Command == UiCommand.UpgradePay), Is.False);
                Assert.That(scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<UiCommandTag>(true))
                    .Any(x => x.Command == UiCommand.RollTower), Is.True);
                var priceBox = quote.GetComponentsInChildren<RectTransform>(true).Single(x => x.name == "PriceBox");
                Assert.That(priceBox.parent.name, Is.EqualTo("AxisSection"));
                Assert.That(priceBox.rect.width, Is.EqualTo(352f).Within(.1f));
                Assert.That(priceBox.rect.height, Is.EqualTo(456.86f).Within(.1f));
                Assert.That(priceBox.anchoredPosition.x, Is.EqualTo(324f).Within(.1f));
                Assert.That(priceBox.anchoredPosition.y, Is.EqualTo(15.37f).Within(.1f));
                Assert.That(priceBox.Find("PriceTitle"), Is.Null);
                Assert.That(priceBox.Find("PriceValue"), Is.Null);
                Assert.That(priceBox.Find("PriceAfter"), Is.Null);
                Assert.That(quote.GetComponentsInChildren<Transform>(true).Single(x => x.name == "SellButton")
                    .GetComponentInChildren<TMP_Text>(true).text, Does.StartWith("판매 "));
                Assert.That(quote.GetComponentsInChildren<RectTransform>(true).Single(x => x.name == "Axis_0").rect.width,
                    Is.EqualTo(612f).Within(.1f));
                var rowRects = Enumerable.Range(0, 4).Select(i => quote.GetComponentsInChildren<RectTransform>(true)
                    .Single(x => x.name == "Axis_" + i)).ToArray();
                for (var i = 1; i < 4; i++)
                    Assert.That(rowRects[i - 1].anchoredPosition.y - rowRects[i].anchoredPosition.y, Is.GreaterThan(82f));
                Assert.That(quote.GetComponentsInChildren<Transform>(true).Count(x => x.name.StartsWith("RailCell_")), Is.EqualTo(SlotLayout.Count));
                for (var i = 0; i < SlotLayout.Count; i++)
                {
                    var cell = quote.GetComponentsInChildren<Transform>(true).Single(x => x.name == "RailCell_" + i);
                    Assert.That(cell.Find("Level"), Is.Not.Null);
                    Assert.That(cell.Find("Price"), Is.Null);
                    Assert.That(cell.Find("PriceCoin"), Is.Null);
                    Assert.That(cell.Find("Tier"), Is.Null);
                }
            }
            finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
        }

        private static void AssertTextFits(TMP_Text text)
        {
            text.ForceMeshUpdate(true, true);
            Assert.That(text.preferredWidth, Is.LessThanOrEqualTo(text.rectTransform.rect.width));
            Assert.That(text.isTextTruncated, Is.False);
        }

        [TestCase(7, "판매 7")]
        [TestCase(0, "판매 0")]
        public void SaleLabelKeepsRefundAndUsesKorean(int refund, string expected) =>
            Assert.That(TowerUpgradeScreen.FormatSellQuote(refund), Is.EqualTo(expected));

        [TestCase(0, "Lv.1")]
        [TestCase(1, "Lv.2")]
        [TestCase(4, "Lv.5")]
        public void RailLevelUsesOneBasedTowerLevel(int tier, string expected)
        {
            var tower = new TowerInstance { Tier = tier };
            Assert.That(TowerUpgradeScreen.FormatRailLevel(tower), Is.EqualTo(expected));
            Assert.That(TowerUpgradeScreen.FormatRailLevel(null), Is.Empty);
        }

        [Test]
        public void IndependentCriticalDamageSurvivesWithoutDuplicatingCritAxis()
        {
            var feedback = new TowerStatFeedback {
                CritChance = new StatContribution(10, 10),
                CritMultiplier = new StatContribution(2, 2.5f)
            };
            Assert.That(TowerUpgradeScreen.FormatIndependentStats(feedback, TowerUniqueAxis.Crit),
                Is.EqualTo("치명 피해 2 <color=#4DA3FF>+0.5</color>x"));
            Assert.That(TowerUpgradeScreen.FormatIndependentStats(feedback, TowerUniqueAxis.Pierce),
                Is.EqualTo("치명타 10% / 치명 피해 2 <color=#4DA3FF>+0.5</color>x"));
        }
    }
}
