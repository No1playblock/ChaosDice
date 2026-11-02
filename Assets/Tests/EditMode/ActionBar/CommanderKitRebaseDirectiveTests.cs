using System;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class CommanderKitRebaseDirectiveTests
    {
        [Test]
        public void Commander_BranchValues_HaveFiveRanks()
        {
            foreach (var commander in ChaosDiceDefaults.CreateCommanders())
            {
                foreach (var branch in commander.PassiveBranches.Concat(commander.UltimateBranches))
                {
                    Assert.That(branch.Values, Has.Length.EqualTo(MetaConstants.MAX_RANK), commander.Id + "/" + branch.Name);
                }
            }
        }

        [Test]
        public void Commander_BranchValues_AreMonotonic()
        {
            foreach (var commander in ChaosDiceDefaults.CreateCommanders())
            {
                foreach (var branch in commander.PassiveBranches.Concat(commander.UltimateBranches))
                {
                    if (branch.Values.Any(value => value.Contains("원페어"))) continue;

                    var numbers = branch.Values.Select(FirstNumber).ToArray();
                    for (var i = 1; i < numbers.Length; i++)
                    {
                        Assert.That(numbers[i], Is.GreaterThan(numbers[i - 1]), commander.Id + "/" + branch.Name);
                    }
                }
            }
        }

        [Test]
        public void Daebak_Ultimate_OnlyAppliesToWinningRanks()
        {
            WithAbility(CommanderArchetype.BetSize, (ability, gamble) =>
            {
                ChargeUltimate(ability);
                Assert.That(ability.ActivateUltimate(null, gamble), Is.True);
                var loss = Result(YahtzeeRank.None, 100, 1000);
                ability.ApplySettlementModifiers(loss);
                Assert.That(loss.Payout, Is.EqualTo(System.Numerics.BigInteger.Zero));
            });
        }

        [Test]
        public void Daebak_Passive_ScalesWithRatioNotAbsolute()
        {
            var fullRatio = 0;
            var tenthRatio = 0;
            WithAbility(CommanderArchetype.BetSize, (ability, gamble) =>
            {
                var result = Result(YahtzeeRank.FullHouse, 100, 100);
                ability.ApplySettlementModifiers(result);
                fullRatio = checked((int)result.Payout);
            });
            WithAbility(CommanderArchetype.BetSize, (ability, gamble) =>
            {
                var result = Result(YahtzeeRank.FullHouse, 100, 1000);
                ability.ApplySettlementModifiers(result);
                tenthRatio = checked((int)result.Payout);
            });
            Assert.That(fullRatio, Is.GreaterThan(tenthRatio));
        }

        [Test]
        public void Ottugi_Passive_TriggersAtSeventyPercent()
        {
            WithAbility(CommanderArchetype.ExtraRoll, (ability, gamble) =>
                Assert.That(ability.GetRecoveryTriggerProbability(), Is.EqualTo(0.70f).Within(0.0001f)));
        }

        [Test]
        public void Ottugi_Ultimate_GrantsTwoRerolls()
        {
            WithAbility(CommanderArchetype.ExtraRoll, (ability, gamble) =>
            {
                ChargeUltimate(ability);
                Assert.That(ability.ActivateUltimate(null, gamble), Is.True);
                Assert.That(ability.GetPendingFreeRerolls(), Is.EqualTo(2));
            });
        }

        [Test]
        public void Janggo_BiasProbabilities()
        {
            WithAbility(CommanderArchetype.DiceCraft, (ability, gamble) =>
            {
                ability.ConfigureFaceBiasForGamble(gamble);
                Assert.That(ReadPrivateFloat(gamble, "biasedFaceProbability"), Is.EqualTo(0.22f).Within(0.0001f));
                ChargeUltimate(ability);
                Assert.That(ability.ActivateUltimate(null, gamble), Is.True);
                ability.ConfigureFaceBiasForGamble(gamble);
                Assert.That(ReadPrivateFloat(gamble, "biasedFaceProbability"), Is.EqualTo(0.38f).Within(0.0001f));
            });
        }

        [Test]
        public void Janggo_PassiveC_IsOptional()
        {
            WithAbility(CommanderArchetype.DiceCraft, (ability, gamble) =>
                Assert.That(ability.GetJanggoNoSixReliefRerolls(), Is.Zero));
        }

        [Test]
        public void Beongae_Streak_SurvivesWaveTransition()
        {
            WithAbility(CommanderArchetype.Combo, (ability, gamble) =>
            {
                InvokePrivate(ability, "HandleGambleResolved", YahtzeeRank.FullHouse, 100, 110, false);
                Assert.That(ability.ComboStreak, Is.EqualTo(1));
                InvokePrivate(ability, "HandleGameStateChanged", GameState.WaveCombat);
                Assert.That(ability.ComboStreak, Is.EqualTo(1));
            });
        }

        [Test]
        public void Beongae_Ultimate_AddsFiveImmediately()
        {
            WithAbility(CommanderArchetype.Combo, (ability, gamble) =>
            {
                InvokePrivate(ability, "HandleGameStateChanged", GameState.PrepPhase);
                ChargeUltimate(ability);
                Assert.That(ability.ActivateUltimate(null, gamble), Is.True);
                Assert.That(ability.ComboStreak, Is.EqualTo(5));
            });
        }

        private static GambleResult Result(YahtzeeRank rank, int stake, int balance)
        {
            return new GambleResult
            {
                Rank = rank,
                Stake = stake,
                BalanceBeforeStake = balance,
                Multiplier = YahtzeeGambleSystem.GetMultiplier(rank),
                Payout = YahtzeeGambleSystem.CalculatePayout(stake, rank)
            };
        }

        private static void WithAbility(CommanderArchetype archetype, Action<CommanderAbilitySystem, YahtzeeGambleSystem> test)
        {
            var root = new GameObject("CommanderKitRebaseTest");
            try
            {
                var ability = root.AddComponent<CommanderAbilitySystem>();
                var gamble = root.AddComponent<YahtzeeGambleSystem>();
                var commander = ChaosDiceDefaults.CreateCommanders().Single(item => item.Archetype == archetype);
                ability.Configure(commander);
                test(ability, gamble);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void ChargeUltimate(CommanderAbilitySystem ability)
        {
            for (var i = 0; i < CommanderAbilitySystem.UltimateChargeMax; i++) ability.AddGambleCharge();
        }

private static float FirstNumber(string value)
        {
            var matches = Regex.Matches(value ?? string.Empty, @"\d+(?:\.\d+)?");
            Assert.That(matches.Count, Is.GreaterThan(0), value);
            return float.Parse(matches[matches.Count - 1].Value, CultureInfo.InvariantCulture);
        }

        private static float ReadPrivateFloat(object target, string fieldName)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null);
            return (float)field.GetValue(target);
        }

        private static void InvokePrivate(object target, string methodName, params object[] args)
        {
            var method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null);
            var parameters = method.GetParameters();
            for (int i = 0; i < args.Length; i++)
                if (parameters[i].ParameterType == typeof(System.Numerics.BigInteger) && args[i] is int n) args[i] = new System.Numerics.BigInteger(n);
            method.Invoke(target, args);
        }
    

