using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class TowerUpgradePresentationTests
    {
        private GameObject owner;
        private GameObject view;
        private ObjectPoolManager pool;
        private TowerInstance tower;
        private TowerUpgradePresentation display;
        private FactionTowerPrefabView prefab;
        private bool reduced;

        [SetUp]
        public void SetUp()
        {
            reduced = SaveManager.LoadReducedMotion();
            SetReduced(false);
            owner = new GameObject("UpgradePresentationTestOwner");
            pool = owner.AddComponent<ObjectPoolManager>();
            BindFaction(TowerFaction.Alley);
        }

        private static void SetReduced(bool value)
        {
            typeof(SaveManager).GetField("cachedReducedMotion", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, value);
            typeof(SaveManager).GetField("hasCachedReducedMotion", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, true);
        }

        private void BindFaction(TowerFaction faction)
        {
            if (view != null) Object.DestroyImmediate(view);
            view = Object.Instantiate(Resources.Load<GameObject>("Towers/FactionPrefabs/" + faction + "Tower"));
            prefab = view.GetComponent<FactionTowerPrefabView>();
            prefab.BindRuntime();
            tower = new TowerInstance { Id = 10, Slot = 1, View = view, Faction = faction };
            pool.BindTowerPresentation(tower);
            display = view.GetComponent<TowerUpgradePresentation>();
        }

        private void Upgrade()
        {
            tower.Tier++;
            pool.BindTowerPresentation(tower);
            display.Request(tower);
            display.Tick(0f);
        }

        [TearDown]
        public void TearDown()
        {
            SetReduced(reduced);
            Object.DestroyImmediate(view);
            Object.DestroyImmediate(owner);
        }

        [Test]
        public void SameSuccessIsConsumedOnceEvenAfterFocusCancellationAndDifferentSuccessRestarts()
        {
            Upgrade();
            Assert.That(display.StartCount, Is.EqualTo(1));
            display.Request(tower);
            display.Tick(0f);
            Assert.That(display.StartCount, Is.EqualTo(1));
            display.Cancel();
            display.Request(tower);
            display.Tick(0f);
            Assert.That(display.StartCount, Is.EqualTo(1));
            Upgrade();
            Assert.That(display.StartCount, Is.EqualTo(2));
        }

        [Test]
        public void CoveredSuccessWaitsButLevelDoesNotAndRebindingInvalidatesPendingSuccess()
        {
            pool.UpgradePresentationOccluded = true;
            Upgrade();
            Assert.That(tower.Tier, Is.EqualTo(1));
            Assert.That(display.StartCount, Is.Zero);
            var replacement = new TowerInstance { Id = tower.Id, View = view, Slot = 1 };
            pool.BindTowerPresentation(replacement);
            pool.UpgradePresentationOccluded = false;
            display.Tick(0f);
            Assert.That(display.StartCount, Is.Zero);
            display.Request(tower);
            display.Tick(0f);
            Assert.That(display.StartCount, Is.Zero);
            Assert.That(view.GetComponentsInChildren<TowerUpgradePictureEffect>(true).Length, Is.EqualTo(1));
            Assert.That(view.transform.Find("OwnedBranches").childCount, Is.EqualTo(3));
        }

        [Test]
        public void NewSelectionSurvivesHighlightAndAuthoredBadgeScaleRestoresOnInterrupt()
        {
            var badge = prefab.TierLabel.transform.parent;
            var authored = new Vector3(0.8f, 1.1f, 1f);
            badge.localScale = authored;
            Upgrade();
            display.Advance(0.06f);
            Assert.That(badge.localScale, Is.Not.EqualTo(authored));
            pool.SetViewSelected(view, true);
            display.Advance(1f);
            Assert.That(badge.localScale, Is.EqualTo(authored));
            Assert.That(view.GetComponent<Outline>().enabled, Is.True);
            Upgrade();
            display.Advance(0.06f);
            // EditMode does not run ordinary MonoBehaviour lifecycle messages.
            typeof(TowerUpgradePresentation).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(display, null);
            view.SetActive(false);
            Assert.That(badge.localScale, Is.EqualTo(authored));
        }

        [Test]
        public void BranchesIncludeLegalExtrasWithoutOrdinaryUpgradeAddingIcons()
        {
            var ids = new List<int>();
            TowerBranchPresentation.Fill(tower, ids);
            Assert.That(ids, Is.Empty);
            tower.Upgrade.AddBranch(0, UpgradeTuning.BranchTier1);
            tower.Upgrade.AddBranch(1, UpgradeTuning.BranchTier2);
            tower.Upgrade.AddBranch(3, UpgradeTuning.BranchTier1);
            tower.Upgrade.FeedbackAugmentBranchBits = 1 << 3;
            Upgrade();
            TowerBranchPresentation.Fill(tower, ids);
            CollectionAssert.AreEqual(new[] { 0, 1, 3 }, ids);
            var root = view.transform.Find("OwnedBranches");
            Assert.That(root.Find("Overflow").GetComponent<TMP_Text>().text, Is.EqualTo("+1"));
            Assert.That(root.Find("Branch_0").GetComponent<Image>().sprite.name, Is.EqualTo("twr_branch_alley_a"));
            Assert.That(root.Find("Branch_1").GetComponent<Image>().sprite.name, Is.EqualTo("twr_branch_alley_c"));
            display.Advance(0.08f);
            Assert.That(root.Find("Branch_0").localScale.x, Is.LessThan(1f));
            pool.BindTowerPresentation(tower); // Movement refresh during icon entry.
            Assert.That(root.Find("Branch_0").localScale, Is.EqualTo(Vector3.one));
            display.Advance(1f);
            Upgrade();
            display.Advance(0.08f);
            Assert.That(root.Find("Branch_0").localScale, Is.EqualTo(Vector3.one));
            CollectionAssert.AreEqual(new[] { 0, 1, 3 }, TowerUpgradeScreen.SelectedBranchIds(tower));
            foreach (var graphic in root.GetComponentsInChildren<Graphic>(true)) Assert.That(graphic.raycastTarget, Is.False);
        }

        [TestCase(TowerFaction.Alley)]
        [TestCase(TowerFaction.Sniper)]
        [TestCase(TowerFaction.Witch)]
        public void PictureDeformationPreservesFeetMuzzleTransformsAndPendingAttackHit(TowerFaction faction)
        {
            BindFaction(faction);
            var origin = prefab.MuzzleAnchor.position;
            var scale = prefab.CatImage.transform.localScale;
            var position = prefab.CatImage.transform.localPosition;
            var hits = 0;
            prefab.AttackNotifyRelay.QueueHit(() => hits++);
            pool.ConfigureTowerAnimator(view, faction);
            // Queue after first configuration; repeated upgrades must not clear this hit.
            prefab.AttackNotifyRelay.QueueHit(() => hits++);
            Upgrade();
            pool.ConfigureTowerAnimator(view, faction);
            display.Advance(0.06f);
            var effect = prefab.CatImage.GetComponent<TowerUpgradePictureEffect>();
            using (var mesh = new VertexHelper())
            {
                mesh.AddVert(new Vector3(-20f, -50f), Color.white, Vector2.zero);
                mesh.AddVert(new Vector3(20f, -50f), Color.white, Vector2.zero);
                mesh.AddVert(new Vector3(20f, 50f), Color.white, Vector2.zero);
                mesh.AddTriangle(0, 1, 2);
                effect.ModifyMesh(mesh);
                var vertex = default(UIVertex);
                mesh.PopulateUIVertex(ref vertex, 0);
                Assert.That(vertex.position.y, Is.EqualTo(-50f));
                mesh.PopulateUIVertex(ref vertex, 2);
                Assert.That(vertex.position.y, Is.LessThan(50f));
            }
            Assert.That(prefab.CatImage.transform.localScale, Is.EqualTo(scale));
            Assert.That(prefab.CatImage.transform.localPosition, Is.EqualTo(position));
            Assert.That(prefab.MuzzleAnchor.position, Is.EqualTo(origin));
            Assert.That(prefab.AttackNotifyRelay.HasPendingHit, Is.True);
            prefab.AttackNotifyRelay.NotifyAttackHit();
            Assert.That(hits, Is.EqualTo(1));
        }

        [Test]
        public void ReducedMotionLeavesStaticSuccessAndFinalBranches()
        {
            SetReduced(true);
            var scale = prefab.TierLabel.transform.parent.localScale;
            tower.Upgrade.AddBranch(0, UpgradeTuning.BranchTier1);
            Upgrade();
            display.Advance(0.06f);
            Assert.That(display.IsHighlighting, Is.True);
            Assert.That(prefab.TierLabel.transform.parent.localScale, Is.EqualTo(scale));
            Assert.That(view.transform.Find("OwnedBranches/Branch_0").localScale, Is.EqualTo(Vector3.one));
            display.Advance(1f);
            Assert.That(display.IsHighlighting, Is.False);
        }

        [Test]
        public void ExtraDetailRowsPreserveAuthoredRowsAndShowAllFourBranchesWithoutRecreating()
        {
            var quote = new GameObject("Quote", typeof(RectTransform));
            try
            {
                var box = new GameObject("PriceBox", typeof(RectTransform)); box.transform.SetParent(quote.transform);
                for (var i = 0; i < 2; i++)
                {
                    var row = new GameObject("Branch_" + i, typeof(RectTransform)); row.transform.SetParent(box.transform);
                    ((RectTransform)row.transform).sizeDelta = new Vector2(306f, 52f);
                    ((RectTransform)row.transform).anchoredPosition = new Vector2(0f, i == 0 ? 54f : -54f);
                    var label = new GameObject("Name", typeof(RectTransform), typeof(TextMeshProUGUI)); label.transform.SetParent(row.transform);
                    var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image)); icon.transform.SetParent(row.transform);
                }
                var originalFirst = box.transform.GetChild(0);
                var originalSecond = box.transform.GetChild(1);
                var authored = ((RectTransform)originalSecond).anchoredPosition;
                var screen = new TowerUpgradeScreen(null, null, null, null, key => Resources.Load<Sprite>("UI/AbilityIcons/" + key));
                typeof(TowerUpgradeScreen).GetMethod("CacheSelectedBranches", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(screen, new object[] { quote.transform });
                tower.Upgrade.AddBranch(0, UpgradeTuning.BranchTier1);
                tower.Upgrade.AddBranch(3, UpgradeTuning.BranchTier1);
                tower.Upgrade.AddBranch(1, UpgradeTuning.BranchTier2);
                tower.Upgrade.AddBranch(2, UpgradeTuning.BranchTier2);
                var refresh = typeof(TowerUpgradeScreen).GetMethod("RefreshSelectedBranches", BindingFlags.Instance | BindingFlags.NonPublic);
                refresh.Invoke(screen, new object[] { tower });
                Assert.That(box.transform.childCount, Is.EqualTo(4));
                Assert.That(box.transform.GetChild(0), Is.SameAs(originalFirst));
                Assert.That(box.transform.GetChild(1), Is.SameAs(originalSecond));
                Assert.That(((RectTransform)originalSecond).anchoredPosition, Is.EqualTo(authored));
                Assert.That(box.transform.Find("ExtraBranch_0/Name").GetComponent<TMP_Text>().text, Is.EqualTo("분할 사격"));
                Assert.That(box.transform.Find("ExtraBranch_1/Name").GetComponent<TMP_Text>().text, Is.EqualTo("집중 사격"));
                refresh.Invoke(screen, new object[] { tower });
                Assert.That(box.transform.childCount, Is.EqualTo(4));
            }
            finally { Object.DestroyImmediate(quote); }
        }

        [TestCase(TowerFaction.Alley)]
        [TestCase(TowerFaction.Sniper)]
        [TestCase(TowerFaction.Witch)]
        public void ActualCombatPreservesTargetsDamageAndCooldownWithResponseOnOrOff(TowerFaction faction)
        {
            var parser = typeof(EconomySystem).Assembly.GetType("ChaosDice.TowerDatabaseCsv")
                .GetMethod("ParseRequired", BindingFlags.NonPublic | BindingFlags.Static);
            var definitions = (TowerDefinition[])parser.Invoke(null,
                new object[] { System.IO.File.ReadAllText("Assets/StreamingAssets/Balance/tower_database.csv") });
            var initialRandom = Random.state;
            var results = new List<string>[2];
            try
            {
                for (var response = 0; response < 2; response++)
                {
                    Random.state = initialRandom;
                    BindFaction(faction);
                    var fixture = new GameObject("UpgradeActualCombat");
                    try
                    {
                        var board = fixture.AddComponent<BoardSystem>();
                        var wave = fixture.AddComponent<WaveSystem>();
                        var combat = fixture.AddComponent<TowerCombat>();
                        var rules = fixture.AddComponent<RuleDraftSystem>();
                        rules.ResetRun();
                        board.Configure(definitions, null, rules);
                        Assert.That(board.TryAddTowerAtSlot(faction, 1), Is.True);
                        tower = board.GetTowerAtSlot(1);
                        tower.View = view;
                        pool.BindTowerPresentation(tower);
                        tower.Tier++;
                        pool.BindTowerPresentation(tower);
                        if (response == 1) { display.Request(tower); display.Tick(0f); display.Advance(0.06f); }
                        tower.Cooldown = 0f;
                        wave.Configure(null, board, rules);
                        typeof(WaveSystem).GetField("running", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(wave, true);
                        var enemy = new EnemyRuntime { Id = 77, Hp = 1000,
                            Definition = new EnemyDefinition { MaxHp = 1000 }, Position = new Vector2(0f, board.GetBaseBoundaryY() + 1f) };
                        ((List<EnemyRuntime>)wave.Enemies).Add(enemy);
                        combat.Configure(board, wave, null, rules, pool);
                        var observed = new List<string>();
                        var tick = 0;
                        combat.Clock = () => tick * 0.05f;
                        combat.HitApplied += hit => observed.Add(tick + ":" + hit.EnemyId + ":" + hit.RawDamage + ":" + hit.EffectiveDamage);
                        for (tick = 0; tick < 100; tick++)
                        {
                            combat.AdvanceCombat(0.05f);
                            if (prefab.AttackNotifyRelay.HasPendingHit) prefab.AttackNotifyRelay.NotifyAttackHit();
                        }
                        Assert.That(observed, Is.Not.Empty, "faction=" + faction + " cooldown=" + tower.Cooldown
                            + " pending=" + prefab.AttackNotifyRelay.HasPendingHit + " hp=" + enemy.Hp
                            + " target=" + enemy.Position + " origin=" + board.GetTowerWorldPosition(tower));
                        observed.Add("hp=" + enemy.Hp + ";cooldown=" + tower.Cooldown);
                        results[response] = observed;
                    }
                    finally { Object.DestroyImmediate(fixture); }
                }
                CollectionAssert.AreEqual(results[0], results[1]);
            }
            finally { Random.state = initialRandom; }
        }
    }
}
