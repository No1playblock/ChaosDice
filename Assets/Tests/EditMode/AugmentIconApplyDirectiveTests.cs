using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class AugmentIconApplyDirectiveTests
    {
        private const string IconFolder = "Assets/Resources/UI/AugmentIcons";
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        [Test]
        public void AugmentFamilyIcons_AreNormalizedSingleSprites()
        {
            var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { IconFolder });
            Assert.That(guids, Has.Length.EqualTo(13));

            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;

                Assert.That(texture, Is.Not.Null, path);
                Assert.That(texture.width, Is.EqualTo(512), path);
                Assert.That(texture.height, Is.EqualTo(512), path);
                Assert.That(sprite, Is.Not.Null, path);
                Assert.That(importer, Is.Not.Null, path);
                Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Sprite), path);
                Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Single), path);
                Assert.That(importer.alphaIsTransparency, Is.True, path);
                Assert.That(importer.mipmapEnabled, Is.False, path);
                Assert.That(importer.wrapMode, Is.EqualTo(TextureWrapMode.Clamp), path);
                Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Bilinear), path);
                Assert.That(importer.maxTextureSize, Is.EqualTo(512), path);
            }
        }

        [Test]
        public void DraftCard_UsesFamilyIcon_AndKeepsTierBadge()
        {
            var host = new GameObject("AugmentIconDraftTest");
            var card = new GameObject("RuleCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            try
            {
                var ui = host.AddComponent<ChaosDiceRuntimeUI>();
                var skin = host.AddComponent<ChaosDiceUiSkin>();
                var tierSprite = Resources.Load<Sprite>("UI/AugmentIcons/aug_fam_aim");
                var familySprite = Resources.Load<Sprite>("UI/AugmentIcons/aug_fam_coin");
                skin.RuleTierIconGold = tierSprite;
                typeof(ChaosDiceRuntimeUI).GetField("skin", PrivateInstance)?.SetValue(ui, skin);

                var tierBadge = CreateImageChild(card.transform, "TierBadge");
                var tierIcon = CreateImageChild(card.transform, "TierIcon");
                var rule = new RuleDefinition { IconId = "coin", Tier = RuleTier.Gold };
                var refresh = typeof(ChaosDiceRuntimeUI).GetMethod("RefreshRuleCardSprites", PrivateInstance);

                Assert.That(refresh, Is.Not.Null);
                refresh.Invoke(ui, new object[] { 0, card, "Gold", rule });

                Assert.That(tierBadge.sprite, Is.SameAs(tierSprite));
                Assert.That(tierIcon.sprite, Is.SameAs(familySprite));
                Assert.That(tierIcon.preserveAspect, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(card);
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void ActivationToast_UsesFamilySprite_AndHidesEnglishSlug()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Resources/AugmentVFX/RuleActivationToastVfx.prefab");
            var familySprite = Resources.Load<Sprite>("UI/AugmentIcons/aug_fam_risk");
            var instance = Object.Instantiate(prefab);
            try
            {
                var view = instance.GetComponent<RuleFeedbackVfxView>();
                view.Configure(Color.white, familySprite, "위험 발동");

                var icon = instance.GetComponentsInChildren<Image>(true)
                    .Single(image => image.gameObject.name == "IconCoreCircle");
                var labels = instance.GetComponentsInChildren<TextMeshProUGUI>(true);
                var iconLabel = labels.Single(label => label.gameObject.name == "IconLabel");
                var messageLabel = labels.Single(label => label.gameObject.name == "MessageLabel");

                Assert.That(icon.sprite, Is.SameAs(familySprite));
                Assert.That(icon.preserveAspect, Is.True);
                Assert.That(iconLabel.text, Is.Empty);
                Assert.That(messageLabel.text, Is.EqualTo("위험 발동"));
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void BuildersAndOwnedSlots_NoLongerUseTierIconAsFamilyPlaceholder()
        {
            var sizedScreens = AssetDatabase.LoadAssetAtPath<MonoScript>(
                "Assets/Scripts/ChaosDice/UI/ChaosDiceRuntimeUI.SizedScreens.cs").text;
            var profileOverlay = AssetDatabase.LoadAssetAtPath<MonoScript>(
                "Assets/Scripts/ChaosDice/UI/ChaosDiceRuntimeUI.InGameProfileOverlay.cs").text;

            Assert.That(sizedScreens, Does.Contain(
                "AddPixelImage(card.transform, \"TierIcon\", null"));
            Assert.That(sizedScreens, Does.Not.Contain(
                "AddPixelImage(card.transform, \"TierIcon\", RuleTierIconSprite"));
            Assert.That(profileOverlay, Does.Contain(
                "SetChildImageSprite(slot.transform, \"Icon\", AugmentFamilySprite(rule.IconId));"));
        }

        private static Image CreateImageChild(Transform parent, string name)
        {
            var child = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            child.transform.SetParent(parent, false);
            return child.GetComponent<Image>();
        }
    }
}
