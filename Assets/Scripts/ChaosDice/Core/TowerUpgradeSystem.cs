using System;
using UnityEngine;

namespace ChaosDice
{
    public enum AxisKind
    {
        None = -1,
        D = 0,
        S = 1,
        M = 2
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
        Applying
    }

    [Serializable]
    public sealed class UpgradeState
    {
        public float DGain;
        public float SGain;
        public float MGain;
        public int DCut;
        public int SCut;
        public int MCut;
        public int Branch1 = -1;
        public int Branch2 = -1;
        [SerializeField] private int branchBits;

        public float DMult => (1f + Mathf.Max(0f, DGain)) * Mathf.Pow(UpgradeTuning.TradeoffCut, Mathf.Max(0, DCut));
        public float SMult => (1f + Mathf.Max(0f, SGain)) * Mathf.Pow(UpgradeTuning.TradeoffCut, Mathf.Max(0, SCut));
        public float MMult => (1f + Mathf.Max(0f, MGain)) * Mathf.Pow(UpgradeTuning.TradeoffCut, Mathf.Max(0, MCut));

        public void AddGain(AxisKind axis, float value)
        {
            value = Mathf.Max(0f, value);
            switch (axis)
            {
                case AxisKind.D: DGain += value; break;
                case AxisKind.S: SGain += value; break;
                case AxisKind.M: MGain += value; break;
            }
        }

