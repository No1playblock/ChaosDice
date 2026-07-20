using System;
using System.Collections.Generic;
using System.IO;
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
            "PerfectHand", "BetCap", "WinStreak", "Interest", "DoubleDown", "JackpotRush", "Jackpot",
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
                var context = new RuleContext(new RuleDefinition { RuleId = 17 }, new RuleRuntimeState());
                context.EmitTel(TelKind.Aura, new Vector2(2f, 3f), 1.5f);
            }
            finally
            {
                RuleEffectDispatcher.OnRuleTel -= listener;
            }

            Assert.That(callCount, Is.EqualTo(1));
            Assert.That(received.RuleId, Is.EqualTo(17));
            Assert.That(received.Kind, Is.EqualTo(TelKind.Aura));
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
            frame.Reset(0.25f);
            new RouletteBehavior().OnTrigger(
                new RuleContext(Rule(67, RuleTrigger.OnPayout, "Roulette", multiplier, p), new RuleRuntimeState()),
                new RuleTriggerArgs(payoutFrame: frame));
            Assert.That(frame.PayoutMultiplier, Is.Zero);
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

        private static RuleDefinition Rule(int id, RuleTrigger trigger, string key, float value, float param = 0f, int maxStacks = 0)
        {
            return new RuleDefinition
            {
                RuleId = id,
                Trigger = trigger,
                Condition = RuleCondition.None,
                Effect = RuleEffect.Scripted,
                BehaviorKey = key,
                EffectValue = value,
                EffectParam = param,
                MaxStacks = maxStacks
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
