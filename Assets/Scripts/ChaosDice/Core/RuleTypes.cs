using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChaosDice
{
    public enum RuleTier { Silver, Gold, Platinum }
    public enum RuleDomain { Tower, Yacht, Gold, Defense }
    public enum SynergyTag { None, Rapid, Pierce, Area, Board, Dice, Hand, Payout, Economy, Risk, Base }
    public enum RuleTrigger { Always, Passive, OnTowerAttack, OnEnemyKilled, OnTowerRoll, OnTowerUpgraded, OnWaveStart, OnWaveClear, OnDiceRoll, OnReroll, OnPayout, OnBet, OnBaseHit, OnGoldSpent }
    public enum RuleCondition { None, EnemyHpBelow, HandTierAtLeast, HandTierIs, DiceFaceCount, WaveIndexAtLeast, WaveIsBoss, GoldAtLeast, GoldBelow, BaseHpBelow, BaseHpAbove, StakeRatioAtLeast, IsCrit }
    public enum RuleEffect { Scripted, TowerDamageMod, TowerAttackSpeedMod, TowerRangeMod, TowerAreaMod, TowerCritChanceMod, TowerCritMultMod, BonusDamagePerHit, TowerPctCurrentHp, DoubleAttackChance, Execute, SellRefundMod, RollCostMod, ExtraRerollPrep, FaceWeightMod, HandTierBonus, PayoutMultModTier, PayoutMultMod, KillRewardMod, ClearBonusMod, BetRefundOnLoss, InterestRate, BaseMaxHpMod, BaseRepairPct, LeakDamageReduceMod }
    public enum RuleValueKind { Multiplier, Flat }
    public enum RuleVisualMarker { None, DotAura, Curse, AreaRing, ConditionalToast }

    [Serializable]
    public sealed class RuleDefinition
    {
        public int RuleId;
        public string RuleName;
        public string IconId;
        public RuleTier Tier;
        public RuleDomain Domain;
        public SynergyTag SynergyTag;
        public RuleTrigger Trigger;
        public RuleCondition Condition;
        public float ConditionParam;
        public RuleEffect Effect;
        public float EffectValue;
        public float EffectParam;
        public RuleValueKind ValueKind;
        public int MaxStacks;
        public string BehaviorKey;
        public string Description;
        public bool HasBoardMarker;
        public RuleVisualMarker VisualMarker;
        public TelKind TelKind;

        public bool IsScripted => !string.IsNullOrEmpty(BehaviorKey) || Effect == RuleEffect.Scripted;

        public static string NormalizeDescriptionForDisplay(string description)
        {
            return (description ?? string.Empty)
                .Replace("\\r\\n", " ")
                .Replace("\\n", " ")
                .Replace("\\r", " ")
                .Replace("\r\n", " ")
                .Replace("\n", " ")
                .Replace("\r", " ");
        }
    }

}
