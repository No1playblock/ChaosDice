using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using BigInteger = System.Numerics.BigInteger;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ChaosDice.BalanceLab
{
    public sealed class LabRunner
    {
        public const string OutputRoot = "TestResults/balance-lab";
        private sealed class Stop : Exception { public Stop(string reason) : base(reason) {} }
        private LabConfig config;
        private LabResult result;
        private readonly ActionLog actions = new ActionLog();
        private readonly EventLog events = new EventLog();
        private readonly Dictionary<int, int> effectCounts = new Dictionary<int, int>();
        private BigDyadic largestHit;
        private BigDyadic largestEffectiveHit;
        private int autoDrawsThisWave, autoGamblesThisWave, deferredFreeTowers;
        private BigInteger totalGambleStake, totalGambleReturn;
        private BigInteger manualStake, manualBalanceBefore;
        private int manualChargesBefore;
        private bool manualGambleActive;
        private int tick, number, cause;
        private EconomySystem economy;
        private BaseHPSystem hp;
        private BoardSystem board;
        private RuleDraftSystem rules;
        private TowerUpgradeSystem upgrades;
        private WaveSystem wave;
        private TowerCombat combat;
        private YahtzeeGambleSystem gamble;
        private CommanderAbilitySystem commanderAbility;
        private CommanderProfile commander;
        private Action<YahtzeeRank, BigInteger, BigInteger, bool> commanderGambleHandler;
        private ScoreSystem score;
        private bool fighting, cleared;
        private long observedGold;
        private readonly Func<double> elapsedOverride;
        private bool used;
        public LabRunner() { }
        internal LabRunner(Func<double> elapsedSeconds) { elapsedOverride = elapsedSeconds; }

        public static string RunFile(string path)
        {
            return new LabRunner().RunJson(File.ReadAllText(path), Path.GetFullPath(path));
        }

        public string RunJson(string json, string source = "inline")
        {
            if (used) throw new InvalidOperationException("Create a fresh LabRunner for each run.");
            used = true;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("Run only in idle EditMode.");
            var folder = Path.GetFullPath(Path.Combine(OutputRoot, DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff") + "-" + Guid.NewGuid().ToString("N")));
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "input.json"), json);
            File.WriteAllText(Path.Combine(folder, "metadata.json"), JsonUtility.ToJson(new RunMetadata {
                runId = Path.GetFileName(folder), utc = DateTime.UtcNow.ToString("O"), unity = Application.unityVersion, configSource = source }, true));
            result = new LabResult { termination = "execution_error", maxHitDamage = "0", maxHitEffectiveDamage = "0", maxEffectiveDamage = "0" };
            GameObject owner = null;
            LabIsolation isolation = null;
            Scene preview = default;
            try
            {
                config = JsonUtility.FromJson<LabConfig>(json);
                Validate();
                ResolveCommander();
                File.WriteAllText(Path.Combine(folder, "config.json"), JsonUtility.ToJson(config, true));
                result.mode = config.mode; result.seed = config.seed;
                result.gameVersion = config.gameVersion; result.rulesVersion = config.rulesVersion;
                isolation = new LabIsolation();
                UnityEngine.Random.InitState(config.seed);
                preview = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
                owner = new GameObject("BalanceLab-IsolatedRun") { hideFlags = HideFlags.HideAndDontSave };
                SceneManager.MoveGameObjectToScene(owner, preview);
                Build(owner);
                Execute();
            }
            catch (Stop stop) { result.termination = stop.Message; }
            catch (ArgumentException invalid) { result.termination = "invalid_input"; result.error = invalid.Message; }
            catch (Exception error) { result.termination = "execution_error"; result.error = error.ToString(); }
            finally
            {
                if (economy != null && config != null)
                {
                    result.gold = economy.Gold; result.goldDelta = economy.Gold - config.startingGold;
                }
                if (hp != null) result.hp = hp.Hp;
                if (score != null) { result.kills = score.Kills.ToString(); result.damage = score.DamageDealt.ToString(); }
                if (board != null)
                {
                    result.finalBoardJson = JsonUtility.ToJson(new BoardSnapshot { entries = board.Towers.Select(t => new TowerSnapshot {
                        id = t.Id, slot = t.Slot, tier = t.Tier, faction = t.Faction.ToString(), invested = t.TotalInvested.ToString(),
                        cooldown = t.Cooldown, upgrade = t.Upgrade }).ToArray() });
                }
                if (rules != null) result.activeRules = rules.ActiveRules.Select(r => r.RuleId).ToArray();
                result.totalGambleStake = totalGambleStake.ToString(CultureInfo.InvariantCulture);
                result.totalGambleReturn = totalGambleReturn.ToString(CultureInfo.InvariantCulture);
                if (commanderAbility != null) result.ultimateCharge = commanderAbility.UltimateCharge;
                result.ticks = tick; result.wave = number;
                result.anomalyCandidate = result.termination == "tick_limit" || result.termination == "event_limit" || result.termination == "wall_timeout";
                result.effects = effectCounts.OrderBy(x => x.Key).Select(x => new EffectCount { ruleId = x.Key, telemetryCount = x.Value }).ToList();
                // Capture results before teardown; callbacks remain isolated until all components are gone.
                EconomySystem.Changed -= GoldChanged;
                WaveSystem.EnemyKilled -= Killed; WaveSystem.EnemyLeaked -= Leaked;
                WaveSystem.WaveCleared -= Cleared; WaveSystem.SpawnProgressed -= Spawned;
                RuleEffectDispatcher.OnRuleTel -= Effect; ResultFeedback.Applied -= Feedback;
                if (commanderGambleHandler != null) YahtzeeGambleSystem.OnGambleResolved -= commanderGambleHandler;
                if (combat != null) combat.HitApplied -= Hit;
                try { if (owner != null) Object.DestroyImmediate(owner); }
                finally
                {
                    try { if (preview.IsValid()) UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(preview); }
                    finally { isolation?.Dispose(); }
                    File.WriteAllText(Path.Combine(folder, "actions.json"), JsonUtility.ToJson(actions, true));
                    File.WriteAllText(Path.Combine(folder, "events.json"), JsonUtility.ToJson(events, true));
                    if (config != null)
                    {
                        // Auto runs replay with their observed, legal choices at the original ticks.
                        var replay = JsonUtility.FromJson<LabConfig>(JsonUtility.ToJson(config));
                        if (config.autoPlay)
                        {
                            replay.autoPlay = false;
                            replay.actions = actions.entries.Select(a => new LabAction {
                                tick = a.tick, id = a.id, index = a.index, expectedId = a.expectedId,
                                stake = a.stake, holdMask = a.holdMask }).ToArray();
                        }
                        File.WriteAllText(Path.Combine(folder, "replay.json"), JsonUtility.ToJson(replay, true));
                    }
                    result.coreDigest = Hash(JsonUtility.ToJson(result) + JsonUtility.ToJson(actions) + JsonUtility.ToJson(events));
                    File.WriteAllText(Path.Combine(folder, "result.json"), JsonUtility.ToJson(result, true));
                }
            }
            return folder;
        }

        private void Validate()
        {
            if (config == null || config.schemaVersion != 1) throw new ArgumentException("Unsupported schemaVersion.");
            if (config.mode != "normal" && config.mode != "injected") throw new ArgumentException("mode must be normal or injected.");
            if (config.map != "lab-six-slot-v1") throw new ArgumentException("Unknown map.");
            if (config.firstWave < 1 || config.lastWave < config.firstWave || config.lastWave > 100)
                throw new ArgumentException("Wave range exceeds the mode's safety cap.");
            if (config.autoDrawsPerWave < 0 || config.autoDrawsPerWave > 10 || config.autoPlay && config.actions != null && config.actions.Length != 0)
                throw new ArgumentException("Invalid auto-play settings; scripted actions cannot be mixed with auto-play.");
            if (config.autoGamblesPerWave < 0 || config.autoGamblesPerWave > 3 || config.autoGambleStakePercent < 1 || config.autoGambleStakePercent > 100)
                throw new ArgumentException("Invalid auto-gamble settings.");
            if (config.startingGold < 0 || config.startingHp < 1 || config.startingHp > 100 || config.initialTowers == null || config.initialRules == null)
                throw new ArgumentException("Invalid starting state.");
            if (config.mode == "normal" && (config.firstWave != 1 || config.startingGold != 150 || config.startingHp != 100 || config.initialTowers.Length != 0 || config.initialRules.Length != 0))
                throw new ArgumentException("Custom starting state requires injected mode; acquisition is not proven.");
            if (config.initialTowers.Length > SlotLayout.Count || config.allowedTowers == null || config.allowedTowers.Length == 0 || config.allowedRules == null)
                throw new ArgumentException("Explicit tower/rule allowlists are required.");
            foreach (var name in config.allowedTowers.Concat(config.initialTowers))
                if (!Enum.TryParse(name, out TowerFaction parsed) || !Enum.IsDefined(typeof(TowerFaction), parsed) || !config.allowedTowers.Contains(name))
                    throw new ArgumentException("Unknown or disallowed tower " + name);
            if (float.IsNaN(config.tickSeconds) || config.tickSeconds < 0.01f || config.tickSeconds > 0.1f || config.maxTicks < 1 || config.maxTicks > 100000
                || config.maxEvents < 1 || config.maxEvents > 1000000 || config.maxWallSeconds < 1 || config.maxWallSeconds > 120)
                throw new ArgumentException("Invalid execution limits.");
            if (config.actions == null || config.actions.Length > 10000) throw new ArgumentException("Invalid action array.");
            int previous = -1;
            foreach (var a in config.actions)
            {
                if (a == null || a.tick < previous || a.tick < 0 || a.tick >= config.maxTicks || string.IsNullOrEmpty(a.id))
                    throw new ArgumentException("Actions require nondecreasing ticks within maxTicks and nonempty IDs.");
                previous = a.tick;
            }
            var game = Application.version + "/" + Application.unityVersion;
            var files = Directory.GetFiles("Assets/Scripts/ChaosDice/Core", "*.cs", SearchOption.AllDirectories)
                .Concat(Directory.GetFiles("Assets/StreamingAssets/Balance", "*.csv"))
                .Concat(Directory.GetFiles("Assets/Resources/Balance", "*.json"))
                .Concat(Directory.GetFiles("Assets/Resources/Combat", "EnemyView_*.prefab"))
                .Concat(Directory.GetFiles("Assets/Tests/BalanceLab/Editor", "*.cs"))
                .Concat(new[] { "Packages/manifest.json", "Packages/packages-lock.json", "ProjectSettings/ProjectVersion.txt" });
            var version = Hash(string.Join("\n", files.OrderBy(x => x, StringComparer.Ordinal).Select(x => x.Replace('\\', '/') + ":" + Hash(File.ReadAllText(x)))));
            if (config.gameVersion != "current" && config.gameVersion != game || config.rulesVersion != "current" && config.rulesVersion != version)
                throw new ArgumentException("Replay version mismatch.");
            config.gameVersion = game; config.rulesVersion = version;
        }

        private void ResolveCommander()
        {
            if (config.commanderId < -1) throw new ArgumentException("Unknown commanderId " + config.commanderId);
            var defaults = ChaosDiceDefaults.CreateCommanders();
            var parse = typeof(CommanderDatabaseCsv).GetMethod("ParseOrDefault", BindingFlags.Static | BindingFlags.NonPublic);
            if (parse == null) throw new MissingMethodException(nameof(CommanderDatabaseCsv), "ParseOrDefault");
            var parsed = (CommanderProfile[])parse.Invoke(null,
                new object[] { File.ReadAllText(CommanderDatabaseCsv.ProjectPath), defaults });
            if (parsed == null || parsed.Length == 0 || ReferenceEquals(parsed, defaults))
                throw new InvalidOperationException("Commander CSV parsing failed.");
            var roster = parsed.OrderBy(x => x.CommanderId).ToArray();
            if (config.commanderId == -1)
            {
                // Separate from Unity's simulation RNG so selection consumes no combat/draft rolls.
                var seedText = "balance-lab-commander-v1:" + config.seed.ToString(CultureInfo.InvariantCulture);
                byte[] digest;
                using (var sha = SHA256.Create()) digest = sha.ComputeHash(Encoding.UTF8.GetBytes(seedText));
                var draw = (uint)digest[0] | (uint)digest[1] << 8 | (uint)digest[2] << 16 | (uint)digest[3] << 24;
                config.commanderId = roster[(int)(draw % (uint)roster.Length)].CommanderId;
            }
            commander = roster.SingleOrDefault(x => x.CommanderId == config.commanderId);
            if (commander == null) throw new ArgumentException("Unknown commanderId " + config.commanderId);
            result.commanderId = commander.CommanderId;
            result.commanderName = commander.DisplayName;
        }

        private void Build(GameObject owner)
        {
            board = owner.AddComponent<BoardSystem>();
            var status = owner.AddComponent<EnemyStatusSystem>();
            wave = owner.AddComponent<WaveSystem>(); combat = owner.AddComponent<TowerCombat>();
            gamble = owner.AddComponent<YahtzeeGambleSystem>();
            economy = owner.AddComponent<EconomySystem>(); hp = owner.AddComponent<BaseHPSystem>();
            score = owner.AddComponent<ScoreSystem>(); rules = owner.AddComponent<RuleDraftSystem>();
            upgrades = owner.AddComponent<TowerUpgradeSystem>();
            upgrades.PersistPending = false; // Must be set BEFORE Configure/ResetRun.
            Set(economy, "baseStartingGold", config.startingGold); Set(hp, "startingHp", config.startingHp);
            var definitions = (TowerDefinition[])typeof(TowerDatabaseCsv).GetMethod("ParseRequired", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { File.ReadAllText(TowerDatabaseCsv.ProjectPath) });
            var defaults = RuleDraftSystem.CreateDefaultRules();
            var ruleDefinitions = (RuleDefinition[])typeof(RuleDatabaseCsv).GetMethod("ParseOrDefault", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { File.ReadAllText(RuleDatabaseCsv.ProjectPath), defaults });
            if (ReferenceEquals(ruleDefinitions, defaults)) throw new InvalidOperationException("Rule CSV parsing failed.");
            rules.ResetRun(); Set(rules, "allRules", ruleDefinitions);
            foreach (var id in config.allowedRules.Concat(config.initialRules))
                if (rules.GetRuleById(id) == null || !config.allowedRules.Contains(id)) throw new ArgumentException("Unknown or disallowed rule " + id);
            economy.Configure(rules); economy.ResetRun(); hp.ResetRun(); score.ResetRun();
            gamble.ResetRun();
            commanderAbility = owner.AddComponent<CommanderAbilitySystem>();
            commanderAbility.Configure(commander);
            // Ordinary MonoBehaviour OnEnable is not dispatched in the EditMode preview.
            // Subscribe the same core handler GameObject activation uses in live play.
            var handler = typeof(CommanderAbilitySystem).GetMethod("HandleGambleResolved", BindingFlags.Instance | BindingFlags.NonPublic);
            if (handler == null) throw new MissingMethodException(nameof(CommanderAbilitySystem), "HandleGambleResolved");
            commanderGambleHandler = (Action<YahtzeeRank, BigInteger, BigInteger, bool>)Delegate.CreateDelegate(
                typeof(Action<YahtzeeRank, BigInteger, BigInteger, bool>), commanderAbility, handler);
            var existing = (Delegate)typeof(YahtzeeGambleSystem).GetField("OnGambleResolved", BindingFlags.Static | BindingFlags.NonPublic)
                .GetValue(null);
            if (existing == null || !existing.GetInvocationList().Contains(commanderGambleHandler))
                YahtzeeGambleSystem.OnGambleResolved += commanderGambleHandler;
            board.Configure(definitions.Where(x => config.allowedTowers.Contains(x.Faction.ToString())).ToArray(), null, rules, economy);
            board.ResetRun(); wave.Configure(null, board, rules);
            Set(wave, "status", status); Set(wave, "cachedBaseBoundaryY", -2.1937224864959719f); Set(wave, "hasCachedBaseBoundary", true);
            combat.Configure(board, wave, score, rules, economy, null); combat.Clock = () => tick * config.tickSeconds;
            combat.HitApplied += Hit;
            upgrades.Configure(board, economy, rules); upgrades.ResetRun();
            foreach (var tower in config.initialTowers) board.DebugPlaceTower((TowerFaction)Enum.Parse(typeof(TowerFaction), tower));
            foreach (var id in config.initialRules) if (!rules.DebugGrantRuleById(id)) throw new ArgumentException("Duplicate initial rule " + id);
            hp.ApplyMaxHpMultiplier(rules.BaseMaxHpMultiplier);
            observedGold = economy.Gold;
            EconomySystem.Changed += GoldChanged;
            WaveSystem.EnemyKilled += Killed;
            WaveSystem.EnemyLeaked += Leaked;
            WaveSystem.WaveCleared += Cleared;
            WaveSystem.SpawnProgressed += Spawned;
            RuleEffectDispatcher.OnRuleTel += Effect;
            ResultFeedback.Applied += Feedback;
            number = config.firstWave;
            Prep();
            Add("commander_selected", commander.CommanderId + ":" + commander.DisplayName);
            // Strategy choice and planned actions live in config/replay; the observed initial state is common to both.
            var initial = JsonUtility.FromJson<LabConfig>(JsonUtility.ToJson(config));
            initial.autoPlay = false; initial.actions = new LabAction[0];
            Add("initial_state", JsonUtility.ToJson(initial));
        }

        private void Execute()
        {
            var watch = Stopwatch.StartNew(); int next = 0;
            for (tick = 0; tick < config.maxTicks; tick++)
            {
                if ((elapsedOverride != null ? elapsedOverride() : watch.Elapsed.TotalSeconds) >= config.maxWallSeconds) throw new Stop("wall_timeout");
                if (cleared)
                {
                    if (number >= config.lastWave) { result.termination = config.autoPlay ? "wave_cap" : "completed"; return; }
                    number++; cleared = false; Prep();
                }
                while (next < config.actions.Length && config.actions[next].tick == tick) Apply(config.actions[next], next++);
                if (config.autoPlay && !fighting) AutoDecide();
                if (hp.Hp <= 0) { result.termination = "defeat"; return; }
                cause = Add("step", fighting ? "combat" : "prep");
                if (fighting)
                {
                    wave.AdvanceWave(config.tickSeconds);
                    if (hp.Hp > 0) combat.AdvanceCombat(config.tickSeconds);
                }
                cause = 0;
                if (hp.Hp <= 0) { result.termination = "defeat"; return; }
            }
            throw new Stop("tick_limit");
        }

        private void Prep()
        {
            fighting = false; autoDrawsThisWave = 0; autoGamblesThisWave = 0; upgrades.BeginWave(number);
            Set(commanderAbility, "currentGameState", GameState.PrepPhase);
            if (config.mode == "normal" && WaveSystem.IsRuleDraftWave(number))
            {
                rules.OpenDraft(number);
                Add("rule_offers", string.Join(",", Enumerable.Range(0, 3).Select(i => rules.GetDraftChoice(i)?.RuleId.ToString() ?? "null")));
            }
        }

        private void AutoDecide()
        {
            // Deterministic local heuristic. Every choice goes through Apply and is saved as a replay action.
            for (int guard = 0; guard < 32 && !fighting; guard++)
            {
                if (manualGambleActive)
                {
                    if (gamble.ManualFreeRerollsRemaining > 0)
                    {
                        var choice = LabDicePlanner.Choose(gamble.Dice, manualStake, commander, rules, gamble, board.IsFull);
                        if (choice.Reroll)
                        {
                            AutoApply("reroll_gamble", -1, -1, null, choice.HoldMask);
                            continue;
                        }
                    }
                    if (ShouldActivateUltimateAtSettlement())
                    {
                        AutoApply("activate_ultimate", -1, -1);
                        continue;
                    }
                    AutoApply("settle_gamble", -1, -1);
                    continue;
                }
                if (rules.IsPanelOpen)
                {
                    int best = -1, bestScore = int.MinValue;
                    for (int i = 0; i < 3; i++)
                    {
                        var offer = rules.GetDraftChoice(i);
                        if (offer == null || !config.allowedRules.Contains(offer.RuleId)) continue;
                        int value = RulePriority(offer);
                        if (value > bestScore) { best = i; bestScore = value; }
                    }
                    if (best < 0) { result.error = "No allowed rule in the actual draft."; throw new Stop("strategy_stalled"); }
                    AutoApply("select_rule", best, rules.GetDraftChoice(best).RuleId);
                    continue;
                }
                if (upgrades.Phase == UpgradePhase.DraftPresenting)
                {
                    int best = -1, bestScore = int.MinValue;
                    for (int i = 0; i < upgrades.Options.Length; i++)
                    {
                        var offer = upgrades.Options[i];
                        if (offer == null) continue;
                        int value = CardPriority(offer);
                        if (value > bestScore) { best = i; bestScore = value; }
                    }
                    if (best < 0) { result.error = "No selectable card in the actual draft."; throw new Stop("strategy_stalled"); }
                    AutoApply("select_card", best, upgrades.Options[best].Id);
                    continue;
                }
                // Roll-dependent ultimates belong to the next gamble. Spend the charged
                // one before buying cards, so its first roll uses the larger prep bankroll.
                if (ShouldActivateUltimateBeforeRoll() && autoGamblesThisWave < config.autoGamblesPerWave
                    && gamble.HasGambleChargeLeft && economy.Gold > 0)
                {
                    AutoApply("activate_ultimate", -1, -1);
                    var boostedStake = BigInteger.Max(1, (BigInteger)economy.Gold * config.autoGambleStakePercent / 100);
                    AutoApply("begin_gamble", -1, -1, boostedStake.ToString(CultureInfo.InvariantCulture));
                    autoGamblesThisWave++;
                    continue;
                }
                if (autoDrawsThisWave < config.autoDrawsPerWave && upgrades.Phase == UpgradePhase.Idle
                    && upgrades.CanBeginDraft(number) && economy.Gold >= upgrades.GetNextDraftCost(number))
                {
                    AutoApply("draw", -1, -1);
                    autoDrawsThisWave++;
                    continue;
                }
                if (autoGamblesThisWave < config.autoGamblesPerWave && gamble.HasGambleChargeLeft && economy.Gold > 0)
                {
                    var stake = BigInteger.Max(1, (BigInteger)economy.Gold * config.autoGambleStakePercent / 100);
                    AutoApply("begin_gamble", -1, -1, stake.ToString(CultureInfo.InvariantCulture));
                    autoGamblesThisWave++;
                    continue;
                }
                AutoApply("start_wave", -1, -1);
            }
            if (!fighting) { result.error = "Auto strategy exceeded its per-wave action guard."; throw new Stop("strategy_stalled"); }
        }

        private bool ShouldActivateUltimateBeforeRoll()
        {
            if (!commanderAbility.CanActivateUltimate(gamble)) return false;
            return commander.Archetype == CommanderArchetype.ExtraRoll
                || commander.Archetype == CommanderArchetype.DiceCraft
                || commander.Archetype == CommanderArchetype.Combo;
        }

        private bool ShouldActivateUltimateAtSettlement()
        {
            if (!commanderAbility.CanActivateUltimate(gamble)) return false;
            var rank = YahtzeeGambleSystem.EvaluateRank(gamble.Dice);
            switch (commander.Archetype)
            {
                case CommanderArchetype.BetSize:
                    return YahtzeeGambleSystem.GetMultiplier(rank) >= 1f;
                case CommanderArchetype.Jackpot:
                    return rank >= YahtzeeRank.Triple;
                case CommanderArchetype.Downside:
                    return YahtzeeGambleSystem.CalculateReturn(manualStake, rank, commander, rules) < manualStake;
                default:
                    return false;
            }
        }

        private void AutoApply(string id, int index, int expectedId, string stake = null, int holdMask = -1)
        {
            Apply(new LabAction { tick = tick, id = id, index = index, expectedId = expectedId,
                stake = stake, holdMask = holdMask }, actions.entries.Count);
            var last = actions.entries[actions.entries.Count - 1];
            if (!last.accepted) { result.error = "Auto action " + id + " rejected: " + last.reason; throw new Stop("strategy_stalled"); }
        }

        private static int RulePriority(RuleDefinition rule)
        {
            switch (rule.Effect)
            {
                case RuleEffect.TowerDamageMod: return 100;
                case RuleEffect.TowerAttackSpeedMod: return 95;
                case RuleEffect.DoubleAttackChance: return 90;
                case RuleEffect.BonusDamagePerHit: return 85;
                case RuleEffect.TowerPctCurrentHp: return 80;
                case RuleEffect.KillRewardMod: return 75;
                case RuleEffect.ClearBonusMod: return 70;
                case RuleEffect.BaseRepairPct: return 65;
                default: return rule.Domain == RuleDomain.Tower ? 55 : rule.Domain == RuleDomain.Defense ? 45 : 20;
            }
        }

        private int CardPriority(UpgradeOption card)
        {
            if (card.IsSummon) return board.Towers.Count < 2 ? 110 : board.Towers.Count < 4 ? 85 : 30;
            if (card.GainAxis == AxisKind.D) return 100;
            if (card.GainAxis == AxisKind.S) return 90;
            if (card.Kind == UpgradeCardKind.Branch) return 80;
            return 60;
        }

        private void Apply(LabAction a, int ordinal)
        {
            cause = Add("action", a.id);
            var row = new ActionRecord { tick = tick, ordinal = ordinal, id = a.id,
                index = a.index, expectedId = a.expectedId, stake = a.stake, holdMask = a.holdMask };
            actions.entries.Add(row);
            string reject = null;
            if (fighting) reject = "prep_required";
            else if (manualGambleActive && a.id != "reroll_gamble" && a.id != "settle_gamble" && a.id != "activate_ultimate")
                reject = "gamble_in_progress";
            else switch (a.id)
            {
                case "draw":
                    if (rules.IsPanelOpen) reject = "rule_choice_required";
                    else if (upgrades.Phase != UpgradePhase.Idle) reject = "draft_already_open";
                    else if (economy.Gold < upgrades.GetNextDraftCost(number)) reject = "insufficient_gold";
                    else if (!upgrades.BeginDraft(number)) reject = "no_legal_offers";
                    else
                    {
                        rules.FireTrigger(RuleTrigger.OnTowerRoll, new RuleTriggerArgs(waveIndex: number, gold: economy.Gold, amount: upgrades.PaidCost));
                        rules.NotifyTowerRolled();
                        Add("card_offers", JsonUtility.ToJson(new Offers { entries = upgrades.Options }));
                    }
                    break;
                case "select_card":
                    if (rules.IsPanelOpen || upgrades.Phase != UpgradePhase.DraftPresenting) reject = "no_card_offer";
                    else if (a.index < 0 || a.index >= upgrades.Options.Length || upgrades.Options[a.index] == null) reject = "invalid_index";
                    else if (a.expectedId >= 0 && upgrades.Options[a.index].Id != a.expectedId) reject = "id_not_offered";
                    else
                    {
                        var offer = upgrades.Options[a.index];
                        var before = board.GetTowerAtSlot(offer.TargetSlot);
                        var detail = new CardSelection {
                            option = offer, cost = upgrades.PaidCost.ToString(),
                            towerId = before != null ? before.Id : 0,
                            tierBefore = before != null ? before.Tier : 0,
                            investedBefore = before != null ? before.TotalInvested.ToString() : "0"
                        };
                        if (!upgrades.SelectOption(a.index)) reject = "illegal_card_selection";
                        else
                        {
                            var after = board.GetTowerAtSlot(offer.TargetSlot);
                            if (after != null)
                            {
                                detail.towerId = after.Id; detail.faction = after.Faction.ToString();
                                detail.slot = after.Slot; detail.tierAfter = after.Tier;
                                detail.investedAfter = after.TotalInvested.ToString();
                            }
                            Add("card_selected", JsonUtility.ToJson(detail));
                        }
                    }
                    break;
                case "select_rule":
                    if (!rules.IsPanelOpen) reject = "no_rule_offer";
                    else
                    {
                        var offer = rules.GetDraftChoice(a.index);
                        if (offer == null) reject = "invalid_index";
                        else if (a.expectedId >= 0 && offer.RuleId != a.expectedId) reject = "id_not_offered";
                        else if (!config.allowedRules.Contains(offer.RuleId)) reject = "rule_disallowed";
                        else if (!rules.ApplyChoice(a.index)) reject = "illegal_rule_selection";
                        else
                        {
                            hp.ApplyMaxHpMultiplier(rules.BaseMaxHpMultiplier);
                            Add("rule_selected", offer.RuleId.ToString());
                            Add("rule_selected_detail", JsonUtility.ToJson(new RuleSelection {
                                ruleId = offer.RuleId, name = offer.RuleName, tier = offer.Tier.ToString(),
                                domain = offer.Domain.ToString(), effect = offer.Effect.ToString(),
                                description = offer.Description }));
                        }
                    }
                    break;
                case "gamble":
                    if (rules.IsPanelOpen || upgrades.Phase != UpgradePhase.Idle) reject = "choice_required";
                    else if (!BigInteger.TryParse(a.stake, NumberStyles.Integer, CultureInfo.InvariantCulture, out var stake) || stake <= 0) reject = "invalid_stake";
                    else if (!gamble.HasGambleChargeLeft) reject = "no_gamble_charge";
                    else if (economy.Gold < stake) reject = "insufficient_gold";
                    else if (!ResolveGamble(stake)) reject = "gamble_failed";
                    break;
                case "begin_gamble":
                    if (rules.IsPanelOpen || upgrades.Phase != UpgradePhase.Idle) reject = "choice_required";
                    else if (!BigInteger.TryParse(a.stake, NumberStyles.Integer, CultureInfo.InvariantCulture, out var manualBet) || manualBet <= 0) reject = "invalid_stake";
                    else if (!gamble.HasGambleChargeLeft) reject = "no_gamble_charge";
                    else if (economy.Gold < manualBet) reject = "insufficient_gold";
                    else if (!BeginGamble(manualBet)) reject = "gamble_failed";
                    break;
                case "reroll_gamble":
                    if (!manualGambleActive) reject = "no_open_gamble";
                    else if (gamble.ManualFreeRerollsRemaining <= 0) reject = "no_rerolls_left";
                    else if (a.holdMask < 0 || a.holdMask > 31) reject = "invalid_hold_mask";
                    else
                    {
                        var before = gamble.Dice.ToArray();
                        var held = Enumerable.Range(0, 5).Select(i => (a.holdMask & (1 << i)) != 0).ToArray();
                        gamble.RerollManual(held);
                        result.rerolls++;
                        Add("gamble_reroll", JsonUtility.ToJson(new RerollDetail {
                            holdMask = a.holdMask, before = before, after = gamble.Dice.ToArray(),
                            remaining = gamble.ManualFreeRerollsRemaining
                        }));
                    }
                    break;
                case "settle_gamble":
                    if (!manualGambleActive) reject = "no_open_gamble";
                    else if (!SettleGamble()) reject = "gamble_failed";
                    break;
                case "activate_ultimate":
                    if (rules.IsPanelOpen || upgrades.Phase != UpgradePhase.Idle) reject = "choice_required";
                    else if (!commanderAbility.CanActivateUltimate(gamble)) reject = "ultimate_not_ready";
                    else
                    {
                        var before = commanderAbility.UltimateChargeValue;
                        var goldBefore = economy.Gold;
                        if (!commanderAbility.ActivateUltimate(economy, gamble)) reject = "ultimate_failed";
                        else
                        {
                            result.ultimates++;
                            Add("ultimate_activated", JsonUtility.ToJson(new UltimateDetail {
                                commanderId = commander.CommanderId, commanderName = commander.DisplayName,
                                abilityName = commander.UltimateName, description = commander.UltimateDescription,
                                reason = UltimateReason(), chargeBefore = before,
                                chargeAfter = commanderAbility.UltimateChargeValue,
                                goldBefore = goldBefore.ToString(CultureInfo.InvariantCulture),
                                goldAfter = economy.Gold.ToString(CultureInfo.InvariantCulture)
                            }));
                        }
                    }
                    break;
                case "start_wave":
                    if (rules.IsPanelOpen || upgrades.Phase != UpgradePhase.Idle) reject = "choice_required";
                    else
                    {
                        rules.BeginWaveRuntime(); fighting = true; Set(commanderAbility, "currentGameState", GameState.WaveCombat); wave.BeginWave(number);
                        var free = rules.ApplyNextWaveOpening(wave);
                        for (int i = 0; i < free && !board.IsFull; i++) board.RollRandomTower();
                        Add("wave_started", wave.TargetCount.ToString());
                    }
                    break;
                default: reject = "unknown_action_id"; break;
            }
            row.accepted = reject == null; row.reason = reject ?? "accepted";
            Add("action_result", row.reason); cause = 0;
        }

        private bool ResolveGamble(BigInteger stake)
        {
            var balanceBefore = economy.Gold;
            if (!economy.TrySpendGold(stake)) return false;
            var chargesBefore = gamble.GamblesAvailable;
            if (!gamble.TryConsumeGambleCharge()) { economy.AddGold(stake); return false; }
            gamble.SetSettlementBalanceBeforeStake(balanceBefore);
            var baseCost = economy.GetTowerRollCost(number);
            var towerCost = rules.GetTowerRollCost(baseCost);
            rules.UpdateCurrentTowerRollCost(towerCost);
            var outcome = gamble.Resolve(stake, commander, commanderAbility, rules, number, towerCost, GetBossBounty(number));
            if (outcome == null)
            {
                economy.AddGold(stake);
                gamble.CancelOpenGambleEntry();
                return false;
            }
            return CompleteGamble(outcome, stake, balanceBefore, chargesBefore);
        }

        private bool BeginGamble(BigInteger stake)
        {
            manualBalanceBefore = economy.Gold;
            if (!economy.TrySpendGold(stake)) return false;
            manualChargesBefore = gamble.GamblesAvailable;
            if (!gamble.TryConsumeGambleCharge()) { economy.AddGold(stake); return false; }
            gamble.SetSettlementBalanceBeforeStake(manualBalanceBefore);
            manualStake = stake;
            manualGambleActive = true;
            var free = 2 + commanderAbility.ConsumeFreeRerollsForGamble() + rules.PrepRerollBonus;
            gamble.BeginManualRoll(commanderAbility, free);
            Add("gamble_roll", JsonUtility.ToJson(new RollDetail {
                stake = stake.ToString(CultureInfo.InvariantCulture), dice = gamble.Dice.ToArray(),
                freeRerolls = gamble.ManualFreeRerollsRemaining,
                biasedFace = gamble.BiasedFace, biasedFaceProbability = gamble.BiasedFaceProbability
            }));
            return true;
        }

        private bool SettleGamble()
        {
            var baseCost = economy.GetTowerRollCost(number);
            var towerCost = rules.GetTowerRollCost(baseCost);
            rules.UpdateCurrentTowerRollCost(towerCost);
            var outcome = gamble.ResolveManual(manualStake, commander, commanderAbility, rules,
                number, towerCost, GetBossBounty(number));
            if (outcome == null) return false;
            manualGambleActive = false;
            return CompleteGamble(outcome, manualStake, manualBalanceBefore, manualChargesBefore);
        }

        private bool CompleteGamble(GambleResult outcome, BigInteger stake, BigInteger balanceBefore, int chargesBefore)
        {
            var beforeCredit = economy.Gold;
            var credited = outcome.ReturnAmount + outcome.RuleGoldReward;
            economy.AddGold(credited);
            ResultFeedback.Publish(new ResultContribution(ResultResource.Gold, 0, Vector2.zero,
                outcome.HasFeedbackBaseReturn ? outcome.FeedbackBaseReturn : outcome.ReturnAmount,
                economy.Gold - beforeCredit, outcome.HasFeedbackBaseReturn));
            deferredFreeTowers += outcome.RuleFreeTowerCount;
            DeliverFreeTowers();
            rules.FireTrigger(RuleTrigger.OnPayout, new RuleTriggerArgs(
                handTier: (int)outcome.Rank, waveIndex: number, gold: economy.Gold,
                amount: outcome.Profit, dice: outcome.Dice));
            gamble.CancelOpenGambleEntry();
            result.gambles++;
            totalGambleStake += stake;
            totalGambleReturn += credited;
            Add("gamble_resolved", JsonUtility.ToJson(new GambleDetail {
                stake = stake.ToString(CultureInfo.InvariantCulture), payout = outcome.Payout.ToString(CultureInfo.InvariantCulture),
                refund = outcome.Refund.ToString(CultureInfo.InvariantCulture), ruleGoldReward = outcome.RuleGoldReward.ToString(CultureInfo.InvariantCulture),
                credited = credited.ToString(CultureInfo.InvariantCulture), profit = outcome.Profit.ToString(CultureInfo.InvariantCulture),
                goldBefore = balanceBefore.ToString(CultureInfo.InvariantCulture), goldAfter = economy.Gold.ToString(CultureInfo.InvariantCulture),
                chargesBefore = chargesBefore, chargesAfter = gamble.GamblesAvailable, freeTowers = outcome.RuleFreeTowerCount,
                rank = outcome.Rank.ToString(), pattern = outcome.Pattern, dice = outcome.Dice
            }));
            return true;
        }

        private string UltimateReason()
        {
            switch (commander.Archetype)
            {
                case CommanderArchetype.ExtraRoll: return "extra_rerolls_before_roll";
                case CommanderArchetype.DiceCraft: return "six_bias_before_roll";
                case CommanderArchetype.Combo: return "prep_combo_before_roll";
                case CommanderArchetype.BetSize: return manualGambleActive ? "winning_hand_before_settlement" : "next_payout_boost";
                case CommanderArchetype.Jackpot: return manualGambleActive ? "promote_observed_hand" : "next_rank_promotion";
                case CommanderArchetype.Downside: return manualGambleActive ? "observed_loss_protection" : "next_loss_protection";
                default: return "ready";
            }
        }

        private void DeliverFreeTowers()
        {
            while (deferredFreeTowers > 0 && board.RollRandomTower())
            {
                deferredFreeTowers--;
                var tower = board.Towers[board.Towers.Count - 1];
                ResultFeedback.Publish(new ResultContribution(ResultResource.TowerCount, tower.Id,
                    board.GetTowerWorldPosition(tower), 0f, 1f));
            }
        }

        private static BigInteger GetBossBounty(int waveIndex)
        {
            foreach (var enemy in EnemyPrefabCatalog.LoadRequired())
                if (enemy != null && enemy.Archetype == EnemyArchetype.Boss)
                    return ChaosDiceDefaults.ScaleBounty(enemy.GoldReward, waveIndex);
            return 0;
        }

        private void GoldChanged()
        {
            var delta = economy.Gold - observedGold; observedGold = economy.Gold;
            if (delta != 0) Add("gold_delta", delta.ToString(CultureInfo.InvariantCulture));
        }
        private void Killed(EnemyRuntime enemy)
        {
            var prior = cause; cause = Add("kill", enemy.Definition.Archetype.ToString(), enemy.Id);
            RunSettlement.Kill(enemy, economy, score, rules); cause = prior;
        }
        private void Leaked(EnemyRuntime enemy)
        {
            var prior = cause; cause = Add("leak", enemy.Definition.LeakDamage.ToString(), enemy.Id);
            result.leaks++; RunSettlement.Leak(enemy, hp, rules, wave); cause = prior;
            if (hp.Hp <= 0) wave.ResetRun();
        }
        private void Cleared(WaveDefinition definition)
        {
            if (hp.Hp <= 0) return;
            var prior = cause; cause = Add("wave_clear", definition.ClearReward.ToString());
            RunSettlement.Clear(definition, economy, score, hp, rules, wave);
            gamble.GrantWaveGambles();
            result.completedWave = number; cleared = true; fighting = false; cause = prior;
        }
        private void Spawned(WaveSystem source, System.Numerics.BigInteger count, System.Numerics.BigInteger target)
        {
            if (source != wave) return;
            result.spawned++; Add("spawn", count + "/" + target);
            rules.ApplyWaveSpawnProgress(source, new ExactHpRatio((BigDyadic)count, (BigDyadic)target));
        }
        private void Effect(RuleTelSignal signal)
        {
            effectCounts.TryGetValue(signal.RuleId, out int count); effectCounts[signal.RuleId] = count + 1;
            Add("rule_telemetry", signal.RuleId + ":" + signal.Kind);
        }
        private void Feedback(ResultContribution value)
        {
            Add("contribution_" + value.Resource, (value.ExactTotal ?? (BigDyadic)value.Total).ToString(), value.TargetId);
        }
        private void Hit(TowerHitObservation hit)
        {
            result.hits++;
            var detail = new HitDetail {
                towerId = hit.TowerId, enemyId = hit.EnemyId,
                rawDamage = hit.RawDamage.ToString(), effectiveDamage = hit.EffectiveDamage.ToString(),
                critStacks = hit.CritStacks, isDot = hit.IsDot, isSpreadSecondary = hit.IsSpreadSecondary
            };
            Add("hit", JsonUtility.ToJson(detail), hit.EnemyId);
            if (result.hits == 1 || hit.RawDamage > largestHit)
            {
                largestHit = hit.RawDamage;
                result.maxHitDamage = detail.rawDamage;
                result.maxHitEffectiveDamage = detail.effectiveDamage;
                result.maxHitTowerId = hit.TowerId;
                result.maxHitEnemyId = hit.EnemyId;
                result.maxHitWave = number;
                result.maxHitTick = tick;
                result.maxHitCritStacks = hit.CritStacks;
                result.maxHitIsDot = hit.IsDot;
            }
            if (result.hits == 1 || hit.EffectiveDamage > largestEffectiveHit)
            {
                largestEffectiveHit = hit.EffectiveDamage;
                result.maxEffectiveDamage = detail.effectiveDamage;
                result.maxEffectiveTowerId = hit.TowerId;
                result.maxEffectiveEnemyId = hit.EnemyId;
                result.maxEffectiveWave = number;
                result.maxEffectiveTick = tick;
                result.maxEffectiveCritStacks = hit.CritStacks;
                result.maxEffectiveIsDot = hit.IsDot;
            }
        }
        private int Add(string kind, string value, int entity = 0)
        {
            if (events.entries.Count >= config.maxEvents) throw new Stop("event_limit");
            int id = events.entries.Count + 1;
            events.entries.Add(new LabEvent { id = id, causeId = cause, tick = tick, wave = number, kind = kind, value = value, entityId = entity });
            return id;
        }
        private static void Set(object target, string field, object value)
        {
            var member = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            if (member == null) throw new MissingFieldException(target.GetType().Name, field);
            member.SetValue(target, value);
        }
        public static string Hash(string text)
        {
            using (var hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", "").ToLowerInvariant();
        }
        [Serializable] private sealed class Offers { public UpgradeOption[] entries; }
        [Serializable] private sealed class CardSelection
        {
            public UpgradeOption option;
            public string cost, faction, investedBefore, investedAfter;
            public int towerId, slot, tierBefore, tierAfter;
        }
        [Serializable] private sealed class RuleSelection
        {
            public int ruleId;
            public string name, tier, domain, effect, description;
        }
        [Serializable] private sealed class HitDetail
        {
            public int towerId, enemyId, critStacks;
            public string rawDamage, effectiveDamage;
            public bool isDot, isSpreadSecondary;
        }
        [Serializable] private sealed class GambleDetail
        {
            public string stake, payout, refund, ruleGoldReward, credited, profit, goldBefore, goldAfter;
            public string rank, pattern;
            public int chargesBefore, chargesAfter, freeTowers;
            public int[] dice;
        }
        [Serializable] private sealed class RollDetail
        {
            public string stake;
            public int[] dice;
            public int freeRerolls, biasedFace;
            public float biasedFaceProbability;
        }
        [Serializable] private sealed class RerollDetail
        {
            public int holdMask, remaining;
            public int[] before, after;
        }
        [Serializable] private sealed class UltimateDetail
        {
            public int commanderId;
            public string commanderName, abilityName, description, reason, goldBefore, goldAfter;
            public float chargeBefore, chargeAfter;
        }
        [Serializable] private sealed class BoardSnapshot { public TowerSnapshot[] entries; }
        [Serializable] private sealed class TowerSnapshot
        {
            public int id, slot, tier;
            public string faction, invested;
            public float cooldown;
            public UpgradeState upgrade;
        }
    }
}
