using UnityEngine;
using BigInteger = System.Numerics.BigInteger;

namespace ChaosDice
{
    // Shared run-only settlement. No meta progression, saving, or service calls.
    internal static class RunSettlement
    {
        internal static BigInteger Kill(EnemyRuntime enemy, EconomySystem economy, ScoreSystem score, RuleDraftSystem rules)
        {
            var reward = rules != null ? rules.GetKillReward(enemy.Definition.GoldReward, economy.Gold) : enemy.Definition.GoldReward;
            economy.AddGold(reward);
            score.RegisterKill();
            return reward;
        }

        internal static void Leak(EnemyRuntime enemy, BaseHPSystem baseHp, RuleDraftSystem rules, WaveSystem wave)
        {
            var baseDamage = enemy != null && enemy.Definition != null ? enemy.Definition.LeakDamage : 1;
            var damage = rules != null ? rules.GetLeakDamage(baseDamage) : baseDamage;
            if (rules != null && rules.TryBlockBaseDamage(damage, wave.BaseCenter)) damage = 0;
            if (rules != null && damage > 0 && damage >= baseHp.Hp && rules.TryPreventBaseLethal(damage, wave.BaseCenter))
            {
                damage = Mathf.Max(0, baseHp.Hp - 1);
            }

            var hpBeforeLeak = baseHp.Hp;
            if (damage > 0) baseHp.Damage(damage);
            if (baseHp.Hp != hpBeforeLeak)
                ResultFeedback.Publish(new ResultContribution(ResultResource.BaseDamage, 0, wave.BaseCenter,
                    -Mathf.Min(baseDamage, hpBeforeLeak), baseHp.Hp - hpBeforeLeak));
            if (rules != null)
            {
                rules.RegisterLeakDamage(damage);
                if (enemy != null) rules.RemoveEnemyRuntime(enemy.Id);
            }
        }

        internal static void Clear(WaveDefinition waveDefinition, EconomySystem economy, ScoreSystem score,
            BaseHPSystem baseHp, RuleDraftSystem rules, WaveSystem wave, ObjectPoolManager objectPool = null)
        {
            if (rules != null && rules.Preparation.Wave > 0 && !rules.Preparation.TryBeginClear(waveDefinition.WaveNumber)) return;
            var economyFrame = new RuleEconomyFrame();
            var goldBeforeClear = economy.Gold;
            economyFrame.Reset();
            if (rules != null)
            {
                rules.FireTrigger(
                    RuleTrigger.OnWaveClear,
                    new RuleTriggerArgs(
                        waveIndex: waveDefinition.WaveNumber,
                        gold: economy.Gold,
                        economyFrame: economyFrame));
                if (economyFrame.GoldReward > 0)
                {
                    economy.AddGold(economyFrame.GoldReward);
                }
            }

            var clearReward = GoldMath.RoundProduct(waveDefinition.ClearReward, economyFrame.ClearRewardMultiplier);
            var extraCredited=economy.Gold-goldBeforeClear;
            var beforeBase=economy.Gold;
            var paidClearReward = rules != null ? rules.GetClearReward(clearReward) : clearReward;
            economy.AddGold(paidClearReward);
            var baseCredited=economy.Gold-beforeBase;
            if (paidClearReward > 0)
            {
                var goldBeforeReward = BigInteger.Max(1, economy.Gold - paidClearReward);
                var intensity = Mathf.Clamp01(GoldMath.Ratio(paidClearReward, goldBeforeReward));
                objectPool?.PlaySettlementGoldFlight(paidClearReward, intensity);
            }
            var beforeInterest=economy.Gold;
            if (rules != null)
            {
                var interest = rules.GetWaveClearInterest(economy.Gold);
                if (interest > 0)
                {
                    economy.AddGold(interest);
                }
            }
            AugmentClearOutcome.Publish(new AugmentClearOutcome(waveDefinition.ClearReward,baseCredited,extraCredited,
                economy.Gold-beforeInterest,economy.Gold-goldBeforeClear,rules!=null?rules.RuntimeState.WaveLeakDamage:0,
                rules!=null&&rules.HasRule(57),rules!=null&&rules.HasRule(50),rules!=null&&rules.HasRule(69)));

            score.RegisterWaveClear(waveDefinition.WaveNumber);
            ResultFeedback.Publish(new ResultContribution(ResultResource.Gold, 0, Vector2.zero,
                waveDefinition.ClearReward, economy.Gold - goldBeforeClear));
            var repairPercent = economyFrame.BaseRepairPercent + (rules != null ? rules.BaseRepairPercentOnWaveClear : 0f);
            if (repairPercent > 0f)
            {
                var hpBeforeRepair = baseHp.Hp;
                baseHp.Repair(Mathf.RoundToInt(baseHp.MaxHp * repairPercent));
                ResultFeedback.Publish(new ResultContribution(ResultResource.Healing, 0, wave.BaseCenter, 0f, baseHp.Hp - hpBeforeRepair));
            }

            rules?.Preparation.CompleteClear(rules.HasRule(55));
            rules?.EndWaveRuntime();
        }
    }
}
