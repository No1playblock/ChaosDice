using BigInteger = System.Numerics.BigInteger;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChaosDice
{
    public enum AxisKind
    {
        None = -1,
        D = 0,
        S = 1,
        M = 2,
        R = 3
    }

    public enum UpgradeCardKind
    {
        Pure,
        Tradeoff,
        Branch,
        Summon
    }

    public enum UpgradePhase
    {
        Idle,
        Quoting,
        Presenting,
        BranchSelecting,
        Applying,
        Selling,
        DraftPresenting,
        GiftSelecting
    }

    [Serializable]
    public sealed partial class UpgradeState
    {
        public float DGain = 1f;
        public float SGain = 1f;
        public float MGain = 1f;
        public float RGain = 1f;
        public int DCut;
        public int SCut;
        public int MCut;
        public int RCut;
        public int DPicks;
        public int SPicks;
        public int MPicks;
        public int RPicks;
        public int Branch1 = -1;
        public int Branch2 = -1;
        [SerializeField] private int branchBits;
        public float FeedbackAugmentDGain;
        public int FeedbackSuppressedD, FeedbackSuppressedS, FeedbackSuppressedM, FeedbackSuppressedR;
        public int FeedbackAugmentBranchBits;

        public UpgradeState CreateFeedbackBaseline()
        {
            var baseline = (UpgradeState)MemberwiseClone();
            baseline.DGain = Mathf.Max(1f, DGain - FeedbackAugmentDGain);
            baseline.SGain = Mathf.Max(1f, SGain - FeedbackAugmentSGain);
            baseline.MGain = Mathf.Max(1f, MGain - FeedbackAugmentMGain);
            baseline.RGain = Mathf.Max(1f, RGain - FeedbackAugmentRGain);
            baseline.DCut -= GiftDCuts; baseline.SCut -= GiftSCuts; baseline.MCut -= GiftMCuts; baseline.RCut -= GiftRCuts;
            baseline.MPicks -= GiftMPicks; baseline.AlleyCritAugmentExtra = 0f;
            baseline.DCut += FeedbackSuppressedD; baseline.SCut += FeedbackSuppressedS;
            baseline.MCut += FeedbackSuppressedM; baseline.RCut += FeedbackSuppressedR;
            baseline.branchBits &= ~FeedbackAugmentBranchBits;
            return baseline;
        }

        public void RecordSuppressedCut(AxisKind axis)
        {
            switch (axis)
            {
                case AxisKind.D: FeedbackSuppressedD++; break;
                case AxisKind.S: FeedbackSuppressedS++; break;
                case AxisKind.M: FeedbackSuppressedM++; break;
                case AxisKind.R: FeedbackSuppressedR++; break;
            }
        }

        public float DMult => AxisScale(DGain, DCut);
        public float SMult => Mathf.Max(0.01f, AxisScale(SGain, SCut));
        public float MMult => AxisScale(MGain, MCut);
        public float RMult => AxisScale(RGain, RCut);

        private static float AxisScale(float gain, int cuts)
        {
            return Mathf.Max(0f, NormalizeGain(gain) - (1f - UpgradeTuning.TradeoffCut) * Mathf.Max(0, cuts));
        }

        public void AddGain(AxisKind axis, float value)
        {
            // Offers encode a one-card ratio, but only its base-relative increment
            // is accumulated. Values below one support legacy additive callers.
            if (value <= 0f) return;
            var increment = value >= 1f ? value - 1f : value;
            switch (axis)
            {
                case AxisKind.D: DGain = NormalizeGain(DGain) + increment; DPicks++; break;
                case AxisKind.S: SGain = NormalizeGain(SGain) + increment; SPicks++; break;
                case AxisKind.M: MGain = NormalizeGain(MGain) + increment; MPicks++; break;
                case AxisKind.R: RGain = NormalizeGain(RGain) + increment; RPicks++; break;
            }
        }

        private static float NormalizeGain(float value)
        {
            // Zero in legacy data represents an unmodified base value.
            return value > 0f ? value : 1f;
        }


        public void AddCut(AxisKind axis)
        {
            switch (axis)
            {
                case AxisKind.D: DCut++; break;
                case AxisKind.S: SCut++; break;
                case AxisKind.M: MCut++; break;
                case AxisKind.R: RCut++; break;
            }
        }

        public void AddBranch(int branchId, int tier)
        {
            if (branchId < 0 || branchId >= UpgradeTuning.BranchCount)
            {
                return;
            }

            branchBits |= 1 << branchId;
            if (tier == UpgradeTuning.BranchTier1 && Branch1 < 0)
            {
                Branch1 = branchId;
            }
            else if (tier == UpgradeTuning.BranchTier2 && Branch2 < 0)
            {
                Branch2 = branchId;
            }
        }

        public bool HasBranch(int branchId)
        {
            return branchId >= 0 && branchId < UpgradeTuning.BranchCount && (branchBits & (1 << branchId)) != 0;
        }
    }

    [Serializable]
    public sealed class UpgradeOption
    {
        public int Id;
        public UpgradeCardKind Kind;
        public AxisKind GainAxis;
        public AxisKind LossAxis;
        public int BranchId = -1;
        public float GainAmount;
        public TowerFaction SummonFaction;
        public int TargetSlot = -1;
        public int TargetTowerId = -1;

        public bool HasLoss => LossAxis != AxisKind.None;
        public bool IsSummon => Kind == UpgradeCardKind.Summon;
    }

    public static class UpgradeTuning
    {
        // #29 F1 scale revision (2026-08-06). Smaller multiplicative steps restore branch tiers 3 and 6.
        public const int BaseUpgradeCost = 55;
        public const float TierScale = 1.6915f;
        public const float TradeoffGain = 1.9163f;
        public const float TradeoffCut = 0.85f;
        public const float PureDamageGain = 0.20f;
        public const float TradeoffDamageGain = 0.25f;
        public const float PureAttackRateGain = 0.15f;
        public const float AlleyCritChanceGain = 0.10f;
        public const float AlleyCritDamageMultiplier = 2f;

        public static float CardGainRatio(AxisKind axis, bool tradeoff)
        {
            if (axis == AxisKind.D) return 1f + (tradeoff ? TradeoffDamageGain : PureDamageGain);
            if (axis == AxisKind.S && !tradeoff) return 1f + PureAttackRateGain;
            // Preserve the first-card delta for axes without a newly approved value.
            return tradeoff ? TradeoffGain : TierScale;
        }
        public const int BranchTier1 = 3;
        public const int BranchTier2 = 6;
        public const int CueIntensityTierSpan = 6; // Presentation normalization only; independent of branch thresholds.
        public const float BranchPowerRatio = TierScale;
        public const float RangeCardMinEfficiency = 0.90f;
        public const float SellRefundRate = 0.50f;
        // Pending /balance-check: converts EffectValue percentage points to a fractional rate.
        // Keep Rule 23 tuning isolated here until the GDD Tuning Knobs entry is defined.
        public const float ThriftyRampPercentPointScale = 0.01f;
        public const int BranchCount = 18;
        public const float DragPickupThreshold = 8f;
        public const int AxisCount = 4;
        public const int PureCardCount = AxisCount;
        public const int TradeoffCardCount = AxisCount * (AxisCount - 1);
        public const int CardCount = PureCardCount + TradeoffCardCount;

        // TODO(balance): #29 OQ2 — all branch values below are provisional against ×1.6915.
        public const float BranchFallbackFloor = 1.20f;
        public const float BranchControlSelfRatio = 1.35f;
        public const float StackGain = 0f;
        public const float BleedThreshold = 0f;
        public const float BleedDpsRatio = 0f;
        public const float BleedDuration = 0f;
        public const float PierceWeightGain = 0f;
        public const float StickySlow = 0f;
        public const float SnareThreshold = 0f;
        public const float SnareDuration = 0f;
        public const float SnareEscalation = 1.6f;
        public const float VortexPull = 0f;
        public const float AlleyTripleShotDamageScale = 1.34f;
        // 범위 효과 반경 — 2026-09-02 흑묘 행 차용을 해체하며 명시화.
        // 값은 전부 해체 이전의 유효값과 동일하다(흑묘 SplashRadius 1.2 기준).
        public const float SniperExplosionRadius = 0.66f;
        public const float SpreadHitRadius = 1.2f;
        public const float RuleAreaBaseRadius = 1.2f;
        public const float RuleDotTickInterval = 1f;
        public const float SniperWideExplosionDamageScale = 0.5f;
        public const float DerivedFieldDamageScale = 0.5f;

        public static BigInteger UpgradeCost(int tier)
        {
            var raw = BaseUpgradeCost * Mathf.Pow(TierScale, Mathf.Max(1, tier) - 1);
            return !float.IsInfinity(raw) && !float.IsNaN(raw) ? ((BigDyadic)raw).RoundToEven()
                : ((ExactRational)BaseUpgradeCost * ExactRational.Pow(TierScale, (BigInteger)System.Math.Max(1, tier) - 1)).RoundToEven();
        }



        public static float AttackInterval(float baseInterval, UpgradeState state)
        {
            return Mathf.Max(float.Epsilon, Mathf.Max(float.Epsilon, baseInterval) / Mathf.Max(float.Epsilon, state != null ? state.SMult : 1f));
        }

        public static float TowerRange(float baseRange, UpgradeState state)
        {
            return Mathf.Max(0f, baseRange) * (state != null ? state.RMult : 1f);
        }

        public static bool IsRangeCardRetired(TowerInstance tower, float baseRange, float laneLength)
        {
            if (tower == null) return false;
            var range = TowerRange(baseRange, tower.Upgrade);
            if (range <= 0f) return false;
            var increment = Mathf.Max(0f, baseRange) * (CardGainRatio(AxisKind.R, false) - 1f);
            var effectiveIncrement = Mathf.Max(0f, Mathf.Min(range + increment, Mathf.Max(0f, laneLength)) - range);
            return effectiveIncrement < increment * RangeCardMinEfficiency;
        }

        public static AxisKind CardGainAxis(int cardId)
        {
            if (cardId < 0 || cardId >= CardCount) return AxisKind.None;
            return cardId < PureCardCount
                ? (AxisKind)cardId
                : (AxisKind)((cardId - PureCardCount) / (AxisCount - 1));
        }

        public static AxisKind CardLossAxis(int cardId)
        {
            if (cardId < PureCardCount || cardId >= CardCount) return AxisKind.None;
            var pair = cardId - PureCardCount;
            var gain = pair / (AxisCount - 1);
            var loss = pair % (AxisCount - 1);
            if (loss >= gain) loss++;
            return (AxisKind)loss;
        }

        public static bool IsCardEligible(int cardId, bool rangeSaturated)
        {
            return cardId >= 0 && cardId < CardCount
                   && (!rangeSaturated || CardGainAxis(cardId) != AxisKind.R);
        }

        public static List<int> EligibleCardIds(bool rangeSaturated)
        {
            var eligible = new List<int>(CardCount);
            for (var cardId = 0; cardId < CardCount; cardId++)
            {
                if (IsCardEligible(cardId, rangeSaturated))
                {
                    eligible.Add(cardId);
                }
            }

            return eligible;
        }

        public static int[] DrawCardIds(List<int> candidates, int count, System.Func<int, int> pickBelow)
        {
            var pool = new List<int>(candidates);
            var take = Mathf.Min(count, pool.Count);
            var drawn = new int[take];
            for (var i = 0; i < take; i++)
            {
                var index = pickBelow(pool.Count);
                drawn[i] = pool[index];
                pool.RemoveAt(index);
            }

            return drawn;
        }



        // TODO(balance): OQ1 - 세 진영의 M 해석은 같은 기대 출력 배수를 목표로 한다.
        public static float ExpectedMultiOutput(UpgradeState state)
        {
            return state != null ? Mathf.Max(float.Epsilon, state.MMult) : 1f;
        }

        public static int AlleyProjectileCount(UpgradeState state)
        {
            return 1;
        }


        public static float CritChance(float baseCritChance, UpgradeState state)
        {
            var baseChance = Mathf.Clamp01(baseCritChance);
            return Mathf.Clamp01(baseChance + (state != null
                ? AlleyCritChanceGain * state.MPicks + state.AlleyCritAugmentExtra - baseChance * (1f - TradeoffCut) * Mathf.Max(0, state.MCut)
                : 0f));
        }

        public static int SniperPierceCount(int basePierceCount, UpgradeState state)
        {
            var target = Mathf.Max(1, basePierceCount) * (state != null ? state.MMult : 1f);
            return Mathf.Max(1, Mathf.RoundToInt(target));
        }

        public static float SniperPierceDamageScale(int basePierceCount, UpgradeState state)
        {
            var target = Mathf.Max(1, basePierceCount) * (state != null ? state.MMult : 1f);
            return target / Mathf.Max(1, SniperPierceCount(basePierceCount, state));
        }

        public static float SniperPierceDamageScaleForHits(int basePierceCount, UpgradeState state, int hitCount)
        {
            return hitCount <= 1 ? 1f : SniperPierceDamageScale(basePierceCount, state);
        }



        public static int CriticalStackCount(float critChance, float randomValue)
        {
            var chance = Mathf.Max(0f, critChance);
            var guaranteed = Mathf.FloorToInt(chance);
            return guaranteed + (Mathf.Clamp01(randomValue) < chance - guaranteed ? 1 : 0);
        }

        public static float CriticalDamageMultiplier(float critChance, float critMultiplier, float randomValue)
        {
            var stacks = CriticalStackCount(critChance, randomValue);
            return stacks > 0 ? Mathf.Pow(Mathf.Max(1f, critMultiplier), stacks) : 1f;
        }

        public static float WitchDuration(float baseDuration, UpgradeState state)
        {
            return Mathf.Max(0f, baseDuration) * ExpectedMultiOutput(state);
        }

        public static int WitchConcurrentFieldCount(float baseDuration, float redeployInterval, UpgradeState state)
        {
            return Mathf.CeilToInt(WitchDuration(baseDuration, state) / Mathf.Max(float.Epsilon, redeployInterval));
        }



        public static float BranchExpectedOutputRatio(int branchId)
        {
            switch (branchId)
            {
                case 12:
                case 13:
                case 14:
                    return BranchControlSelfRatio;
                default:
                    return branchId >= 0 && branchId < BranchCount ? BranchPowerRatio : 0f;
            }
        }

        public static float WeightedPierceDamageMultiplier(int hitIndex, int hitCount)
        {
            var t = hitCount > 1
                ? (Mathf.Clamp(hitIndex, 1, hitCount) - 1f) / (hitCount - 1f)
                : 0f;
            var multiplier = BranchPowerRatio * (1f + PierceWeightGain * t);
            return Mathf.Max(BranchFallbackFloor, multiplier);
        }

        public static bool IsBranchBlockedByG3(int branchId)
        {
            // TODO(G3): clear this list after enemy slow, stop, pull, and bleed channels exist.
            return branchId == 5 || branchId == 12 || branchId == 13 || branchId == 14;
        }

        public static int[] GetBranchOfferIds(TowerFaction faction, int tier, int firstBranch)
        {
            var factionBase = (int)faction * 6;
            var raw = tier == BranchTier1
                ? new[] { factionBase, factionBase + 3 }
                : new[]
                {
                    factionBase + (firstBranch == factionBase ? 1 : 4),
                    factionBase + (firstBranch == factionBase ? 2 : 5)
                };
            var count = 0;
            for (var i = 0; i < raw.Length; i++)
            {
                if (!IsBranchBlockedByG3(raw[i])) count++;
            }

            var result = new int[count];
            var index = 0;
            for (var i = 0; i < raw.Length; i++)
            {
                if (!IsBranchBlockedByG3(raw[i])) result[index++] = raw[i];
            }
            return result;
        }

        public static bool ShouldAutoSelectBranch(TowerFaction faction, int tier, int firstBranch)
        {
            return GetBranchOfferIds(faction, tier, firstBranch).Length == 1;
        }





        public static float SniperExplosionDamageScale => Mathf.Max(0f, BranchPowerRatio - 1f);

        public static int GetSiblingBranch(int branchId)
        {
            var local = branchId % 6;
            if (local == 0) return branchId + 3;
            if (local == 3) return branchId - 3;
            if (local == 1 || local == 4) return branchId + 1;
            if (local == 2 || local == 5) return branchId - 1;
            return -1;
        }

        public static bool IsBranchTier(int tier)
        {
            return tier == BranchTier1 || tier == BranchTier2;
        }
    }

    public sealed partial class TowerUpgradeSystem : MonoBehaviour
    {
        // An isolated verification instance must never read or write player preferences.
        internal bool PersistPending { get; set; } = true;
        private const int PresentedCardCount = 3;

        [SerializeField] private BoardSystem board;
        [SerializeField] private EconomySystem economy;
        [SerializeField] private RuleDraftSystem rules;

        private readonly UpgradeOption[] options = new UpgradeOption[PresentedCardCount];
        private readonly RuleUpgradeFrame upgradeFrame = new RuleUpgradeFrame();
        private int selectedSlot = -1;
        private BigInteger paidCost;
        public bool PendingRestoreBlocked { get; private set; }
        public bool IsGift => Phase == UpgradePhase.GiftSelecting;
        public bool BlocksPreparation => PendingRestoreBlocked || Phase == UpgradePhase.DraftPresenting || IsGift || (rules != null && rules.Preparation.HasPending);
        private BigInteger draftWave = 1;
        private BigInteger draftCount;
        private System.Func<bool> draftSummonChoice = () => UnityEngine.Random.value < 0.5f;

        public static event Action Changed;
        public UpgradePhase Phase { get; private set; }
        public bool LastLossSuppressed {get;private set;}
        public float LastBaseGain {get;private set;}
        public float LastAppliedGain {get;private set;}
        public int SelectedSlot => selectedSlot;
        public BigInteger PaidCost => paidCost;
        public BigInteger DraftCount => draftCount;
        public bool IsDraft => Phase == UpgradePhase.DraftPresenting;
        public UpgradePaymentSource PaymentSource => IsGift ? UpgradePaymentSource.BranchGift
            : IsDraft ? UpgradePaymentSource.PaidMixedDraft
            : rules != null && rules.Preparation.Pending != null ? UpgradePaymentSource.DirectPaidUpgrade
            : UpgradePaymentSource.None;
        public bool CanClose => Phase == UpgradePhase.Quoting;
        public UpgradeOption[] Options => options;

        [Serializable]
        private sealed class PendingUpgradeData
        {
            public int Phase;
            public int TowerId;
            public int Slot;
            public int Tier;
            public int PaidCost;
            public string PaidCostDecimal;
            public bool IsDraft;
            public int DraftWave;
            public string DraftWaveDecimal;
            public int DraftCount;
            public string DraftCountDecimal;
            public UpgradeOption[] Options;
            public int ReworkVersion;
            public AugmentPreparationLedger.SaveData Ledger;
        }

        public void Configure(BoardSystem boardSystem, EconomySystem economySystem, RuleDraftSystem ruleSystem)
        {
            board = boardSystem;
            economy = economySystem;
            rules = ruleSystem;
            TryRestorePending();
        }

        public void ResetRun()
        {
            LastLossSuppressed=false;LastBaseGain=LastAppliedGain=0;
            if (PendingRestoreBlocked) return; // Unsupported save remains preserved until explicit owner migration.

            if (selectedSlot >= 0)
            {
                board?.EndUpgrade(selectedSlot, false, 0);
            }

            PendingRestoreBlocked = false;
            Phase = UpgradePhase.Idle;
            selectedSlot = -1;
            paidCost = 0;
            if (rules != null) rules.RuntimeState.Preparation = new AugmentPreparationLedger();
            draftWave = 1;
            draftCount = 0;
            ClearOptions();
            ClearPending();
            Changed?.Invoke();
        }

        public void BeginWave(BigInteger waveNumber)
        {
            draftWave = BigInteger.Max(1, waveNumber);
            if (Phase == UpgradePhase.Idle)
            {
                ClearPending();
            }
            Changed?.Invoke();
        }

        public BigInteger GetNextDraftCost(BigInteger waveNumber)
        {
            if (economy == null) return 0;
            waveNumber = BigInteger.Max(1, waveNumber);
            var cost = economy.GetDraftCost(waveNumber, draftCount + 1);
            rules?.UpdateCurrentTowerRollCost(cost);
            return cost;
        }

        public bool CanBeginDraft(BigInteger waveNumber)
        {
            if (PendingRestoreBlocked || board == null || economy == null || Phase != UpgradePhase.Idle)
            {
                return false;
            }

            if (board.Count == 0)
            {
                foreach (TowerFaction faction in System.Enum.GetValues(typeof(TowerFaction)))
                {
                    if (board.GetDefinition(faction) != null) return true;
                }

                return false;
            }

            for (var i = 0; i < board.Towers.Count; i++)
            {
                var tower = board.Towers[i];
                if (tower == null) continue;
                var tier = tower.Tier + 1;
                if (UpgradeTuning.IsBranchTier(tier))
                {
                    if (UpgradeTuning.GetBranchOfferIds(tower.Faction, tier, tower.Upgrade.Branch1).Length > 0)
                        return true;
                    continue;
                }

                var definition = board.GetDefinition(tower);
                var saturated = definition != null
                                 && UpgradeTuning.IsRangeCardRetired(tower, definition.Range, board.GetLaneLength());
                if (UpgradeTuning.EligibleCardIds(saturated).Count > 0) return true;
            }

            return false;
        }

        public bool BeginUpgrade(int slot)
        {
            if (PendingRestoreBlocked || board == null || board.GetTowerAtSlot(slot) == null)
            {
                return false;
            }

            if (Phase == UpgradePhase.Quoting)
            {
                if (slot == selectedSlot)
                {
                    return true;
                }

                board.EndUpgrade(selectedSlot, false, 0);
            }
            else if (Phase != UpgradePhase.Idle)
            {
                return false;
            }

            if (!board.TryBeginUpgrade(slot))
            {
                selectedSlot = -1;
                paidCost = 0;
                Phase = UpgradePhase.Idle;
                ClearOptions();
                Changed?.Invoke();
                return false;
            }

            selectedSlot = slot;
            paidCost = 0;
            Phase = UpgradePhase.Quoting;
            Changed?.Invoke();
            return true;
        }

        public bool BeginDraft(BigInteger waveNumber)
        {
            if (PendingRestoreBlocked || board == null || economy == null || Phase != UpgradePhase.Idle)
            {
                return false;
            }

            waveNumber = BigInteger.Max(1, waveNumber);
            if (waveNumber != draftWave)
            {
                draftWave = waveNumber;
            }

            BuildDraftOptions();
            if (!HasOption())
            {
                ClearOptions();
                return false;
            }

            var cost = GetNextDraftCost(waveNumber);
            var goldBeforePayment = economy.Gold;
            if (!economy.TrySpendGold(cost))
            {
                ClearOptions();
                return false;
            }

            paidCost = cost;
            rules?.Preparation.BeginMixedPayment();
            ResultFeedback.Publish(new ResultContribution(ResultResource.Gold, 0, Vector2.zero, -cost, economy.Gold - goldBeforePayment));
            draftCount++;
            selectedSlot = -1;
            Phase = UpgradePhase.DraftPresenting;
            SavePending(null);
            GameCueBus.Emit(CueKind.DraftOpen, Vector2.zero);
            Changed?.Invoke();
            return true;
        }

        private void BuildDraftOptions()
        {
            ClearOptions();
            var summonCandidates = new List<UpgradeOption>(3);
            foreach (TowerFaction faction in System.Enum.GetValues(typeof(TowerFaction)))
            {
                // A draft must never surface a faction that the configured board cannot instantiate.
                if (!board.IsFull && board.GetDefinition(faction)?.Faction == faction)
                {
                    var summon = CreateSummon(faction);
                    summon.TargetSlot = GetSummonTargetSlot(summonCandidates.Count);
                    summonCandidates.Add(summon);
                }
            }

            var upgradeCandidates = new List<UpgradeOption>();
            for (var i = 0; i < board.Towers.Count; i++)
            {
                var tower = board.Towers[i];
                if (tower == null) continue;
                if (board.GetDefinition(tower)?.Faction != tower.Faction) continue;
                var tier = tower.Tier + 1;
                if (UpgradeTuning.IsBranchTier(tier))
                {
                    var branchIds = UpgradeTuning.GetBranchOfferIds(tower.Faction, tier, tower.Upgrade.Branch1);
                    for (var b = 0; b < branchIds.Length; b++)
                    {
                        var branch = CreateBranch(branchIds[b]);
                        branch.TargetSlot = tower.Slot;
                        branch.TargetTowerId = tower.Id;
                        upgradeCandidates.Add(branch);
                    }
                    continue;
                }

                var definition = board.GetDefinition(tower);
                var saturated = definition != null
                                 && UpgradeTuning.IsRangeCardRetired(tower, definition.Range, board.GetLaneLength());
                var cardIds = UpgradeTuning.EligibleCardIds(saturated);
                for (var c = 0; c < cardIds.Count; c++)
                {
                    var card = CreateCard(cardIds[c], tier);
                    card.TargetSlot = tower.Slot;
                    card.TargetTowerId = tower.Id;
                    upgradeCandidates.Add(card);
                }
            }

            var drawn = DrawDraftOptions(summonCandidates, upgradeCandidates, options.Length,
                draftSummonChoice, upperExclusive => UnityEngine.Random.Range(0, upperExclusive));
            System.Array.Copy(drawn, options, drawn.Length);
        }

        internal static UpgradeOption[] DrawDraftOptions(List<UpgradeOption> summons, List<UpgradeOption> upgrades,
            int count, System.Func<bool> chooseSummon, System.Func<int, int> pickBelow)
        {
            var summonPool = summons.FindAll(option => option != null);
            var upgradePool = upgrades.FindAll(option => option != null);
            // Do not offer an incomplete draft or clone cards when no distinct fallback exists.
            if (summonPool.Count + upgradePool.Count < count) return System.Array.Empty<UpgradeOption>();
            var bothKinds = summonPool.Count > 0 && upgradePool.Count > 0;
            var summonOnly = upgradePool.Count == 0;
            var drawn = new UpgradeOption[count];
            for (var i = 0; i < count; i++)
            {
                // Independent coin flips; earlier slots never force the next slot's requested kind.
                var summon = bothKinds ? chooseSummon() : summonOnly;
                var primary = summon ? summonPool : upgradePool;
                var secondary = summon ? upgradePool : summonPool;
                drawn[i] = TakeRandom(primary, pickBelow) ?? TakeRandom(secondary, pickBelow);
            }
            return drawn;
        }

        private static UpgradeOption TakeRandom(List<UpgradeOption> source, System.Func<int, int> pickBelow)
        {
            if (source == null || source.Count == 0) return null;
            var index = pickBelow(source.Count);
            var result = source[index];
            source.RemoveAt(index);
            return result;
        }

        private int GetSummonTargetSlot(int candidateIndex)
        {
            if (board == null || board.IsFull)
            {
                return -1;
            }

            var emptySlotIndex = 0;
            for (var slot = 0; slot < board.Capacity; slot++)
            {
                if (board.GetTowerAtSlot(slot) != null) continue;
                if (emptySlotIndex == candidateIndex) return slot;
                emptySlotIndex++;
            }

            // More factions than empty slots is valid: each card still points at a
            // real empty slot and choosing one card consumes the draft immediately.
            for (var slot = 0; slot < board.Capacity; slot++)
            {
                if (board.GetTowerAtSlot(slot) == null) return slot;
            }

            return -1;
        }

        private bool HasOption()
        {
            for (var i = 0; i < options.Length; i++)
            {
                if (options[i] != null) return true;
            }

            return false;
        }

        public bool CancelQuote()
        {
            if (Phase != UpgradePhase.Quoting)
            {
                return false;
            }

            board?.EndUpgrade(selectedSlot, false, 0);
            Phase = UpgradePhase.Idle;
            selectedSlot = -1;
            paidCost = 0;
            ClearOptions();
            Changed?.Invoke();
            return true;
        }

        public bool BeginSell()
        {
            if (Phase != UpgradePhase.Quoting)
            {
                return false;
            }

            Phase = UpgradePhase.Selling;
            Changed?.Invoke();
            return true;
        }

        public void CancelSell()
        {
            if (Phase != UpgradePhase.Selling)
            {
                return;
            }

            Phase = UpgradePhase.Quoting;
            Changed?.Invoke();
        }

        public bool ConfirmSell()
        {
            if (Phase != UpgradePhase.Selling || board == null)
            {
                return false;
            }

            var slot = board.UpgradingSlot;
            var tower = board.GetTowerAtSlot(slot);
            if (tower == null)
            {
                return false;
            }

            board.EndUpgrade(slot, false, 0);
            Phase = UpgradePhase.Idle;
            selectedSlot = -1;
            paidCost = 0;
            ClearOptions();
            ClearPending();
            var sold = board.TrySellTower(tower.Id);
            Changed?.Invoke();
            return sold;
        }


        public BigInteger GetQuotedCost()
        {
            var tower = board != null ? board.GetTowerAtSlot(selectedSlot) : null;
            return tower != null ? GetQuote(tower).Payable : 0;
        }

        public bool ConfirmPayment()
        {
            if (PendingRestoreBlocked || (rules != null && (rules.Preparation.HasPending || rules.Preparation.MixedPaymentPending))) return false;
            if (Phase != UpgradePhase.Quoting || board == null || economy == null)
            {
                return false;
            }

            var tower = board.GetTowerAtSlot(selectedSlot);
            if (tower == null)
            {
                CancelQuote();
                return false;
            }

            var quote = GetQuote(tower);
            paidCost = quote.Payable;
            var goldBeforePayment = economy.Gold;
            if (!economy.TrySpendGold(paidCost))
            {
                paidCost = 0;
                return false;
            }

            rules?.Preparation.BeginPaidUpgrade(quote, tower.Id, UpgradeTuning.IsBranchTier(tower.Tier + 1));
            ResultFeedback.Publish(new ResultContribution(ResultResource.Gold, tower.Id, board.GetTowerWorldPosition(tower), -paidCost, economy.Gold - goldBeforePayment));
            var nextTier = tower.Tier + 1;
            if (UpgradeTuning.IsBranchTier(nextTier))
            {
                DrawBranches(tower, nextTier);
                Phase = UpgradePhase.BranchSelecting;
                if (options[0] != null && options[1] == null)
                {
                    // G3-blocked alternatives are omitted, so a sole legal branch is
                    // resolved synchronously without ever presenting branch UI.
                    return SelectOption(0);
                }
            }
            else
            {
                DrawCards(tower, nextTier);
                Phase = UpgradePhase.Presenting;
            }

            SavePending(tower);
            Changed?.Invoke();
            return true;
        }

        public bool SelectOption(int optionIndex)
        {
            if ((Phase != UpgradePhase.Presenting
                 && Phase != UpgradePhase.BranchSelecting
                 && Phase != UpgradePhase.DraftPresenting
                 && Phase != UpgradePhase.GiftSelecting)
                || optionIndex < 0 || optionIndex >= options.Length)
            {
                return false;
            }

            var option = options[optionIndex];
            if (option == null || board == null)
            {
                return false;
            }

            if (Phase == UpgradePhase.GiftSelecting) return SelectGift(option);
            using var economyMutation = economy.DeferNotifications();
            var draft = Phase == UpgradePhase.DraftPresenting;

            if (draft && rules != null && !rules.Preparation.MixedPaymentPending) return false;
            var targetSlot = draft ? option.TargetSlot : selectedSlot;
            var tower = board.GetTowerAtSlot(targetSlot);
            // Existing prepaid mixed draft remains PaidMixedDraft; rework consumption is unresolved.
            if (option.IsSummon)
            {
                if (!draft
                    || board.IsFull
                    || option.TargetSlot < 0
                    || board.GetTowerAtSlot(option.TargetSlot) != null
                    || !board.TryAddTowerAtSlot(option.SummonFaction, option.TargetSlot, paidCost))
                {
                    return false;
                }

                rules?.Preparation.CompleteMixedChoice(false, false, 0, paidCost);
                Phase = UpgradePhase.Applying;
                paidCost = 0;
                selectedSlot = -1;
                draft = true;
                ClearOptions();
                ClearPending();
                Phase = UpgradePhase.Idle;
                Changed?.Invoke();
                return true;
            }

            if (tower == null
                || (draft && option.TargetTowerId > 0 && tower.Id != option.TargetTowerId)
                || (draft && !board.TryBeginUpgrade(targetSlot)))
            {
                return false;
            }

            if (rules != null && (draft ? !rules.Preparation.MixedPaymentPending :
                rules.Preparation.Pending == null || rules.Preparation.Pending.Committed || rules.Preparation.Pending.TowerId != tower.Id)) return false;
            selectedSlot = targetSlot;

            Phase = UpgradePhase.Applying;
            var appliedTier = tower.Tier + 1;
            var observedSuppression=false;
            if (option.Kind == UpgradeCardKind.Branch)
            {
                tower.Upgrade.FeedbackAugmentBranchBits &= ~(1 << option.BranchId);
                tower.Upgrade.AddBranch(option.BranchId, appliedTier);
            }
            else
            {
                tower.Upgrade.ApplyCardGain(option, tower.Faction);
                var suppressLoss = option.HasLoss && rules != null && rules.TrySuppressUpgradeLoss(new UpgradeLossQuery(tower.Id, appliedTier, option.LossAxis));
                observedSuppression=suppressLoss;
                if (suppressLoss) tower.Upgrade.RecordSuppressedCut(option.LossAxis);
                if (option.HasLoss && !suppressLoss)
                {
                    tower.Upgrade.AddCut(option.LossAxis);
                }
            }

            upgradeFrame.Reset();
            upgradeFrame.BranchSelected = option.Kind == UpgradeCardKind.Branch;
            upgradeFrame.SelectedBranchId = option.BranchId;
            rules?.FireTrigger(
                RuleTrigger.OnTowerUpgraded,
                new RuleTriggerArgs(
                    sourceId: tower.Id,
                    targetId: tower.Id,
                    worldPosition: board.GetTowerWorldPosition(tower),
                    amount: appliedTier,
                    hitIndex: option.Id,
                    upgradeFrame: upgradeFrame));

            if (upgradeFrame.ExtraGainMult > 0f)
            {
                tower.Upgrade.AddGain(AxisKind.D, 1f + upgradeFrame.ExtraGainMult);
                tower.Upgrade.FeedbackAugmentDGain += upgradeFrame.ExtraGainMult;
            }

            if (draft && rules != null)
                rules.Preparation.CompleteMixedChoice(true, option.Kind == UpgradeCardKind.Branch && rules.HasRule(28), tower.Id, paidCost);
            var hasTransaction = rules != null && rules.Preparation.Pending != null && !rules.Preparation.Pending.Committed;
            var gift = (hasTransaction && option.Kind == UpgradeCardKind.Branch && rules.HasRule(28))
                || (rules != null && rules.Preparation.Pending != null && rules.Preparation.Pending.Gift);
            BigInteger actualRefund = 0;
            if (hasTransaction)
            {
                var beforeRefund = economy.Gold;
                economy.AddGold(rules.Preparation.RequestedRefund);
                actualRefund = (BigInteger)economy.Gold - beforeRefund;
                rules.Preparation.CompletePaidUpgrade(actualRefund, gift);
            }
            if (draft && !hasTransaction) rules?.Preparation.RecordPurchase(paidCost);
            board.EndUpgrade(selectedSlot, true, paidCost, actualRefund);
            LastLossSuppressed=observedSuppression;
            LastBaseGain=option.Kind==UpgradeCardKind.Branch?0:UpgradeTuning.CardGainRatio(option.GainAxis,option.Kind==UpgradeCardKind.Tradeoff);
            LastAppliedGain=option.GainAmount;
            var world = board.GetTowerWorldPosition(tower);
            GameCueBus.Emit(CueKind.TowerUpgrade, world, Mathf.Clamp01(appliedTier / (float)UpgradeTuning.CueIntensityTierSpan), (int)tower.Faction);
            if (option.Kind == UpgradeCardKind.Branch)
            {
                GameCueBus.Emit(CueKind.BranchPick, world, appliedTier == UpgradeTuning.BranchTier1 ? 1f : 2f, option.BranchId);
            }

            if (gift)
            {
                paidCost = 0;
                Phase = UpgradePhase.GiftSelecting;
                DrawCards(tower, tower.Tier);
                SavePending(tower);
                Changed?.Invoke();
                return true;
            }

            Phase = UpgradePhase.Idle;
            selectedSlot = -1;
            paidCost = 0;
            ClearOptions();
            ClearPending();
            Changed?.Invoke();
            return true;
        }

        private void DrawCards(TowerInstance tower, int tier)
        {
            ClearOptions();
            var definition = board != null ? board.GetDefinition(tower) : null;
            var saturated = board != null && definition != null
                            && UpgradeTuning.IsRangeCardRetired(tower, definition.Range, board.GetLaneLength());
            var candidates = UpgradeTuning.EligibleCardIds(saturated);
            var drawn = UpgradeTuning.DrawCardIds(
                candidates,
                PresentedCardCount,
                upperExclusive => UnityEngine.Random.Range(0, upperExclusive));
            for (var i = 0; i < drawn.Length; i++)
            {
                options[i] = CreateCard(drawn[i], tier);
                if (Phase != UpgradePhase.GiftSelecting && paidCost > 0 && rules != null)
                    options[i].GainAmount = rules.Preparation.AmplifyGain(options[i].GainAmount, true);
            }
        }

        private static UpgradeOption CreateCard(int id, int tier)
        {
            // Every card adds a fixed base-relative step; tier is kept in the signature so
            // the draw call remains explicit about which upgrade is being offered.
            var isPure = id < UpgradeTuning.PureCardCount;
            return new UpgradeOption
            {
                Id = id,
                Kind = isPure ? UpgradeCardKind.Pure : UpgradeCardKind.Tradeoff,
                GainAxis = UpgradeTuning.CardGainAxis(id),
                LossAxis = UpgradeTuning.CardLossAxis(id),
                GainAmount = UpgradeTuning.CardGainRatio(UpgradeTuning.CardGainAxis(id), !isPure)
            };
        }

        private static UpgradeOption CreateSummon(TowerFaction faction)
        {
            return new UpgradeOption
            {
                Id = 1000 + (int)faction,
                Kind = UpgradeCardKind.Summon,
                GainAxis = AxisKind.None,
                LossAxis = AxisKind.None,
                BranchId = -1,
                GainAmount = 0f,
                SummonFaction = faction,
                TargetSlot = -1,
                TargetTowerId = -1
            };
        }

        private void DrawBranches(TowerInstance tower, int tier)
        {
            ClearOptions();
            var ids = UpgradeTuning.GetBranchOfferIds(tower.Faction, tier, tower.Upgrade.Branch1);
            for (var i = 0; i < ids.Length && i < options.Length; i++)
            {
                options[i] = CreateBranch(ids[i]);
            }
        }

        private static UpgradeOption CreateBranch(int id)
        {
            return new UpgradeOption
            {
                Id = id,
                Kind = UpgradeCardKind.Branch,
                GainAxis = AxisKind.None,
                LossAxis = AxisKind.None,
                BranchId = id,
                GainAmount = UpgradeTuning.BranchPowerRatio
            };
        }

        private void SavePending(TowerInstance tower)
        {
            if (!PersistPending) return;
            var data = new PendingUpgradeData
            {
                ReworkVersion = Phase == UpgradePhase.DraftPresenting ? 2 : 1,
                Ledger = rules?.Preparation.Capture(),
                Phase = (int)Phase,
                TowerId = tower != null ? tower.Id : 0,
                Slot = selectedSlot,
                Tier = tower != null ? tower.Tier : 0,
                PaidCostDecimal = paidCost.ToString(System.Globalization.CultureInfo.InvariantCulture),
                IsDraft = Phase == UpgradePhase.DraftPresenting,
                DraftWaveDecimal = draftWave.ToString(System.Globalization.CultureInfo.InvariantCulture),
                DraftCountDecimal = draftCount.ToString(System.Globalization.CultureInfo.InvariantCulture),
                Options = CloneOptions(options)
            };
            SaveManager.WritePendingTowerUpgrade(JsonUtility.ToJson(data));
        }

        private void TryRestorePending()
        {
            if (!PersistPending) return;
            if (Phase != UpgradePhase.Idle || board == null || !SaveManager.HasPendingTowerUpgrade())
            {
                return;
            }

            if (economy == null) { RejectPending("Economy unavailable; no pending can be resumed."); return; }
            PendingUpgradeData data;
            try { data = JsonUtility.FromJson<PendingUpgradeData>(SaveManager.ReadPendingTowerUpgrade()); }
            catch (ArgumentException error) { RejectPending(error.Message); return; }
            if (data == null || data.ReworkVersion == 0)
            { RejectPending("Legacy pending model requires explicit migration; source and balances preserved."); return; }
            if (data.ReworkVersion == 1) { TryRestoreReworkPending(data); return; }
            if (data.ReworkVersion != 2 || !data.IsDraft || (UpgradePhase)data.Phase != UpgradePhase.DraftPresenting)
            { RejectPending("Unknown pending model/source; original preserved."); return; }
            if (rules != null && (data.Ledger == null || data.Ledger.RunId != rules.Preparation.RunId || !rules.Preparation.MixedPaymentPending))
            { RejectPending("PaidMixedDraft requires the same hydrated run and actual balance."); return; }
            var restoredPhase = data != null ? (UpgradePhase)data.Phase : UpgradePhase.Idle;
            BigInteger restoredPaidCost, restoredDraftWave, restoredDraftCount;
            try
            {
                restoredPaidCost = data == null ? 0 : data.PaidCostDecimal == null ? BigInteger.Max(0, data.PaidCost) : NonNegativeCount.Parse(data.PaidCostDecimal).Value;
                restoredDraftWave = data == null ? 0 : data.DraftWaveDecimal == null ? BigInteger.Max(0, data.DraftWave) : NonNegativeCount.Parse(data.DraftWaveDecimal).Value;
                restoredDraftCount = data == null ? 0 : data.DraftCountDecimal == null ? BigInteger.Max(0, data.DraftCount) : NonNegativeCount.Parse(data.DraftCountDecimal).Value;
            }
            catch (System.FormatException) { RejectPending("Invalid pending upgrade numeric data; original save preserved."); return; }
            if (data != null && data.IsDraft && restoredPhase == UpgradePhase.DraftPresenting)
            {
                if (restoredPaidCost <= 0 || restoredDraftWave < 1 || restoredDraftCount < 1)
                {
                    RejectPending("Invalid current pending data; original preserved.");
                    return;
                }

                selectedSlot = -1;
                paidCost = restoredPaidCost;
                draftWave = restoredDraftWave;
                draftCount = restoredDraftCount;
                CopyOptions(data.Options, options);
                foreach (var option in options)
                {
                    if (option != null && (option.Kind == UpgradeCardKind.Pure || option.Kind == UpgradeCardKind.Tradeoff))
                        option.GainAmount = UpgradeTuning.CardGainRatio(option.GainAxis, option.Kind == UpgradeCardKind.Tradeoff);
                }
                if (!HasOption())
                {
                    RejectPending("Invalid current pending data; original preserved.");
                    paidCost = 0;
                    return;
                }

                PendingRestoreBlocked = false;
                Phase = UpgradePhase.DraftPresenting;
                Changed?.Invoke();
                return;
            }

            RejectPending("Unsupported current pending source; original preserved.");
        }

        private static UpgradeOption[] CloneOptions(UpgradeOption[] source)
        {
            var clone = new UpgradeOption[PresentedCardCount];
            CopyOptions(source, clone);
            return clone;
        }

        private static void CopyOptions(UpgradeOption[] source, UpgradeOption[] target)
        {
            for (var i = 0; i < target.Length; i++)
            {
                var item = source != null && i < source.Length ? source[i] : null;
                target[i] = item == null ? null : new UpgradeOption
                {
                    Id = item.Id,
                    Kind = item.Kind,
                    GainAxis = item.GainAxis,
                    LossAxis = item.LossAxis,
                    BranchId = item.BranchId,
                    GainAmount = item.GainAmount,
                    SummonFaction = item.SummonFaction,
                    TargetSlot = item.TargetSlot,
                    TargetTowerId = item.TargetTowerId
                };
            }
        }

        private void ClearOptions()
        {
            for (var i = 0; i < options.Length; i++)
            {
                options[i] = null;
            }
        }

        private void ClearPending()
        {
            if (!PersistPending) return;
            SaveManager.ClearPendingTowerUpgrade();
        }


        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            Changed = null;
        }
    }
}
