using System;
using NUnit.Framework;
using System.Linq;

namespace ChaosDice.Tests
{
    public sealed class TowerUpgradeUxDirectiveTests
    {
        [Test]
        public void T2_AlleyFactionAxisDoesNotAddProjectiles()
        {
            Assert.That(UpgradeTuning.AlleyProjectileCount(new UpgradeState { MGain = 99f }), Is.EqualTo(1));
        }

        [TestCase(0.10f, 1.9f)]
        [TestCase(1.11f, 19.9f)]
        public void T3_StackedCritExpectationMatchesTenXModel(float chance, float expected)
        {
            var random = new Random(20260803);
            var total = 0f;
            const int samples = 10000;
            for (var i = 0; i < samples; i++)
            {
                total += UpgradeTuning.CriticalDamageMultiplier(chance, 10f, (float)random.NextDouble());
            }
            Assert.That(total / samples, Is.EqualTo(expected).Within(0.5f));
        }

        [TestCase(1f, 1)]
        [TestCase(1.01f, 2)]
        [TestCase(2.4f, 3)]
        public void T4_SniperBeamUsesCeilingSegments(float multiplier, int expected)
        {
            Assert.That(UpgradeTuning.BeamSegmentCount(1f, new UpgradeState { MGain = multiplier - 1f }), Is.EqualTo(expected));
        }

        [Test]
        public void T5_WitchDurationAndConcurrencyHaveNoCap()
        {
            var baseState = new UpgradeState();
            var tripleState = new UpgradeState { MGain = 2f };
            Assert.That(UpgradeTuning.WitchDuration(3f, baseState), Is.EqualTo(3f));
            Assert.That(UpgradeTuning.WitchConcurrentFieldCount(3f, 2.5f, baseState), Is.EqualTo(2));
            Assert.That(UpgradeTuning.WitchDuration(3f, tripleState), Is.EqualTo(9f));
            Assert.That(UpgradeTuning.WitchConcurrentFieldCount(3f, 2.5f, tripleState), Is.EqualTo(4));
        }

        [Test]
        public void T6_AllFourAxesRemainUnboundedAboveTen()
        {
            var state = new UpgradeState { DGain = 49f, SGain = 49f, MGain = 49f, RGain = 49f };
            Assert.That(state.DMult, Is.EqualTo(50f));
            Assert.That(state.SMult, Is.EqualTo(50f));
            Assert.That(state.MMult, Is.EqualTo(50f));
            Assert.That(state.RMult, Is.EqualTo(50f));
        }

        [Test]
        public void T7_QuotingLayoutMatchesAuthoritativeCoordinates()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            var sheet = FindSceneObject("TowerUpgradeSheet").GetComponent<UnityEngine.RectTransform>();
            Assert.That(sheet.anchoredPosition, Is.EqualTo(new UnityEngine.Vector2(0f, -543f)));
            Assert.That(sheet.sizeDelta, Is.EqualTo(new UnityEngine.Vector2(1080f, 834f)));
            Assert.That(FindSceneObject("DragHandle").GetComponent<UnityEngine.RectTransform>().anchoredPosition.y, Is.EqualTo(377f));
            Assert.That(FindSceneObject("UPGRADE_CLOSE").GetComponent<UnityEngine.RectTransform>().anchoredPosition, Is.EqualTo(new UnityEngine.Vector2(464f, 331f)));
            var payY = FindSceneObject("UPGRADE_PAY").GetComponent<UnityEngine.RectTransform>().anchoredPosition.y;
            var captionY = FindSceneObject("RailCaption").GetComponent<UnityEngine.RectTransform>().anchoredPosition.y;
            var railY = FindSceneObject("RailCell_0").GetComponent<UnityEngine.RectTransform>().anchoredPosition.y;
            Assert.That(payY, Is.EqualTo(-247f));
            Assert.That(captionY, Is.EqualTo(-51f));
            Assert.That(railY, Is.EqualTo(-107f));
            Assert.That(railY, Is.GreaterThan(payY), "강화 가격 레일은 강화하기 CTA 위에 있어야 한다.");
        }

