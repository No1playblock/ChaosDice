using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ChaosDice.BalanceLab;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ChaosDice.Tests
{
    public sealed class BalanceLabTests
    {
        [Serializable] private sealed class HitProbe { public string rawDamage, effectiveDamage; }
        [Serializable] private sealed class GambleProbe
        {
            public string stake, credited, ruleGoldReward, goldBefore, goldAfter, rank;
            public int[] dice;
        }
        private static double Dyadic(string value)
        {
            var parts = value.Split(new[] { "*2^" }, StringSplitOptions.None);
            return double.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture)
                * Math.Pow(2, int.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture));
        }
        private static LabAction Action(int tick, string id, int index = -1, int expected = -1, string stake = null, int holdMask = -1)
            => new LabAction { tick = tick, id = id, index = index, expectedId = expected, stake = stake, holdMask = holdMask };
        private static LabConfig Baseline() => new LabConfig { mode = "injected", actions = new[] { Action(0, "start_wave") } };
        private static string Run(LabConfig c) => new LabRunner().RunJson(JsonUtility.ToJson(c));
        private static LabResult Result(string folder) => JsonUtility.FromJson<LabResult>(File.ReadAllText(Path.Combine(folder, "result.json")));

        [Test]
        public void ScriptedGamble_UsesRealRollAndRejectsIllegalBets()
        {
            var config = Baseline();
            config.maxTicks = 1;
            config.actions = new[] {
                Action(0, "gamble", stake: "0"), Action(0, "gamble", stake: "9999"),
                Action(0, "gamble", stake: "10"), Action(0, "gamble", stake: "10"),
                Action(0, "gamble", stake: "10")
            };
            var folder = Run(config);
            var outcome = Result(folder);
            var actionRows = JsonUtility.FromJson<ActionLog>(File.ReadAllText(Path.Combine(folder, "actions.json"))).entries;
            var rolls = JsonUtility.FromJson<EventLog>(File.ReadAllText(Path.Combine(folder, "events.json"))).entries
                .Where(e => e.kind == "gamble_resolved").Select(e => JsonUtility.FromJson<GambleProbe>(e.value)).ToArray();
            Assert.That(outcome.termination, Is.EqualTo("tick_limit"), outcome.error);
            Assert.That(outcome.gambles, Is.EqualTo(2));
            Assert.That(actionRows.Select(a => a.reason), Is.EqualTo(new[] { "invalid_stake", "insufficient_gold", "accepted", "accepted", "no_gamble_charge" }));
            Assert.That(rolls.Length, Is.EqualTo(2));
            foreach (var roll in rolls)
            {
                Assert.That(roll.dice.Length, Is.EqualTo(5));
                Assert.That(roll.rank, Is.EqualTo(YahtzeeGambleSystem.EvaluateRank(roll.dice).ToString()));
                Assert.That(long.Parse(roll.goldAfter), Is.EqualTo(long.Parse(roll.goldBefore) - long.Parse(roll.stake) + long.Parse(roll.credited)));
            }
            var replay = LabRunner.RunFile(Path.Combine(folder, "replay.json"));
            Assert.That(Result(replay).coreDigest, Is.EqualTo(outcome.coreDigest));
        }

        [Test]
        public void ManualGamble_UsesLegalHoldsAndRejectsExtraRerolls()
        {
            var config = Baseline();
            config.maxTicks = 1;
            config.actions = new[] {
                Action(0, "begin_gamble", stake: "10"),
                Action(0, "reroll_gamble", holdMask: 32),
                Action(0, "reroll_gamble", holdMask: 31),
                Action(0, "reroll_gamble", holdMask: 0),
                Action(0, "reroll_gamble", holdMask: 0),
                Action(0, "settle_gamble")
            };
            var folder = Run(config);
            var result = Result(folder);
            var rows = JsonUtility.FromJson<ActionLog>(File.ReadAllText(Path.Combine(folder, "actions.json"))).entries;
            var observed = JsonUtility.FromJson<EventLog>(File.ReadAllText(Path.Combine(folder, "events.json"))).entries;
            Assert.That(result.termination, Is.EqualTo("tick_limit"), result.error);
            Assert.That(rows.Select(x => x.reason), Is.EqualTo(new[] {
                "accepted", "invalid_hold_mask", "accepted", "accepted", "no_rerolls_left", "accepted" }));
            Assert.That(result.rerolls, Is.EqualTo(2));
            Assert.That(result.gambles, Is.EqualTo(1));
            Assert.That(observed.Count(x => x.kind == "gamble_roll"), Is.EqualTo(1));
            Assert.That(observed.Count(x => x.kind == "gamble_reroll"), Is.EqualTo(2));
            Assert.That(Result(LabRunner.RunFile(Path.Combine(folder, "replay.json"))).coreDigest,
                Is.EqualTo(result.coreDigest));
        }

        [Test]
        public void Ultimate_RejectsEarlyActivationWithoutChangingCharge()
        {
            var config = Baseline();
            config.maxTicks = 1;
            config.actions = new[] { Action(0, "activate_ultimate"), Action(0, "gamble", stake: "1") };
            var folder = Run(config);
            var outcome = Result(folder);
            var rows = JsonUtility.FromJson<ActionLog>(File.ReadAllText(Path.Combine(folder, "actions.json"))).entries;
            Assert.That(rows[0].reason, Is.EqualTo("ultimate_not_ready"));
            Assert.That(outcome.ultimates, Is.Zero);
            Assert.That(outcome.ultimateCharge, Is.EqualTo(1));
            Assert.That(outcome.commanderId, Is.EqualTo(0));
        }

        [Test]
        public void RandomCommander_ResolvesFromRosterAndFreezesSelectionForReplay()
        {
            var config = Baseline();
            config.commanderId = -1;
            config.maxTicks = 1;
            config.actions = new[] { Action(0, "gamble", stake: "1") };
            var observedIds = new HashSet<int>();
            for (var offset = 0; offset < 6; offset++)
            {
                config.seed = 20261021 + offset;
                var folder = Run(config);
                var result = Result(folder);
                var saved = JsonUtility.FromJson<LabConfig>(File.ReadAllText(Path.Combine(folder, "config.json")));
                var replayConfig = JsonUtility.FromJson<LabConfig>(File.ReadAllText(Path.Combine(folder, "replay.json")));
                var input = JsonUtility.FromJson<LabConfig>(File.ReadAllText(Path.Combine(folder, "input.json")));
                Assert.That(result.termination, Is.EqualTo("tick_limit"), result.error);
                Assert.That(input.commanderId, Is.EqualTo(-1));
                Assert.That(result.commanderId, Is.InRange(0, 5));
                Assert.That(saved.commanderId, Is.EqualTo(result.commanderId));
                Assert.That(replayConfig.commanderId, Is.EqualTo(result.commanderId));
                Assert.That(Result(LabRunner.RunFile(Path.Combine(folder, "replay.json"))).coreDigest,
                    Is.EqualTo(result.coreDigest));
                observedIds.Add(result.commanderId);
            }
            Assert.That(observedIds.Count, Is.GreaterThan(1), "Different seeds should select more than one commander.");
        }

        [Test]
        public void InjectedDiceRule_UsesRealGambleRewardPath()
        {
            var config = Baseline();
            config.maxTicks = 1;
            config.allowedRules = new[] { 36 }; // Bonanza grants gold from the actual five dice.
            config.initialRules = new[] { 36 };
            config.actions = new[] { Action(0, "gamble", stake: "50") };
            var folder = Run(config);
            var result = Result(folder);
            var detail = JsonUtility.FromJson<EventLog>(File.ReadAllText(Path.Combine(folder, "events.json"))).entries
                .Where(e => e.kind == "gamble_resolved").Select(e => JsonUtility.FromJson<GambleProbe>(e.value)).Single();
            Assert.That(result.gambles, Is.EqualTo(1), result.error);
            Assert.That(long.Parse(detail.ruleGoldReward), Is.GreaterThan(0));
            Assert.That(result.effects.Any(x => x.ruleId == 36 && x.telemetryCount > 0), Is.True);
            Assert.That(long.Parse(detail.goldAfter), Is.EqualTo(long.Parse(detail.goldBefore) - long.Parse(detail.stake) + long.Parse(detail.credited)));
            var replay = LabRunner.RunFile(Path.Combine(folder, "replay.json"));
            Assert.That(Result(replay).coreDigest, Is.EqualTo(result.coreDigest));
        }

        [Test]
        public void AutoBatch_UsesDistinctSeedsAndKeepsEveryRun()
        {
            var batch = new LabBatchSession(2, 20261021);
            Assert.That(batch.IsRunning, Is.True);
            batch.RunNext();
            Assert.That(batch.Summary.completed, Is.EqualTo(1));
            Assert.That(File.Exists(Path.Combine(batch.Folder, "summary.json")), Is.True);
            batch.RunNext();
            Assert.That(batch.Summary.status, Is.EqualTo("completed"), batch.Summary.error);
            Assert.That(batch.Summary.completed, Is.EqualTo(2));
            Assert.That(batch.Summary.runs.Select(r => r.seed), Is.EqualTo(new[] { 20261021, 20261022 }));
            Assert.That(batch.Summary.runs.Select(r => r.runFolder).Distinct().Count(), Is.EqualTo(2));
            foreach (var run in batch.Summary.runs)
            {
                Assert.That(File.Exists(Path.Combine(run.runFolder, "replay.json")), Is.True);
                var detail = Path.Combine(run.runFolder, "batch-detail.html");
                Assert.That(File.Exists(detail), Is.True);
                var page = File.ReadAllText(detail);
                Assert.That(page, Does.Contain("웨이브별 진행"));
                Assert.That(page, Does.Contain("선택한 카드·증강과 타워 강화"));
                Assert.That(run.seed, Is.EqualTo(Result(run.runFolder).seed));
                Assert.That(run.termination, Is.EqualTo(Result(run.runFolder).termination));
            }
            var saved = JsonUtility.FromJson<LabBatchSummary>(File.ReadAllText(Path.Combine(batch.Folder, "summary.json")));
            Assert.That(saved.completed, Is.EqualTo(2));
            var index = File.ReadAllText(Path.Combine(batch.Folder, "summary.html"));
            Assert.That(index, Does.Contain("role=\"tablist\""));
            Assert.That(index, Does.Contain("20261022"));
            Assert.That(index, Does.Contain("batch-detail.html"));
            TestContext.WriteLine(batch.Folder);
        }

        [Test]
        public void AutoBatch_RejectsInvalidCountAndCanCancelBetweenGames()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new LabBatchSession(0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LabBatchSession(101, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LabBatchSession(2, int.MaxValue));
            var batch = new LabBatchSession(3, 123);
            batch.RunNext();
            batch.Cancel();
            Assert.That(batch.Summary.status, Is.EqualTo("canceled"));
            Assert.That(batch.Summary.completed, Is.EqualTo(1));
            Assert.That(JsonUtility.FromJson<LabBatchSummary>(File.ReadAllText(Path.Combine(batch.Folder, "summary.json"))).runs.Count, Is.EqualTo(1));
        }

        [Test]
        public void WaveOne_NoTowers_HasIndependentSpawnLeakAndClearAccounting()
        {
            // Authored W1: budget=6*.7=4.2, grunt share .75/cost1 =>3;
            // runner share .25/cost.6 =>2. Each leaks1. Clear reward30.
            var path = Run(Baseline()); var r = Result(path);
            Assert.That(r.termination, Is.EqualTo("completed"), r.error);
            Assert.That(r.spawned, Is.EqualTo(5)); Assert.That(r.leaks, Is.EqualTo(5));
            Assert.That(r.hp, Is.EqualTo(95)); Assert.That(r.gold, Is.EqualTo(180));
            Assert.That(r.kills, Is.EqualTo("0")); Assert.That(r.damage, Is.EqualTo("0"));
            Assert.That(r.completedWave, Is.EqualTo(1));
            TestContext.WriteLine(path);
        }

        [Test]
        public void NormalExample_ReplaysExactCoreStateAndEventOrder()
        {
            var original = LabRunner.RunFile("tools/balance-lab/examples/wave-one.json");
            var replay = LabRunner.RunFile(Path.Combine(original, "replay.json"));
            Assert.That(Result(original).termination, Is.EqualTo("completed"));
            Assert.That(Result(replay).coreDigest, Is.EqualTo(Result(original).coreDigest));
            Assert.That(File.ReadAllText(Path.Combine(replay,"events.json")), Is.EqualTo(File.ReadAllText(Path.Combine(original,"events.json"))));
            Assert.That(int.Parse(Result(original).kills), Is.GreaterThan(0));
            TestContext.WriteLine(original); TestContext.WriteLine(replay);
        }

        [Test]
        public void AutoSurvival_ReplaysChoicesAndRecordsTheLargestActualHit()
        {
            var original = LabRunner.RunFile("tools/balance-lab/examples/auto-survival.json");
            var replay = LabRunner.RunFile(Path.Combine(original, "replay.json"));
            var first = Result(original);
            var second = Result(replay);
            Assert.That(first.termination, Is.EqualTo("defeat"), first.error);
            Assert.That(first.completedWave, Is.GreaterThan(1));
            Assert.That(second.termination, Is.EqualTo(first.termination), second.error);
            Assert.That(second.coreDigest, Is.EqualTo(first.coreDigest));
            var observed = JsonUtility.FromJson<EventLog>(File.ReadAllText(Path.Combine(original, "events.json"))).entries;
            Assert.That(observed.Count(x => x.kind == "hit"), Is.EqualTo(first.hits));
            Assert.That(observed.Any(x => x.kind == "hit" && JsonUtility.FromJson<HitProbe>(x.value).rawDamage == first.maxHitDamage), Is.True);
            Assert.That(Dyadic(first.maxHitDamage), Is.EqualTo(observed.Where(x => x.kind == "hit").Max(x => Dyadic(JsonUtility.FromJson<HitProbe>(x.value).rawDamage))).Within(0.00001));
            Assert.That(Dyadic(first.maxEffectiveDamage), Is.EqualTo(observed.Where(x => x.kind == "hit").Max(x => Dyadic(JsonUtility.FromJson<HitProbe>(x.value).effectiveDamage))).Within(0.00001));
            Assert.That(observed.Any(x => x.kind == "card_selected"), Is.True);
            Assert.That(observed.Any(x => x.kind == "rule_selected_detail"), Is.True);
            Assert.That(first.gambles, Is.GreaterThan(0));
            Assert.That(observed.Count(x => x.kind == "gamble_resolved"), Is.EqualTo(first.gambles));
            Assert.That(first.rerolls, Is.GreaterThan(0));
            Assert.That(observed.Count(x => x.kind == "gamble_reroll"), Is.EqualTo(first.rerolls));
            Assert.That(observed.Count(x => x.kind == "gamble_roll"), Is.EqualTo(first.gambles));
            Assert.That(first.gambles, Is.GreaterThan(first.completedWave), "All available gamble charges should be used while gold remains.");
            Assert.That(first.ultimates, Is.GreaterThan(0), "Eight actual gamble resolutions should charge an ultimate.");
            Assert.That(observed.Count(x => x.kind == "ultimate_activated"), Is.EqualTo(first.ultimates));
            var replayConfig = JsonUtility.FromJson<LabConfig>(File.ReadAllText(Path.Combine(original, "replay.json")));
            Assert.That(replayConfig.autoPlay, Is.False);
            Assert.That(replayConfig.actions.Length, Is.GreaterThan(10));
            TestContext.WriteLine(original);
        }

        [Test]
        public void AutoSurvival_SafetyWaveCapIsNotReportedAsDefeat()
        {
            var config = JsonUtility.FromJson<LabConfig>(File.ReadAllText("tools/balance-lab/examples/auto-survival.json"));
            config.lastWave = 1;
            config.autoDrawsPerWave = 0;
            var result = Result(Run(config));
            Assert.That(result.termination, Is.EqualTo("wave_cap"), result.error);
            Assert.That(result.hp, Is.GreaterThan(0));
            Assert.That(result.anomalyCandidate, Is.False);
        }

        [Test]
        public void ComboCommander_AutoUsesUltimateAndReplays()
        {
            var config = JsonUtility.FromJson<LabConfig>(File.ReadAllText("tools/balance-lab/examples/auto-survival.json"));
            config.commanderId = 5;
            var original = Run(config);
            var first = Result(original);
            Assert.That(first.commanderId, Is.EqualTo(5), first.error);
            Assert.That(first.ultimates, Is.GreaterThan(0), first.error);
            Assert.That(Result(LabRunner.RunFile(Path.Combine(original, "replay.json"))).coreDigest,
                Is.EqualTo(first.coreDigest));
        }

        [Test]
        public void AutoUltimates_UseCommanderSpecificTiming()
        {
            for (var commanderId = 0; commanderId < 6; commanderId++)
            {
                var config = JsonUtility.FromJson<LabConfig>(File.ReadAllText("tools/balance-lab/examples/auto-survival.json"));
                config.commanderId = commanderId;
                var folder = Run(config);
                var result = Result(folder);
                var rows = JsonUtility.FromJson<ActionLog>(File.ReadAllText(Path.Combine(folder, "actions.json"))).entries;
                var ultimates = rows.Select((row, index) => new { row, index })
                    .Where(x => x.row.id == "activate_ultimate" && x.row.accepted).ToArray();
                Assert.That(result.ultimates, Is.GreaterThan(0), "Commander " + commanderId + ": " + result.error);
                Assert.That(ultimates.Length, Is.EqualTo(result.ultimates));
                foreach (var use in ultimates)
                {
                    if (commanderId == 1 || commanderId == 4 || commanderId == 5)
                        Assert.That(rows[use.index + 1].id, Is.EqualTo("begin_gamble"), "Pre-roll ability: " + commanderId);
                    else
                    {
                        var prior = rows.Take(use.index).Select(x => x.id).LastOrDefault(x => x == "begin_gamble" || x == "settle_gamble");
                        Assert.That(prior, Is.EqualTo("begin_gamble"), "Settlement ability: " + commanderId);
                        Assert.That(rows[use.index + 1].id, Is.EqualTo("settle_gamble"), "Settlement ability: " + commanderId);
                    }
                }
            }
        }

        [Serializable] private sealed class RollBiasProbe
        {
            public string stake;
            public int biasedFace;
            public float biasedFaceProbability;
        }

        [Test]
        public void JanggoUltimate_BiasesTheNextGambleBeforeItsFirstRoll()
        {
            var config = JsonUtility.FromJson<LabConfig>(File.ReadAllText("tools/balance-lab/examples/auto-survival.json"));
            config.commanderId = 4;
            config.seed = 12349;
            var folder = Run(config);
            var result = Result(folder);
            var events = JsonUtility.FromJson<EventLog>(File.ReadAllText(Path.Combine(folder, "events.json"))).entries;
            var activations = events.Where(e => e.kind == "ultimate_activated").ToArray();
            Assert.That(activations.Length, Is.GreaterThan(0), result.error);
            foreach (var activation in activations)
            {
                var roll = events.FirstOrDefault(e => e.id > activation.id && e.kind == "gamble_roll");
                Assert.That(roll, Is.Not.Null, "Ultimate must be followed by a gamble.");
                Assert.That(roll.tick, Is.EqualTo(activation.tick));
                var bias = JsonUtility.FromJson<RollBiasProbe>(roll.value);
                Assert.That(bias.biasedFace, Is.EqualTo(6));
                Assert.That(bias.biasedFaceProbability, Is.EqualTo(CommanderAbilitySystem.JANGGO_ULT_P).Within(0.0001f));
                Assert.That(long.Parse(bias.stake), Is.GreaterThan(0));
            }
            Assert.That(Result(LabRunner.RunFile(Path.Combine(folder, "replay.json"))).coreDigest,
                Is.EqualTo(result.coreDigest));
        }

        [Test]
        public void Actions_RejectUnknownUnofferedAndUnaffordableWithoutCharging()
        {
            var c = Baseline(); var input = new List<LabAction> {
                Action(0,"select_rule",0,999999), Action(0,"unknown"),
                Action(0,"draw"), Action(0,"select_card",0,999999), Action(0,"select_card",99), Action(0,"select_card",0) };
            for (var i=1;i<=3;i++) { input.Add(Action(i,"draw")); input.Add(Action(i,"select_card",0)); }
            input.Add(Action(4,"draw")); input.Add(Action(5,"start_wave")); c.actions=input.ToArray();
            var path=Run(c); var log=JsonUtility.FromJson<ActionLog>(File.ReadAllText(Path.Combine(path,"actions.json")));
            Assert.That(log.entries[0].reason, Is.EqualTo("no_rule_offer"));
            Assert.That(log.entries[1].reason, Is.EqualTo("unknown_action_id"));
            Assert.That(log.entries[3].reason, Is.EqualTo("id_not_offered"));
            Assert.That(log.entries[4].reason, Is.EqualTo("invalid_index"));
            Assert.That(log.entries[log.entries.Count-2].reason, Is.EqualTo("insufficient_gold"));
            Assert.That(log.entries.Count(x=>x.accepted && x.id=="draw"), Is.EqualTo(4));
            var ev=JsonUtility.FromJson<EventLog>(File.ReadAllText(Path.Combine(path,"events.json")));
            Assert.That(ev.entries.Where(x=>x.kind=="gold_delta" && long.Parse(x.value)<0).Sum(x=>long.Parse(x.value)),Is.EqualTo(-116));
            Assert.That(ev.entries.Any(x=>x.kind=="gold_delta" && x.causeId>0), Is.True);
        }

        [Test]
        public void InjectedEffect_RecordsActualTelemetryAndWaveRangeCompletes()
        {
            var c=Baseline(); c.initialRules=new[]{68}; c.allowedRules=new[]{68};
            var path=Run(c); var r=Result(path);
            Assert.That(r.termination,Is.EqualTo("completed"),r.error);
            Assert.That(r.mode,Is.EqualTo("injected"));
            Assert.That(r.effects.Any(x=>x.ruleId==68 && x.telemetryCount>0),Is.True);
            c=Baseline(); c.lastWave=2; c.actions=new[]{Action(0,"start_wave"),Action(1000,"start_wave")};
            path=Run(c); r=Result(path);
            Assert.That(r.termination,Is.EqualTo("completed"),r.error);
            Assert.That(r.completedWave,Is.EqualTo(2));
        }

        [Test]
        public void RuleSelection_RejectsAnIdThatIsNotInTheActualOpenOffer()
        {
            var c=JsonUtility.FromJson<LabConfig>(File.ReadAllText("tools/balance-lab/examples/wave-one.json"));
            c.actions=new[]{Action(0,"select_rule",0,999999)}.Concat(c.actions).ToArray();
            var path=Run(c); var log=JsonUtility.FromJson<ActionLog>(File.ReadAllText(Path.Combine(path,"actions.json")));
            Assert.That(log.entries[0].accepted,Is.False);
            Assert.That(log.entries[0].reason,Is.EqualTo("id_not_offered"));
            Assert.That(log.entries[1].accepted,Is.True);
            Assert.That(Result(path).termination,Is.EqualTo("completed"));
        }

        [Test]
        public void LimitsAndDefeat_AreDistinctFromInfiniteLoopClaims()
        {
            var c=Baseline(); c.maxTicks=1;
            var r=Result(Run(c)); Assert.That(r.termination,Is.EqualTo("tick_limit")); Assert.That(r.anomalyCandidate,Is.True);
            c=Baseline(); c.maxEvents=1;
            r=Result(Run(c)); Assert.That(r.termination,Is.EqualTo("event_limit")); Assert.That(r.anomalyCandidate,Is.True);
            c=Baseline(); c.startingHp=1;
            r=Result(Run(c)); Assert.That(r.termination,Is.EqualTo("defeat")); Assert.That(r.completedWave,Is.Zero);
            Assert.That(r.gold,Is.EqualTo(150)); Assert.That(r.anomalyCandidate,Is.False);
        }

        [Test]
        public void WallDeadlineAndExecutionExceptions_AreRecordedAndScopeIsRestored()
        {
            var c=Baseline(); c.maxWallSeconds=1;
            var deadline=new LabRunner(()=>2).RunJson(JsonUtility.ToJson(c));
            Assert.That(Result(deadline).termination,Is.EqualTo("wall_timeout"));
            Assert.That(Result(deadline).anomalyCandidate,Is.True);
            var failure=new LabRunner(()=>throw new InvalidOperationException("clock probe failure")).RunJson(JsonUtility.ToJson(c));
            Assert.That(Result(failure).termination,Is.EqualTo("execution_error"));
            StringAssert.Contains("clock probe failure",Result(failure).error);
            Assert.That(Result(Run(Baseline())).termination,Is.EqualTo("completed"));
        }

        [Test]
        public void InvalidSchemaVersionMapAndNonNormalState_AreRecorded()
        {
            var c=Baseline(); c.schemaVersion=999; Assert.That(Result(Run(c)).termination,Is.EqualTo("invalid_input"));
            c=Baseline(); c.map="missing"; Assert.That(Result(Run(c)).termination,Is.EqualTo("invalid_input"));
            c=Baseline(); c.mode="normal"; c.startingGold=9000; Assert.That(Result(Run(c)).termination,Is.EqualTo("invalid_input"));
            c=Baseline(); c.rulesVersion="wrong-version"; Assert.That(Result(Run(c)).termination,Is.EqualTo("invalid_input"));
            c=Baseline(); c.actions=new[]{Action(1,"draw"),Action(0,"start_wave")}; Assert.That(Result(Run(c)).termination,Is.EqualTo("invalid_input"));
        }

        [Test]
        public void RunIsolation_PreservesListenersRandomLayoutAndPendingPlayerData()
        {
            var random=JsonUtility.ToJson(UnityEngine.Random.state);
            var positions=Enumerable.Range(0,SlotLayout.Count).Select(SlotLayout.WorldOf).ToArray();
            var key="ChaosDice.Run.PendingTowerUpgrade";
            var exists=PlayerPrefs.HasKey(key); var pending=PlayerPrefs.GetString(key,"<absent>");
            int observed=0; System.Action listener=()=>observed++; EconomySystem.Changed+=listener;
            try
            {
                var c=Baseline(); c.actions=new[]{Action(0,"draw"),Action(0,"select_card",0),Action(1,"start_wave")};
                var a=Run(c); var b=Run(c);
                Assert.That(Result(a).coreDigest,Is.EqualTo(Result(b).coreDigest));
                Assert.That(observed,Is.Zero,"Lab must not notify existing live UI or gameplay listeners.");
                Assert.That(JsonUtility.ToJson(UnityEngine.Random.state),Is.EqualTo(random));
                Assert.That(Enumerable.Range(0,SlotLayout.Count).Select(SlotLayout.WorldOf),Is.EqualTo(positions));
                Assert.That(PlayerPrefs.HasKey(key),Is.EqualTo(exists)); Assert.That(PlayerPrefs.GetString(key,"<absent>"),Is.EqualTo(pending));
                var root=new GameObject("ListenerRestorationProbe");
                try { root.AddComponent<EconomySystem>().ResetRun(); Assert.That(observed,Is.EqualTo(1)); }
                finally { Object.DestroyImmediate(root); }
            }
            finally { EconomySystem.Changed-=listener; }
        }

        [Test]
        public void ReferenceSingleHit_UsesActualCombatAndSharedKillReward()
        {
            var isolationType=typeof(LabRunner).Assembly.GetType("ChaosDice.BalanceLab.LabIsolation");
            using ((IDisposable)Activator.CreateInstance(isolationType,true))
            {
                var root=new GameObject("BalanceLabReferenceHit");
                try
                {
                    var board=root.AddComponent<BoardSystem>(); var wave=root.AddComponent<WaveSystem>();
                    var rules=root.AddComponent<RuleDraftSystem>(); var economy=root.AddComponent<EconomySystem>();
                    var score=root.AddComponent<ScoreSystem>(); var combat=root.AddComponent<TowerCombat>();
                    rules.ResetRun(); economy.ResetRun(); score.ResetRun();
                    board.Configure(new[]{new TowerDefinition { Faction=TowerFaction.Alley,AttackType=TowerAttackType.Single,
                        Damage=10,Range=100,FireInterval=1,CritChance=0,CritMult=2 }},null,rules,economy);
                    board.DebugPlaceTower(TowerFaction.Alley); board.Towers[0].Cooldown=0;
                    wave.Configure(null,board,rules);
                    typeof(WaveSystem).GetField("running",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(wave,true);
                    var enemy=new EnemyRuntime { Id=1, Hp=3, Definition=new EnemyDefinition { MaxHp=3,GoldReward=7 }, Position=SlotLayout.WorldOf(0)+Vector2.up };
                    ((List<EnemyRuntime>)wave.Enemies).Add(enemy);
                    System.Action<EnemyRuntime> kill=e=>RunSettlement.Kill(e,economy,score,rules); WaveSystem.EnemyKilled+=kill;
                    combat.Configure(board,wave,score,rules,economy,null); combat.Clock=()=>0;
                    for(int i=0;i<100 && wave.Enemies.Count>0;i++) combat.AdvanceCombat(.05f);
                    Assert.That(wave.Enemies,Is.Empty); Assert.That(score.Kills,Is.EqualTo(System.Numerics.BigInteger.One));
                    // Game score counts raw hit damage including overkill; feedback clamps to remaining HP.
                    Assert.That(score.DamageDealt,Is.EqualTo((System.Numerics.BigInteger)10));
                    Assert.That(economy.Gold,Is.EqualTo(157));
                }
                finally { Object.DestroyImmediate(root); }
            }
        }
    }
}
