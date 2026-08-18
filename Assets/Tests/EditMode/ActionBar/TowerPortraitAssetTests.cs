using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class TowerPortraitAssetTests
    {
        [TestCase(TowerFaction.Alley, "Assets/Art/UIAssets/towerUpgrade/cat_alley_portrait_lv01.png")]
        [TestCase(TowerFaction.Sniper, "Assets/Art/UIAssets/towerUpgrade/cat_sniper_portrait_lv01.png")]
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

                var runtimeUi = root.AddComponent<ChaosDiceRuntimeUI>();
                SetField(runtimeUi, "skin", skin);

                var method = typeof(ChaosDiceRuntimeUI).GetMethod(
                    "GetTowerUpgradePortrait",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(method, Is.Not.Null);
                Assert.That(method.Invoke(runtimeUi, new object[] { faction }), Is.SameAs(sprite));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Missing field: {fieldName}");
            field.SetValue(target, value);
        }
    }
}
