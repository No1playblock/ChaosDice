using System.Globalization;
using UnityEngine;

namespace ChaosDice
{
    public static class RuleNumericFeedback
    {
        public static string ReadTower(TowerInstance tower, RuleDraftSystem rules)
        {
            if(tower==null||rules==null)return string.Empty;
            var text=new System.Text.StringBuilder();
            foreach(var id in new[]{2,3,7,10,11,25})if(rules.HasRule(id))
            {
                var e=rules.RuntimeState.Get(RuleRuntimeScope.Tower,id,tower.Id);
                if(id==2||id==7){var seconds=Mathf.Max(0,e.ExpiresAt-Time.time);
                    if(seconds>0)text.Append(id==2?"사냥본능 ":"광란 ").Append(seconds.ToString("0.0")).Append("s ");}
                else if(id==11)text.Append("이월 ").Append(e.CarryDamage.ToSingle().ToString("0.##")).Append(' ');
                else text.Append(id==3?"연타 ":id==10?"정밀 ":"단련 ").Append(e.StackCount).Append(' ');
            }
            return text.ToString().Trim();
        }
        private static string N(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);
        private static string P(float value) => (value >= 0f ? "+" : "") + N(value * 100f) + "%";
        public static string Read(RuleDefinition rule, RuleDraftSystem rules, BoardSystem board, WaveSystem wave, long gold, int hp, int maxHp)
        {
            if(rule==null||rules==null)return string.Empty;
            var entry=rules.RuntimeState.Get(rule.RuleId);
            var preparation=rules.Preparation;
            switch(rule.RuleId)
            {
                case 1: case 3: case 25: return "타워별 적용 · 선택 정보에서 현재 누적 확인";
                case 10: return "타워별 적용 · 길냥이 고정 치명 배율은 누적 제외";
                case 2: case 7: return "타워별 임시 효과 · 선택 정보에서 남은 시간 확인";
                case 11: return "타워별 이월 피해 · 선택 정보에서 확인";
                case 27: return "현재 전체 공속 "+P(Mathf.Pow(rule.EffectValue,entry.StackCount)-1f);
                case 29: return "현재 전체 누적 "+entry.StackCount;
                case 30: case 32: case 33: case 35:
                    return preparation.InCombat ? "이번 웨이브 적용 "+P(entry.ActiveValue)
                        : entry.Value>0 ? "다음 웨이브 예약 "+P(entry.Value) : "다음 웨이브 예약 없음";
                case 41: return preparation.RefundReserved||preparation.RefundInPayment ? "환급 예약 1회" : "환급 예약 없음";
                case 58: return rules.GoldShieldAvailable ? "방패 준비" : preparation.InCombat ? "방패 소모 또는 조건 미충족" : "개전 조건 대기";
                case 59: case 61:
                    var amount=rule.RuleId==59 ? preparation.InCombat ? preparation.ActiveSpender
                        : AugmentPreparationLedger.Ratio(System.Numerics.BigInteger.Max(0,preparation.Spending),System.Numerics.BigInteger.Max(0,preparation.Spending)+preparation.Gold)*preparation.Tuning.SpenderMax
                        : preparation.InCombat ? preparation.ActiveAlchemy : preparation.MaximumLossRatio*preparation.Tuning.AlchemyMax;
                    return (preparation.InCombat?"이번 웨이브 적용 ":"다음 웨이브 예약 ")+P(amount.ToSingle());
                case 63: return rules.CliffPassiveActive ? "조건 충족 · 피해 "+P(rule.EffectValue-1) : "조건 대기";
                case 66: return preparation.BrinkActive ? "재기 진행 · 남은 골드 "+System.Numerics.BigInteger.Max(0,preparation.BrinkThreshold-preparation.Gold)
                    : preparation.InCombat && preparation.BrinkThreshold>0 && preparation.Gold>=preparation.BrinkThreshold ? "재기 완료" : "개전 조건 대기";
                case 71: return entry.Flag ? "이번 웨이브 사용 완료" : "이번 웨이브 사용 가능 1회";
                case 72: return "영구 피해 "+P(Mathf.Pow(rule.EffectValue,entry.StackCount)-1)+" · 생존 "+(entry.Flag?"사용 완료":"사용 가능 1회");
            }
            switch(rule.RuleId)
            {
                case 34: case 37: case 49: case 51: case 54: case 55: case 57: case 60: case 64: case 69: break;
                default:return string.Empty; // Fixed tuning already belongs to the explanation, not current state.
            }
            var value = ReadValue(rule, rules, board, wave, gold, hp, maxHp);
            return value; // Only the dynamic-state whitelist reaches this point.
        }
        private static string ReadValue(RuleDefinition rule, RuleDraftSystem rules, BoardSystem board, WaveSystem wave, long gold, int hp, int maxHp)
        {
            var runtime = rules.RuntimeState;
            var e = runtime.Get(rule.RuleId);
            var ledger = runtime.Preparation;
            var count = e.StackCount;
            var remaining = Mathf.Max(0f, e.ExpiresAt - Time.time);
            if (board != null)
                foreach (var tower in board.Towers)
                {
                    var scoped = runtime.Get(RuleRuntimeScope.Tower, rule.RuleId, tower.Id);
                    if (scoped.ExpiresAt > 0f && scoped.ExpiresAt <= Time.time) continue;
                    count = Mathf.Max(count, scoped.StackCount);
                    remaining = Mathf.Max(remaining, scoped.ExpiresAt - Time.time);
                }
            if (wave != null)
                foreach (var enemy in wave.Enemies)
                    count = Mathf.Max(count, runtime.Get(RuleRuntimeScope.Enemy, rule.RuleId, enemy.Id).StackCount);
            switch (rule.RuleId)
            {
                case 1: case 3: case 10: case 25: case 27: case 29: return "최대 누적 " + count;
                case 2: case 7: return "지속 " + N(Mathf.Max(0f, remaining)) + "s";
                case 4: return "현재 체력 " + P(rule.EffectValue);
                case 5: case 24: case 46: case 52: return "확률 " + N((rule.RuleId == 46 || rule.RuleId == 52 ? rule.EffectParam : rule.EffectValue) * 100f) + "%";
                case 6: return "체력 " + N(rule.ConditionParam * 100f) + "%";
                case 8: case 9: case 13: case 14: case 16: case 17: case 18: case 21:
                    var mods = RuleMods.Identity();
                    if (RuleBehaviorRegistry.TryGet(rule.BehaviorKey, out var behavior)) behavior.ContributeMods(new RuleContext(rule, runtime, false), ref mods);
                    var result = "";
                    if (!Mathf.Approximately(mods.TowerDamageMultiplier, 1f)) result += "피해 " + P(mods.TowerDamageMultiplier - 1f) + " ";
                    if (!Mathf.Approximately(mods.TowerAttackSpeedMultiplier, 1f)) result += "속도 " + P(mods.TowerAttackSpeedMultiplier - 1f) + " ";
                    if (!Mathf.Approximately(mods.TowerRangeMultiplier, 1f)) result += "사거리 " + P(mods.TowerRangeMultiplier - 1f) + " ";
                    if (!Mathf.Approximately(mods.TowerAreaMultiplier, 1f)) result += "범위 " + P(mods.TowerAreaMultiplier - 1f) + " ";
                    if (!Mathf.Approximately(mods.TowerDotMultiplier, 1f)) result += "지속 피해 " + P(mods.TowerDotMultiplier - 1f) + " ";
                    if (mods.AddsPierceTarget) result += "관통 +1 ";
                    if (mods.DotMaxHpPerTickAdd > 0f) result += "최대 체력 " + P(mods.DotMaxHpPerTickAdd);
                    if (mods.SpreadDamageRatio > 0f) result += "주변 피해 " + N(mods.SpreadDamageRatio * 100f) + "%";
                    return result.Trim();
                case 11: return "이월 피해 " + N(MaxCarry(rule.RuleId, runtime, board));
                case 12: return "사거리 비율 " + P(rule.EffectValue);
                case 15: return "지속 " + N(rule.EffectParam) + "s  피해 " + N(rule.EffectValue * 100f) + "%";
                case 19: return "대상당 " + P(rule.EffectValue);
                case 20: case 70: return "피해 " + P(rule.EffectValue - 1f);
                case 22: return "범위 " + P(rule.EffectValue - 1f) + "  지속 피해 " + P(rule.EffectParam - 1f);
                case 23: return "판매 최종 환급률 " + AugmentRateText.Percent(ledger.Tuning.SaleRate) + " · 보드 순투자 기준";
                case 26: return "보드 최대 강화 미만 타워 · 유료 강화 견적 -" + AugmentRateText.Percent(ledger.Tuning.GrowthDiscount);
                case 28: return "유료 갈래 완료 후 같은 타워 일반 강화 무료 1회";
                case 30: case 32: case 33: case 35:
                    return "예약 " + P(e.Value) + "  활성 " + P(e.ActiveValue);
                case 34: return "예약 " + N(e.Value) + "  남은 시간 " + N(wave != null ? wave.ColdSnapRemaining : 0f) + "s";
                case 37: return ledger.MatchingReservation >= 3
                    ? "다음 유료 일반 강화 증가분 예약 " + P(ledger.MatchingBonus(ledger.MatchingReservation).ToSingle())
                    : "예약 없음";
                case 31: return "최종 1 눈 하나당 베팅액 " + AugmentRateText.Percent(ledger.Tuning.OnesRate) + " · 합산 후 내림";
                case 36: return "합계당 " + N(rule.EffectValue * 100f) + "%";
                case 38: case 42: return "등급당 " + P(rule.EffectValue);
                case 39: return "눈당 " + P(rule.EffectValue);
                case 40: case 43: case 44: case 47: case 48: case 62: case 65: return "배당 " + P(rule.EffectValue - 1f);
                case 41: return "다음 유료 강화 " + AugmentRateText.Percent(ledger.Tuning.UpgradeRefund) + " 환급 예약 " + (ledger.RefundReserved || ledger.RefundInPayment ? "1" : "0");
                case 45: case 53: return "배당 " + P(rule.EffectValue);
                case 49: return "이전 등급 " + e.StackCount;
                case 50: return "보상 " + P(rule.EffectValue);
                case 57: return "현재 순투자 " + ledger.Investment + " · 클리어 예정 +" + ledger.ClearAssetCredit(ledger.Investment);
                case 59: return "다음 웨이브 피해 " + P((ledger.InCombat ? ledger.ActiveSpender : AugmentPreparationLedger.Ratio(System.Numerics.BigInteger.Max(0, ledger.Spending), System.Numerics.BigInteger.Max(0, ledger.Spending) + ledger.Gold)*ledger.Tuning.SpenderMax).ToSingle());
                case 51: return "남은 횟수 " + (e.Flag && wave != null && e.Counter == System.Numerics.BigInteger.Max(0, wave.CurrentWaveNumber - 1) / Mathf.Max(1, Mathf.RoundToInt(rule.EffectParam)) ? "0" : "1") + "  주기 " + N(rule.EffectParam);
                case 54: return "누적 " + (remaining > 0f ? count : 0) + "  지속 " + N(remaining) + "s";
                case 55: return "다음 유료 강화 " + AugmentRateText.Percent(ledger.Tuning.CouponDiscount) + " 할인 쿠폰 " + (ledger.Coupon || ledger.CouponInPayment ? "1" : "0") + (ledger.CouponInPayment ? " · 결제 예약" : "");
                case 56: return "확률 " + N(rule.EffectValue * 100f) + "%";
                case 58: return "방패 잔여 " + (rules.GoldShieldAvailable ? "1" : "0") + " · 개전 현금 ≥ 순투자 " + AugmentRateText.Percent(ledger.Tuning.ShieldFraction);
                case 60: return "현재 피해 " + P(ledger.RichBonus.ToSingle()) + " · 현금 " + ledger.Gold + " / 순투자 " + ledger.Investment;
                case 61: return "다음 웨이브 피해 " + P((ledger.InCombat ? ledger.ActiveAlchemy : ledger.MaximumLossRatio * ledger.Tuning.AlchemyMax).ToSingle());
                case 63: return "활성 " + (rules.CliffPassiveActive ? "1" : "0") + "  피해 " + P(rules.CliffPassiveActive ? rule.EffectValue - 1f : 0f);
                case 64: return "연패 " + count + "  배당 " + P(count * rule.EffectValue);
                case 66: return "활성 " + (ledger.BrinkActive ? "1" : "0") + " · 개전 고정 견적 " + ledger.BrinkThreshold + " · 도달 후 재점화 없음";
                case 67: return "성공 " + N(rule.EffectParam * 100f) + "%  무지급 " + N(RouletteBehavior.CalculateLossProbability(rule.EffectParam, rule.EffectValue) * 100f) + "%";
                case 68: return "피해 +" + N(SpikeFieldBehavior.TickDamage) + " / " + N(SpikeFieldBehavior.TickInterval) + "s  감속 -" + N(rule.EffectValue * 100f) + "%";
                case 69: return "보상 " + P((rule.EffectValue - 1f) / (1f + runtime.WaveLeakDamage));
                case 71: return "남은 횟수 " + (e.Flag ? "0" : "1") + "  기절 " + N(LastRoarBehavior.StunDuration) + "s";
                case 72: return "누적 " + count + "  피해 " + P(Mathf.Pow(rule.EffectValue, count) - 1f) + "  생존 " + (e.Flag ? "0" : "1");
                default: return "";
            }
        }
        private static float MaxCarry(int id, RuleRuntimeState runtime, BoardSystem board)
        {
            var value = 0f;
            if (board != null) foreach (var tower in board.Towers) value = Mathf.Max(value, runtime.Get(RuleRuntimeScope.Tower, id, tower.Id).CarryDamage.ToSingle());
            return value;
        }
    }
}
