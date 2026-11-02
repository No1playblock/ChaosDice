using System.Globalization;
using UnityEngine;

namespace ChaosDice
{
    public readonly struct StatContribution
    {
        public readonly float Base, Total;
        public float Augment => Total - Base;
        public StatContribution(float baseline, float total) { Base = baseline; Total = total; }
        public string Format(string suffix = "")
        {
            var delta = Total - Base;
            var text = Base.ToString("0.##", CultureInfo.InvariantCulture);
            if (Mathf.Abs(delta) > 0.00001f) text += " <color=#4DA3FF>" + (delta > 0 ? "+" : "") + delta.ToString("0.##", CultureInfo.InvariantCulture) + "</color>";
            return text + suffix;
        }
    }

    public sealed class TowerStatFeedback
    {
        public StatContribution Damage, Speed, Range, Pierce, CritChance, CritMultiplier, Duration;
        public static TowerStatFeedback Read(TowerInstance tower, TowerDefinition definition, RuleDraftSystem rules, float now)
        {
            var baseline = tower.Upgrade.CreateFeedbackBaseline();
            var damageBase = definition.AttackType == TowerAttackType.AreaDoT ? definition.DotTickDamage : definition.Damage;
            var runtime = RuleMods.Identity(); rules?.ContributeTowerRuntimeMods(tower.Id, now, ref runtime);
            var interval = definition.AttackType == TowerAttackType.AreaDoT ? definition.RedeployInterval : definition.FireInterval;
            var baseSpeed = 1f / Mathf.Max(float.Epsilon, UpgradeTuning.AttackInterval(interval, baseline));
            var speed = 1f / Mathf.Max(float.Epsilon, UpgradeTuning.AttackInterval(interval, tower.Upgrade) * (rules != null ? rules.TowerAttackIntervalMultiplier : 1f) / Mathf.Max(float.Epsilon, runtime.TowerAttackSpeedMultiplier));
            var baseCrit = UpgradeTuning.CritChance(definition.CritChance, baseline);
            var crit = UpgradeTuning.CritChance(definition.CritChance, tower.Upgrade) + (rules != null ? rules.TowerCritChanceAdd : 0f) + runtime.TowerCritChanceAdd;
            if (tower.Faction == TowerFaction.Alley) { baseCrit = Mathf.Clamp01(baseCrit); crit = Mathf.Clamp01(crit); }
            var critMult = tower.Faction == TowerFaction.Alley ? UpgradeTuning.AlleyCritDamageMultiplier : definition.CritMult > 0f ? definition.CritMult : 2f;
            return new TowerStatFeedback {
                Damage = new StatContribution(damageBase * baseline.DMult, (damageBase * tower.Upgrade.DMult * (rules != null ? rules.TowerDamageMultiplier : 1f) + (rules != null ? rules.TowerBonusDamagePerHit : 0f)) * runtime.TowerDamageMultiplier),
                Speed = new StatContribution(baseSpeed, speed),
                Range = new StatContribution(UpgradeTuning.TowerRange(definition.Range, baseline), UpgradeTuning.TowerRange(definition.Range, tower.Upgrade) * (rules != null ? rules.TowerRangeMultiplier : 1f)),
                Pierce = new StatContribution(definition.AttackType == TowerAttackType.PierceLine ? UpgradeTuning.SniperPierceCount(definition.BasePierceCount, baseline) : 1, (definition.AttackType == TowerAttackType.PierceLine ? UpgradeTuning.SniperPierceCount(definition.BasePierceCount, tower.Upgrade) : 1) + (rules != null && rules.AddsPierceTarget ? 1 : 0)),
                CritChance = new StatContribution(baseCrit * 100f, crit * 100f),
                CritMultiplier = new StatContribution(critMult, critMult + (tower.Faction != TowerFaction.Alley && rules != null ? Mathf.Max(0f, rules.TowerCritMultiplierAdd + runtime.TowerCritMultiplierAdd) : 0f)),
                Duration = new StatContribution(UpgradeTuning.WitchDuration(definition.DotDuration, baseline), UpgradeTuning.WitchDuration(definition.DotDuration, tower.Upgrade))
            };
        }
    }
}