        [Test]
        public void T8_PresentingCardsUseFixedLabelsAndActualValues()
        {
            var formatter = typeof(ChaosDiceRuntimeUI).GetMethod(
                "FormatUpgradeOption",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            Assert.That(formatter, Is.Not.Null);
            var tower = new TowerInstance { Faction = TowerFaction.Alley, Upgrade = new UpgradeState() };
            var definition = new TowerDefinition { Faction = TowerFaction.Alley, Damage = 6f, FireInterval = 1f, Range = 3f, CritChance = 0.1f, CritMult = 10f, BeamPathMult = 1f };
            var pure = new UpgradeOption { Kind = UpgradeCardKind.Pure, GainAxis = AxisKind.D, LossAxis = AxisKind.None, GainAmount = 1.2f };
            var trade = new UpgradeOption { Kind = UpgradeCardKind.Tradeoff, GainAxis = AxisKind.D, LossAxis = AxisKind.S, GainAmount = 1.49f };
            var pureText = (string)formatter.Invoke(null, new object[] { pure, tower, definition });
            var tradeText = (string)formatter.Invoke(null, new object[] { trade, tower, definition });
            StringAssert.Contains("+120%", pureText);
            StringAssert.Contains("실제 값", pureText);
            StringAssert.Contains("+149% / -15%", tradeText);
        }

        [Test]
        public void T9_OverlayIsTransparentAndBlocksUnderlyingInput()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            var overlay = FindSceneObject("TowerUpgradeOverlay");
            Assert.That(overlay.GetComponent<UnityEngine.UI.Image>().color.a, Is.EqualTo(0f));
            var group = overlay.GetComponent<UnityEngine.CanvasGroup>();
            Assert.That(group, Is.Not.Null);
            Assert.That(group.blocksRaycasts, Is.True);
            Assert.That(group.interactable, Is.True);
        }

