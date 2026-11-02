using BigInteger = System.Numerics.BigInteger;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChaosDice
{
    public enum GameState
    {
        CommanderSelect,
        PrepPhase,
        WaveCombat,
        RuleDraft,
        GameOver
    }

    public enum TowerFaction
    {
        Alley,
        Sniper,
        Witch
    }

    public enum TowerUniqueAxis
    {
        Crit,
        Pierce,
        Duration
    }

    public enum TowerAttackType
    {
        Single,
        PierceLine,
        AreaDoT
    }

    public enum EnemyArchetype
    {
        Grunt,
        Runner,
        Brute,
        Boss
    }

    public enum WaveKind
    {
        Normal,
        Spike,
        Boss
    }

    public enum CommanderArchetype
    {
        BetSize,
        ExtraRoll,
        Jackpot,
        Downside,
        DiceCraft,
        Combo
    }

    public enum GambleState
    {
        Idle,
        Rolling,
        Holding,
        Resolving,
        Payout
    }

    public enum YahtzeeRank
    {
        None = 0,
        OnePair = 1,
        TwoPair = 2,
        Triple = 3,
        FullHouse = 4,
        FourOfAKind = 5,
        Straight = 6,
        Yahtzee = 7
    }

    public enum HandRank
    {
        None = 0,
        OnePair = 1,
        TwoPair = 2,
        Triple = 3,
        FullHouse = 4,
        Straight = 5,
        FourKind = 6,
        Yacht = 7
    }

    [Serializable]
    public struct BoardPosition : IEquatable<BoardPosition>
    {
        public int X;
        public int Depth;

        public BoardPosition(int x, int depth)
        {
            X = x;
            Depth = depth;
        }

        public bool Equals(BoardPosition other)
        {
            return X == other.X && Depth == other.Depth;
        }
    }

    [Serializable]
    public sealed class TowerDefinition
    {
        public TowerFaction Faction;
        public string DisplayName;
        public Color Color;
        public float Damage;
        public float Range;
        // AreaDoT uses RedeployInterval instead of FireInterval.
        public float FireInterval;
        public float SplashRadius;
        public TowerAttackType AttackType;
        public int BasePierceCount;
        public float PierceFalloff;
        public float CritChance;
        public float CritMult;
        public float BeamPathMult;
        public TowerUniqueAxis UniqueAxis = TowerUniqueAxis.Duration;
        public string UniqueAxisName;
        public string UniqueAxisNote;
        public string UniqueAxisUnit;
        public float DotTickDamage;
        public float DotDuration;
        public float RedeployInterval;
        public float DotTickInterval;
        public string PrefabId;
        public string FireFlashVfxId;
        public string ProjectileVfxId;
        public string ImpactVfxId;
    }

    [Serializable]
    public sealed class TowerInstance
    {
        public int Id;
        public TowerFaction Faction;
        public int Tier;
        public int Slot;
        public BigInteger TotalInvested;
        public UpgradeState Upgrade = new UpgradeState();
        public float Cooldown;
        public GameObject View;
    }

    [Serializable]
    public sealed class EnemyDefinition
    {
        public EnemyArchetype Archetype;
        public string DisplayName;
        public Color Color;
        public float MaxHp;
        [NonSerialized] private BigDyadic? exactMaxHp;
        public BigDyadic ExactMaxHp => exactMaxHp ?? (BigDyadic)MaxHp;
        internal void SetScaledMaxHp(int value) { exactMaxHp = value; MaxHp = value; }
        public float MoveSpeed;
        public long GoldReward;
        public int LeakDamage;
        public float SpawnCost;
    }

    public sealed class EnemyRuntime
    {
        public int Id;
        public EnemyDefinition Definition;
        public BigDyadic Hp;
        public Vector2 Position;
        public float AnimPhase;
        public float HitFlashRemaining;
        public float HitFlashDuration;
        public float HitFlashCooldown;
        public EnemyViewProfile ViewProfile;
        public EnemyStatusVisual StatusVisual;
        public GameObject View;
        internal RectTransform HitVisual;
    }

    [Serializable]
    public sealed class WaveDefinition
    {
        public BigInteger WaveNumber;
        public WaveKind Kind;
        public float SpawnInterval;
        public WavePlan SpawnPlan;
        public BigInteger ClearReward;
        public float RequiredPower;
    }

    [Serializable]
    public sealed class CommanderBranchDisplay
    {
        public string Name;
        public string Description;
        public string Icon;
        public string[] Values;

        public CommanderBranchDisplay()
        {
        }

        public CommanderBranchDisplay(string name, string description, string icon, string[] values)
        {
            Name = name;
            Description = description;
            Icon = icon;
            Values = values;
        }
    }

    [Serializable]
    public sealed class CommanderProfile
    {
        public int CommanderId;
        public string Id;
        public string DisplayName;
        public CommanderArchetype Archetype;
        public string GamblingStyleLabel;
        public string PassiveSummary;
        public string UltimateSummary;
        public string PassiveAbilityId;
        public string UltimateAbilityId;
        public string PassiveName;
        public string PassiveDescription;
        public string UltimateName;
        public string UltimateDescription;
        public CommanderBranchDisplay[] PassiveBranches;
        public CommanderBranchDisplay[] UltimateBranches;
        public string FullBodySpritePath;
        public string PortraitSpritePath;
    }

    public sealed class GambleResult
    {
        // Set by GameLoopManager only after the economy has received the confirmed payout.
        public long SettlementId { get; internal set; }
        public BigInteger ConfirmedReturnAmount { get; internal set; }
        public BigInteger ConfirmedNetProfit { get; internal set; }
        public BigInteger ConfirmedGoldBalance { get; internal set; }
        public YahtzeeRank Rank;
        // Rank of the rolled faces before rule effects adjust the settlement tier.
        public YahtzeeRank RolledRank;
        public BigInteger Stake;
        public BigInteger BalanceBeforeStake;
        public BigInteger Payout;
        public BigInteger Refund;
        public int[] Dice;
        // Preserve the physical UI slot order. Dice remains sorted for existing settlement consumers.
        public int[] DiceInSlotOrder;
        public string Pattern;
        public float Multiplier;
        /// <summary>Unrounded payout rate for the betting table; actual settlement keeps Multiplier.</summary>
        public float? QuotedMultiplier;
        // Retain the rule settlement channel when a commander replaces the base payout.
        public float RulePayoutFactor = 1f;
        public BigInteger RuleGoldReward;
        public IReadOnlyList<AugmentSettlementFactor> AugmentFactors { get; internal set; }
        internal GambleIncomeTrace IncomeTrace;
        internal IReadOnlyList<AugmentSettlementFactor> IncomeRows;
        public BigInteger IncomeBaseline { get; internal set; }
        public bool IncomeTraceReconciled { get; internal set; }
        public int RuleFreeTowerCount;
        public BigInteger RuleBossBounty;
        public BigInteger RuleWaveIndex;
        public BigInteger FeedbackBaseReturn;
        public bool HasFeedbackBaseReturn;

        public BigInteger ReturnAmount => Payout + Refund;
        public BigInteger Profit => ReturnAmount - Stake;
    }

    [Serializable]
    public sealed class RunHandLog
    {
        public const int RankCount = 8;
        public int[] Counts = new int[RankCount];
        public int TotalGambles;
        public BigInteger RunBestPayout;
        public HandRank RunBestHand;

        public void Reset()
        {
            EnsureCounts();
            for (var i = 0; i < Counts.Length; i++)
            {
                Counts[i] = 0;
            }

            TotalGambles = 0;
            RunBestPayout = 0;
            RunBestHand = HandRank.None;
        }

        public RunHandLog Clone()
        {
            EnsureCounts();
            return new RunHandLog
            {
                Counts = CopyCounts(Counts),
                TotalGambles = TotalGambles,
                RunBestPayout = RunBestPayout,
                RunBestHand = RunBestHand
            };
        }

        public void EnsureCounts()
        {
            if (Counts == null || Counts.Length != RankCount)
            {
                var source = Counts;
                Counts = new int[RankCount];
                if (source != null)
                {
                    Array.Copy(source, Counts, Mathf.Min(source.Length, Counts.Length));
                }
            }
        }

        internal static int[] CopyCounts(int[] source)
        {
            var copy = new int[RankCount];
            if (source != null)
            {
                Array.Copy(source, copy, Mathf.Min(source.Length, copy.Length));
            }

            return copy;
        }
    }

    [Serializable]
    public sealed class PlayRecord
    {
        public int[] CumulativeHandCounts = new int[RunHandLog.RankCount];
        public int TotalGambles;
        public BigInteger HighestPayout;
        public HandRank HighestPayoutHand;
        public int YachtCount;
        public int HighTierCount;

        public int TotalRuns;
        public System.Numerics.BigInteger TotalKills;
        public void EnsureCounts()
        {
            if (CumulativeHandCounts == null || CumulativeHandCounts.Length != RunHandLog.RankCount)
            {
                CumulativeHandCounts = RunHandLog.CopyCounts(CumulativeHandCounts);
            }

            TotalGambles = Mathf.Max(0, TotalGambles);
            HighestPayout = BigInteger.Max(0, HighestPayout);
            YachtCount = Mathf.Max(0, YachtCount);
            HighTierCount = Mathf.Max(0, HighTierCount);
            TotalRuns = Mathf.Max(0, TotalRuns);
            TotalKills = System.Numerics.BigInteger.Max(0, TotalKills);
            HighestPayoutHand = ClampHandRank(HighestPayoutHand);
        }

        public PlayRecord Clone()
        {
            EnsureCounts();
            return new PlayRecord
            {
                CumulativeHandCounts = RunHandLog.CopyCounts(CumulativeHandCounts),
                TotalGambles = TotalGambles,
                HighestPayout = HighestPayout,
                HighestPayoutHand = HighestPayoutHand,
                YachtCount = YachtCount,
                HighTierCount = HighTierCount,
                TotalRuns = TotalRuns,
                TotalKills = TotalKills
            };
        }

        public static HandRank ClampHandRank(HandRank rank)
        {
            return (int)rank >= 0 && (int)rank < RunHandLog.RankCount ? rank : HandRank.None;
        }
    }

    public static class ChaosDiceDefaults
    {
        public static CommanderProfile[] CreateCommanders()
        {
            return new[]
            {
                CreateCommander(0, "bet_size", "\uB300\uBC15", CommanderArchetype.BetSize, "\uD55C\uBC29 \uBCA0\uD305", "\uBCA0\uD305\uC561\uC774 \uD074\uC218\uB85D \uC2B9\uB9AC \uC871\uBCF4 \uBC30\uC728\uC774 \uC99D\uAC00\uD569\uB2C8\uB2E4.", "\uB2E4\uC74C \uBCA0\uD305 \uBC30\uB2F9\uC744 \uD06C\uAC8C \uD0A4\uC6C1\uB2C8\uB2E4.", "daebak_passive_bet_size", "daebak_ultimate_all_in_jackpot", "commander_00_daebak.png", "commander_portrait_daebak_circle_alpha-soft.png"),
                CreateCommander(1, "extra_roll", "\uC624\uB69D\uC774", CommanderArchetype.ExtraRoll, "\uCD94\uAC00 \uAD74\uB9BC", "\uAF5D \uC871\uBCF4\uB97C \uD55C \uBC88 \uB354 \uBCF5\uAD6C\uD560 \uAE30\uD68C\uB97C \uC90D\uB2C8\uB2E4.", "\uC774\uBC88 \uB3C4\uBC15\uC5D0 \uBB34\uB8CC \uB9AC\uB864\uC744 \uB300\uB7C9\uC73C\uB85C \uC90D\uB2C8\uB2E4.", "ottugi_passive_extra_roll", "ottugi_ultimate_free_rerolls", "commander_01_oddugi.png", "commander_portrait_ottugi_circle_alpha-soft.png"),
                CreateCommander(2, "jackpot", "\uB7ED\uD0A4", CommanderArchetype.Jackpot, "\uC7AD\uD31F", "\uC57C\uCD94\uC640 \uD3EC\uCE74\uC778\uB4DC \uBC30\uC728\uC774 \uC99D\uAC00\uD569\uB2C8\uB2E4.", "\uB2E4\uC74C \uC815\uC0B0\uC758 \uC871\uBCF4\uB97C \uD55C \uB2E8\uACC4 \uC62C\uB9BD\uB2C8\uB2E4.", "lucky_passive_jackpot_multiplier", "lucky_ultimate_rank_ladder", "commander_02_lucky.png", "commander_portrait_lucky_circle_facefix_alpha-soft.png"),
                CreateCommander(3, "downside", "\uB178\uC7A5", CommanderArchetype.Downside, "\uD558\uBC29 \uBCF4\uD638", "\uC190\uC2E4 \uC815\uC0B0 \uC2DC \uC190\uC2E4\uBD84\uC758 \uC77C\uBD80\uB97C \uD658\uAE09\uD569\uB2C8\uB2E4.", "\uC774\uBC88 \uBCA0\uD305\uC758 \uC190\uC2E4\uC744 \uD06C\uAC8C \uBCF4\uD638\uD569\uB2C8\uB2E4.", "nojang_passive_loss_refund", "nojang_ultimate_loss_guard", "commander_03_nojang.png", "commander_portrait_nojang_circle_alpha-soft.png"),
                CreateCommander(4, "dice_craft", "\uC7A5\uACE0", CommanderArchetype.DiceCraft, "\uB0A9\uC8FC\uC0AC\uC704", "\uBAA8\uB4E0 \uC8FC\uC0AC\uC704\uC5D0 6\uC774 \uC798 \uB098\uC635\uB2C8\uB2E4.", "\uC774\uBC88 \uB3C4\uBC15 6 \uD655\uB960\uC744 \uD06C\uAC8C \uC62C\uB9BD\uB2C8\uB2E4.", "jango_passive_loaded_six", "jango_ultimate_lucky_six", "commander_04_jango.png", "commander_portrait_jango_circle_alpha-soft.png"),
                CreateCommander(5, "combo", "\uBC88\uAC1C", CommanderArchetype.Combo, "\uC5F0\uC1C4 \uCF64\uBCF4", "\uC900\uBE44 \uB2E8\uACC4\uC5D0\uC11C \uB3C4\uBC15\uC744 \uC5F0\uB2EC\uC544 \uD560\uC218\uB85D \uC774\uAE34 \uBC30\uB2F9\uC774 \uCEE4\uC9D1\uB2C8\uB2E4.", "\uC774\uBC88 \uC900\uBE44 \uB2E8\uACC4 \uB05D\uAE4C\uC9C0 \uCF64\uBCF4\uB97C \uCD5C\uB300\uB85C \uD3ED\uC8FC\uC2DC\uD0B5\uB2C8\uB2E4.", "beongae_passive_combo", "beongae_ultimate_overdrive", "commander_05_beongae.png", "commander_portrait_beongae_circle_alpha-soft.png")
            };
        }

        private static CommanderProfile CreateCommander(int commanderId, string id, string displayName, CommanderArchetype archetype, string styleLabel, string passiveSummary, string ultimateSummary, string passiveAbilityId, string ultimateAbilityId, string fullBodyFileName, string portraitFileName)
        {
            var profile = new CommanderProfile
            {
                CommanderId = commanderId,
                Id = id,
                DisplayName = displayName,
                Archetype = archetype,
                GamblingStyleLabel = styleLabel,
                PassiveSummary = passiveSummary,
                UltimateSummary = ultimateSummary,
                PassiveAbilityId = passiveAbilityId,
                UltimateAbilityId = ultimateAbilityId,
                FullBodySpritePath = "Assets/Art/newCommanders/" + fullBodyFileName,
                PortraitSpritePath = "Assets/Art/Commanders/Portrait/" + portraitFileName
            };
            ApplyCommanderFallbackBranches(profile);
            return profile;
        }

        private static void ApplyCommanderFallbackBranches(CommanderProfile profile)
        {
            switch (profile.Archetype)
            {
                case CommanderArchetype.BetSize:
                    profile.PassiveBranches = Branches(
                        Values("최대 +0.084", "최대 +0.088", "최대 +0.093", "최대 +0.097", "최대 +0.101"),
                        Values("올인 시 +0.013칸", "올인 시 +0.025칸", "올인 시 +0.038칸", "올인 시 +0.051칸", "올인 시 +0.064칸"),
                        Values("베팅x0.004", "베팅x0.007", "베팅x0.011", "베팅x0.014", "베팅x0.018"));
                    profile.UltimateBranches = Branches(
                        Values("x1.87", "x1.94", "x2.01", "x2.08", "x2.15"),
                        Values("게이지 0.020 환급", "게이지 0.040 환급", "게이지 0.062 환급", "게이지 0.085 환급", "게이지 0.105 환급"),
                        Values("확률 6%", "확률 13%", "확률 19%", "확률 25%", "확률 32%"));
                    break;
                case CommanderArchetype.ExtraRoll:
                    profile.PassiveBranches = Branches(
                        Values("74%", "79%", "83%", "88%", "92%"),
                        Values("+0.30칸", "+0.62칸", "+0.92칸", "+1.23칸", "+1.54칸"),
                        Values("20%", "40%", "59%", "79%", "99%"));
                    profile.UltimateBranches = Branches(
                        Values("2.21회", "2.43회", "2.64회", "2.85회", "3.06회"),
                        Values("남긴 1개당 +0.12", "남긴 1개당 +0.25", "남긴 1개당 +0.37", "남긴 1개당 +0.50", "남긴 1개당 +0.62"),
                        Values("확률 5%", "확률 10%", "확률 15%", "확률 21%", "확률 26%"));
                    break;
                case CommanderArchetype.Jackpot:
                    profile.PassiveBranches = Branches(
                        Values("+0.33", "+0.35", "+0.38", "+0.41", "+0.43"),
                        Values("+0.30칸", "+0.62칸", "+0.95칸", "+1.26칸", "+1.58칸"),
                        Values("베팅x0.15", "베팅x0.29", "베팅x0.43", "베팅x0.58", "베팅x0.72"));
                    profile.UltimateBranches = Branches(
                        Values("+1.10단계", "+1.20단계", "+1.30단계", "+1.40단계", "+1.49단계"),
                        Values("환급 0.07", "환급 0.14", "환급 0.22", "환급 0.29", "환급 0.36"),
                        Values("확률 0.7%", "확률 1.3%", "확률 2.0%", "확률 2.6%", "확률 3.3%"));
                    break;
                case CommanderArchetype.Downside:
                    profile.PassiveBranches = Branches(
                        Values("환급 22%", "환급 24%", "환급 26%", "환급 28%", "환급 30%"),
                        Values("손실100당 +0.04칸", "손실100당 +0.08칸", "손실100당 +0.11칸", "손실100당 +0.15칸", "손실100당 +0.19칸"),
                        Values("+1.0%/연패", "+1.9%/연패", "+2.9%/연패", "+3.8%/연패", "+4.8%/연패"));
                    profile.UltimateBranches = Branches(
                        Values("베팅x0.11 하한", "베팅x0.23 하한", "베팅x0.34 하한", "베팅x0.46 하한", "베팅x0.57 하한"),
                        Values("게이지 14% 환급", "게이지 28% 환급", "게이지 42% 환급", "게이지 56% 환급", "게이지 70% 환급"),
                        Values("확률 4%", "확률 7%", "확률 11%", "확률 14%", "확률 18%"));
                    break;
                case CommanderArchetype.DiceCraft:
                    profile.PassiveBranches = Branches(
                        Values("확률 22.35%", "확률 22.70%", "확률 23.05%", "확률 23.40%", "확률 23.75%"),
                        Values("6 하나당 +0.018", "6 하나당 +0.035", "6 하나당 +0.053", "6 하나당 +0.071", "6 하나당 +0.088"),
                        Values("확률 5%", "확률 10%", "확률 15%", "확률 20%", "확률 25%"));
                    profile.UltimateBranches = Branches(
                        Values("확률 38.9%", "확률 39.8%", "확률 40.6%", "확률 41.5%", "확률 42.4%"),
                        Values("게이지 0.18", "게이지 0.35", "게이지 0.53", "게이지 0.71", "게이지 0.88"),
                        Values("+0.7%", "+1.4%", "+2.1%", "+2.8%", "+3.5%"));
                    break;
                case CommanderArchetype.Combo:
                    profile.PassiveBranches = Branches(
                        Values("+7.4%", "+7.7%", "+8.1%", "+8.4%", "+8.8%"),
                        Values("승리당 +0.04", "승리당 +0.09", "승리당 +0.13", "승리당 +0.17", "승리당 +0.21"),
                        Values("확률 4%", "확률 9%", "확률 13%", "확률 17%", "확률 21%"));
                    profile.UltimateBranches = Branches(
                        Values("+5.20단계", "+5.40단계", "+5.65단계", "+5.85단계", "+6.05단계"),
                        Values("게이지 0.15 환급", "게이지 0.30 환급", "게이지 0.45 환급", "게이지 0.57 환급", "게이지 0.71 환급"),
                        Values("확률 4%", "확률 7%", "확률 11%", "확률 14%", "확률 18%"));
                    break;
            }
        }

        private static CommanderBranchDisplay[] Branches(string[] a, string[] b, string[] c)
        {
            return new[]
            {
                new CommanderBranchDisplay("A", string.Empty, string.Empty, a),
                new CommanderBranchDisplay("B", string.Empty, string.Empty, b),
                new CommanderBranchDisplay("C", string.Empty, string.Empty, c)
            };
        }

        private static string[] Values(string rank1, string rank2, string rank3, string rank4, string rank5)
        {
            return new[] { rank1, rank2, rank3, rank4, rank5 };
        }


        public static WaveDefinition CreateWave(BigInteger waveNumber)
        {
            return CreateWave(waveNumber, EnemyPrefabCatalog.LoadRequired());
        }

        // Legacy F1-F4 base growth, shaped by the staged wave_progression profile (2026-10-03).
        internal const float HpGrowth = 1.171f;
        internal const float BountyGrowth = 1.05f;
        internal const float BudgetBase = 6f;
        internal const float BudgetGrowth = 1.12f;
        // GDD #12 F2: decay before spike compression.
        internal const float SpawnDecay = 0.96f;
        internal const float SpawnIntervalMin = 0.10f;
        internal const int SpikePeriod = 5;
        internal const int BossPeriod = 10;
        internal const float SpikeMultiplier = 1.30f;
        internal const float RequiredPowerSafety = 1.5f;
        // GDD #8 F1 — BASE_CLEAR. 2026-07-26 상향(구 10).
        // 근거: design/balance/balance-check-베팅원금-2026-07-26.md — 베팅액 중앙값 +24%,
        //       무도박 수명은 +1웨이브에 그친다.
        internal const int BaseClearReward = 30;
        internal const int ClearRewardGrowth = 3;

        internal static WaveDefinition CreateWave(BigInteger waveNumber, EnemyDefinition[] baseEnemies)
        {
            var normalizedWave = BigInteger.Max(1, waveNumber);
            var kind = GetWaveKind(normalizedWave);
            var budget = CalculateWaveBudget(normalizedWave);
            var scaled = CreateScaledDefinitions(normalizedWave, baseEnemies);
            var types = new List<EnemyDefinition>(4);
            var counts = new List<System.Numerics.BigInteger>(4);
            AddMobCount(types, counts, scaled, EnemyArchetype.Grunt, budget, GetBudgetShare(kind, EnemyArchetype.Grunt, normalizedWave), normalizedWave);
            AddMobCount(types, counts, scaled, EnemyArchetype.Runner, budget, GetBudgetShare(kind, EnemyArchetype.Runner, normalizedWave), normalizedWave);
            AddMobCount(types, counts, scaled, EnemyArchetype.Brute, budget, GetBudgetShare(kind, EnemyArchetype.Brute, normalizedWave), normalizedWave);

            var plan = new WavePlan(types.ToArray(), counts.ToArray(),
                kind == WaveKind.Boss ? FindEnemy(scaled, EnemyArchetype.Boss) : null);

            return new WaveDefinition
            {
                WaveNumber = normalizedWave,
                Kind = kind,
                SpawnInterval = CalculateSpawnInterval(normalizedWave),
                SpawnPlan = plan,
                ClearReward = BaseClearReward + ClearRewardGrowth * (normalizedWave - 1),
                RequiredPower = CalculateRequiredPower(normalizedWave, kind, budget, scaled)
            };
        }

        internal static bool IsBossWave(BigInteger waveNumber)
        {
            return waveNumber > 0 && waveNumber % BossPeriod == 0;
        }

        internal static bool IsSpikeWave(BigInteger waveNumber)
        {
            return waveNumber > 0 && waveNumber % SpikePeriod == 0 && !IsBossWave(waveNumber);
        }

        internal static float CalculateWaveBudget(BigInteger waveNumber)
        {
            var normalizedWave = BigInteger.Max(1, waveNumber);
            var budget = BudgetBase * Mathf.Pow(BudgetGrowth, (float)(normalizedWave - 1))
                * WaveProgressionBalance.ForWave(normalizedWave).BudgetMultiplier;
            return IsSpikeWave(normalizedWave) ? budget * SpikeMultiplier : budget;
        }

        internal static float CalculateSpawnInterval(BigInteger waveNumber)
        {
            var normalizedWave = BigInteger.Max(1, waveNumber);
            var baseInterval = Mathf.Max(
                SpawnIntervalMin,
                WaveSystem.BaseSpawnInterval * Mathf.Pow(SpawnDecay, (float)(normalizedWave - 1)));
            baseInterval *= WaveProgressionBalance.ForWave(normalizedWave).IntervalMultiplier;
            return IsSpikeWave(normalizedWave) ? baseInterval / SpikeMultiplier : baseInterval;
        }

        internal static int ScaleHp(float baseHp, BigInteger waveNumber)
        {
            float raw = baseHp * Mathf.Pow(HpGrowth, (float)(BigInteger.Max(1, waveNumber) - 1))
                * WaveProgressionBalance.ForWave(waveNumber).HpMultiplier;
            if (float.IsNaN(raw) || baseHp <= 0f) throw new InvalidOperationException("Invalid scaled HP.");
            // Compare before converting. A float cannot represent int.MaxValue exactly.
            if ((double)raw >= WaveProgressionBalance.HpCap) return WaveProgressionBalance.HpCap;
            return Mathf.Max(1, Mathf.RoundToInt(raw));
        }

        internal static long ScaleBounty(long baseBounty, BigInteger waveNumber)
        {
            if (baseBounty < 0) throw new ArgumentOutOfRangeException(nameof(baseBounty));
            if (baseBounty == 0) return 0;
            var raw = baseBounty * Mathf.Pow(BountyGrowth, (float)(BigInteger.Max(1, waveNumber) - 1));
            if (float.IsPositiveInfinity(raw) || (double)raw >= GoldMath.Maximum) return GoldMath.Maximum;
            return (long)BigInteger.Min(GoldMath.Maximum, ((BigDyadic)raw).RoundToEven());
        }

        private static WaveKind GetWaveKind(BigInteger waveNumber)
        {
            if (IsBossWave(waveNumber))
            {
                return WaveKind.Boss;
            }

            return IsSpikeWave(waveNumber) ? WaveKind.Spike : WaveKind.Normal;
        }

        private static EnemyDefinition[] CreateScaledDefinitions(BigInteger waveNumber, EnemyDefinition[] baseEnemies)
        {
            if (baseEnemies == null || baseEnemies.Length == 0)
            {
                throw new InvalidOperationException("Enemy database is empty.");
            }

            var scaled = new EnemyDefinition[baseEnemies.Length];
            for (var i = 0; i < baseEnemies.Length; i++)
            {
                var source = baseEnemies[i];
                scaled[i] = new EnemyDefinition
                {
                    Archetype = source.Archetype,
                    DisplayName = source.DisplayName,
                    Color = source.Color,
                    MaxHp = source.MaxHp,
                    MoveSpeed = source.MoveSpeed * WaveProgressionBalance.ForWave(waveNumber).SpeedMultiplier,
                    GoldReward = ScaleBounty(source.GoldReward, waveNumber),
                    LeakDamage = source.LeakDamage * WaveProgressionBalance.ForWave(waveNumber).LeakMultiplier,
                    SpawnCost = source.SpawnCost
                };
                scaled[i].SetScaledMaxHp(ScaleHp(source.MaxHp, waveNumber));
            }

            return scaled;
        }

        private static void AddMobCount(List<EnemyDefinition> types, List<System.Numerics.BigInteger> counts, EnemyDefinition[] enemies, EnemyArchetype archetype, float budget, float share, BigInteger waveNumber)
        {
            if (share <= 0f)
            {
                return;
            }

            var enemy = FindEnemy(enemies, archetype);
            float raw = budget * share / enemy.SpawnCost;
            var count = BigInteger.Max(1, !float.IsNaN(raw) && !float.IsInfinity(raw)
                ? ((BigDyadic)raw).RoundToEven()
                : (WaveNumericModel.Budget(waveNumber) * ExactRational.FromSingle(share) / ExactRational.FromSingle(enemy.SpawnCost)).RoundToEven());
            types.Add(enemy);
            counts.Add(count);
        }

        private static float CalculateRequiredPower(BigInteger waveNumber, WaveKind kind, float budget, EnemyDefinition[] scaled)
        {
            if (float.IsInfinity(budget) || float.IsNaN(budget)) budget = 1f; // Budget cancels from this display-only weighted average.
            var weightedHp = 0f;
            var fractionalCount = 0f;
            var maxHp = 0f;
            var minimumCrossTime = float.PositiveInfinity;
            var mobArchetypes = new[] { EnemyArchetype.Grunt, EnemyArchetype.Runner, EnemyArchetype.Brute };
            for (var i = 0; i < mobArchetypes.Length; i++)
            {
                var archetype = mobArchetypes[i];
                var share = GetBudgetShare(kind, archetype, waveNumber);
                if (share <= 0f)
                {
                    continue;
                }

                var enemy = FindEnemy(scaled, archetype);
                var count = budget * share / enemy.SpawnCost;
                weightedHp += enemy.MaxHp * count;
                fractionalCount += count;
                maxHp = Mathf.Max(maxHp, enemy.MaxHp);
                minimumCrossTime = Mathf.Min(minimumCrossTime, CalculateCrossTime(enemy.MoveSpeed));
            }

            if (float.IsInfinity(weightedHp) || float.IsInfinity(fractionalCount)) return CalculateRequiredPower(waveNumber, kind, 1f, scaled);
            var averageHp = weightedHp / Mathf.Max(float.Epsilon, fractionalCount);
            var arrivalRate = averageHp / CalculateSpawnInterval(waveNumber);
            var burstNeed = maxHp / minimumCrossTime;
            var mobNeed = Mathf.Max(arrivalRate, burstNeed);
            var bossNeed = 0f;
            if (kind == WaveKind.Boss)
            {
                var boss = FindEnemy(scaled, EnemyArchetype.Boss);
                bossNeed = boss.MaxHp / CalculateCrossTime(boss.MoveSpeed);
            }

            return Mathf.Round((mobNeed + bossNeed) * RequiredPowerSafety);
        }

        private static float CalculateCrossTime(float relativeMoveSpeed)
        {
            return WaveSystem.MaxDepth / (relativeMoveSpeed * WaveSystem.LaneSpeedBase);
        }

        private static float GetBudgetShare(WaveKind kind, EnemyArchetype archetype, BigInteger waveNumber)
        {
            if (WaveProgressionBalance.IsIntroWave(waveNumber))
            {
                return archetype == EnemyArchetype.Grunt ? 0.75f : archetype == EnemyArchetype.Runner ? 0.25f : 0f;
            }
            if (kind == WaveKind.Spike)
            {
                switch (archetype)
                {
                    case EnemyArchetype.Grunt: return 0.20f;
                    case EnemyArchetype.Runner: return 0.70f;
                    case EnemyArchetype.Brute: return 0.10f;
                    default: return 0f;
                }
            }

            if (kind == WaveKind.Boss)
            {
                switch (archetype)
                {
                    case EnemyArchetype.Grunt: return 0.50f;
                    case EnemyArchetype.Runner: return 0.50f;
                    default: return 0f;
                }
            }

            switch (archetype)
            {
                case EnemyArchetype.Grunt: return 0.50f;
                case EnemyArchetype.Runner: return 0.30f;
                case EnemyArchetype.Brute: return 0.20f;
                default: return 0f;
            }
        }

        private static EnemyDefinition FindEnemy(EnemyDefinition[] enemies, EnemyArchetype archetype)
        {
            for (var i = 0; i < enemies.Length; i++)
            {
                if (enemies[i].Archetype == archetype)
                {
                    return enemies[i];
                }
            }

            throw new InvalidOperationException("Enemy database is missing archetype " + archetype + ".");
        }

        public static TowerDefinition FindTower(TowerDefinition[] towers, TowerFaction faction)
        {
            for (var i = 0; i < towers.Length; i++)
            {
                if (towers[i].Faction == faction)
                {
                    return towers[i];
                }
            }

            return towers[0];
        }
    }

    public static class ChaosVisuals
    {
        private static Sprite squareSprite;
        private static Sprite enemySprite;
        private static Sprite circleSprite;
        private static Sprite dangerVignetteSprite;

        public static Sprite SquareSprite
        {
            get
            {
                if (squareSprite != null)
                {
                    return squareSprite;
                }

                var texture = new Texture2D(16, 16, TextureFormat.RGBA32, false);
                var pixels = new Color[16 * 16];
                for (var i = 0; i < pixels.Length; i++)
                {
                    pixels[i] = Color.white;
                }

                texture.SetPixels(pixels);
                texture.Apply();
                texture.hideFlags = HideFlags.HideAndDontSave;
                squareSprite = Sprite.Create(texture, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
                squareSprite.hideFlags = HideFlags.HideAndDontSave;
                return squareSprite;
            }
        }

        public static Sprite EnemySprite
        {
            get
            {
                if (enemySprite != null)
                {
                    return enemySprite;
                }

                var size = 64;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var pixels = new Color[size * size];
                var center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
                var fill = Color.white;
                var transparent = new Color(1f, 1f, 1f, 0f);
                for (var y = 0; y < size; y++)
                {
                    for (var x = 0; x < size; x++)
                    {
                        var offset = new Vector2(x, y) - center;
                        var distance = offset.magnitude;
                        var edge = Mathf.Abs(offset.x) + Mathf.Abs(offset.y) * 0.78f;
                        pixels[y * size + x] = distance < 22f || edge < 25f ? fill : transparent;
                    }
                }

                texture.SetPixels(pixels);
                texture.Apply();
                texture.hideFlags = HideFlags.HideAndDontSave;
                enemySprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
                enemySprite.hideFlags = HideFlags.HideAndDontSave;
                return enemySprite;
            }
        }

        public static Sprite CircleSprite
        {
            get
            {
                if (circleSprite != null)
                {
                    return circleSprite;
                }

                var size = 128;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var pixels = new Color[size * size];
                var center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
                var fill = Color.white;
                var transparent = new Color(1f, 1f, 1f, 0f);
                var radius = size * 0.5f - 1f;
                for (var y = 0; y < size; y++)
                {
                    for (var x = 0; x < size; x++)
                    {
                        var distance = (new Vector2(x, y) - center).magnitude;
                        pixels[y * size + x] = distance <= radius ? fill : transparent;
                    }
                }

                texture.SetPixels(pixels);
                texture.Apply();
                texture.hideFlags = HideFlags.HideAndDontSave;
                circleSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 128f);
                circleSprite.hideFlags = HideFlags.HideAndDontSave;
                return circleSprite;
            }
        }

        public static void DestroyView(GameObject view)
        {
            if (view == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(view);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(view);
            }
        }


        public static Sprite DangerVignetteSprite
        {
            get
            {
                if (dangerVignetteSprite != null)
                {
                    return dangerVignetteSprite;
                }

                const int size = 64;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    name = "DangerVignetteTexture",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave
                };
                var pixels = new Color32[size * size];
                for (var y = 0; y < size; y++)
                {
                    for (var x = 0; x < size; x++)
                    {
                        var normalizedX = (x + 0.5f) / size;
                        var sideDistance = Mathf.Abs(normalizedX * 2f - 1f);
                        var edge = Mathf.InverseLerp(0.58f, 1f, sideDistance);
                        var alpha = Mathf.SmoothStep(0f, 1f, edge);
                        pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                    }
                }

                texture.SetPixels32(pixels);
                texture.Apply(false, false);
                dangerVignetteSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
                dangerVignetteSprite.name = "DangerVignetteSprite";
                dangerVignetteSprite.hideFlags = HideFlags.HideAndDontSave;
                return dangerVignetteSprite;
            }
        }


        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            squareSprite = null;
            enemySprite = null;
            circleSprite = null;
            dangerVignetteSprite = null;
        }
    }
}
