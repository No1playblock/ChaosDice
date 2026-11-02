using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class TowerPortraitAssetTests
    {
        [TestCase(TowerFaction.Alley, "Assets/Art/UIAssets/towerUpgrade/cat_alley_portrait_lv01.png")]
        [TestCase(TowerFaction.Sniper, "Assets/Art/Towers/FactionPrefabs/sniper/magician-portrait.png")]
        [TestCase(TowerFaction.Witch, "Assets/Art/UIAssets/towerUpgrade/cat_witch_portrait_lv01.png")]
        public void FactionPortrait_IsImportedAndMapped(TowerFaction faction, string assetPath)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            Assert.That(sprite, Is.Not.Null, assetPath);

            var root = new GameObject("TowerPortraitAssetTest");
            root.SetActive(false);
            try
            {
                var skin = root.AddComponent<ChaosDiceUiSkin>();
                skin.TowerUpgradePortraitAlley = faction == TowerFaction.Alley ? sprite : null;
                skin.TowerUpgradePortraitSniper = faction == TowerFaction.Sniper ? sprite : null;
                skin.TowerUpgradePortraitWitch = faction == TowerFaction.Witch ? sprite : null;

                var screen = new TowerUpgradeScreen(skin, null, () => null, () => null, null);

                var method = typeof(TowerUpgradeScreen).GetMethod(
                    "GetTowerUpgradePortrait",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(method, Is.Not.Null);
                Assert.That(method.Invoke(screen, new object[] { faction }), Is.SameAs(sprite));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
