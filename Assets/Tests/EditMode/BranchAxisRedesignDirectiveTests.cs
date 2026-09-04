using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class BranchAxisRedesignDirectiveTests
    {
        // 구분자는 하이픈이다. 2026-08-09 branch-axis-redesign 지시서는 중점(·)을 썼으나,
        // 2026-08-11 "TowerUpgrade 장식 문자 제거" 결정이 이를 뒤집었다(중점·유니코드 화살표 등을
        // 일반 문장부호로 대체). 같은 결정으로 만들어진
        // TowerUpgradeValueArrowIconTests.TowerUpgradeStateText_DoesNotUseDecorativeUnicodeCharacters가
        // "연발 ·" 을 명시적으로 금지하므로, 중점으로 되돌리면 두 테스트가 충돌한다.
        private static readonly string[] CanonBranchNames =
        {
            "연발 - 2회 공격", "삼연발 - 3회 공격", "분산 사격 - 두 번째 탄이 다른 적",
            "집착 - 연속 명중 누적", "끈질김 - 중첩 유지", "생채기 - 출혈",
            "정렬 사격", "이중 관통선", "가중 관통",
            "관통 폭발", "연쇄 폭발", "광역 폭발",
            "점착 장판", "속박", "소용돌이",
            "맹독 확산", "역병", "농축독"
        };

        [Test]
        public void UpgradeScaleRevisionConstantsAndCostsAreApplied()
        {
            Assert.That(UpgradeTuning.BaseUpgradeCost, Is.EqualTo(55));
            Assert.That(UpgradeTuning.TierScale, Is.EqualTo(1.6915f));
            Assert.That(UpgradeTuning.TradeoffGain, Is.EqualTo(1.9163f));
            Assert.That(UpgradeTuning.BranchTier1, Is.EqualTo(3));
            Assert.That(UpgradeTuning.BranchTier2, Is.EqualTo(6));
            Assert.That(UpgradeTuning.BranchPowerRatio, Is.EqualTo(UpgradeTuning.TierScale));
            CollectionAssert.AreEqual(
                new[] { 55, 93, 157, 266, 450, 762 },
                Enumerable.Range(1, 6).Select(UpgradeTuning.UpgradeCost).ToArray());
        }

        [Test]
        public void UpgradeRatio_IsScale_RegardlessOfAxisChoice()
        {
            foreach (var axis in new[] { AxisKind.D, AxisKind.S, AxisKind.M, AxisKind.R })
            {
                var state = new UpgradeState();
                state.AddGain(axis, UpgradeTuning.TierScale);
                var ratio = axis == AxisKind.D ? state.DMult
                    : axis == AxisKind.S ? state.SMult
                    : axis == AxisKind.M ? state.MMult
                    : state.RMult;
                Assert.That(ratio, Is.EqualTo(UpgradeTuning.TierScale).Within(0.0001f), axis.ToString());
            }

            var tradeoff = new UpgradeState();
            tradeoff.AddGain(AxisKind.D, UpgradeTuning.TradeoffGain);
            tradeoff.AddCut(AxisKind.S);
            Assert.That(
                tradeoff.DMult * tradeoff.SMult,
                Is.EqualTo(UpgradeTuning.TradeoffGain * UpgradeTuning.TradeoffCut).Within(0.0001f));
        }

        [Test]
        public void GoldEfficiency_IsEqual_ForFocusedAndSpread()
        {
            var focusedCost = Enumerable.Range(1, 6).Sum(UpgradeTuning.UpgradeCost);
            var focusedEfficiency = (Mathf.Pow(UpgradeTuning.TierScale, 6) - 1f) / focusedCost;

            var spreadTowerCost = Enumerable.Range(1, 3).Sum(UpgradeTuning.UpgradeCost);
            var spreadEfficiency = 6f * (Mathf.Pow(UpgradeTuning.TierScale, 3) - 1f) / (6f * spreadTowerCost);

            Assert.That(focusedEfficiency / spreadEfficiency, Is.InRange(0.98f, 1.02f));
        }

        [Test]
        public void RangeAxis_ReachesFullLane_OnlyViaLossThenGain()
        {
            const float baseRange = 3f;
            const float laneLength = 7.13f;
            var tower = new TowerInstance { Upgrade = new UpgradeState() };

            tower.Upgrade.AddGain(AxisKind.R, UpgradeTuning.TierScale);
            Assert.That(UpgradeTuning.IsRangeCardRetired(tower, baseRange, laneLength), Is.True);

            tower.Upgrade.AddCut(AxisKind.R);
            Assert.That(UpgradeTuning.IsRangeCardRetired(tower, baseRange, laneLength), Is.False);

            tower.Upgrade.AddGain(AxisKind.R, UpgradeTuning.TierScale);
            Assert.That(UpgradeTuning.TowerRange(baseRange, tower.Upgrade), Is.GreaterThanOrEqualTo(laneLength));
        }

        [Test]
        public void PierceCountGrowsWithAxis()
        {
            Assert.That(UpgradeTuning.SniperPierceCount(2, new UpgradeState()), Is.EqualTo(2));
            Assert.That(
                UpgradeTuning.SniperPierceCount(2, new UpgradeState { MGain = 4.84f }),
                Is.EqualTo(10));
        }

        [TestCase(1.13f)]
        [TestCase(1.6915f)]
        [TestCase(4.84f)]
        public void PierceDamageScaleRepaysRounding(float multiplier)
        {
            var state = new UpgradeState { MGain = multiplier };
            var count = UpgradeTuning.SniperPierceCount(2, state);
            var scale = UpgradeTuning.SniperPierceDamageScale(2, state);
            Assert.That(count * scale, Is.EqualTo(2f * state.MMult).Within(2f * state.MMult * 0.001f));
        }

        [Test]
        public void WeightedPierceAverageIsIndependentOfPierceCount()
        {
            var averages = new[] { 2, 6, 10 }
                .Select(count => Enumerable.Range(1, count)
                    .Average(index => UpgradeTuning.WeightedPierceDamageMultiplier(index, count)))
                .ToArray();
            Assert.That(averages[1] / averages[0], Is.InRange(0.98f, 1.02f));
            Assert.That(averages[2] / averages[0], Is.InRange(0.98f, 1.02f));
        }

        [Test]
        public void WeightedPierceFloorOnSingleTarget()
        {
            Assert.That(
                UpgradeTuning.WeightedPierceDamageMultiplier(1, 1),
                Is.GreaterThanOrEqualTo(UpgradeTuning.BranchFallbackFloor));
        }

        [Test]
        public void SniperAxisDoesNotGrowOnSingleTarget()
        {
            var state = new UpgradeState { MGain = 4.84f };
            Assert.That(UpgradeTuning.SniperPierceDamageScaleForHits(2, state, 1), Is.EqualTo(1f));
        }

        [Test]
        public void BranchIdsAreStable()
        {
            Assert.That(UpgradeTuning.BranchCount, Is.EqualTo(CanonBranchNames.Length));
            var state = new UpgradeState();
            for (var id = 0; id < UpgradeTuning.BranchCount; id++)
            {
                state.AddBranch(id, UpgradeTuning.BranchTier1);
                Assert.That(state.HasBranch(id), Is.True, id.ToString());
            }

            var roundTrip = JsonUtility.FromJson<UpgradeState>(JsonUtility.ToJson(state));
            for (var id = 0; id < UpgradeTuning.BranchCount; id++)
            {
                Assert.That(roundTrip.HasBranch(id), Is.True, id.ToString());
            }
        }

        [Test]
        public void G3BlockedBranchesAreNeverOffered()
        {
            var blocked = new[] { 5, 12, 13, 14 };
            for (var iteration = 0; iteration < 1000; iteration++)
            {
                foreach (TowerFaction faction in new[] { TowerFaction.Alley, TowerFaction.Sniper, TowerFaction.Witch })
                {
                    foreach (var firstBranch in new[] { (int)faction * 6, (int)faction * 6 + 3 })
                    {
                        var offers = UpgradeTuning.GetBranchOfferIds(faction, UpgradeTuning.BranchTier1, firstBranch)
                            .Concat(UpgradeTuning.GetBranchOfferIds(faction, UpgradeTuning.BranchTier2, firstBranch));
                        Assert.That(offers.Intersect(blocked), Is.Empty);
                    }
                }
            }
        }

[Test]
        public void WitchFirstBranchAutoSelectsWhenBlocked()
        {
            var offers = UpgradeTuning.GetBranchOfferIds(
                TowerFaction.Witch,
                UpgradeTuning.BranchTier1,
                -1);
            CollectionAssert.AreEqual(new[] { 15 }, offers);
            Assert.That(
                UpgradeTuning.ShouldAutoSelectBranch(TowerFaction.Witch, UpgradeTuning.BranchTier1, -1),
                Is.True);

            var root = new GameObject("BranchAutoSelectTest");
            try
            {
                var board = root.AddComponent<BoardSystem>();
                var economy = root.AddComponent<EconomySystem>();
                var upgrades = root.AddComponent<TowerUpgradeSystem>();
                economy.ResetRun();
                economy.AddGold(1000);
                board.Configure(
                    new[]
                    {
                        new TowerDefinition
                        {
                            Faction = TowerFaction.Witch,
                            Damage = 0f,
                            Range = 3f,
                            AttackType = TowerAttackType.AreaDoT,
                            DotTickDamage = 3f,
                            DotDuration = 3f,
                            RedeployInterval = 2.5f,
                            DotTickInterval = 1f
                        }
                    },
                    null,
                    null,
                    economy);

                var addTower = typeof(BoardSystem).GetMethod(
                    "AddTower",
                    BindingFlags.NonPublic | BindingFlags.Instance);
                Assert.That(addTower, Is.Not.Null);
                addTower.Invoke(board, new object[] { TowerFaction.Witch, 0, 20 });
                var tower = board.GetTowerAtSlot(0);
                tower.Tier = UpgradeTuning.BranchTier1 - 1;
                upgrades.Configure(board, economy, null);

                Assert.That(upgrades.BeginUpgrade(0), Is.True);
                Assert.That(upgrades.ConfirmPayment(), Is.True);
                Assert.That(tower.Tier, Is.EqualTo(UpgradeTuning.BranchTier1));
                Assert.That(tower.Upgrade.HasBranch(15), Is.True);
                Assert.That(upgrades.Phase, Is.EqualTo(UpgradePhase.Idle), "BranchSelecting UI must be skipped.");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void AlleySecondBBranchAutoSelectsTenacity()
        {
            var offers = UpgradeTuning.GetBranchOfferIds(
                TowerFaction.Alley,
                UpgradeTuning.BranchTier2,
                3);
            CollectionAssert.AreEqual(new[] { 4 }, offers);
            Assert.That(
                UpgradeTuning.ShouldAutoSelectBranch(TowerFaction.Alley, UpgradeTuning.BranchTier2, 3),
                Is.True);
        }

        [Test]
        public void NoDeadPierceFalloffReferences()
        {
            var tuning = File.ReadAllText("Assets/Scripts/ChaosDice/Core/TowerUpgradeSystem.cs");
            var combat = TestSourceReader.CombatSources();
            var runtimeSource = tuning + combat;
            StringAssert.DoesNotContain("PierceFalloff", runtimeSource);
            StringAssert.DoesNotContain("PierceSeries", runtimeSource);
            StringAssert.DoesNotContain("BeamSegmentCount", runtimeSource);
        }

        [Test]
        public void BranchNamesMatchCanon()
        {
            var field = typeof(TowerUpgradeScreen).GetField(
                "BranchNames",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.That(field, Is.Not.Null);
            CollectionAssert.AreEqual(CanonBranchNames, (string[])field.GetValue(null));
        }

        [Test]
        public void BranchExpectedOutputUsesCommonTargets()
        {
            for (var id = 0; id < UpgradeTuning.BranchCount; id++)
            {
                var expected = id >= 12 && id <= 14
                    ? UpgradeTuning.BranchControlSelfRatio
                    : UpgradeTuning.BranchPowerRatio;
                Assert.That(UpgradeTuning.BranchExpectedOutputRatio(id), Is.EqualTo(expected), id.ToString());
            }
            Assert.That(UpgradeTuning.BranchExpectedOutputRatio(-1), Is.Zero);
            Assert.That(UpgradeTuning.BranchExpectedOutputRatio(18), Is.Zero);
        }
    }
}
