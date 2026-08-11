using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class TowerUpgradeValueArrowIconTests
    {
        private const string GainPath = "Assets/Art/UIAssets/towerUpgrade/icon_value_arrow_body_26x26.png";
        private const string LossPath = "Assets/Art/UIAssets/towerUpgrade/icon_value_arrow_secondary_26x26.png";

        [Test]
        public void PresentingValueArrows_UseImportedGainAndLossImages()
        {
            var gain = AssetDatabase.LoadAssetAtPath<Sprite>(GainPath);
            var loss = AssetDatabase.LoadAssetAtPath<Sprite>(LossPath);

            Assert.That(gain, Is.Not.Null, GainPath);
            Assert.That(loss, Is.Not.Null, LossPath);
            Assert.That(gain.texture.width, Is.EqualTo(26));
            Assert.That(gain.texture.height, Is.EqualTo(26));
            Assert.That(loss.texture.width, Is.EqualTo(26));
            Assert.That(loss.texture.height, Is.EqualTo(26));

            var runtimePath = Path.Combine(
                Application.dataPath,
                "Scripts/ChaosDice/UI/ChaosDiceRuntimeUITowerUpgradeAssets.cs");
            var skinPath = Path.Combine(
                Application.dataPath,
                "Scripts/ChaosDice/UI/ChaosDiceUiSkin.cs");
            var runtimeSource = File.ReadAllText(runtimePath);
            var skinSource = File.ReadAllText(skinPath);

            StringAssert.Contains("Image[] towerUpgradeChoiceGainValueArrows", runtimeSource);
            StringAssert.Contains("Image[] towerUpgradeChoiceLossValueArrows", runtimeSource);
            StringAssert.DoesNotContain("towerUpgradeChoiceGainValueArrowTexts", runtimeSource);
            StringAssert.DoesNotContain("towerUpgradeChoiceLossValueArrowTexts", runtimeSource);
            StringAssert.Contains("TowerUpgradeGainValueArrow", skinSource);
            StringAssert.Contains("TowerUpgradeLossValueArrow", skinSource);
        }


        [Test]
        public void PresentingSlashes_UseImagesAndFollowMixedGainLossState()
        {
            const string slashPath = "Assets/Art/UIAssets/towerUpgrade/icon_slash_black_thin_126x220.png";
            var slash = AssetDatabase.LoadAssetAtPath<Sprite>(slashPath);
            Assert.That(slash, Is.Not.Null, slashPath);

            var runtimePath = Path.Combine(
                Application.dataPath,
                "Scripts/ChaosDice/UI/ChaosDiceRuntimeUITowerUpgradeAssets.cs");
            var runtimeSource = File.ReadAllText(runtimePath);

            StringAssert.Contains("Image[] towerUpgradeChoiceSlashes", runtimeSource);
            StringAssert.Contains("towerUpgradeChoiceSlashes[i].gameObject.SetActive(hasLoss)", runtimeSource);
            StringAssert.Contains("towerUpgradeChoiceSlashes[index].gameObject.SetActive(false)", runtimeSource);
            StringAssert.DoesNotContain("towerUpgradeChoiceSlashTexts", runtimeSource);
        }
        [Test]
        public void PresentingRankBadge_ActivatesAuthoredBadgeAndNestedTextRoot()
        {
            var runtimePath = Path.Combine(
                Application.dataPath,
                "Scripts/ChaosDice/UI/ChaosDiceRuntimeUITowerUpgradeAssets.cs");
            var runtimeSource = File.ReadAllText(runtimePath);

            StringAssert.Contains("var badgeRoot = FindChild(card != null ? card.transform : null, \"RankBadgeArt\")", runtimeSource);
            StringAssert.Contains("var textRoot = FindChild(badgeRoot != null ? badgeRoot.transform : null, \"Text\")", runtimeSource);
            StringAssert.Contains("if (badgeRoot != null) badgeRoot.SetActive(visible)", runtimeSource);
            StringAssert.Contains("if (textRoot != null) textRoot.SetActive(visible)", runtimeSource);
            StringAssert.Contains("if (visible) rankText.text = $\"누적 {picks}회\"", runtimeSource);
        }

        [Test]
        public void TowerUpgradeAxisArt_UsesNewFactionSpecificSprites()
        {
            var paths = new[]
            {
                "Assets/Art/UIAssets/towerUpgrade/icon_attack.png",
                "Assets/Art/UIAssets/towerUpgrade/icon_attack_speed.png",
                "Assets/Art/UIAssets/towerUpgrade/illustration_range_large.png",
                "Assets/Art/UIAssets/towerUpgrade/illustration_critical_large.png",
                "Assets/Art/UIAssets/towerUpgrade/illustration_duration_large.png",
                "Assets/Art/UIAssets/towerUpgrade/illustration_penetration_large.png"
            };

            foreach (var path in paths)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                Assert.That(sprite, Is.Not.Null, path);
                Assert.That(sprite.texture.width, Is.GreaterThan(0), path);
                Assert.That(sprite.texture.height, Is.GreaterThan(0), path);
            }

            for (var index = 0; index < 2; index++)
            {
                var path = paths[index];
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);

                Assert.That(importer, Is.Not.Null, path);
                Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Single), path);
                Assert.That(sprite.rect.width, Is.EqualTo(sprite.texture.width), path);
                Assert.That(sprite.rect.height, Is.EqualTo(sprite.texture.height), path);
            }

            var runtimeSource = File.ReadAllText(Path.Combine(
                Application.dataPath,
                "Scripts/ChaosDice/UI/ChaosDiceRuntimeUITowerUpgradeAssets.cs"));
            var quoteSource = File.ReadAllText(Path.Combine(
                Application.dataPath,
                "Scripts/ChaosDice/UI/ChaosDiceRuntimeUI.TowerUpgradeOverlay.cs"));

            StringAssert.Contains("TowerUpgradeCriticalIllustration", runtimeSource);
            StringAssert.Contains("TowerUpgradePenetrationIllustration", runtimeSource);
            StringAssert.Contains("TowerUpgradeDurationIllustration", runtimeSource);
            StringAssert.Contains("TowerUpgradeAxisIcon(axis, tower.Faction)", quoteSource);
        }




[Test]
        public void TowerUpgradeStateText_DoesNotUseDecorativeUnicodeCharacters()
        {
            var sellSource = File.ReadAllText(Path.Combine(
                Application.dataPath,
                "Scripts/ChaosDice/UI/ChaosDiceRuntimeUITowerSell.cs"));
            var assetsSource = File.ReadAllText(Path.Combine(
                Application.dataPath,
                "Scripts/ChaosDice/UI/ChaosDiceRuntimeUITowerUpgradeAssets.cs"));
            var overlaySource = File.ReadAllText(Path.Combine(
                Application.dataPath,
                "Scripts/ChaosDice/UI/ChaosDiceRuntimeUI.TowerUpgradeOverlay.cs"));

            StringAssert.DoesNotContain("🐾", sellSource);
            StringAssert.DoesNotContain("A · 확실성", assetsSource);
            StringAssert.DoesNotContain("B · 폭발력", assetsSource);
            StringAssert.DoesNotContain("출력 목표가 <b>×", assetsSource);
            StringAssert.Contains("label.text = tierText", assetsSource);
            StringAssert.DoesNotContain("연발 ·", overlaySource);
            StringAssert.DoesNotContain("집착 ·", overlaySource);
            StringAssert.DoesNotContain("이미 지불됐어요 ·", overlaySource);
            StringAssert.DoesNotContain(" → ", overlaySource);
        }
}
}
