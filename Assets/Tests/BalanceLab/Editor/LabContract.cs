using System;
using System.Collections.Generic;

namespace ChaosDice.BalanceLab
{
    [Serializable] public sealed class LabConfig
    {
        public int schemaVersion = 1;
        public string gameVersion = "current";
        public string rulesVersion = "current";
        public string mode = "normal";
        public string map = "lab-six-slot-v1";
        public int seed = 20261021, firstWave = 1, lastWave = 1;
        public int startingGold = 150, startingHp = 100;
        public float tickSeconds = 0.05f;
        public int maxTicks = 8000, maxEvents = 20000, maxWallSeconds = 30;
        public string[] allowedTowers = { "Alley", "Sniper", "Witch" };
        public int[] allowedRules = new int[0]; // Empty means no augment may be selected.
        public string[] initialTowers = new string[0];
        public int[] initialRules = new int[0];
        public LabAction[] actions = new LabAction[0];
        public bool autoPlay;
        public int commanderId = 0; // -1 selects a seeded random commander from the actual CSV roster.
        public int autoDrawsPerWave = 3;
        public int autoGamblesPerWave = 3; // All available charges; the real bank caps at three.
        public int autoGambleStakePercent = 25;
    }

    [Serializable] public sealed class LabAction
    {
        public int tick;
        public string id;
        public int index = -1;
        public int expectedId = -1;
        public string stake;
        public int holdMask = -1; // Bit i = hold die i (0..4) during a manual reroll.
    }

    [Serializable] public sealed class ActionRecord
    {
        public int tick, ordinal;
        public string id;
        public int index, expectedId;
        public string stake;
        public int holdMask;
        public bool accepted;
        public string reason;
    }

    [Serializable] public sealed class LabEvent
    {
        public int id, causeId, tick, wave, entityId;
        public string kind, value;
    }

    [Serializable] public sealed class EffectCount
    {
        public int ruleId, telemetryCount;
    }

    [Serializable] public sealed class LabResult
    {
        public string termination, error, mode, gameVersion, rulesVersion, coreDigest;
        public int seed, ticks, wave, hp, completedWave, leaks, spawned;
        public long gold, goldDelta;
        public string kills, damage;
        public string finalBoardJson;
        public int[] activeRules;
        public int hits, maxHitTowerId, maxHitEnemyId, maxHitWave, maxHitTick, maxHitCritStacks;
        public bool maxHitIsDot;
        public string maxHitDamage, maxHitEffectiveDamage;
        public int maxEffectiveTowerId, maxEffectiveEnemyId, maxEffectiveWave, maxEffectiveTick, maxEffectiveCritStacks;
        public bool maxEffectiveIsDot;
        public string maxEffectiveDamage;
        public bool anomalyCandidate;
        public int gambles;
        public int rerolls;
        public int commanderId, ultimates, ultimateCharge;
        public string commanderName;
        public string totalGambleStake, totalGambleReturn;
        public List<EffectCount> effects = new List<EffectCount>();
        public string[] limitations = {
            "Editor fixed-step component execution; no rendered scene, physics, services, or account meta. Auto-play uses the core manual hold/reroll path and a one-roll expected-utility heuristic; it does not prove global optimality.",
            "lab-six-slot-v1 is a frozen test geometry, not a claim to reproduce the current authored scene.",
            "Effect counts measure emitted RuleTel signals; passive modifiers and silent behavior calls are not activation counts.",
            "Causal IDs describe synchronous action/kill/clear/step scopes, not complete per-projectile causal chains.",
            "Same-version local replay comparison is required; cross-platform determinism is not guaranteed."
        };
    }

    [Serializable] public sealed class ActionLog { public List<ActionRecord> entries = new List<ActionRecord>(); }
    [Serializable] public sealed class EventLog { public List<LabEvent> entries = new List<LabEvent>(); }
    [Serializable] public sealed class RunMetadata { public string runId, utc, unity, configSource; }
}
