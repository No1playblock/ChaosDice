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
        Branch
    }

    public enum UpgradePhase
    {
        Idle,
        Quoting,
        Presenting,
        BranchSelecting,
        Applying,
        Selling
    }

    [Serializable]
    public sealed class UpgradeState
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

        public float DMult => NormalizeGain(DGain) * Mathf.Pow(UpgradeTuning.TradeoffCut, Mathf.Max(0, DCut));
        public float SMult => NormalizeGain(SGain) * Mathf.Pow(UpgradeTuning.TradeoffCut, Mathf.Max(0, SCut));
        public float MMult => NormalizeGain(MGain) * Mathf.Pow(UpgradeTuning.TradeoffCut, Mathf.Max(0, MCut));
        public float RMult => NormalizeGain(RGain) * Mathf.Pow(UpgradeTuning.TradeoffCut, Mathf.Max(0, RCut));

        public void AddGain(AxisKind axis, float value)
        {
            value = Mathf.Max(0f, value);
            if (value <= 0f) return;
            switch (axis)
            {
                case AxisKind.D: DGain = NormalizeGain(DGain) * value; DPicks++; break;
                case AxisKind.S: SGain = NormalizeGain(SGain) * value; SPicks++; break;
                case AxisKind.M: MGain = NormalizeGain(MGain) * value; MPicks++; break;
                case AxisKind.R: RGain = NormalizeGain(RGain) * value; RPicks++; break;
            }
        }

        private static float NormalizeGain(float value)
        {
            // Legacy run data used zero as the additive identity. In the multiplicative
            // model it migrates to one when read or when the next upgrade is applied.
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

        public bool HasLoss => LossAxis != AxisKind.None;
    }

    public static class UpgradeTuning
    {
        // #29 F1 scale revision (2026-08-06). Smaller multiplicative steps restore branch tiers 3 and 6.
        public const int BaseUpgradeCost = 55;
        public const float TierScale = 1.6915f;
        public const float TradeoffGain = 1.9163f;
        public const float TradeoffCut = 0.85f;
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

        public static int UpgradeCost(int tier)
        {
            return Mathf.RoundToInt(BaseUpgradeCost * Mathf.Pow(TierScale, Mathf.Max(1, tier) - 1));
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
            var effective = Mathf.Min(range * TierScale, Mathf.Max(0f, laneLength)) / range;
            return effective < TierScale * RangeCardMinEfficiency;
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
            return Mathf.Max(0f, baseCritChance) * ExpectedMultiOutput(state);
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

    public sealed class TowerUpgradeSystem : MonoBehaviour
    {
        private const int PresentedCardCount = 3;
        private const string PendingKey = "ChaosDice.Run.PendingTowerUpgrade";

        [SerializeField] private BoardSystem board;
        [SerializeField] private EconomySystem economy;
        [SerializeField] private RuleDraftSystem rules;

        private readonly UpgradeOption[] options = new UpgradeOption[PresentedCardCount];
        private readonly RuleUpgradeFrame upgradeFrame = new RuleUpgradeFrame();
        private int selectedSlot = -1;
        private int paidCost;

        public static event Action Changed;
        public UpgradePhase Phase { get; private set; }
        public int SelectedSlot => selectedSlot;
        public int PaidCost => paidCost;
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
            public UpgradeOption[] Options;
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
            if (selectedSlot >= 0)
            {
                board?.EndUpgrade(selectedSlot, false, 0);
            }

            Phase = UpgradePhase.Idle;
            selectedSlot = -1;
            paidCost = 0;
            ClearOptions();
            ClearPending();
            Changed?.Invoke();
        }

        public bool BeginUpgrade(int slot)
        {
            if (board == null || board.GetTowerAtSlot(slot) == null)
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


        public int GetQuotedCost()
        {
            var tower = board != null ? board.GetTowerAtSlot(selectedSlot) : null;
            return tower != null ? UpgradeTuning.UpgradeCost(tower.Tier + 1) : 0;
        }

        public bool ConfirmPayment()
        {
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

            paidCost = UpgradeTuning.UpgradeCost(tower.Tier + 1);
            if (!economy.TrySpendGold(paidCost))
            {
                paidCost = 0;
                return false;
            }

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
            if ((Phase != UpgradePhase.Presenting && Phase != UpgradePhase.BranchSelecting) || optionIndex < 0 || optionIndex >= options.Length)
            {
                return false;
            }

            var option = options[optionIndex];
            var tower = board != null ? board.GetTowerAtSlot(selectedSlot) : null;
            if (option == null || tower == null)
            {
                return false;
            }

            Phase = UpgradePhase.Applying;
            var appliedTier = tower.Tier + 1;
            if (option.Kind == UpgradeCardKind.Branch)
            {
                tower.Upgrade.AddBranch(option.BranchId, appliedTier);
            }
            else
            {
                tower.Upgrade.AddGain(option.GainAxis, option.GainAmount);
                if (option.HasLoss && (rules == null || !rules.TrySuppressUpgradeLoss(new UpgradeLossQuery(tower.Id, appliedTier, option.LossAxis))))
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
            }

            if (option.Kind == UpgradeCardKind.Branch && upgradeFrame.GrantSiblingBranch)
            {
                var sibling = UpgradeTuning.GetSiblingBranch(option.BranchId);
                if (!UpgradeTuning.IsBranchBlockedByG3(sibling))
                {
                    tower.Upgrade.AddBranch(sibling, appliedTier);
                }
            }

            board.EndUpgrade(selectedSlot, true, paidCost);
            var world = board.GetTowerWorldPosition(tower);
            GameCueBus.Emit(CueKind.TowerUpgrade, world, Mathf.Clamp01(appliedTier / (float)UpgradeTuning.CueIntensityTierSpan), (int)tower.Faction);
            if (option.Kind == UpgradeCardKind.Branch)
            {
                GameCueBus.Emit(CueKind.BranchPick, world, appliedTier == UpgradeTuning.BranchTier1 ? 1f : 2f, option.BranchId);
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
            }
        }

        private static UpgradeOption CreateCard(int id, int tier)
        {
            // Every tier is one multiplicative step; tier is kept in the signature so
            // the draw call remains explicit about which upgrade is being offered.
            var isPure = id < UpgradeTuning.PureCardCount;
            return new UpgradeOption
            {
                Id = id,
                Kind = isPure ? UpgradeCardKind.Pure : UpgradeCardKind.Tradeoff,
                GainAxis = UpgradeTuning.CardGainAxis(id),
                LossAxis = UpgradeTuning.CardLossAxis(id),
                GainAmount = isPure ? UpgradeTuning.TierScale : UpgradeTuning.TradeoffGain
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
            var data = new PendingUpgradeData
            {
                Phase = (int)Phase,
                TowerId = tower.Id,
                Slot = selectedSlot,
                Tier = tower.Tier,
                PaidCost = paidCost,
                Options = CloneOptions(options)
            };
            PlayerPrefs.SetString(PendingKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        private void TryRestorePending()
        {
            if (Phase != UpgradePhase.Idle || board == null || !PlayerPrefs.HasKey(PendingKey))
            {
                return;
            }

            var data = JsonUtility.FromJson<PendingUpgradeData>(PlayerPrefs.GetString(PendingKey, string.Empty));
            var tower = data != null ? board.GetTowerAtSlot(data.Slot) : null;
            var restoredPhase = data != null ? (UpgradePhase)data.Phase : UpgradePhase.Idle;
            if (tower == null || tower.Id != data.TowerId || tower.Tier != data.Tier ||
                (restoredPhase != UpgradePhase.Presenting && restoredPhase != UpgradePhase.BranchSelecting) ||
                !board.TryBeginUpgrade(data.Slot))
            {
                ClearPending();
                return;
            }

            selectedSlot = data.Slot;
            paidCost = Mathf.Max(0, data.PaidCost);
            Phase = restoredPhase;
            if (restoredPhase == UpgradePhase.BranchSelecting)
            {
                // Rebuild deterministic branch offers so legacy pending data cannot
                // surface a branch that is currently blocked by G3.
                DrawBranches(tower, tower.Tier + 1);
                if (options[0] != null && options[1] == null)
                {
                    SelectOption(0);
                    return;
                }
            }
            else
            {
                CopyOptions(data.Options, options);
                for (var i = 0; i < options.Length; i++)
                {
                    var option = options[i];
                    if (option == null || option.Kind == UpgradeCardKind.Branch) continue;
                    option.GainAmount = option.Kind == UpgradeCardKind.Pure
                        ? UpgradeTuning.TierScale
                        : UpgradeTuning.TradeoffGain;
                }
            }
            Changed?.Invoke();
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
                    GainAmount = item.GainAmount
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

        private static void ClearPending()
        {
            PlayerPrefs.DeleteKey(PendingKey);
            PlayerPrefs.Save();
        }


        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            Changed = null;
        }
    }
}
