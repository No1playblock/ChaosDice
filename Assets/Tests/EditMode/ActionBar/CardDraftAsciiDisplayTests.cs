using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using ChaosDice.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class CardDraftAsciiDisplayTests
    {
        private const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;
        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;

        [Test]
        public void CardDraftDisplayText_IsLocalizedToKorean()
        {
            var screen = new TowerUpgradeScreen(null, null, () => null, () => null, null);
            var draftMethod = typeof(TowerUpgradeScreen).GetMethod("DraftOptionText", PrivateInstance);
            Assert.That(draftMethod, Is.Not.Null);

            foreach (TowerFaction faction in Enum.GetValues(typeof(TowerFaction)))
            {
                var text = (string)draftMethod.Invoke(screen, new object[]
                {
                    new UpgradeOption
                    {
                        Kind = UpgradeCardKind.Summon,
                        SummonFaction = faction,
                        TargetSlot = 1
                    }
                });
                AssertLocalizedCopy(text, faction + " summon card");
                StringAssert.Contains("\uC18C\uD658", text, faction + " summon card");
            }

            foreach (var fieldName in new[] { "BranchNames", "BranchEffects", "BranchVisuals" })
            {
                var field = typeof(TowerUpgradeScreen).GetField(fieldName, PrivateStatic);
                Assert.That(field, Is.Not.Null, fieldName);
                foreach (var value in (string[])field.GetValue(null))
                    AssertLocalizedCopy(value, fieldName);
            }

            var axisName = typeof(TowerUpgradeScreen).GetMethod("AxisName", PrivateStatic);
            var axisNote = typeof(TowerUpgradeScreen).GetMethod("AxisNote", PrivateStatic);
            var factionName = typeof(TowerUpgradeScreen).GetMethod("FactionName", PrivateStatic);
            var format = typeof(TowerUpgradeScreen).GetMethod("FormatUpgradeOption", PrivateStatic);
            Assert.That(axisName, Is.Not.Null);
            Assert.That(axisNote, Is.Not.Null);
            Assert.That(factionName, Is.Not.Null);
            Assert.That(format, Is.Not.Null);

            foreach (var definition in Definitions())
            {
                AssertLocalizedCopy((string)axisName.Invoke(null, new object[] { AxisKind.D, definition }), "damage label");
                AssertLocalizedCopy((string)axisName.Invoke(null, new object[] { AxisKind.M, definition }), "special label");
                AssertLocalizedCopy((string)axisNote.Invoke(null, new object[] { definition }), "special note");
                AssertLocalizedCopy((string)factionName.Invoke(null, new object[] { definition.Faction, definition }), "tower name");
            }

            var tower = new TowerInstance { Faction = TowerFaction.Alley, Upgrade = new UpgradeState() };
            var option = new UpgradeOption
            {
                GainAxis = AxisKind.D,
                LossAxis = AxisKind.S,
                GainAmount = UpgradeTuning.TradeoffGain
            };
            AssertLocalizedCopy((string)format.Invoke(null, new object[] { option, tower, Definitions()[0] }), "upgrade card values");
        }

        private static void AssertLocalizedCopy(string value, string label)
        {
            Assert.That(value, Is.Not.Null, label);
            var plainText = Regex.Replace(value, "<[^>]+>", string.Empty);
            Assert.That(Regex.IsMatch(plainText, @"[A-Za-z]{2,}"), Is.False, label + " still contains English copy");
        }
        private static TowerDefinition[] Definitions()
        {
            return new[]
            {
                new TowerDefinition
                {
                    Faction = TowerFaction.Alley,
                    DisplayName = "골목 길냥이",
                    Damage = 10f,
                    FireInterval = 1f,
                    Range = 3f,
                    AttackType = TowerAttackType.Single,
                    CritChance = 0.1f,
                    UniqueAxis = TowerUniqueAxis.Crit,
                    UniqueAxisName = "치명타",
                    UniqueAxisNote = "크리",
                    UniqueAxisUnit = "%"
                },
                new TowerDefinition
                {
                    Faction = TowerFaction.Sniper,
                    DisplayName = "카드 마술사 고양이",
                    Damage = 12f,
                    FireInterval = 1.5f,
                    Range = 4f,
                    AttackType = TowerAttackType.PierceLine,
                    BasePierceCount = 2,
                    UniqueAxis = TowerUniqueAxis.Pierce,
                    UniqueAxisName = "관통 수",
                    UniqueAxisNote = "관통",
                    UniqueAxisUnit = "명"
                },
                new TowerDefinition
                {
                    Faction = TowerFaction.Witch,
                    DisplayName = "흑묘 주술단",
                    Damage = 4f,
                    FireInterval = 2f,
                    Range = 3f,
                    AttackType = TowerAttackType.AreaDoT,
                    DotTickDamage = 4f,
                    DotDuration = 3f,
                    RedeployInterval = 2f,
                    UniqueAxis = TowerUniqueAxis.Duration,
                    UniqueAxisName = "지속시간",
                    UniqueAxisNote = "장판",
                    UniqueAxisUnit = "초"
                }
            };
        }
    }
}

