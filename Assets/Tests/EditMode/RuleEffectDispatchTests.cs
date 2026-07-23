using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class RuleEffectDispatchTests
    {
        private static readonly string[] GddBehaviorKeys =
        {
            "ClawStack", "HunterInstinct", "ComboRamp", "Frenzy", "LongScope", "CritRamp",
            "HeavyShot", "PierceRamp", "Snipe", "PiercePlus", "FocusFire", "Ember", "WideRadius",
            "DotAmp", "Spread", "Multikill", "Curse", "Hellfire", "Pandemic", "ThriftyMerchant",
            "LuckyHand", "MergeMastery", "MassProduce", "CloneCat", "GoldenHand", "BoardTranscend",
            "EmberDie", "GoldPip", "DiceBless", "BurstDie", "ColdSnap", "DiceStorm", "Bonanza",
            "JackpotDie", "SixLover", "HandGrade", "TripleScale", "StraightReward", "YachtMania",
            "PerfectHand", "BossBet", "WinStreak", "Interest", "OpeningJackpot", "JackpotRush", "Jackpot",
            "JackpotHunt", "MegaJackpot", "KillStreak", "FireSale", "MidasTouch", "AssetHolder",
            "GoldShield", "Spender", "RichGuard", "Alchemy", "HighRoller", "Martingale", "AllInReward",
            "Brink", "Roulette", "SpikeField", "FlawlessSeal", "TauntWall", "LastRoar", "UndyingCore"
        };

        [Test]
        public void RegistryExplicitlyContainsAll66GddBehaviorKeys()
        {
            Assert.That(GddBehaviorKeys.Length, Is.EqualTo(RuleBehaviorRegistry.GddBehaviorCount));
            for (var i = 0; i < GddBehaviorKeys.Length; i++)
            {
                Assert.That(RuleBehaviorRegistry.Contains(GddBehaviorKeys[i]), Is.True, GddBehaviorKeys[i]);
            }
        }

        [Test]
        public void CurrentCsvBehaviorKeysAreRegisteredAndScriptedRowsHaveKeys()
        {
            var table = LoadRuleCsv();
            var effectIndex = table.HeaderIndex("Effect");
            var behaviorIndex = table.HeaderIndex("BehaviorKey");
            var scriptedRows = 0;

            for (var i = 0; i < table.Rows.Count; i++)
            {
                var row = table.Rows[i];
                var effect = Cell(row, effectIndex);
                var behaviorKey = Cell(row, behaviorIndex);
                if (string.Equals(effect, "Scripted", StringComparison.Ordinal))
                {
                    scriptedRows++;
                    Assert.That(behaviorKey, Is.Not.Empty, "CSV row " + (i + 2));
                }

                if (!string.IsNullOrEmpty(behaviorKey))
                {
                    Assert.That(RuleBehaviorRegistry.Contains(behaviorKey), Is.True, behaviorKey);
                }
            }

            Assert.That(scriptedRows, Is.GreaterThan(0));
        }

        [Test]
        public void S1CsvAuthorityRowsMatchHandlerContract()
        {
            var table = LoadRuleCsv();
            var claw = table.RowById(1);
            var frenzy = table.RowById(7);
            var scope = table.RowById(8);
            var critRamp = table.RowById(10);
            var radius = table.RowById(16);
            var pandemic = table.RowById(22);

            Assert.That(Cell(claw, table.HeaderIndex("BehaviorKey")), Is.EqualTo("ClawStack"));
            Assert.That(Cell(claw, table.HeaderIndex("EffectValue")), Is.EqualTo("0.08"));
            Assert.That(Cell(frenzy, table.HeaderIndex("Condition")), Is.EqualTo("None"));
            Assert.That(Cell(scope, table.HeaderIndex("SynergyTag")), Is.EqualTo("Pierce"));
            Assert.That(Cell(scope, table.HeaderIndex("BehaviorKey")), Is.EqualTo("LongScope"));
            Assert.That(Cell(critRamp, table.HeaderIndex("MaxStacks")), Is.EqualTo("5"));
            Assert.That(Cell(radius, table.HeaderIndex("EffectParam")), Is.EqualTo("0.02"));
            Assert.That(Cell(pandemic, table.HeaderIndex("MaxStacks")), Is.EqualTo("5"));
        }

        [Test]
        public void SixDataDrivenRulesBypassBehaviorBuckets()
        {
            var dataDrivenIds = new HashSet<int> { 4, 5, 6, 40, 43, 63 };
            var table = LoadRuleCsv();
            var idIndex = table.HeaderIndex("RuleId");
            var behaviorIndex = table.HeaderIndex("BehaviorKey");
            var rules = new List<RuleDefinition>(dataDrivenIds.Count);

            for (var i = 0; i < table.Rows.Count; i++)
            {
                var row = table.Rows[i];
                int ruleId;
                if (!int.TryParse(Cell(row, idIndex), out ruleId) || !dataDrivenIds.Contains(ruleId))
                {
                    continue;
                }

                Assert.That(Cell(row, behaviorIndex), Is.Empty, "RuleId " + ruleId);
                rules.Add(new RuleDefinition { RuleId = ruleId, Trigger = RuleTrigger.Always, BehaviorKey = string.Empty });
            }

            Assert.That(rules.Count, Is.EqualTo(dataDrivenIds.Count));
            var dispatcher = new RuleEffectDispatcher();
            dispatcher.Reindex(rules);
            Assert.That(dispatcher.GetBucketCount(RuleTrigger.Always), Is.Zero);
        }

        [Test]
        public void S0ImplementedBehaviorsUseRuleParametersWithoutHardcodedBalanceValues()
        {
            var state = new RuleRuntimeState();
            var mods = RuleMods.Identity();

            var heavy = new RuleDefinition { RuleId = 9, EffectValue = 1.23f, EffectParam = 0.81f };
            new HeavyShotBehavior().ContributeMods(new RuleContext(heavy, state), ref mods);
            Assert.That(mods.TowerDamageMultiplier, Is.EqualTo(1.23f).Within(0.0001f));
            Assert.That(mods.TowerAttackSpeedMultiplier, Is.EqualTo(0.81f).Within(0.0001f));

            var focus = new RuleDefinition { RuleId = 14, EffectValue = 1.71f, EffectParam = 0.64f };
            new FocusFireBehavior().ContributeMods(new RuleContext(focus, state), ref mods);
            Assert.That(mods.TowerDamageMultiplier, Is.EqualTo(1.23f * 1.71f).Within(0.0001f));
            Assert.That(mods.TowerAttackSpeedMultiplier, Is.EqualTo(0.81f * 0.64f).Within(0.0001f));

            var dot = new RuleDefinition { RuleId = 17, EffectValue = 1.37f };
            new DotAmpBehavior().ContributeMods(new RuleContext(dot, state), ref mods);
            Assert.That(mods.TowerDotMultiplier, Is.EqualTo(1.37f).Within(0.0001f));
        }

        [Test]
        public void RuntimeStateIsCentralAndResettable()
        {
            var state = new RuleRuntimeState();
            Assert.That(state.AddStack(25, 3, 5), Is.EqualTo(3));
            Assert.That(state.AddStack(25, 4, 5), Is.EqualTo(5));
            Assert.That(state.Get(25).StackCount, Is.EqualTo(5));
            state.Reset();
            Assert.That(state.Count, Is.Zero);
            Assert.That(state.Get(25).StackCount, Is.Zero);
        }

        [Test]
        public void IsCritConditionIsEvaluatedBeforeDispatch()
        {
            var rule = new RuleDefinition { Condition = RuleCondition.IsCrit };
            Assert.That(RuleEffectDispatcher.EvaluateCondition(rule, new RuleTriggerArgs(isCrit: false)), Is.False);
            Assert.That(RuleEffectDispatcher.EvaluateCondition(rule, new RuleTriggerArgs(isCrit: true)), Is.True);
        }

        [Test]
        public void T3SignalPublishesAsReadonlyPayloadWithoutSceneDependency()
        {
            var received = default(RuleTelSignal);
            var callCount = 0;
            Action<RuleTelSignal> listener = signal =>
            {
                received = signal;
                callCount++;
            };

            RuleEffectDispatcher.OnRuleTel += listener;
            try
            {
                var context = new RuleContext(new RuleDefinition { RuleId = 17, TelKind = TelKind.Status }, new RuleRuntimeState());
                context.EmitTel(new Vector2(2f, 3f), 1.5f);
            }
            finally
            {
                RuleEffectDispatcher.OnRuleTel -= listener;
            }

            Assert.That(callCount, Is.EqualTo(1));
            Assert.That(received.RuleId, Is.EqualTo(17));
            Assert.That(received.Kind, Is.EqualTo(TelKind.Status));
            Assert.That(received.WorldPos, Is.EqualTo(new Vector2(2f, 3f)));
            Assert.That(received.Magnitude, Is.EqualTo(1.5f));
        }

        [Test]
        public void S1RegistryImplementsAllNineteenCombatBehaviors()
        {
            var keys = new[]
            {
                "ClawStack", "HunterInstinct", "ComboRamp", "Frenzy", "LongScope", "HeavyShot",
                "CritRamp", "PierceRamp", "Snipe", "PiercePlus", "FocusFire", "Ember",
                "WideRadius", "DotAmp", "Spread", "Multikill", "Curse", "Hellfire", "Pandemic"
            };

            Assert.That(keys.Length, Is.EqualTo(19));
            for (var i = 0; i < keys.Length; i++)
            {
                Assert.That(RuleBehaviorRegistry.IsImplemented(keys[i]), Is.True, keys[i]);
            }
        }

        [Test]
        public void S1StaticHandlersComposeFromRuleParameters()
        {
            var rules = new List<RuleDefinition>
            {
                Rule(8, RuleTrigger.Always, "LongScope", 1.15f),
                Rule(13, RuleTrigger.Always, "PiercePlus", 0.50f),
                Rule(16, RuleTrigger.Always, "WideRadius", 1.20f, 0.02f),
                Rule(17, RuleTrigger.Always, "DotAmp", 1.40f),
                Rule(18, RuleTrigger.Always, "Spread", 0.05f),
                Rule(20, RuleTrigger.OnTowerAttack, "Curse", 1.20f),
                Rule(21, RuleTrigger.Always, "Hellfire", 0.012f),
                Rule(22, RuleTrigger.OnEnemyKilled, "Pandemic", 1.40f, 1.30f, 5)
            };
            var dispatcher = new RuleEffectDispatcher();
            dispatcher.Reindex(rules);
            var mods = RuleMods.Identity();

            dispatcher.ContributeMods(ref mods);

            Assert.That(mods.TowerRangeMultiplier, Is.EqualTo(1.15f).Within(0.0001f));
            Assert.That(mods.TargetFarthestEnemy, Is.True);
            Assert.That(mods.AddsPierceTarget, Is.True);
            Assert.That(mods.PierceDamageMultiplier, Is.EqualTo(1.50f).Within(0.0001f));
            Assert.That(mods.TowerAreaMultiplier, Is.EqualTo(1.20f * 1.05f * 1.40f).Within(0.0001f));
            Assert.That(mods.DensityDamagePerTargetAdd, Is.EqualTo(0.02f).Within(0.0001f));
            Assert.That(mods.TowerDotMultiplier, Is.EqualTo(1.40f * 1.30f).Within(0.0001f));
            Assert.That(mods.SpreadDamageRatio, Is.EqualTo(0.05f).Within(0.0001f));
            Assert.That(mods.DotAffectedDamageMultiplier, Is.EqualTo(1.20f).Within(0.0001f));
            Assert.That(mods.DotMaxHpPerTickAdd, Is.EqualTo(0.012f).Within(0.0001f));
            Assert.That(mods.PandemicEnabled, Is.True);
            Assert.That(mods.PandemicMaxChain, Is.EqualTo(5));
        }

        [Test]
        public void ClawAndComboKeepEntityScopedStateAndResetOnIdle()
        {
            var state = new RuleRuntimeState();
            var frame = new RuleAttackFrame();
            var claw = new ClawStackBehavior();
            var clawRule = Rule(1, RuleTrigger.OnTowerAttack, "ClawStack", 0.08f, 5f, 5);
            var args = new RuleTriggerArgs(sourceId: 7, targetId: 11, attackFrame: frame);

            claw.OnTrigger(new RuleContext(clawRule, state), args);
            claw.OnTrigger(new RuleContext(clawRule, state), args);
            Assert.That(state.GetEnemyDamageTakenMultiplier(11), Is.EqualTo(1.16f).Within(0.0001f));
            Assert.That(state.GetEnemyDamageTakenMultiplier(12), Is.EqualTo(1f));

            frame.Reset();
            var combo = new ComboRampBehavior();
            var comboRule = Rule(3, RuleTrigger.OnTowerAttack, "ComboRamp", 0.02f, 15f, 15);
            combo.OnTrigger(new RuleContext(comboRule, state), args);
            combo.OnTrigger(new RuleContext(comboRule, state), args);
            Assert.That(frame.DamageMultiplier, Is.EqualTo(1.02f * 1.04f).Within(0.0001f));
            state.ResetTowerEntries(7, RuleRuntimeReset.OnIdle);
            Assert.That(state.Get(RuleRuntimeScope.Tower, 3, 7).StackCount, Is.Zero);
        }

        [Test]
        public void CritHandlersHonorGddCritSemanticsWithDataTableConditionNone()
        {
            var critRamp = Rule(10, RuleTrigger.OnTowerAttack, "CritRamp", 0.2f, 0f, 5);
            var frenzy = Rule(7, RuleTrigger.OnTowerAttack, "Frenzy", 1.3f, 1f);
            var dispatcher = new RuleEffectDispatcher();
            dispatcher.Reindex(new[] { critRamp, frenzy });

            dispatcher.FireTrigger(RuleTrigger.OnTowerAttack, new RuleTriggerArgs(sourceId: 4, time: 10f, isCrit: false));
            Assert.That(dispatcher.RuntimeState.Get(RuleRuntimeScope.Tower, 10, 4).StackCount, Is.Zero);

            dispatcher.FireTrigger(RuleTrigger.OnTowerAttack, new RuleTriggerArgs(sourceId: 4, time: 10f, isCrit: true));
            var mods = RuleMods.Identity();
            dispatcher.RuntimeState.ContributeTowerMods(4, 10.5f, ref mods);
            Assert.That(mods.TowerCritMultiplierAdd, Is.EqualTo(0.2f).Within(0.0001f));
            Assert.That(mods.TowerAttackSpeedMultiplier, Is.EqualTo(1.3f).Within(0.0001f));

            dispatcher.RuntimeState.ResetTowerEntries(4, RuleRuntimeReset.OnNonCrit);
            mods = RuleMods.Identity();
            dispatcher.RuntimeState.ContributeTowerMods(4, 10.5f, ref mods);
            Assert.That(mods.TowerCritMultiplierAdd, Is.Zero);
            Assert.That(mods.TowerAttackSpeedMultiplier, Is.EqualTo(1.3f).Within(0.0001f));
        }

        [Test]
        public void RouletteDerivesLossProbabilityAndKeepsExpectedValueNeutral()
        {
            const float p = 0.10f;
            const float multiplier = 5.00f;
            var q = RouletteBehavior.CalculateLossProbability(p, multiplier);

            Assert.That(q, Is.EqualTo(p * (multiplier - 1f)).Within(0.000001f));
            Assert.That(q, Is.EqualTo(0.40f).Within(0.000001f));
            Assert.That(RouletteBehavior.CalculateExpectedMultiplier(p, multiplier), Is.EqualTo(1.00f).Within(0.000001f));
            Assert.That(RouletteBehavior.ResolveMultiplier(p, multiplier, 0.05f), Is.EqualTo(5f));
            Assert.That(RouletteBehavior.ResolveMultiplier(p, multiplier, 0.25f), Is.Zero);
            Assert.That(RouletteBehavior.ResolveMultiplier(p, multiplier, 0.75f), Is.EqualTo(1f));

            var frame = new RulePayoutFrame();
            frame.Reset(false);
            ((float[])GetPrivate(frame, "rolls"))[67] = 0.25f;
            new RouletteBehavior().OnTrigger(
                new RuleContext(Rule(67, RuleTrigger.OnPayout, "Roulette", multiplier, p), new RuleRuntimeState()),
                new RuleTriggerArgs(payoutFrame: frame));
            Assert.That(frame.SpikeMultiplier, Is.Zero);
            Assert.That(RuleBehaviorRegistry.IsImplemented("Roulette"), Is.True);
        }

        [Test]
        public void ResyncedCsvHasSeventyTwoRowsExpectedTiersIconsAndOnlySixDataDrivenRules()
        {
            var table = LoadRuleCsv();
            var tierIndex = table.HeaderIndex("Tier");
            var behaviorIndex = table.HeaderIndex("BehaviorKey");
            var iconIndex = table.HeaderIndex("IconId");
            var idIndex = table.HeaderIndex("RuleId");
            var tierCounts = new Dictionary<string, int>();
            var emptyBehaviorIds = new HashSet<int>();

            Assert.That(table.Rows.Count, Is.EqualTo(72));
            Assert.That(iconIndex, Is.GreaterThanOrEqualTo(0));
            for (var i = 0; i < table.Rows.Count; i++)
            {
                var tier = Cell(table.Rows[i], tierIndex);
                int count;
                tierCounts.TryGetValue(tier, out count);
                tierCounts[tier] = count + 1;
                Assert.That(Cell(table.Rows[i], iconIndex), Is.Not.Empty, "RuleId " + Cell(table.Rows[i], idIndex));
                if (string.IsNullOrEmpty(Cell(table.Rows[i], behaviorIndex)))
                {
                    emptyBehaviorIds.Add(int.Parse(Cell(table.Rows[i], idIndex)));
                }
            }

            Assert.That(tierCounts["Silver"], Is.EqualTo(19));
            Assert.That(tierCounts["Gold"], Is.EqualTo(28));
            Assert.That(tierCounts["Platinum"], Is.EqualTo(25));
            Assert.That(emptyBehaviorIds.SetEquals(new[] { 4, 5, 6, 40, 43, 63 }), Is.True);

            var roulette = table.RowById(67);
            Assert.That(Cell(roulette, table.HeaderIndex("RuleName")), Is.EqualTo("러시안룰렛"));
            Assert.That(Cell(roulette, table.HeaderIndex("EffectValue")), Is.EqualTo("5.00"));
            Assert.That(Cell(roulette, table.HeaderIndex("EffectParam")), Is.EqualTo("0.10"));
            Assert.That(Cell(roulette, behaviorIndex), Is.EqualTo("Roulette"));
            Assert.That(Cell(roulette, iconIndex), Is.EqualTo("roulette"));
        }

        [Test]
        public void AttackHandlersUseHitContextAndRequestDotWithoutAllocatingStateInHandlers()
        {
            var state = new RuleRuntimeState();
            var frame = new RuleAttackFrame();
            var args = new RuleTriggerArgs(
                sourceId: 2,
                targetId: 3,
                hitIndex: 3,
                hitCount: 4,
                normalizedDistance: 0.5f,
                targetHasDot: true,
                attackFrame: frame);

            new PierceRampBehavior().OnTrigger(new RuleContext(Rule(11, RuleTrigger.OnTowerAttack, "PierceRamp", 0.12f), state), args);
            new SnipeBehavior().OnTrigger(new RuleContext(Rule(12, RuleTrigger.OnTowerAttack, "Snipe", 0.40f), state), args);
            new MultikillBehavior().OnTrigger(new RuleContext(Rule(19, RuleTrigger.OnTowerAttack, "Multikill", 0.05f), state), args);
            new CurseBehavior().OnTrigger(new RuleContext(Rule(20, RuleTrigger.OnTowerAttack, "Curse", 1.20f), state), args);
            new EmberBehavior().OnTrigger(new RuleContext(Rule(15, RuleTrigger.OnTowerAttack, "Ember", 0.05f, 3f), state), args);

            Assert.That(frame.DamageMultiplier, Is.EqualTo(1.24f * 1.20f * 1.15f * 1.20f).Within(0.0001f));
            Assert.That(frame.EmberDamageRatio, Is.EqualTo(0.05f).Within(0.0001f));
            Assert.That(frame.EmberDuration, Is.EqualTo(3f).Within(0.0001f));
            Assert.That(frame.EmberRuleId, Is.EqualTo(15));
        }

        [Test]
        public void RuleDotsTickFromCentralRuntimeAndExpire()
        {
            var state = new RuleRuntimeState();
            var processor = new CountingDotProcessor();
            state.ApplyOrRefreshDot(new RuleDotState
            {
                RuleId = 15,
                SourceTowerId = 2,
                TargetId = 9,
                TickDamage = 4f,
                RemainingDuration = 3f,
                TickInterval = 1f,
                TimeUntilTick = 1f
            });

            state.AdvanceDots(1f, processor);
            state.AdvanceDots(2f, processor);

            Assert.That(processor.TickCount, Is.EqualTo(3));
            Assert.That(processor.TotalDamage, Is.EqualTo(12f).Within(0.0001f));
            Assert.That(state.HasDot(9), Is.False);
        }

        [Test]
        public void WarmedS1DispatchPathAllocatesZeroManagedBytes()
        {
            var dispatcher = new RuleEffectDispatcher();
            dispatcher.Reindex(new[] { Rule(3, RuleTrigger.OnTowerAttack, "ComboRamp", 0.02f, 15f, 15) });
            var frame = new RuleAttackFrame();
            var args = new RuleTriggerArgs(sourceId: 1, targetId: 2, attackFrame: frame);
            dispatcher.FireTrigger(RuleTrigger.OnTowerAttack, args);

            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 1000; i++)
            {
                frame.Reset();
                dispatcher.FireTrigger(RuleTrigger.OnTowerAttack, args);
            }
            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.That(allocated, Is.Zero);
        }

        [Test]
        public void S2T1RegistryImplementsFourteenBoardEconomyBehaviorsAndLeavesThriftyMerchantBlocked()
        {
            var keys = new[]
            {
                "LuckyHand", "MergeMastery", "MassProduce", "CloneCat", "GoldenHand", "BoardTranscend",
                "KillStreak", "FireSale", "MidasTouch", "AssetHolder", "GoldShield", "Spender", "RichGuard", "Alchemy"
            };

            Assert.That(keys.Length, Is.EqualTo(14));
            for (var i = 0; i < keys.Length; i++)
            {
                Assert.That(RuleBehaviorRegistry.IsImplemented(keys[i]), Is.True, keys[i]);
            }
            Assert.That(RuleBehaviorRegistry.IsImplemented("ThriftyMerchant"), Is.False);
        }

        [Test]
        public void S2T2AllCsvBehaviorKeysRemainRegistered()
        {
            var table = LoadRuleCsv();
            var behaviorIndex = table.HeaderIndex("BehaviorKey");
            for (var i = 0; i < table.Rows.Count; i++)
            {
                var key = Cell(table.Rows[i], behaviorIndex);
                if (!string.IsNullOrEmpty(key))
                {
                    Assert.That(RuleBehaviorRegistry.Contains(key), Is.True, key);
                }
            }
        }

        [Test]
        public void S2T3GoldSpentFiresOnlyAfterSuccessfulPositiveSpendAndAfterChanged()
        {
            var gameObject = new GameObject("S2_GoldSpent_Test");
            var rules = gameObject.AddComponent<RuleDraftSystem>();
            var economy = gameObject.AddComponent<EconomySystem>();
            try
            {
                ReindexForTest(rules, Rule(59, RuleTrigger.OnGoldSpent, "Spender", 0.05f, 100f));
                economy.Configure(rules);
                economy.ResetRun();
                var changedCalls = 0;
                var pendingAtChanged = -1f;
                Action changed = () =>
                {
                    changedCalls++;
                    pendingAtChanged = rules.RuntimeState.Get(59).Value;
                };
                EconomySystem.Changed += changed;
                try
                {
                    Assert.That(economy.TrySpendGold(10), Is.True);
                    Assert.That(changedCalls, Is.EqualTo(1));
                    Assert.That(pendingAtChanged, Is.Zero);
                    Assert.That(rules.RuntimeState.Get(59).Value, Is.EqualTo(0.005f).Within(0.000001f));

                    Assert.That(economy.TrySpendGold(1000), Is.False);
                    Assert.That(changedCalls, Is.EqualTo(1));
                    economy.AddGold(10);
                    Assert.That(changedCalls, Is.EqualTo(2));
                    Assert.That(rules.RuntimeState.Get(59).Value, Is.EqualTo(0.005f).Within(0.000001f));
                }
                finally
                {
                    EconomySystem.Changed -= changed;
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void S2T4MergeMasteryCapsAtThirtyWhileBoardTranscendKeepsGrowing()
        {
            var dispatcher = new RuleEffectDispatcher();
            dispatcher.Reindex(new[]
            {
                Rule(25, RuleTrigger.OnMerge, "MergeMastery", 1.05f, 0f, 30),
                Rule(29, RuleTrigger.OnMerge, "BoardTranscend", 1.02f)
            });
            var frame = new RuleMergeFrame();
            var args = new RuleTriggerArgs(targetId: 7, mergeFrame: frame);
            for (var i = 0; i < 35; i++)
            {
                frame.Reset();
                dispatcher.FireTrigger(RuleTrigger.OnMerge, args);
            }

            Assert.That(dispatcher.RuntimeState.Get(RuleRuntimeScope.Tower, 25, 7).StackCount, Is.EqualTo(30));
            Assert.That(dispatcher.RuntimeState.Get(29).StackCount, Is.EqualTo(35));
        }

        [Test]
        public void S2T5MassProduceAndFireSaleMultiplyAndResetIndependently()
        {
            var dispatcher = new RuleEffectDispatcher();
            dispatcher.Reindex(new[]
            {
                Rule(26, RuleTrigger.OnTowerRoll, "MassProduce", 0.03f),
                Rule(55, RuleTrigger.Passive, "FireSale", 0.40f, 0.20f)
            });
            dispatcher.RuntimeState.EndWave();
            var frame = new RuleTowerRollFrame();
            frame.Reset(1);
            dispatcher.FireTrigger(RuleTrigger.OnTowerRoll, new RuleTriggerArgs(towerRollFrame: frame));

            var mods = RuleMods.Identity();
            dispatcher.ContributeMods(ref mods);
            Assert.That(mods.TowerRollCostMultiplier, Is.EqualTo(0.97f * 0.80f).Within(0.0001f));

            dispatcher.RuntimeState.NotifyTowerRolled();
            mods = RuleMods.Identity();
            dispatcher.ContributeMods(ref mods);
            Assert.That(mods.TowerRollCostMultiplier, Is.EqualTo(0.97f).Within(0.0001f));

            dispatcher.RuntimeState.EndWave();
            mods = RuleMods.Identity();
            dispatcher.ContributeMods(ref mods);
            Assert.That(mods.TowerRollCostMultiplier, Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void FireSaleChargesOverTwoWavesCapsAndResetsOnTowerRoll()
        {
            var dispatcher = new RuleEffectDispatcher();
            dispatcher.Reindex(new[]
            {
                Rule(55, RuleTrigger.Passive, "FireSale", 0.40f, 0.20f)
            });

            dispatcher.RuntimeState.EndWave();
            var mods = RuleMods.Identity();
            dispatcher.ContributeMods(ref mods);
            Assert.That(mods.TowerRollCostMultiplier, Is.EqualTo(0.80f).Within(0.0001f));

            dispatcher.RuntimeState.EndWave();
            mods = RuleMods.Identity();
            dispatcher.ContributeMods(ref mods);
            Assert.That(mods.TowerRollCostMultiplier, Is.EqualTo(0.60f).Within(0.0001f));

            dispatcher.RuntimeState.EndWave();
            mods = RuleMods.Identity();
            dispatcher.ContributeMods(ref mods);
            Assert.That(mods.TowerRollCostMultiplier, Is.EqualTo(0.60f).Within(0.0001f));

            dispatcher.RuntimeState.NotifyTowerRolled();
            mods = RuleMods.Identity();
            dispatcher.ContributeMods(ref mods);
            Assert.That(mods.TowerRollCostMultiplier, Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void S2T6LuckyAndGoldenHandTakeHigherResultWithoutDoublePromotion()
        {
            var dispatcher = new RuleEffectDispatcher();
            dispatcher.Reindex(new[]
            {
                Rule(24, RuleTrigger.OnTowerRoll, "LuckyHand", 1f),
                Rule(28, RuleTrigger.OnTowerRoll, "GoldenHand", 1f)
            });
            var frame = new RuleTowerRollFrame();
            frame.Reset(1);
            dispatcher.FireTrigger(RuleTrigger.OnTowerRoll, new RuleTriggerArgs(towerRollFrame: frame));
            Assert.That(frame.ResultLevel, Is.EqualTo(2));
        }

        [Test]
        public void S2T7SpenderPromotesOnNextWaveAndClearsAtWaveEnd()
        {
            var dispatcher = new RuleEffectDispatcher();
            dispatcher.Reindex(new[] { Rule(59, RuleTrigger.OnGoldSpent, "Spender", 0.05f, 100f) });
            dispatcher.FireTrigger(RuleTrigger.OnGoldSpent, new RuleTriggerArgs(amount: 200));

            var mods = RuleMods.Identity();
            dispatcher.ContributeMods(ref mods);
            Assert.That(mods.TowerDamageMultiplier, Is.EqualTo(1f));

            dispatcher.RuntimeState.BeginWave();
            mods = RuleMods.Identity();
            dispatcher.ContributeMods(ref mods);
            Assert.That(mods.TowerDamageMultiplier, Is.EqualTo(1.10f).Within(0.0001f));

            dispatcher.RuntimeState.EndWave();
            mods = RuleMods.Identity();
            dispatcher.ContributeMods(ref mods);
            Assert.That(mods.TowerDamageMultiplier, Is.EqualTo(1f));
        }

        [Test]
        public void S2T8GoldShieldAndRichGuardHonorThousandGoldBoundaries()
        {
            var dispatcher = new RuleEffectDispatcher();
            dispatcher.Reindex(new[]
            {
                Rule(58, RuleTrigger.Passive, "GoldShield", 0.02f, 1000f),
                Rule(60, RuleTrigger.Passive, "RichGuard", 0.03f, 1000f)
            });
            var goldValues = new[] { 999, 1000, 1999, 2000 };
            var groups = new[] { 0, 1, 1, 2 };
            for (var i = 0; i < goldValues.Length; i++)
            {
                dispatcher.RuntimeState.UpdateGold(goldValues[i]);
                var mods = RuleMods.Identity();
                dispatcher.ContributeMods(ref mods);
                Assert.That(mods.LeakDamageMultiplier, Is.EqualTo(1f - groups[i] * 0.02f).Within(0.0001f));
                Assert.That(mods.TowerDamageMultiplier, Is.EqualTo(1f + groups[i] * 0.03f).Within(0.0001f));
            }
        }

        [Test]
        public void S2T9ProbabilityHandlersAreDeterministicWithFixedSeed()
        {
            var first = RunProbabilitySequence(71823);
            var second = RunProbabilitySequence(71823);
            Assert.That(second, Is.EqualTo(first));
        }

        [Test]
        public void S2T10ConfirmedDataAndUnlimitedEconomyPathsKeepGrowing()
        {
            var table = LoadRuleCsv();
            var valueIndex = table.HeaderIndex("EffectValue");
            var paramIndex = table.HeaderIndex("EffectParam");
            var maxStacksIndex = table.HeaderIndex("MaxStacks");
            Assert.That(Cell(table.RowById(56), valueIndex), Is.EqualTo("0.05"));
            Assert.That(Cell(table.RowById(54), paramIndex), Is.EqualTo("2.0"));
            Assert.That(Cell(table.RowById(54), maxStacksIndex), Is.EqualTo("5"));
            Assert.That(Cell(table.RowById(56), paramIndex), Is.EqualTo("5"));
            Assert.That(Cell(table.RowById(61), valueIndex), Is.EqualTo("0.01"));
            Assert.That(Cell(table.RowById(61), paramIndex), Is.EqualTo("100"));

            var fallback = RuleDraftSystem.CreateDefaultRules();
            Assert.That(FindRule(fallback, 54).EffectParam, Is.EqualTo(2f));
            Assert.That(FindRule(fallback, 54).MaxStacks, Is.EqualTo(5));
            Assert.That(FindRule(fallback, 56).EffectValue, Is.EqualTo(0.05f));
            Assert.That(FindRule(fallback, 56).EffectParam, Is.EqualTo(5f));
            Assert.That(FindRule(fallback, 61).EffectValue, Is.EqualTo(0.01f));
            Assert.That(FindRule(fallback, 61).EffectParam, Is.EqualTo(100f));

            var state = new RuleRuntimeState();
            var kill = new KillStreakBehavior();
            var killRule = Rule(54, RuleTrigger.OnEnemyKilled, "KillStreak", 0.10f, 2f);
            for (var i = 0; i < 100; i++)
            {
                kill.OnTrigger(new RuleContext(killRule, state), new RuleTriggerArgs(time: i));
            }
            var mods = RuleMods.Identity();
            kill.ContributeMods(new RuleContext(killRule, state), ref mods);
            Assert.That(mods.KillRewardMultiplier, Is.GreaterThan(5f));

            var economyFrame = new RuleEconomyFrame();
            new AssetHolderBehavior().OnTrigger(
                new RuleContext(Rule(57, RuleTrigger.OnWaveClear, "AssetHolder", 0.10f), state),
                new RuleTriggerArgs(gold: 1000000, economyFrame: economyFrame));
            Assert.That(economyFrame.GoldReward, Is.EqualTo(100000));

            state.UpdateGold(100000);
            mods = RuleMods.Identity();
            new GoldShieldBehavior().ContributeMods(
                new RuleContext(Rule(58, RuleTrigger.Passive, "GoldShield", 0.02f, 1000f), state), ref mods);
            Assert.That(mods.LeakDamageMultiplier, Is.LessThan(0f));

            var alchemyRule = Rule(61, RuleTrigger.OnPayout, "Alchemy", 0.01f, 100f);
            new AlchemyBehavior().OnTrigger(new RuleContext(alchemyRule, state), new RuleTriggerArgs(amount: -100000));
            mods = RuleMods.Identity();
            new AlchemyBehavior().ContributeMods(new RuleContext(alchemyRule, state), ref mods);
            Assert.That(mods.TowerDamageMultiplier, Is.GreaterThan(10f));
        }

        [Test]
        public void WarmedS2FiveNewTriggerPathsAllocateZeroManagedBytes()
        {
            var dispatcher = new RuleEffectDispatcher();
            dispatcher.Reindex(new[]
            {
                Rule(26, RuleTrigger.OnTowerRoll, "MassProduce", 0.03f),
                Rule(29, RuleTrigger.OnMerge, "BoardTranscend", 1.02f),
                Rule(57, RuleTrigger.OnWaveClear, "AssetHolder", 0.10f),
                Rule(59, RuleTrigger.OnGoldSpent, "Spender", 0.05f, 100f),
                Rule(61, RuleTrigger.OnPayout, "Alchemy", 0.01f, 100f)
            });
            var rollFrame = new RuleTowerRollFrame();
            var mergeFrame = new RuleMergeFrame();
            var economyFrame = new RuleEconomyFrame();
            rollFrame.Reset(1);
            dispatcher.FireTrigger(RuleTrigger.OnTowerRoll, new RuleTriggerArgs(towerRollFrame: rollFrame));
            dispatcher.FireTrigger(RuleTrigger.OnMerge, new RuleTriggerArgs(targetId: 1, mergeFrame: mergeFrame));
            dispatcher.FireTrigger(RuleTrigger.OnWaveClear, new RuleTriggerArgs(gold: 100, economyFrame: economyFrame));
            dispatcher.FireTrigger(RuleTrigger.OnGoldSpent, new RuleTriggerArgs(amount: 100));
            dispatcher.FireTrigger(RuleTrigger.OnPayout, new RuleTriggerArgs(amount: -100));

            var rollArgs = new RuleTriggerArgs(towerRollFrame: rollFrame);
            var mergeArgs = new RuleTriggerArgs(targetId: 1, mergeFrame: mergeFrame);
            var clearArgs = new RuleTriggerArgs(gold: 100, economyFrame: economyFrame);
            var spendArgs = new RuleTriggerArgs(amount: 100);
            var payoutArgs = new RuleTriggerArgs(amount: -100);
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 1000; i++)
            {
                rollFrame.Reset(1);
                mergeFrame.Reset();
                economyFrame.Reset();
                dispatcher.FireTrigger(RuleTrigger.OnTowerRoll, rollArgs);
                dispatcher.FireTrigger(RuleTrigger.OnMerge, mergeArgs);
                dispatcher.FireTrigger(RuleTrigger.OnWaveClear, clearArgs);
                dispatcher.FireTrigger(RuleTrigger.OnGoldSpent, spendArgs);
                dispatcher.FireTrigger(RuleTrigger.OnPayout, payoutArgs);
            }
            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(allocated, Is.Zero);
        }

        [Test]
        public void S3T1RegistersThirteenHandlersAndKeepsColdSnapBlocked()
        {
            var implemented = new[]
            {
                "EmberDie", "GoldPip", "DiceBless", "BurstDie", "DiceStorm", "Bonanza", "JackpotDie",
                "HandGrade", "SixLover", "StraightReward", "TripleScale", "YachtMania", "PerfectHand"
            };
            Assert.That(implemented.Length, Is.EqualTo(13));
            for (var i = 0; i < implemented.Length; i++)
            {
                Assert.That(RuleBehaviorRegistry.IsImplemented(implemented[i]), Is.True, implemented[i]);
            }
            Assert.That(RuleBehaviorRegistry.IsImplemented("ColdSnap"), Is.False);
        }

        [Test]
        public void S3T2EveryCsvBehaviorKeyRemainsRegistered()
        {
            var table = LoadRuleCsv();
            var behavior = table.HeaderIndex("BehaviorKey");
            for (var i = 0; i < table.Rows.Count; i++)
            {
                var key = Cell(table.Rows[i], behavior);
                if (!string.IsNullOrEmpty(key)) Assert.That(RuleBehaviorRegistry.Contains(key), Is.True, key);
            }
        }

        [Test]
        public void S3T3OnDiceRollFiresOnlyAtConfirmedSettlement()
        {
            var go = new GameObject("S3T3");
            var gamble = go.AddComponent<YahtzeeGambleSystem>();
            var rules = go.AddComponent<RuleDraftSystem>();
            var telCount = 0;
            Action<RuleTelSignal> listener = signal => { if (signal.RuleId == 36) telCount++; };
            RuleEffectDispatcher.OnRuleTel += listener;
            try
            {
                ReindexForTest(rules, Rule(36, RuleTrigger.OnDiceRoll, "Bonanza", 0.01f, telKind: TelKind.Gold));
                gamble.BeginManualRoll();
                Assert.That(telCount, Is.Zero);
                gamble.RerollManual(new[] { false, false, false, false, false });
                Assert.That(telCount, Is.Zero);
                Assert.That(gamble.DebugForceDiceFaces(6, 6, 6, 6, 6), Is.True);
                var result = gamble.ResolveManual(100, null, null, rules, 1, 20, 50);
                Assert.That(result, Is.Not.Null);
                Assert.That(telCount, Is.EqualTo(1));
                Assert.That(result.RuleGoldReward, Is.EqualTo(30));
            }
            finally
            {
                RuleEffectDispatcher.OnRuleTel -= listener;
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void S3T4PerfectHandUsesDocumentRankLadderAndKeepsYahtzeeAtSeven()
        {
            var go = new GameObject("S3T4");
            var gamble = go.AddComponent<YahtzeeGambleSystem>();
            var rules = go.AddComponent<RuleDraftSystem>();
            try
            {
                ReindexForTest(rules, Rule(45, RuleTrigger.OnDiceRoll, "PerfectHand", 1f, telKind: TelKind.Payout));
                Assert.That(gamble.DebugForceDiceFaces(6, 6, 6, 6, 5), Is.True);
                var upgraded = gamble.ResolveManual(100, null, null, rules);
                Assert.That(upgraded.Rank, Is.EqualTo(YahtzeeRank.Straight));
                Assert.That(upgraded.Payout, Is.EqualTo(220));

                Assert.That(gamble.DebugForceDiceFaces(6, 6, 6, 6, 6), Is.True);
                var capped = gamble.ResolveManual(100, null, null, rules);
                Assert.That(capped.Rank, Is.EqualTo(YahtzeeRank.Yahtzee));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void S3T5PerfectHandPromotesStraightAndArmsDiceStorm()
        {
            var go = new GameObject("S3T5");
            var gamble = go.AddComponent<YahtzeeGambleSystem>();
            var rules = go.AddComponent<RuleDraftSystem>();
            try
            {
                var storm = Rule(35, RuleTrigger.OnDiceRoll, "DiceStorm", 0.5f, 0.5f, condition: RuleCondition.HandTierIs, conditionParam: (float)YahtzeeRank.Yahtzee, telKind: TelKind.Burst);
                ReindexForTest(rules, storm, Rule(45, RuleTrigger.OnDiceRoll, "PerfectHand", 1f, telKind: TelKind.Payout));
                gamble.DebugForceDiceFaces(1, 2, 3, 4, 5);
                var result = gamble.ResolveManual(100, null, null, rules);
                Assert.That(result.Rank, Is.EqualTo(YahtzeeRank.Yahtzee));
                Assert.That(rules.RuntimeState.Get(35).Value, Is.EqualTo(0.5f).Within(0.0001f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void S3T6ReservationsPromoteConsumeAndExpireAtTheirSpecifiedLifetimes()
        {
            var dispatcher = new RuleEffectDispatcher();
            dispatcher.Reindex(new[]
            {
                Rule(30, RuleTrigger.OnDiceRoll, "EmberDie", 0.05f, 6f, telKind: TelKind.Status),
                Rule(32, RuleTrigger.OnDiceRoll, "DiceBless", 0.02f, telKind: TelKind.Empower),
                Rule(33, RuleTrigger.OnDiceRoll, "BurstDie", 0.06f, 6f, telKind: TelKind.Burst),
                Rule(35, RuleTrigger.OnDiceRoll, "DiceStorm", 0.5f, 0.5f, condition: RuleCondition.HandTierIs, conditionParam: (float)YahtzeeRank.Yahtzee, telKind: TelKind.Burst),
                Rule(37, RuleTrigger.OnDiceRoll, "JackpotDie", 1f, condition: RuleCondition.HandTierAtLeast, conditionParam: (float)YahtzeeRank.Triple, telKind: TelKind.Spawn)
            });
            var diceFrame = new RuleDiceRollFrame();
            diceFrame.Reset(7, 100, 20, 50, 3f);
            var dice = new[] { 6, 6, 6, 6, 6 };
            dispatcher.FireDiceRoll(new RuleTriggerArgs(handTier: 7, dice: dice, diceRollFrame: diceFrame));
            Assert.That(dispatcher.RuntimeState.Get(30).ActiveValue, Is.Zero);
            Assert.That(dispatcher.RuntimeState.Get(33).Value, Is.GreaterThan(0f));

            dispatcher.RuntimeState.BeginWave();
            var go = new GameObject("S3Wave");
            var wave = go.AddComponent<WaveSystem>();
            try
            {
                var waveFrame = new RuleWaveFrame();
                waveFrame.Reset(wave, 0f);
                dispatcher.FireWaveStart(waveFrame);
                Assert.That(dispatcher.RuntimeState.Get(30).ActiveValue, Is.GreaterThan(0f));
                Assert.That(dispatcher.RuntimeState.Get(32).ActiveValue, Is.GreaterThan(0f));
                Assert.That(dispatcher.RuntimeState.Get(33).ActiveValue, Is.Zero);
                Assert.That(dispatcher.RuntimeState.Get(37).ActiveValue, Is.Zero);
                Assert.That(waveFrame.FreeTowerCount, Is.EqualTo(3));

                waveFrame.Reset(wave, 0.49f);
                dispatcher.FireWaveProgress(waveFrame);
                Assert.That(dispatcher.RuntimeState.Get(35).ActiveValue, Is.EqualTo(0.5f).Within(0.0001f));
                waveFrame.Reset(wave, 0.5f);
                dispatcher.FireWaveProgress(waveFrame);
                Assert.That(dispatcher.RuntimeState.Get(35).ActiveValue, Is.Zero);

                dispatcher.RuntimeState.EndWave();
                Assert.That(dispatcher.RuntimeState.Get(30).ActiveValue, Is.Zero);
                Assert.That(dispatcher.RuntimeState.Get(32).ActiveValue, Is.Zero);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void S3T7FreeTowerCostsNoGoldAndFullBoardDeliveryIsDeferred()
        {
            var go = new GameObject("S3T7");
            var board = go.AddComponent<MergeBoard>();
            var economy = go.AddComponent<EconomySystem>();
            var manager = go.AddComponent<GameLoopManager>();
            try
            {
                SetPrivate(board, "width", 1);
                SetPrivate(board, "depth", 1);
                board.Configure(new[]
                {
                    new TowerDefinition { Faction = TowerFaction.Alley, Color = Color.white },
                    new TowerDefinition { Faction = TowerFaction.Sniper, Color = Color.white },
                    new TowerDefinition { Faction = TowerFaction.Witch, Color = Color.white }
                }, null);
                economy.ResetRun();
                var gold = economy.Gold;
                Assert.That(board.RollRandomTowerAtLevel(1), Is.True);
                Assert.That(economy.Gold, Is.EqualTo(gold));
                Assert.That(board.RollRandomTowerAtLevel(1), Is.False);

                SetPrivate(manager, "board", board);
                typeof(GameLoopManager).GetMethod("QueueFreeTowers", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(manager, new object[] { 1 });
                Assert.That((int)GetPrivate(manager, "deferredFreeTowerCount"), Is.EqualTo(1));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void S3T8GoldFaucetsAndPayoutsUseCsvCoefficientsWithoutCaps()
        {
            var diceFrame = new RuleDiceRollFrame();
            diceFrame.Reset(7, 100, 20, 50, 3f);
            var state = new RuleRuntimeState();
            new GoldPipBehavior().OnTrigger(
                new RuleContext(Rule(31, RuleTrigger.OnDiceRoll, "GoldPip", 1f, 1f, telKind: TelKind.Gold), state),
                new RuleTriggerArgs(dice: new[] { 1, 1, 4, 5, 6 }, diceRollFrame: diceFrame));
            new BonanzaBehavior().OnTrigger(
                new RuleContext(Rule(36, RuleTrigger.OnDiceRoll, "Bonanza", 0.01f, telKind: TelKind.Gold), state),
                new RuleTriggerArgs(dice: new[] { 6, 6, 6, 6, 6 }, diceRollFrame: diceFrame));
            new StraightRewardBehavior().OnTrigger(
                new RuleContext(Rule(41, RuleTrigger.OnDiceRoll, "StraightReward", 2f, 1f, telKind: TelKind.Spawn), state),
                new RuleTriggerArgs(diceRollFrame: diceFrame));
            Assert.That(diceFrame.GoldReward, Is.EqualTo(72));
            Assert.That(diceFrame.FreeTowerCount, Is.EqualTo(1));

            var payout = new RulePayoutFrame();
            payout.Reset(true, 50);
            new HandGradeBehavior().OnTrigger(
                new RuleContext(Rule(38, RuleTrigger.OnPayout, "HandGrade", 0.02f, telKind: TelKind.Gold), state),
                new RuleTriggerArgs(handTier: 7, amount: 100, payoutFrame: payout));
            new YachtManiaBehavior().OnTrigger(
                new RuleContext(Rule(44, RuleTrigger.OnPayout, "YachtMania", 3f, 1f, telKind: TelKind.Payout), state),
                new RuleTriggerArgs(handTier: 7, payoutFrame: payout));
            Assert.That(payout.GoldReward, Is.EqualTo(64));
            Assert.That(payout.PayoutBonusSum, Is.EqualTo(2f));

            var source = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts/ChaosDice/Core/RuleBehaviors.Yacht.cs"));
            var start = source.IndexOf("internal static class DiceRuleMath", StringComparison.Ordinal);
            var s3 = source.Substring(start);
            Assert.That(s3, Does.Not.Contain("Mathf.Clamp"));
            Assert.That(s3, Does.Not.Contain("Mathf.Min"));
            Assert.That(s3, Does.Not.Contain("Mathf.Max"));
        }

        [Test]
        public void S3T9FixedInputsProduceIdenticalResults()
        {
            var first = ResolveBonanzaWithSeed(9127);
            var second = ResolveBonanzaWithSeed(9127);
            Assert.That(second, Is.EqualTo(first));
        }

        [Test]
        public void S3T10NoneTelPublishesNothingAndAllocatesZeroBytes()
        {
            var count = 0;
            Action<RuleTelSignal> listener = signal => count++;
            RuleEffectDispatcher.OnRuleTel += listener;
            try
            {
                var context = new RuleContext(new RuleDefinition { RuleId = 32, TelKind = TelKind.None }, new RuleRuntimeState());
                context.EmitTel(Vector2.zero, 30f);
                var before = GC.GetAllocatedBytesForCurrentThread();
                for (var i = 0; i < 1000; i++) context.EmitTel(Vector2.zero, 30f);
                var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
                Assert.That(count, Is.Zero);
                Assert.That(allocated, Is.Zero);
            }
            finally
            {
                RuleEffectDispatcher.OnRuleTel -= listener;
            }
        }

        [Test]
        public void S3T11CsvOwnsAllTwentyThreeTelAssignmentsAndHandlersDoNotSelectKinds()
        {
            var expected = new Dictionary<int, string>
            {
                { 30, "Status" }, { 31, "Gold" }, { 32, "Empower" }, { 33, "Burst" }, { 35, "Burst" },
                { 36, "Gold" }, { 37, "Spawn" }, { 38, "Gold" }, { 39, "Payout" }, { 41, "Spawn" },
                { 42, "Payout" }, { 44, "Payout" }, { 45, "Payout" },
                { 46, "Payout" }, { 47, "Payout" }, { 48, "Payout" }, { 51, "Payout" },
                { 52, "Payout" }, { 64, "Payout" }, { 66, "Gold" }, { 69, "Gold" },
                { 70, "Status" }, { 72, "Guard" }
            };
            var table = LoadRuleCsv();
            var idIndex = table.HeaderIndex("RuleId");
            var telIndex = table.HeaderIndex("TelKind");
            var assigned = 0;
            for (var i = 0; i < table.Rows.Count; i++)
            {
                var id = int.Parse(Cell(table.Rows[i], idIndex));
                string kind;
                expected.TryGetValue(id, out kind);
                Assert.That(Cell(table.Rows[i], telIndex), Is.EqualTo(kind ?? "None"), "RuleId " + id);
                if (kind != null) assigned++;
            }
            Assert.That(assigned, Is.EqualTo(23));

            var source = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts/ChaosDice/Core/RuleBehaviors.Yacht.cs"));
            var start = source.IndexOf("internal static class DiceRuleMath", StringComparison.Ordinal);
            var s3 = source.Substring(start);
            Assert.That(s3, Does.Not.Contain("TelKind."));
            Assert.That(s3, Does.Not.Contain("RuleId =="));
            Assert.That(s3, Does.Not.Contain("switch (context.Rule.RuleId)"));
        }

        [Test]
        public void S3T12TelWithNoSubscribersIsSafeAndOnDiceRollAllocatesZero()
        {
            var context = new RuleContext(new RuleDefinition { RuleId = 36, TelKind = TelKind.Gold }, new RuleRuntimeState());
            Assert.DoesNotThrow(() => context.EmitTel(Vector2.zero, 30f));

            var dispatcher = new RuleEffectDispatcher();
            dispatcher.Reindex(new[] { Rule(31, RuleTrigger.OnDiceRoll, "GoldPip", 1f, 1f, telKind: TelKind.None) });
            var frame = new RuleDiceRollFrame();
            frame.Reset(0, 100, 20, 50, 3f);
            var args = new RuleTriggerArgs(dice: new[] { 1, 2, 3, 4, 5 }, diceRollFrame: frame);
            dispatcher.FireDiceRoll(args);
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 1000; i++) dispatcher.FireDiceRoll(args);
            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(allocated, Is.Zero);
        }

        [Test]
        public void S4T1RegistersAllFifteenEffectsAndKeepsDeferredDefenseBlocked()
        {
            var implemented = new[]
            {
                "Jackpot", "BossBet", "JackpotHunt", "WinStreak", "Interest", "OpeningJackpot",
                "MegaJackpot", "JackpotRush", "HighRoller", "Martingale", "AllInReward", "Brink",
                "FlawlessSeal", "TauntWall", "UndyingCore"
            };
            Assert.That(implemented.Length, Is.EqualTo(15));
            for (var i = 0; i < implemented.Length; i++)
            {
                Assert.That(RuleBehaviorRegistry.IsImplemented(implemented[i]), Is.True, implemented[i]);
            }

            Assert.That(RuleBehaviorRegistry.IsImplemented("SpikeField"), Is.False);
            Assert.That(RuleBehaviorRegistry.IsImplemented("LastRoar"), Is.False);
            Assert.That(RuleBehaviorRegistry.IsImplemented("ColdSnap"), Is.False);
        }

        [Test]
        public void S4T2DeterministicPayoutContributionsComposeAdditivelyWithoutCap()
        {
            var dispatcher = new RuleEffectDispatcher();
            dispatcher.Reindex(new[]
            {
                Rule(48, RuleTrigger.OnPayout, "JackpotHunt", 3f, condition: RuleCondition.HandTierAtLeast, conditionParam: (float)YahtzeeRank.FourOfAKind),
                Rule(53, RuleTrigger.OnPayout, "JackpotRush", 0.5f),
                Rule(62, RuleTrigger.OnPayout, "HighRoller", 1.2f, condition: RuleCondition.StakeRatioAtLeast, conditionParam: 0.5f),
                Rule(65, RuleTrigger.OnPayout, "AllInReward", 2f, condition: RuleCondition.StakeRatioAtLeast, conditionParam: 1f)
            });
            var frame = new RulePayoutFrame();
            frame.Reset(true);
            dispatcher.FirePayoutSettlement(new RuleTriggerArgs(handTier: (int)YahtzeeRank.FourOfAKind, stakeRatio: 1f, payoutFrame: frame));
            Assert.That(frame.PayoutBonusSum, Is.EqualTo(3.7f).Within(0.0001f));

            var rushOnly = new RulePayoutFrame();
            rushOnly.Reset(true);
            new JackpotRushBehavior().OnTrigger(
                new RuleContext(Rule(53, RuleTrigger.OnPayout, "JackpotRush", 0.5f), new RuleRuntimeState()),
                new RuleTriggerArgs(stakeRatio: 0.4f, payoutFrame: rushOnly));
            Assert.That(rushOnly.PayoutBonusSum, Is.EqualTo(0.2f).Within(0.0001f));

            var go = new GameObject("S4AdditivePayout");
            var rules = go.AddComponent<RuleDraftSystem>();
            try
            {
                ReindexForTest(rules, Rule(48, RuleTrigger.OnPayout, "JackpotHunt", 3f, condition: RuleCondition.HandTierAtLeast, conditionParam: (float)YahtzeeRank.FourOfAKind));
                var result = new GambleResult { Rank = YahtzeeRank.FourOfAKind, Stake = 100, Payout = 100 };
                rules.ApplyGambleSettlement(result);
                Assert.That(result.Payout, Is.EqualTo(300));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void S4T3SpikeChannelsUseIndependentFrameRolls()
        {
            var state = new RuleRuntimeState();
            var frame = new RulePayoutFrame();
            frame.Reset(false);
            ((float[])GetPrivate(frame, "rolls"))[46] = 0.02f;
            ((float[])GetPrivate(frame, "rolls"))[52] = 0.02f;
            var args = new RuleTriggerArgs(payoutFrame: frame);
            new JackpotBehavior().OnTrigger(new RuleContext(Rule(46, RuleTrigger.OnPayout, "Jackpot", 2f, 0.1f), state), args);
            new MegaJackpotBehavior().OnTrigger(new RuleContext(Rule(52, RuleTrigger.OnPayout, "MegaJackpot", 10f, 0.03f), state), args);
            Assert.That(frame.SpikeMultiplier, Is.EqualTo(20f));
            Assert.That(frame.PayoutBonusSum, Is.Zero);
        }

        [Test]
        public void S4T4WinStreakMigratesToRuntimeStateAndPreviewDoesNotCommit()
        {
            var state = new RuleRuntimeState();
            var behavior = new WinStreakBehavior();
            var context = new RuleContext(Rule(49, RuleTrigger.OnPayout, "WinStreak", 0.1f, 5f, 5), state);

            for (var i = 0; i < 6; i++)
            {
                var frame = new RulePayoutFrame();
                frame.Reset(true);
                behavior.OnTrigger(context, new RuleTriggerArgs(amount: 10, commitState: true, payoutFrame: frame));
                Assert.That(frame.PayoutBonusSum, Is.EqualTo(0.1f * Mathf.Min(i + 1, 5)).Within(0.0001f));
            }
            Assert.That(state.Get(49).StackCount, Is.EqualTo(5));

            var preview = new RulePayoutFrame();
            preview.Reset(true);
            behavior.OnTrigger(context, new RuleTriggerArgs(amount: -10, commitState: false, payoutFrame: preview));
            Assert.That(state.Get(49).StackCount, Is.EqualTo(5));
            behavior.OnTrigger(context, new RuleTriggerArgs(amount: -10, commitState: true, payoutFrame: preview));
            Assert.That(state.Get(49).StackCount, Is.Zero);
        }

        [Test]
        public void S4T5OpeningJackpotTriggersOncePerFiveWaveRound()
        {
            var state = new RuleRuntimeState();
            var behavior = new OpeningJackpotBehavior();
            var context = new RuleContext(Rule(51, RuleTrigger.OnPayout, "OpeningJackpot", 1.5f, 5f), state);
            var first = new RulePayoutFrame();
            first.Reset(true);
            behavior.OnTrigger(context, new RuleTriggerArgs(waveIndex: 1, commitState: true, payoutFrame: first));
            Assert.That(first.PayoutBonusSum, Is.EqualTo(0.5f));

            var sameRound = new RulePayoutFrame();
            sameRound.Reset(true);
            behavior.OnTrigger(context, new RuleTriggerArgs(waveIndex: 5, commitState: true, payoutFrame: sameRound));
            Assert.That(sameRound.PayoutBonusSum, Is.Zero);

            var nextRound = new RulePayoutFrame();
            nextRound.Reset(true);
            behavior.OnTrigger(context, new RuleTriggerArgs(waveIndex: 6, commitState: true, payoutFrame: nextRound));
            Assert.That(nextRound.PayoutBonusSum, Is.EqualTo(0.5f));
        }

        [Test]
        public void S4T6MartingaleAppliesOldLossCountThenUpdatesAfterResolution()
        {
            var state = new RuleRuntimeState();
            var behavior = new MartingaleBehavior();
            var context = new RuleContext(Rule(64, RuleTrigger.OnPayout, "Martingale", 0.2f, 3f, 3), state);
            for (var i = 0; i < 4; i++)
            {
                behavior.OnPayoutResolved(context, new RuleTriggerArgs(amount: -1, commitState: true));
            }
            Assert.That(state.Get(64).StackCount, Is.EqualTo(3));

            var frame = new RulePayoutFrame();
            frame.Reset(true);
            behavior.OnTrigger(context, new RuleTriggerArgs(payoutFrame: frame));
            Assert.That(frame.PayoutBonusSum, Is.EqualTo(0.6f).Within(0.0001f));
            behavior.OnPayoutResolved(context, new RuleTriggerArgs(amount: 1, commitState: true));
            Assert.That(state.Get(64).StackCount, Is.Zero);
        }

        [Test]
        public void S4T7DefenseHandlersUseLeakEnemyAndSessionRuntimeState()
        {
            var state = new RuleRuntimeState();
            var flawless = new FlawlessSealBehavior();
            var flawlessContext = new RuleContext(Rule(69, RuleTrigger.OnWaveClear, "FlawlessSeal", 2f), state);
            var economy = new RuleEconomyFrame();
            economy.Reset();
            flawless.OnTrigger(flawlessContext, new RuleTriggerArgs(economyFrame: economy));
            Assert.That(economy.ClearRewardMultiplier, Is.EqualTo(2f));

            state.RegisterLeakDamage(3);
            economy.Reset();
            flawless.OnTrigger(flawlessContext, new RuleTriggerArgs(economyFrame: economy));
            Assert.That(economy.ClearRewardMultiplier, Is.EqualTo(1.25f).Within(0.0001f));

            state.BeginWave();
            Assert.That(state.WaveLeakDamage, Is.Zero);

            var taunt = new TauntWallBehavior();
            taunt.OnEnemyNearBase(new RuleContext(Rule(70, RuleTrigger.Passive, "TauntWall", 1.5f), state), 77, Vector2.zero);
            Assert.That(state.GetEnemyDamageTakenMultiplier(77), Is.EqualTo(1.5f));
            state.RemoveEnemy(77);
            Assert.That(state.GetEnemyDamageTakenMultiplier(77), Is.EqualTo(1f));

            var undyingRule = FindRule(RuleDraftSystem.CreateDefaultRules(), 72);
            Assert.That(undyingRule.EffectParam, Is.EqualTo(0.1f));
            var undying = new UndyingCoreBehavior();
            var undyingContext = new RuleContext(undyingRule, state);
            economy.Reset();
            undying.OnTrigger(undyingContext, new RuleTriggerArgs(economyFrame: economy));
            undying.OnTrigger(undyingContext, new RuleTriggerArgs(economyFrame: economy));
            var mods = RuleMods.Identity();
            undying.ContributeMods(undyingContext, ref mods);
            Assert.That(mods.TowerDamageMultiplier, Is.EqualTo(1.03f * 1.03f).Within(0.0001f));
            Assert.That(economy.BaseRepairPercent, Is.EqualTo(undyingRule.EffectParam * 2f).Within(0.0001f));
            Assert.That(undying.TryPreventLethal(undyingContext, 100, Vector2.zero), Is.True);
            Assert.That(undying.TryPreventLethal(undyingContext, 100, Vector2.zero), Is.False);
        }

        [Test]
        public void S4T8BrinkAndBossBetUseRuleDataAndSettlementBossFlag()
        {
            var dispatcher = new RuleEffectDispatcher();
            dispatcher.Reindex(new[]
            {
                Rule(47, RuleTrigger.OnPayout, "BossBet", 1.5f, telKind: TelKind.Payout, condition: RuleCondition.WaveIsBoss),
                Rule(66, RuleTrigger.OnEnemyKilled, "Brink", 3f, condition: RuleCondition.GoldBelow, conditionParam: 100f)
            });

            var bossFrame = new RulePayoutFrame();
            bossFrame.Reset(true);
            dispatcher.FirePayoutSettlement(new RuleTriggerArgs(isBossWave: true, payoutFrame: bossFrame));
            Assert.That(bossFrame.PayoutBonusSum, Is.EqualTo(0.5f));

            var normalFrame = new RulePayoutFrame();
            normalFrame.Reset(true);
            dispatcher.FirePayoutSettlement(new RuleTriggerArgs(isBossWave: false, payoutFrame: normalFrame));
            Assert.That(normalFrame.PayoutBonusSum, Is.Zero);

            dispatcher.RuntimeState.UpdateGold(100);
            var mods = RuleMods.Identity();
            dispatcher.ContributeMods(ref mods);
            Assert.That(mods.KillRewardMultiplier, Is.EqualTo(3f));

            dispatcher.RuntimeState.UpdateGold(101);
            mods = RuleMods.Identity();
            dispatcher.ContributeMods(ref mods);
            Assert.That(mods.KillRewardMultiplier, Is.EqualTo(1f));

            var go = new GameObject("S4BossBet");
            var rules = go.AddComponent<RuleDraftSystem>();
            try
            {
                ReindexForTest(
                    rules,
                    Rule(47, RuleTrigger.OnPayout, "BossBet", 1.5f, telKind: TelKind.Payout, condition: RuleCondition.WaveIsBoss));

                var boss = new GambleResult { Rank = YahtzeeRank.OnePair, Stake = 100, Payout = 100, RuleWaveIndex = 10 };
                rules.ApplyGambleSettlement(boss);
                Assert.That(boss.Payout, Is.EqualTo(150));

                var normal = new GambleResult { Rank = YahtzeeRank.OnePair, Stake = 100, Payout = 100, RuleWaveIndex = 9 };
                rules.ApplyGambleSettlement(normal);
                Assert.That(normal.Payout, Is.EqualTo(100));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void S4T9AssignedTelKindsPublishAndFiveNoneRulesAllocateZero()
        {
            var table = LoadRuleCsv();
            var telIndex = table.HeaderIndex("TelKind");
            var assignedIds = new[] { 46, 47, 48, 51, 52, 64, 66, 69, 70, 72 };
            var assignedKinds = new[]
            {
                "Payout", "Payout", "Payout", "Payout", "Payout",
                "Payout", "Gold", "Gold", "Status", "Guard"
            };
            for (var i = 0; i < assignedIds.Length; i++)
            {
                Assert.That(Cell(table.RowById(assignedIds[i]), telIndex), Is.EqualTo(assignedKinds[i]), assignedIds[i].ToString());
            }

            var noneIds = new[] { 49, 50, 53, 62, 65 };
            for (var i = 0; i < noneIds.Length; i++)
            {
                Assert.That(Cell(table.RowById(noneIds[i]), telIndex), Is.EqualTo("None"), noneIds[i].ToString());
            }

            var emittedIds = new HashSet<int>();
            Action<RuleTelSignal> listener = signal => emittedIds.Add(signal.RuleId);
            RuleEffectDispatcher.OnRuleTel += listener;
            try
            {
                var state = new RuleRuntimeState();
                var payout = new RulePayoutFrame();
                payout.Reset(true);
                var payoutArgs = new RuleTriggerArgs(isBossWave: true, amount: 1, payoutFrame: payout);
                new JackpotBehavior().OnTrigger(new RuleContext(Rule(46, RuleTrigger.OnPayout, "Jackpot", 2f, 1f, telKind: TelKind.Payout), state), payoutArgs);
                new BossBetBehavior().OnTrigger(new RuleContext(Rule(47, RuleTrigger.OnPayout, "BossBet", 1.5f, telKind: TelKind.Payout), state), payoutArgs);
                new JackpotHuntBehavior().OnTrigger(new RuleContext(Rule(48, RuleTrigger.OnPayout, "JackpotHunt", 3f, telKind: TelKind.Payout), state), payoutArgs);
                new OpeningJackpotBehavior().OnTrigger(new RuleContext(Rule(51, RuleTrigger.OnPayout, "OpeningJackpot", 1.5f, 5f, telKind: TelKind.Payout), state), payoutArgs);
                new MegaJackpotBehavior().OnTrigger(new RuleContext(Rule(52, RuleTrigger.OnPayout, "MegaJackpot", 10f, 1f, telKind: TelKind.Payout), state), payoutArgs);
                state.AddStack(64, 1, 3);
                new MartingaleBehavior().OnTrigger(new RuleContext(Rule(64, RuleTrigger.OnPayout, "Martingale", 0.2f, 3f, 3, TelKind.Payout), state), payoutArgs);
                new BrinkBehavior().OnTrigger(new RuleContext(Rule(66, RuleTrigger.OnEnemyKilled, "Brink", 3f, telKind: TelKind.Gold), state), payoutArgs);
                var economy = new RuleEconomyFrame();
                economy.Reset();
                var economyArgs = new RuleTriggerArgs(economyFrame: economy);
                new FlawlessSealBehavior().OnTrigger(new RuleContext(Rule(69, RuleTrigger.OnWaveClear, "FlawlessSeal", 2f, telKind: TelKind.Gold), state), economyArgs);
                new TauntWallBehavior().OnEnemyNearBase(new RuleContext(Rule(70, RuleTrigger.Passive, "TauntWall", 1.5f, telKind: TelKind.Status), state), 70, Vector2.zero);
                new UndyingCoreBehavior().OnTrigger(new RuleContext(Rule(72, RuleTrigger.OnWaveClear, "UndyingCore", 1.03f, 0.1f, telKind: TelKind.Guard), state), economyArgs);
                Assert.That(emittedIds, Is.EquivalentTo(assignedIds));

                var noneState = new RuleRuntimeState();
                var noneFrame = new RulePayoutFrame();
                noneFrame.Reset(true);
                var noneArgs = new RuleTriggerArgs(amount: 1, payoutFrame: noneFrame);
                var winStreak = new WinStreakBehavior();
                var winContext = new RuleContext(Rule(49, RuleTrigger.OnPayout, "WinStreak", 0.1f, 5f, 5), noneState);
                var interest = new InterestBehavior();
                var interestContext = new RuleContext(Rule(50, RuleTrigger.OnWaveClear, "Interest", 0.05f), noneState);
                var rush = new JackpotRushBehavior();
                var rushContext = new RuleContext(Rule(53, RuleTrigger.OnPayout, "JackpotRush", 0.5f), noneState);
                var highRoller = new HighRollerBehavior();
                var highContext = new RuleContext(Rule(62, RuleTrigger.OnPayout, "HighRoller", 1.2f), noneState);
                var allIn = new AllInRewardBehavior();
                var allInContext = new RuleContext(Rule(65, RuleTrigger.OnPayout, "AllInReward", 2f), noneState);

                winStreak.OnTrigger(winContext, noneArgs);
                interest.OnTrigger(interestContext, noneArgs);
                rush.OnTrigger(rushContext, noneArgs);
                highRoller.OnTrigger(highContext, noneArgs);
                allIn.OnTrigger(allInContext, noneArgs);
                var before = GC.GetAllocatedBytesForCurrentThread();
                for (var i = 0; i < 1000; i++)
                {
                    winStreak.OnTrigger(winContext, noneArgs);
                    interest.OnTrigger(interestContext, noneArgs);
                    rush.OnTrigger(rushContext, noneArgs);
                    highRoller.OnTrigger(highContext, noneArgs);
                    allIn.OnTrigger(allInContext, noneArgs);
                }
                Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
                Assert.That(emittedIds, Is.EquivalentTo(assignedIds));
            }
            finally
            {
                RuleEffectDispatcher.OnRuleTel -= listener;
            }

            var files = new[] { "RuleBehaviors.Payout.cs", "RuleBehaviors.Risk.cs", "RuleBehaviors.Defense.cs" };
            for (var i = 0; i < files.Length; i++)
            {
                var source = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts/ChaosDice/Core", files[i]));
                Assert.That(source, Does.Not.Contain("TelKind."));
                Assert.That(source, Does.Not.Contain("RuleId =="));
                Assert.That(source, Does.Not.Contain("Mathf.Clamp"));
                Assert.That(source, Does.Not.Contain("Mathf.Min"));
                Assert.That(source, Does.Not.Contain("PayoutMultiplierCap"));
            }
        }

        [Test]
        public void S4T10PayoutDispatchAllocatesZeroBytesAfterWarmup()
        {
            var dispatcher = new RuleEffectDispatcher();
            dispatcher.Reindex(new[]
            {
                Rule(48, RuleTrigger.OnPayout, "JackpotHunt", 3f, condition: RuleCondition.HandTierAtLeast, conditionParam: (float)YahtzeeRank.FourOfAKind),
                Rule(62, RuleTrigger.OnPayout, "HighRoller", 1.2f, condition: RuleCondition.StakeRatioAtLeast, conditionParam: 0.5f),
                Rule(64, RuleTrigger.OnPayout, "Martingale", 0.2f, 3f, 3),
                Rule(65, RuleTrigger.OnPayout, "AllInReward", 2f, condition: RuleCondition.StakeRatioAtLeast, conditionParam: 1f)
            });
            var frame = new RulePayoutFrame();
            frame.Reset(true);
            var args = new RuleTriggerArgs(handTier: (int)YahtzeeRank.FourOfAKind, stakeRatio: 1f, payoutFrame: frame);
            dispatcher.FirePayoutSettlement(args);
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 1000; i++) dispatcher.FirePayoutSettlement(args);
            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(allocated, Is.Zero);
        }

        private static int ResolveBonanzaWithSeed(int seed)
        {
            UnityEngine.Random.InitState(seed);
            var go = new GameObject("S3Seed");
            var gamble = go.AddComponent<YahtzeeGambleSystem>();
            var rules = go.AddComponent<RuleDraftSystem>();
            try
            {
                ReindexForTest(rules, Rule(36, RuleTrigger.OnDiceRoll, "Bonanza", 0.01f, telKind: TelKind.None));
                gamble.DebugForceDiceFaces(1, 2, 3, 4, 5);
                var result = gamble.ResolveManual(100, null, null, rules);
                return result.Payout + result.RuleGoldReward * 1000 + (int)result.Rank;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static void SetPrivate(object target, string name, object value)
        {
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        }

        private static object GetPrivate(object target, string name)
        {
            return target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
        }

        private static string RunProbabilitySequence(int seed)
        {
            UnityEngine.Random.InitState(seed);
            var roll = new RuleTowerRollFrame();
            var merge = new RuleMergeFrame();
            var attack = new RuleAttackFrame();
            roll.Reset(1);
            new LuckyHandBehavior().OnTrigger(new RuleContext(Rule(24, RuleTrigger.OnTowerRoll, "LuckyHand", 0.5f), new RuleRuntimeState()), new RuleTriggerArgs(towerRollFrame: roll));
            new GoldenHandBehavior().OnTrigger(new RuleContext(Rule(28, RuleTrigger.OnTowerRoll, "GoldenHand", 0.5f), new RuleRuntimeState()), new RuleTriggerArgs(towerRollFrame: roll));
            new CloneCatBehavior().OnTrigger(new RuleContext(Rule(27, RuleTrigger.OnMerge, "CloneCat", 0.5f), new RuleRuntimeState()), new RuleTriggerArgs(mergeFrame: merge));
            new MidasTouchBehavior().OnTrigger(new RuleContext(Rule(56, RuleTrigger.OnTowerAttack, "MidasTouch", 0.5f, 5f), new RuleRuntimeState()), new RuleTriggerArgs(waveIndex: 10, attackFrame: attack));
            return roll.ResultLevel + ":" + merge.PreserveMaterial + ":" + attack.GoldReward;
        }

        private static void ReindexForTest(RuleDraftSystem rules, params RuleDefinition[] definitions)
        {
            var activeRulesField = typeof(RuleDraftSystem).GetField("activeRules", BindingFlags.Instance | BindingFlags.NonPublic);
            var dispatcherField = typeof(RuleDraftSystem).GetField("ruleDispatcher", BindingFlags.Instance | BindingFlags.NonPublic);
            var activeRules = (List<RuleDefinition>)activeRulesField.GetValue(rules);
            activeRules.Clear();
            activeRules.AddRange(definitions);
            ((RuleEffectDispatcher)dispatcherField.GetValue(rules)).Reindex(activeRules);
            typeof(RuleDraftSystem).GetMethod("RecalculateModifiers", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(rules, null);
        }

        private static RuleDefinition FindRule(IReadOnlyList<RuleDefinition> rules, int ruleId)
        {
            for (var i = 0; i < rules.Count; i++)
            {
                if (rules[i] != null && rules[i].RuleId == ruleId)
                {
                    return rules[i];
                }
            }

            Assert.Fail("Missing fallback RuleId " + ruleId);
            return null;
        }

        private static RuleDefinition Rule(
            int id,
            RuleTrigger trigger,
            string key,
            float value,
            float param = 0f,
            int maxStacks = 0,
            TelKind telKind = TelKind.None,
            RuleCondition condition = RuleCondition.None,
            float conditionParam = 0f)
        {
            return new RuleDefinition
            {
                RuleId = id,
                Trigger = trigger,
                Condition = condition,
                ConditionParam = conditionParam,
                Effect = RuleEffect.Scripted,
                BehaviorKey = key,
                EffectValue = value,
                EffectParam = param,
                MaxStacks = maxStacks,
                TelKind = telKind
            };
        }

        private sealed class CountingDotProcessor : IRuleDotProcessor
        {
            public int TickCount { get; private set; }
            public float TotalDamage { get; private set; }

            public bool ProcessRuleDotTick(in RuleDotState dot)
            {
                TickCount++;
                TotalDamage += dot.TickDamage;
                return true;
            }
        }

        private static CsvTable LoadRuleCsv()
        {
            var path = Path.Combine(Application.dataPath, "StreamingAssets/Balance/rule_database.csv");
            return CsvTable.Parse(File.ReadAllText(path, Encoding.UTF8));
        }

        private static string Cell(string[] row, int index)
        {
            return index >= 0 && index < row.Length ? row[index] : string.Empty;
        }

        private sealed class CsvTable
        {
            private readonly string[] header;

            private CsvTable(string[] header, List<string[]> rows)
            {
                this.header = header;
                Rows = rows;
            }

            public List<string[]> Rows { get; }

            public int HeaderIndex(string name)
            {
                for (var i = 0; i < header.Length; i++)
                {
                    if (string.Equals(header[i], name, StringComparison.Ordinal))
                    {
                        return i;
                    }
                }

                return -1;
            }

            public string[] RowById(int ruleId)
            {
                var idIndex = HeaderIndex("RuleId");
                for (var i = 0; i < Rows.Count; i++)
                {
                    int parsed;
                    if (int.TryParse(Cell(Rows[i], idIndex), out parsed) && parsed == ruleId)
                    {
                        return Rows[i];
                    }
                }

                Assert.Fail("Missing RuleId " + ruleId);
                return null;
            }

            public static CsvTable Parse(string text)
            {
                var records = new List<string[]>();
                var cells = new List<string>();
                var cell = new StringBuilder();
                var quoted = false;

                for (var i = 0; i < text.Length; i++)
                {
                    var ch = text[i];
                    if (ch == '"')
                    {
                        if (quoted && i + 1 < text.Length && text[i + 1] == '"')
                        {
                            cell.Append('"');
                            i++;
                        }
                        else
                        {
                            quoted = !quoted;
                        }

                        continue;
                    }

                    if (ch == ',' && !quoted)
                    {
                        cells.Add(cell.ToString());
                        cell.Length = 0;
                        continue;
                    }

                    if ((ch == '\r' || ch == '\n') && !quoted)
                    {
                        if (ch == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                        {
                            i++;
                        }

                        cells.Add(cell.ToString());
                        cell.Length = 0;
                        if (cells.Count > 1 || cells[0].Length > 0)
                        {
                            records.Add(cells.ToArray());
                        }

                        cells.Clear();
                        continue;
                    }

                    cell.Append(ch);
                }

                if (cell.Length > 0 || cells.Count > 0)
                {
                    cells.Add(cell.ToString());
                    records.Add(cells.ToArray());
                }

                Assert.That(records.Count, Is.GreaterThan(1));
                var header = records[0];
                records.RemoveAt(0);
                return new CsvTable(header, records);
            }
        }
    }
}