[Test]
        public void Daebak_PassiveB_UsesStakeToBalanceRatio()
        {
            float full = 0f;
            float tenth = 0f;
            WithAbility(CommanderArchetype.BetSize, (ability, gamble) =>
            {
                SetBranchRank(ability, "passive_b", 1);
                ability.ApplySettlementModifiers(Result(YahtzeeRank.FullHouse, 100, 100), gamble);
                full = ability.UltimateChargeValue;
            });
            WithAbility(CommanderArchetype.BetSize, (ability, gamble) =>
            {
                SetBranchRank(ability, "passive_b", 1);
                ability.ApplySettlementModifiers(Result(YahtzeeRank.FullHouse, 100, 1000), gamble);
                tenth = ability.UltimateChargeValue;
            });
            Assert.That(full, Is.EqualTo(0.013f).Within(0.0001f));
            Assert.That(tenth, Is.EqualTo(0.0013f).Within(0.0001f));
        }

        [Test]
        public void Beongae_LossAlwaysClearsStreak()
        {
            WithAbility(CommanderArchetype.Combo, (ability, gamble) =>
            {
                InvokePrivate(ability, "HandleGambleResolved", YahtzeeRank.FullHouse, 100, 110, false);
                InvokePrivate(ability, "HandleGambleResolved", YahtzeeRank.None, 100, 0, false);
                Assert.That(ability.ComboStreak, Is.Zero);
            });
        }

        [Test]
        public void Beongae_LossAlwaysResetsStreak_EvenAtHighStreak()
        {
            WithAbility(CommanderArchetype.Combo, (ability, gamble) =>
            {
                SetBranchRank(ability, "passive_a", MetaConstants.MAX_RANK);
                for (var i = 0; i < 20; i++)
                {
                    InvokePrivate(ability, "HandleGambleResolved", YahtzeeRank.FullHouse, 100, 100, false);
                }

                var loss = Result(YahtzeeRank.Triple, 100, 1000);
                ability.ApplySettlementModifiers(loss, gamble);
                Assert.That(loss.ReturnAmount, Is.GreaterThanOrEqualTo((System.Numerics.BigInteger)(loss.Stake)));

                InvokePrivate(ability, "HandleGambleResolved", loss.Rank, loss.Stake, loss.ReturnAmount, false);
                Assert.That(ability.ComboStreak, Is.Zero);
            });
        }

        [Test]
        public void Lucky_GoldenLadder_DoesNotTriggerFromNone()
        {
            WithAbility(CommanderArchetype.Jackpot, (ability, gamble) =>
            {
                SetBranchRank(ability, "ultimate_c", MetaConstants.MAX_RANK);
                ChargeUltimate(ability);
                gamble.SetSeed(1);
                Assert.That(ability.ActivateUltimate(null, gamble), Is.True);
                var result = Result(YahtzeeRank.None, 100, 100);
                ability.ApplyPreSettlementModifiers(result, gamble);
                Assert.That(result.Rank, Is.Not.EqualTo(YahtzeeRank.Yahtzee));
            });
        }

        [Test]
        public void ForbiddenLegacyCommanderBranches_AreAbsent()
        {
            var source = TestSourceReader.CommanderRuleSources();
            StringAssert.DoesNotContain("pressure", source);
            StringAssert.DoesNotContain("retain", source);
            StringAssert.DoesNotContain("NojangPassiveStreakCap", source);
        }

        private static void SetBranchRank(CommanderAbilitySystem ability, string branchId, int rank)
        {
            var field = typeof(CommanderAbilitySystem).GetField("branchRanks", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null);
            var ranks = (System.Collections.Generic.Dictionary<string, int>)field.GetValue(ability);
            ranks[branchId] = rank;
        }
}
}