namespace ChaosDice.Tests
{
    public sealed class CardDraftVisualFeedbackTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private const string Art = "Assets/Art/UIAssets/towerUpgrade/";
        private Scene fixtureScene;
        private Transform presenting;
        private TowerUpgradeScreen screen;
        private TowerUpgradeSystem upgrades;
        private BoardSystem board;
        private Sprite summonBackground;
        private ChaosDiceUiSkin skin;

        [SetUp]
        public void SetUp()
        {
            fixtureScene = EditorSceneManager.NewPreviewScene();
            var owner = new GameObject("CardDraftVisualFixture");
            SceneManager.MoveGameObjectToScene(owner, fixtureScene);
            owner.SetActive(false);
            var economy = owner.AddComponent<EconomySystem>();
            board = owner.AddComponent<BoardSystem>();
            board.Configure(new[]
            {
                new TowerDefinition
                {
                    Faction = TowerFaction.Alley, DisplayName = "골목 길냥이", Damage = 10f,
                    FireInterval = 1f, Range = 3f, CritChance = 0.2f,
                    AttackType = TowerAttackType.Single, UniqueAxis = TowerUniqueAxis.Crit
                }
            }, null, null, economy);
            board.ResetRun();
            Assert.That(board.DebugPlaceTower(TowerFaction.Alley), Is.True);
            Assert.That(board.DebugPlaceTower(TowerFaction.Alley), Is.True);
            upgrades = owner.AddComponent<TowerUpgradeSystem>();
            upgrades.Configure(board, economy, null);
            var manager = owner.AddComponent<GameLoopManager>();
            typeof(GameLoopManager).GetField("board", PrivateInstance).SetValue(manager, board);
            skin = owner.AddComponent<ChaosDiceUiSkin>();
            summonBackground = LoadSprite("9-sliced/card_presenting_9slice_316x748.png");
            skin.TowerUpgradeChoiceUpgradeBackground = LoadSprite("9-sliced/card_presenting_upgrade_9slice_316x748.png");
            skin.TowerUpgradePortraitAlley = LoadSprite("cat_alley_portrait_lv01.png");
            skin.TowerUpgradeAttackIllustration = LoadSprite("icon_attack.png");
            skin.TowerUpgradeCriticalIllustration = LoadSprite("illustration_critical_large.png");
            skin.TowerUpgradeLossValueArrow = LoadSprite("icon_value_arrow_secondary_26x26.png");
            presenting = Node("Presenting", owner.transform);
            for (var i = 0; i < 3; i++)
            {
                var card = Node("ChoiceCard_" + i, presenting);
                var background = card.gameObject.AddComponent<Image>();
                background.sprite = summonBackground;
                background.color = Color.white;
                Label("Title", Node("CardHeader", card)).color = ChaosDiceUiPalette.Ink;
                Label("Description", card);
                foreach (var name in new[] { "GainIllustration_Pure", "GainValueIcon", "LossValueIcon" })
                    Node(name, card).gameObject.AddComponent<Image>();
                foreach (var name in new[] { "GainValueBefore", "GainValueAfter", "LossValueBefore", "LossValueAfter" })
                    Label(name, card);
                foreach (var name in new[] { "GainValueArrow", "LossValueArrow" })
                    Node(name, card).gameObject.AddComponent<Image>().sprite = LoadSprite("icon_value_arrow_body_26x26.png");
            }
            screen = new TowerUpgradeScreen(skin, manager, () => owner, () => owner.transform, null);
            typeof(TowerUpgradeScreen).GetField("towerUpgradeChoiceRoot", PrivateInstance).SetValue(screen, presenting.gameObject);
            Invoke("CacheTowerUpgradeBranchPresentingAssetReferences");
        }