        public void AddCut(AxisKind axis)
        {
            switch (axis)
            {
                case AxisKind.D: DCut++; break;
                case AxisKind.S: SCut++; break;
                case AxisKind.M: MCut++; break;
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
        public const int BaseUpgradeCost = 40;
        public const float TierScale = 2.2f;
        public const float BaseUpgradeEffect = 0.50f;
        public const float TradeoffGain = 1.4f;
        public const float TradeoffCut = 0.85f;
        // #29 R8a (2026-08-02 /balance-check P0-2). 구 3·6은 목표 도달권에서 미달.
        public const int BranchTier1 = 2;
        public const int BranchTier2 = 4;
        public const int CueIntensityTierSpan = 6; // 연출 정규화 전용. 문턱과 무관 — 우연히 같았을 뿐.
        public const float BranchPowerRatio = 2f;
        public const float SellRefundRate = 0.50f;
        public const float PierceFalloffMax = 0.80f;
        public const int BranchCount = 18;
        public const float DragPickupThreshold = 8f;

        // TODO(balance): OQ2 - 갈래별 시작값은 모두 출력 x2.0 기준이며 balance-check에서 재조정한다.
        public const float PursuitDamagePerKill = 1f;
        public const float FrenzySpeedMultiplier = 2f;
        public const float AlleyTripleShotDamageScale = 1.34f;
        public const float AlleyPrecisionSecondShotMultiplier = 3f;
        public const float SniperExplosionRadiusScale = 0.55f;
        public const float SniperWideExplosionDamageScale = 0.5f;
        public const float DerivedFieldDamageScale = 0.5f;
        public const float WitchTripleFieldDuration = 4f;
        public const float WitchExtendedFieldDuration = 6f;

        public static int UpgradeCost(int tier)
        {
            return Mathf.RoundToInt(BaseUpgradeCost * Mathf.Pow(TierScale, Mathf.Max(1, tier) - 1));
        }

        public static float UpgradeEffect(int tier)
        {
            return BaseUpgradeEffect * Mathf.Pow(TierScale, Mathf.Max(1, tier) - 1);
        }

        public static float AttackInterval(float baseInterval, UpgradeState state)
        {
            return Mathf.Max(float.Epsilon, Mathf.Max(float.Epsilon, baseInterval) / Mathf.Max(float.Epsilon, state != null ? state.SMult : 1f));
        }

        // TODO(balance): OQ1 - 세 진영의 M 해석은 같은 기대 출력 배수를 목표로 한다.
        public static float ExpectedMultiOutput(UpgradeState state)
        {
            return state != null ? Mathf.Max(float.Epsilon, state.MMult) : 1f;
        }

        // TODO(balance): OQ1 - 저격 감쇠 완화는 0.80 상한 안에서 같은 기대 출력을 맞춘다.
        public static float SniperFalloff(float baseFalloff, UpgradeState state)
        {
            var multiplier = ExpectedMultiOutput(state);
            var eased = 1f - (1f - Mathf.Clamp01(baseFalloff)) / multiplier;
            return Mathf.Min(PierceFalloffMax, eased);
        }

        public static float WitchDuration(float baseDuration, UpgradeState state)
        {
            return Mathf.Max(0f, baseDuration) * ExpectedMultiOutput(state);
        }

        public static float BranchDamageMultiplier(TowerInstance tower)
        {
            if (tower == null || tower.Faction != TowerFaction.Sniper || tower.Upgrade == null)
            {
                return 1f;
            }

            var multiplier = tower.Upgrade.HasBranch(6) ? HighPierceDamageScale : 1f;
            if (tower.Upgrade.HasBranch(7)) multiplier *= UltraPierceDamageScale;
            else if (tower.Upgrade.HasBranch(8)) multiplier *= BroadPierceDamageScale;
            return multiplier;
        }

        public static float BranchExpectedOutputRatio(int branchId)
        {
            switch (branchId)
            {
                case 0: return 2f;
                case 1: return 3f * AlleyTripleShotDamageScale / 2f;
                case 2: return (1f + AlleyPrecisionSecondShotMultiplier) / 2f;
                case 3:
                case 4:
                case 5: return BranchPowerRatio;
                case 6: return HighPierceDamageScale * PierceSeries(2, 0.78f) / PierceSeries(2, 0.70f);
                case 7: return UltraPierceDamageScale * PierceSeries(2, PierceFalloffMax) / PierceSeries(2, 0.78f);
                case 8: return BroadPierceDamageScale * PierceSeries(4, 0.78f) / PierceSeries(2, 0.78f);
                case 9: return 1f + SniperExplosionDamageScale * 0.70f / PierceSeries(2, 0.70f);
                case 10: return BranchPowerRatio;
                case 11: return 4f * SniperWideExplosionDamageScale;
                case 12: return 2f;
                case 13: return 3f * WitchTripleFieldDuration / (2f * 3f);
                case 14: return 2f * WitchExtendedFieldDuration / (2f * 3f);
                case 15:
                case 16:
                case 17: return BranchPowerRatio;
                default: return 0f;
            }
        }

        public static float SniperExplosionDamageScale => PierceSeries(2, 0.70f) / 0.70f;
        private static float HighPierceDamageScale => BranchPowerRatio * PierceSeries(2, 0.70f) / PierceSeries(2, 0.78f);
        private static float UltraPierceDamageScale => BranchPowerRatio * PierceSeries(2, 0.78f) / PierceSeries(2, PierceFalloffMax);
        private static float BroadPierceDamageScale => BranchPowerRatio * PierceSeries(2, 0.78f) / PierceSeries(4, 0.78f);

        private static float PierceSeries(int count, float falloff)
        {
            var sum = 0f;
            for (var i = 0; i < Mathf.Max(1, count); i++) sum += Mathf.Pow(falloff, i);
            return sum;
        }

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
            if (Phase != UpgradePhase.Idle || board == null || !board.TryBeginUpgrade(slot))
            {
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
            }
            else
            {
                DrawCards(nextTier);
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
                tower.Upgrade.AddGain(AxisKind.D, upgradeFrame.ExtraGainMult);
            }

            if (option.Kind == UpgradeCardKind.Branch && upgradeFrame.GrantSiblingBranch)
            {
                tower.Upgrade.AddBranch(UpgradeTuning.GetSiblingBranch(option.BranchId), appliedTier);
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

        private void DrawCards(int tier)
        {
            ClearOptions();
            var pure = UnityEngine.Random.Range(0, 3);
            options[0] = CreateCard(pure, tier);
            var firstTradeoff = UnityEngine.Random.Range(3, 9);
            var secondTradeoff = UnityEngine.Random.Range(3, 8);
            if (secondTradeoff >= firstTradeoff)
            {
                secondTradeoff++;
            }

            options[1] = CreateCard(firstTradeoff, tier);
            options[2] = CreateCard(secondTradeoff, tier);
        }

        private static UpgradeOption CreateCard(int id, int tier)
        {
            var effect = UpgradeTuning.UpgradeEffect(tier);
            if (id < 3)
            {
                return new UpgradeOption
                {
                    Id = id,
                    Kind = UpgradeCardKind.Pure,
                    GainAxis = (AxisKind)id,
                    LossAxis = AxisKind.None,
                    GainAmount = effect
                };
            }

            var pair = id - 3;
            var gain = pair / 2;
            var loss = pair % 2 >= gain ? pair % 2 + 1 : pair % 2;
            return new UpgradeOption
            {
                Id = id,
                Kind = UpgradeCardKind.Tradeoff,
                GainAxis = (AxisKind)gain,
                LossAxis = (AxisKind)loss,
                GainAmount = effect * UpgradeTuning.TradeoffGain
            };
        }

        private void DrawBranches(TowerInstance tower, int tier)
        {
            ClearOptions();
            var factionBase = (int)tower.Faction * 6;
            if (tier == UpgradeTuning.BranchTier1)
            {
                options[0] = CreateBranch(factionBase);
                options[1] = CreateBranch(factionBase + 3);
            }
            else
            {
                var firstWasA = tower.Upgrade.Branch1 == factionBase;
                options[0] = CreateBranch(factionBase + (firstWasA ? 1 : 4));
                options[1] = CreateBranch(factionBase + (firstWasA ? 2 : 5));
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
            CopyOptions(data.Options, options);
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
    }
}
