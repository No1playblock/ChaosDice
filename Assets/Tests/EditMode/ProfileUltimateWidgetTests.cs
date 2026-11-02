using System.Reflection;
using ChaosDice.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class ProfileUltimateWidgetTests
    {
        private GameObject root;
        private ProfileUltimateWidget widget;
        private CommanderAbilitySystem ability;
        private Image icon;
        private Image[] cells;
        private GameObject ready;
        private TMP_Text progress;
        private Sprite charging, gold, chip, legacy;
        private Texture2D texture;
        private readonly CommanderProfile commander = new CommanderProfile
        {
            Archetype = CommanderArchetype.BetSize,
            UltimateAbilityId = "daebak_ultimate_all_in_jackpot"
        };

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Profile ultimate test");
            widget = root.AddComponent<ProfileUltimateWidget>();
            ability = root.AddComponent<CommanderAbilitySystem>();
            ability.Configure(commander);
            texture = new Texture2D(2, 2);
            charging = NewSprite(); gold = NewSprite(); chip = NewSprite(); legacy = NewSprite();
            icon = Child("Icon").AddComponent<Image>();
            cells = new Image[8];
            for (var i = 0; i < cells.Length; i++) cells[i] = Child("Cell" + i).AddComponent<Image>();
            ready = Child("Ready");
            var textRoot = Child("Progress");
            var label = new GameObject("Label", typeof(RectTransform)); label.transform.SetParent(textRoot.transform);
            progress = label.AddComponent<TextMeshProUGUI>();
            Set("icon", icon); Set("allInIcon", chip); Set("otherUltimateIcon", legacy);
            Set("cells", cells); Set("chargingCell", charging); Set("readyCell", gold);
            Set("ready", ready); Set("progress", progress);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
            foreach (var sprite in new[] { charging, gold, chip, legacy }) Object.DestroyImmediate(sprite);
            Object.DestroyImmediate(texture);
        }

        [TestCase(0), TestCase(4), TestCase(7), TestCase(8)]
        public void ChargeTransitions_UseUntintedStateArtAndReadyVisibility(int charge)
        {
            for (var i = 0; i < charge; i++) ability.AddGambleCharge();
            widget.Render(commander, ability.UltimateCharge, ability.UltimateChargeNeeded);
            Assert.That(icon.sprite, Is.SameAs(chip));
            for (var i = 0; i < cells.Length; i++)
            {
                Assert.That(cells[i].gameObject.activeSelf, Is.EqualTo(i < charge));
                Assert.That(cells[i].sprite, Is.SameAs(charge == 8 ? gold : charging));
                Assert.That(cells[i].color, Is.EqualTo(Color.white));
            }
            Assert.That(ready.activeSelf, Is.EqualTo(charge == 8));
            Assert.That(progress.transform.parent.gameObject.activeSelf, Is.EqualTo(charge != 8));
            if (charge != 8) Assert.That(progress.text, Is.EqualTo(charge + "/8"));
        }

        [Test]
        public void RealActivation_ResetsCellsAndHidesReady()
        {
            for (var i = 0; i < 8; i++) ability.AddGambleCharge();
            widget.Render(commander, ability.UltimateCharge, 8);
            Assert.That(ability.ActivateUltimate(null, null), Is.True);
            widget.Render(commander, ability.UltimateCharge, 8);
            Assert.That(ready.activeSelf, Is.False);
            Assert.That(progress.text, Is.EqualTo("0/8"));
            foreach (var cell in cells) Assert.That(cell.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void CommanderSwitch_RestoresExistingIconAndPreservesAuthoredTint()
        {
            widget.Render(commander, 8, 8);
            icon.color = Color.magenta;
            foreach (var id in new[] { "ottugi_ultimate_free_rerolls", "lucky_ultimate_rank_ladder", "nojang_ultimate_loss_guard", "jango_ultimate_lucky_six", "beongae_ultimate_overdrive" })
            {
                widget.Render(new CommanderProfile { UltimateAbilityId = id }, 4, 8);
                Assert.That(icon.sprite, Is.SameAs(legacy));
                Assert.That(icon.color, Is.EqualTo(Color.magenta));
            }
            widget.Render(commander, 0, 8);
            Assert.That(icon.sprite, Is.SameAs(chip));
        }

        private GameObject Child(string name)
        {
            var child = new GameObject(name, typeof(RectTransform)); child.transform.SetParent(root.transform); return child;
        }
        private Sprite NewSprite() => Sprite.Create(texture, new Rect(0, 0, 2, 2), Vector2.one * .5f);
        private void Set(string name, object value) => typeof(ProfileUltimateWidget).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(widget, value);
    }
}