        [TearDown]
        public void TearDown()
        {
            if (fixtureScene.IsValid() && fixtureScene.isLoaded) EditorSceneManager.ClosePreviewScene(fixtureScene);
        }

        [Test]
        public void RedrawAfterRecacheRestoresSummonPortraitAndClearsMixedRows()
        {
            var hierarchy = presenting.GetComponentsInChildren<Transform>(true).Select(t => t.name).ToArray();
            var initialDamageGain = board.GetTowerAtSlot(0).Upgrade.DGain;
            var initialCriticalCut = board.GetTowerAtSlot(0).Upgrade.MCut;
            var mixed = Upgrade(0, true);
            var pure = Upgrade(1, false);
            var summon = new UpgradeOption { Kind = UpgradeCardKind.Summon, SummonFaction = TowerFaction.Alley, TargetSlot = 2, LossAxis = AxisKind.None };
            Refresh(mixed, pure, summon);
            AssertCard(0, skin.TowerUpgradeChoiceUpgradeBackground, true, true, "강화 - 슬롯 1");
            AssertCard(1, skin.TowerUpgradeChoiceUpgradeBackground, true, false, "강화 - 슬롯 2");
            AssertCard(2, summonBackground, true, false, "소환 - 슬롯 3");

            Invoke("CacheTowerUpgradeBranchPresentingAssetReferences");
            Refresh(summon, mixed, pure);
            AssertCard(0, summonBackground, true, false, "소환 - 슬롯 3");
            Assert.That(Part<TMP_Text>(0, "GainValueAfter").gameObject.activeSelf, Is.False);
            AssertCard(1, skin.TowerUpgradeChoiceUpgradeBackground, true, true, "강화 - 슬롯 1");
            AssertCard(2, skin.TowerUpgradeChoiceUpgradeBackground, true, false, "강화 - 슬롯 2");

            Refresh(pure, summon, mixed);
            AssertCard(0, skin.TowerUpgradeChoiceUpgradeBackground, true, false, "강화 - 슬롯 2");
            Assert.That(Part<TMP_Text>(0, "GainValueAfter").gameObject.activeSelf, Is.True);
            AssertCard(1, summonBackground, true, false, "소환 - 슬롯 3");
            AssertCard(2, skin.TowerUpgradeChoiceUpgradeBackground, true, true, "강화 - 슬롯 1");
            CollectionAssert.AreEqual(hierarchy, presenting.GetComponentsInChildren<Transform>(true).Select(t => t.name).ToArray());
            Assert.That(board.GetTowerAtSlot(0).Upgrade.DGain, Is.EqualTo(initialDamageGain));
            Assert.That(board.GetTowerAtSlot(0).Upgrade.MCut, Is.EqualTo(initialCriticalCut));

            pure.TargetTowerId += 1000;
            Refresh(null, pure, summon);
            Assert.That(Part<TMP_Text>(0, "CardHeader/Title").gameObject.activeSelf, Is.False);
            Assert.That(Part<Image>(0, "GainIllustration_Pure").gameObject.activeSelf, Is.False);
            StringAssert.Contains("선택할 수 없습니다", Part<TMP_Text>(1, "Description").text);
            Assert.That(Part<TMP_Text>(1, "GainValueAfter").gameObject.activeSelf, Is.False);
        }