        [Test]
        public void T10_BakedSceneUsesVersionedNewHierarchyOnly()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            Assert.That(FindSceneObject("TowerUpgradeUx_2026_08_03_v2"), Is.Not.Null);
            Assert.That(FindSceneObjects("ChoiceCard_").Length, Is.EqualTo(3));
            Assert.That(FindSceneObjects("BranchCard_").Length, Is.EqualTo(2));
            Assert.That(FindSceneObjects("UpgradeCard_").Length, Is.EqualTo(0));
        }

        [Test]
        public void T11_QuotingRailUsesSlotNumberAndNextUpgradePrice()
        {
            var formatter = typeof(ChaosDiceRuntimeUI).GetMethod(
                "FormatRailPrice",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            Assert.That(formatter, Is.Not.Null);
            Assert.That(formatter.Invoke(null, new object[] { null }), Is.EqualTo("빈칸"));
            Assert.That(formatter.Invoke(null, new object[] { new TowerInstance { Tier = 0 } }), Is.EqualTo(UpgradeTuning.UpgradeCost(1).ToString("N0")));
            Assert.That(formatter.Invoke(null, new object[] { new TowerInstance { Tier = 3 } }), Is.EqualTo(UpgradeTuning.UpgradeCost(4).ToString("N0")));

            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            var caption = FindSceneObject("RailCaption").GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
            Assert.That(caption.text, Is.EqualTo("다음 강화 가격"));
            for (var i = 0; i < SlotLayout.Count; i++)
            {
                var cell = FindSceneObject("RailCell_" + i);
                Assert.That(cell.GetComponent<UnityEngine.UI.Button>(), Is.Null);
                Assert.That(cell.GetComponent<UnityEngine.UI.Image>().raycastTarget, Is.False);
                Assert.That(cell.transform.Find("SlotLabel"), Is.Not.Null);
                Assert.That(cell.transform.Find("PriceCoin"), Is.Not.Null);
                Assert.That(cell.transform.Find("PriceLabel"), Is.Not.Null);
                Assert.That(
                    cell.transform.Find("SlotLabel").GetComponentInChildren<TMPro.TextMeshProUGUI>(true).text,
                    Is.EqualTo((i + 1).ToString()));
            }
        }

        [Test]
        public void T12_AxisNamesContainNoInternalAxisLetters()
        {
            var formatter = typeof(ChaosDiceRuntimeUI).GetMethod(
                "AxisName",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            Assert.That(formatter, Is.Not.Null);
            foreach (TowerFaction faction in Enum.GetValues(typeof(TowerFaction)))
            {
                foreach (var axis in new[] { AxisKind.D, AxisKind.S, AxisKind.R, AxisKind.M })
                {
                    var text = (string)formatter.Invoke(null, new object[] { axis, faction });
                    Assert.That(text, Does.Not.Contain("D "));
                    Assert.That(text, Does.Not.Contain("S "));
                    Assert.That(text, Does.Not.Contain("X "));
                    Assert.That(text, Does.Not.Contain("R "));
                    Assert.That(text, Does.Not.Contain("⤢"));
                }
            }
        }

        [Test]
        public void T13_AxisValueFormatsHaveNoLegacyUnits()
        {
            var formatter = typeof(ChaosDiceRuntimeUI).GetMethod(
                "FormatAxisValue",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            Assert.That(formatter, Is.Not.Null);
            Assert.That(formatter.Invoke(null, new object[] { AxisKind.D, TowerFaction.Alley, 28.6f }), Is.EqualTo("29"));
            Assert.That(formatter.Invoke(null, new object[] { AxisKind.S, TowerFaction.Alley, 0.4f }), Is.EqualTo("0.40"));
            Assert.That(formatter.Invoke(null, new object[] { AxisKind.R, TowerFaction.Alley, 3f }), Is.EqualTo("3.0"));
            Assert.That(formatter.Invoke(null, new object[] { AxisKind.M, TowerFaction.Alley, 0.1f }), Is.EqualTo("10.0%"));
            Assert.That(formatter.Invoke(null, new object[] { AxisKind.M, TowerFaction.Sniper, 1f }), Is.EqualTo("1.0회"));
            Assert.That(formatter.Invoke(null, new object[] { AxisKind.M, TowerFaction.Witch, 3f }), Is.EqualTo("3.0초"));
            foreach (var text in new[] { "29", "0.40", "3.0", "10.0%", "1.0회", "3.0초" })
            {
                Assert.That(text, Does.Not.Contain("/초"));
                Assert.That(text, Does.Not.Contain("m"));
                Assert.That(text, Does.Not.Contain("×"));
            }
        }

        [Test]
        public void T14_QuotingHeaderAndAxisRowsDoNotOverlap()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            var status = FindSceneObject("TowerStatus").GetComponent<UnityEngine.RectTransform>();
            var firstAxis = FindSceneObject("AxisLabel_0").GetComponent<UnityEngine.RectTransform>();
            var statusBottom = status.anchoredPosition.y - status.rect.height * 0.5f;
            var axisTop = firstAxis.anchoredPosition.y + firstAxis.rect.height * 0.5f;
            Assert.That(statusBottom, Is.GreaterThanOrEqualTo(axisTop));
        }


        private static UnityEngine.GameObject FindSceneObject(string name)
        {
            return UnityEngine.Resources.FindObjectsOfTypeAll<UnityEngine.GameObject>()
                .FirstOrDefault(value => value.scene.IsValid() && value.name == name);
        }

        private static UnityEngine.GameObject[] FindSceneObjects(string prefix)
        {
            return UnityEngine.Resources.FindObjectsOfTypeAll<UnityEngine.GameObject>()
                .Where(value => value.scene.IsValid() && value.name.StartsWith(prefix, StringComparison.Ordinal))
                .ToArray();
        }

    }
}