        [Test]
        public void TradeoffKeepsStatIconsAndValuesWithReadableGainLossAndArrowColors()
        {
            Refresh(Upgrade(0, true), Upgrade(1, false), null);
            var description = Part<TMP_Text>(0, "Description").text;
            StringAssert.Contains("<color=#246B3A>공격력 강화</color>", description);
            StringAssert.Contains("<color=#A83226>치명타 확률 감소</color>", description);
            Assert.That(description, Is.EqualTo("<color=#246B3A>공격력 강화</color>\n<color=#A83226>치명타 확률 감소</color>"));
            Assert.That(Part<TMP_Text>(0, "GainValueBefore").text, Is.EqualTo("10"));
            Assert.That(Part<TMP_Text>(0, "GainValueAfter").text, Is.EqualTo("19"));
            Assert.That(float.Parse(Part<TMP_Text>(0, "LossValueBefore").text), Is.EqualTo(20f));
            Assert.That(float.Parse(Part<TMP_Text>(0, "LossValueAfter").text), Is.EqualTo(17f));
            Assert.That(Part<TMP_Text>(0, "GainValueAfter").color, Is.EqualTo(ChaosDiceUiPalette.UpgradeGainText));
            Assert.That(Part<TMP_Text>(0, "LossValueAfter").color, Is.EqualTo(ChaosDiceUiPalette.UpgradeLossText));
            foreach (var name in new[] { "GainValueBefore", "LossValueBefore" })
                Assert.That(Part<TMP_Text>(0, name).color, Is.EqualTo(ChaosDiceUiPalette.TextSecondary));
            foreach (var name in new[] { "GainValueIcon", "LossValueIcon" })
            {
                Assert.That(Part<Image>(0, name).gameObject.activeSelf, Is.True);
                Assert.That(Part<Image>(0, name).sprite, Is.Not.Null);
            }
            var png = new Texture2D(2, 2);
            try
            {
                png.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(skin.TowerUpgradeLossValueArrow)));
                var pixel = (Color)png.GetPixels32().First(p => p.a == 255);
                foreach (var name in new[] { "GainValueArrow", "LossValueArrow" })
                {
                    var arrow = Part<Image>(0, name);
                    Assert.That(arrow.gameObject.activeSelf, Is.True);
                    Assert.That(arrow.sprite, Is.SameAs(skin.TowerUpgradeLossValueArrow));
                    Assert.That(pixel * arrow.color, Is.EqualTo(ChaosDiceUiPalette.TextSecondary));
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(png); }
            Assert.That(Part<TMP_Text>(1, "GainValueAfter").color, Is.EqualTo(ChaosDiceUiPalette.UpgradeGainText));
            Assert.That(Part<TMP_Text>(1, "LossValueAfter").gameObject.activeSelf, Is.False);
        }

        private UpgradeOption Upgrade(int slot, bool mixed) => new UpgradeOption
        {
            Kind = mixed ? UpgradeCardKind.Tradeoff : UpgradeCardKind.Pure,
            TargetSlot = slot, TargetTowerId = board.GetTowerAtSlot(slot).Id,
            GainAxis = AxisKind.D, LossAxis = mixed ? AxisKind.M : AxisKind.None,
            GainAmount = mixed ? UpgradeTuning.TradeoffGain : UpgradeTuning.TierScale
        };

        private void Refresh(params UpgradeOption[] options)
        {
            for (var i = 0; i < 3; i++) upgrades.Options[i] = options[i];
            Invoke("RefreshTowerUpgradeAssetDraftChoices", upgrades);
        }

        private void AssertCard(int index, Sprite background, bool portrait, bool loss, string title)
        {
            var card = presenting.Find("ChoiceCard_" + index);
            Assert.That(card.GetComponent<Image>().sprite, Is.SameAs(background));
            Assert.That(card.GetComponent<Image>().color, Is.EqualTo(Color.white));
            Assert.That(Part<TMP_Text>(index, "CardHeader/Title").text, Is.EqualTo(title));
            Assert.That(Part<Image>(index, "GainIllustration_Pure").gameObject.activeSelf, Is.EqualTo(portrait));
            if (portrait) Assert.That(Part<Image>(index, "GainIllustration_Pure").sprite, Is.SameAs(skin.TowerUpgradePortraitAlley));
            Assert.That(Part<TMP_Text>(index, "LossValueAfter").gameObject.activeSelf, Is.EqualTo(loss));
        }

        private T Part<T>(int index, string path) where T : Component => presenting.Find("ChoiceCard_" + index + "/" + path).GetComponent<T>();
        private void Invoke(string method, params object[] args) => typeof(TowerUpgradeScreen).GetMethod(method, PrivateInstance).Invoke(screen, args);
        private static Transform Node(string name, Transform parent)
        {
            var node = new GameObject(name, typeof(RectTransform)).transform;
            node.SetParent(parent, false);
            return node;
        }
        private static TextMeshProUGUI Label(string name, Transform parent) => Node(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        private static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art + path);
            Assert.That(sprite, Is.Not.Null, path);
            return sprite;
        }
    }
}
