using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using UnityEngine;

namespace ChaosDice.BalanceLab
{
    // Presentation only: all numbers and choices come from the saved game run.
    internal static class LabBatchDetailReport
    {
        [Serializable] private sealed class CardChoice
        {
            public UpgradeOption option;
            public string cost, faction, investedBefore, investedAfter;
            public int towerId, slot, tierBefore, tierAfter;
        }

        [Serializable] private sealed class RuleChoice
        {
            public int ruleId;
            public string name, tier, domain, effect, description;
        }

        [Serializable] private sealed class GambleChoice
        {
            public string stake, payout, refund, ruleGoldReward, credited, profit, goldBefore, goldAfter;
            public string rank, pattern;
            public int chargesBefore, chargesAfter, freeTowers;
            public int[] dice;
        }
        [Serializable] private sealed class UltimateChoice
        {
            public string commanderName, abilityName, description, reason, goldBefore, goldAfter;
            public float chargeBefore, chargeAfter;
        }
        [Serializable] private sealed class RollChoice
        {
            public string stake;
            public int[] dice;
            public int freeRerolls, biasedFace;
            public float biasedFaceProbability;
        }
        [Serializable] private sealed class RerollChoice
        {
            public int holdMask, remaining;
            public int[] before, after;
        }

        [Serializable] private sealed class BoardSnapshot { public TowerSnapshot[] entries; }
        [Serializable] private sealed class TowerSnapshot
        {
            public int id, slot, tier;
            public string faction, invested;
        }

        private sealed class WaveCounts
        {
            public int spawn, kill, leak, hit, clear, gamble;
            public long gold;
        }

        public static void Write(string folder)
        {
            var result = JsonUtility.FromJson<LabResult>(File.ReadAllText(Path.Combine(folder, "result.json")));
            var actions = JsonUtility.FromJson<ActionLog>(File.ReadAllText(Path.Combine(folder, "actions.json")));
            var events = JsonUtility.FromJson<EventLog>(File.ReadAllText(Path.Combine(folder, "events.json")));
            var board = JsonUtility.FromJson<BoardSnapshot>(result.finalBoardJson ?? "{}");
            var waves = new SortedDictionary<int, WaveCounts>();
            var choices = new StringBuilder();
            var gambles = new StringBuilder();
            var rolls = new StringBuilder();
            var ultimates = new StringBuilder();
            var notable = new StringBuilder();
            foreach (var item in events.entries)
            {
                if (item.wave > 0 && !waves.TryGetValue(item.wave, out _)) waves.Add(item.wave, new WaveCounts());
                var counts = item.wave > 0 ? waves[item.wave] : null;
                switch (item.kind)
                {
                    case "spawn": if (counts != null) counts.spawn++; break;
                    case "kill": if (counts != null) counts.kill++; break;
                    case "leak": if (counts != null) counts.leak++; break;
                    case "hit": if (counts != null) counts.hit++; break;
                    case "wave_clear": if (counts != null) counts.clear++; break;
                    case "gamble_roll":
                        var firstRoll = JsonUtility.FromJson<RollChoice>(item.value);
                        rolls.Append("<tr><td>").Append(item.wave).Append("</td><td>").Append(item.tick)
                            .Append("</td><td>첫 굴림</td><td>—</td><td>")
                            .Append(E(Dice(firstRoll.dice))).Append("</td><td>")
                            .Append(firstRoll.freeRerolls).Append("</td><td>")
                            .Append(firstRoll.biasedFace > 0
                                ? firstRoll.biasedFace + " 눈 " + (firstRoll.biasedFaceProbability * 100f).ToString("0.#", CultureInfo.InvariantCulture) + "%"
                                : "기본").Append("</td></tr>");
                        break;
                    case "gamble_reroll":
                        var reroll = JsonUtility.FromJson<RerollChoice>(item.value);
                        var kept = Enumerable.Range(0, 5).Where(i => (reroll.holdMask & (1 << i)) != 0)
                            .Select(i => (i + 1) + "번:" + (reroll.before != null && i < reroll.before.Length ? reroll.before[i].ToString() : "?")).ToArray();
                        rolls.Append("<tr><td>").Append(item.wave).Append("</td><td>").Append(item.tick)
                            .Append("</td><td>재굴림</td><td>").Append(E(kept.Length == 0 ? "전부 다시" : string.Join(" · ", kept)))
                            .Append("</td><td>").Append(E(Dice(reroll.before))).Append(" → ")
                            .Append(E(Dice(reroll.after))).Append("</td><td>").Append(reroll.remaining)
                            .Append("</td><td>첫 굴림과 동일</td></tr>");
                        break;
                    case "gamble_resolved":
                        if (counts != null) counts.gamble++;
                        var gamble = JsonUtility.FromJson<GambleChoice>(item.value);
                        gambles.Append("<tr><td>").Append(item.wave).Append("</td><td>").Append(item.tick)
                            .Append("</td><td>").Append(E(gamble.stake)).Append("</td><td>")
                            .Append(E(gamble.dice == null ? "—" : string.Join(" · ", gamble.dice.Select(d => d.ToString()).ToArray())))
                            .Append("</td><td>").Append(E(gamble.rank)).Append(" · ").Append(E(gamble.pattern))
                            .Append("</td><td>").Append(E(gamble.payout)).Append(" + 환급 ").Append(E(gamble.refund))
                            .Append(" + 증강 ").Append(E(gamble.ruleGoldReward)).Append("</td><td>")
                            .Append(E(gamble.goldBefore)).Append("→").Append(E(gamble.goldAfter))
                            .Append("</td><td>").Append(gamble.chargesBefore).Append("→").Append(gamble.chargesAfter)
                            .Append("</td><td>").Append(gamble.freeTowers).Append("</td></tr>");
                        break;
                    case "ultimate_activated":
                        var ultimate = JsonUtility.FromJson<UltimateChoice>(item.value);
                        ultimates.Append("<tr><td>").Append(item.wave).Append("</td><td>").Append(item.tick)
                            .Append("</td><td>").Append(E(ultimate.commanderName)).Append("</td><td>")
                            .Append(E(ultimate.abilityName)).Append(" · ").Append(E(ultimate.description))
                            .Append("</td><td>").Append(E(ultimate.reason)).Append("</td><td>")
                            .Append(ultimate.chargeBefore).Append("→").Append(ultimate.chargeAfter)
                            .Append("</td><td>").Append(E(ultimate.goldBefore)).Append("→")
                            .Append(E(ultimate.goldAfter)).Append("</td></tr>");
                        break;
                    case "gold_delta":
                        if (counts != null && long.TryParse(item.value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var delta)) counts.gold += delta;
                        break;
                    case "card_selected":
                        var card = JsonUtility.FromJson<CardChoice>(item.value);
                        var option = card.option;
                        var label = option == null ? "카드 선택" : option.Kind == UpgradeCardKind.Summon
                            ? card.faction + " 소환" : option.Kind == UpgradeCardKind.Branch
                                ? "갈래 " + option.BranchId + " 선택"
                                : option.GainAxis + " 강화 ×" + option.GainAmount.ToString("0.###", CultureInfo.InvariantCulture);
                        if (option != null) label += " · 카드 #" + option.Id;
                        choices.Append("<tr><td>").Append(item.wave).Append("</td><td>").Append(item.tick)
                            .Append("</td><td>").Append(E(label)).Append("</td><td>타워 #").Append(card.towerId)
                            .Append(" · ").Append(E(card.faction)).Append(" · 슬롯 ").Append(card.slot)
                            .Append(" · 티어 ").Append(card.tierBefore).Append("→").Append(card.tierAfter)
                            .Append(" · 투자 ").Append(E(card.investedBefore)).Append("→").Append(E(card.investedAfter))
                            .Append(" · 비용 ").Append(E(card.cost)).Append("</td></tr>");
                        break;
                    case "rule_selected_detail":
                        var rule = JsonUtility.FromJson<RuleChoice>(item.value);
                        choices.Append("<tr><td>").Append(item.wave).Append("</td><td>").Append(item.tick)
                            .Append("</td><td>증강 #").Append(rule.ruleId).Append(" · ").Append(E(rule.name))
                            .Append("</td><td>").Append(E(rule.description)).Append(" · ").Append(E(rule.tier))
                            .Append(" / ").Append(E(rule.domain)).Append("</td></tr>");
                        break;
                }
                if (item.kind == "commander_selected" || item.kind == "card_selected" || item.kind == "rule_selected_detail" || item.kind == "wave_clear" || item.kind == "gamble_resolved" || item.kind == "ultimate_activated")
                    notable.Append("<tr><td>").Append(item.id).Append("</td><td>").Append(item.wave)
                        .Append("</td><td>").Append(item.tick).Append("</td><td>").Append(E(item.kind))
                        .Append("</td><td class=\"raw\">").Append(E(item.value)).Append("</td></tr>");
            }

            var html = new StringBuilder("<!doctype html><html lang=\"ko\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><title>Balance Lab 판별 상세</title>");
            html.Append("<style>body{font:15px system-ui,'Malgun Gothic',sans-serif;color:#e9eef9;background:#101827;margin:0;padding:24px}main{max-width:1200px;margin:auto}h1{margin:0 0 8px}h2{font-size:19px;margin:0 0 14px}p{line-height:1.55}.muted{color:#aab8ca}.grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(180px,1fr));gap:10px}.metric,.panel{background:#1a2738;border:1px solid #34435a;border-radius:12px;padding:16px}.metric small{display:block;color:#aab8ca}.metric strong{font-size:23px}section{margin-top:16px}.scroll{overflow:auto}table{border-collapse:collapse;width:100%;min-width:650px}th,td{border-bottom:1px solid #34435a;padding:9px;text-align:left;vertical-align:top}th{color:#9bdac9}a{color:#9bdac9}.raw{font:12px ui-monospace,monospace;overflow-wrap:anywhere}.empty{color:#aab8ca}</style></head><body><main>");
            html.Append("<h1>시드 ").Append(result.seed).Append(" · ").Append(E(Status(result.termination))).Append("</h1><p class=\"muted\">실행 ID ")
                .Append(E(Path.GetFileName(folder))).Append(" · 게임 ").Append(E(result.gameVersion)).Append("</p>");
            if (!string.IsNullOrEmpty(result.error)) html.Append("<section class=\"panel\"><h2>실행 오류</h2><pre class=\"raw\">").Append(E(result.error)).Append("</pre></section>");
            html.Append("<div class=\"grid\">");
            Metric(html, "도달 웨이브", result.wave.ToString()); Metric(html, "클리어 웨이브", result.completedWave.ToString());
            Metric(html, "남은 체력", result.hp.ToString()); Metric(html, "최종 골드", result.gold.ToString());
            Metric(html, "처치", result.kills); Metric(html, "피해 점수", result.damage);
            Metric(html, "스폰 / 누수", result.spawned + " / " + result.leaks);
            Metric(html, "도박 횟수", result.gambles.ToString());
            Metric(html, "재굴림 횟수", result.rerolls.ToString());
            Metric(html, "지휘관", result.commanderName);
            Metric(html, "궁극기 사용 / 최종 게이지", result.ultimates + "회 / " + result.ultimateCharge);
            Metric(html, "총 베팅 / 돌려받은 골드", result.totalGambleStake + " / " + result.totalGambleReturn);
            Metric(html, "타격 횟수", result.hits.ToString()); html.Append("</div>");
            html.Append("<section class=\"panel\"><h2>최고 단일 타격</h2><div class=\"grid\">");
            Metric(html, "원시 피해 · 과잉 피해 포함", Damage(result.maxHitDamage));
            Metric(html, "실효 피해 · 적의 남은 HP 기준", Damage(result.maxEffectiveDamage));
            html.Append("</div><p>원시 최고: 웨이브 ").Append(result.maxHitWave).Append(" · tick ").Append(result.maxHitTick)
                .Append(" · 타워 #").Append(result.maxHitTowerId).Append(" → 적 #").Append(result.maxHitEnemyId)
                .Append(" · 치명타 중첩 ").Append(result.maxHitCritStacks).Append(" · DOT ").Append(result.maxHitIsDot ? "예" : "아니오")
                .Append("<br>실효 최고: 웨이브 ").Append(result.maxEffectiveWave).Append(" · tick ").Append(result.maxEffectiveTick)
                .Append(" · 타워 #").Append(result.maxEffectiveTowerId).Append(" → 적 #").Append(result.maxEffectiveEnemyId)
                .Append(" · 치명타 중첩 ").Append(result.maxEffectiveCritStacks).Append(" · DOT ").Append(result.maxEffectiveIsDot ? "예" : "아니오")
                .Append("</p></section>");
            html.Append("<section class=\"panel\"><h2>웨이브별 진행</h2><div class=\"scroll\"><table><tr><th>웨이브</th><th>상태</th><th>스폰</th><th>처치</th><th>누수</th><th>타격</th><th>도박</th><th>골드 변화</th></tr>");
            foreach (var wave in waves)
                html.Append("<tr><td>").Append(wave.Key).Append("</td><td>").Append(wave.Value.clear > 0 ? "클리어" : "진행 중")
                    .Append("</td><td>").Append(wave.Value.spawn).Append("</td><td>").Append(wave.Value.kill)
                    .Append("</td><td>").Append(wave.Value.leak).Append("</td><td>").Append(wave.Value.hit)
                    .Append("</td><td>").Append(wave.Value.gamble)
                    .Append("</td><td>").Append(wave.Value.gold.ToString("+#;-#;0", CultureInfo.InvariantCulture)).Append("</td></tr>");
            if (waves.Count == 0) html.Append("<tr><td colspan=\"8\" class=\"empty\">웨이브 기록 없음</td></tr>");
            html.Append("</table></div></section>");
            html.Append("<section class=\"panel\"><h2>도박 내역</h2><p class=\"muted\">실제 수동 굴림 경로로 홀드·재굴림을 수행한 뒤 정산합니다. 기존 증강 발동을 고려한 한 번 앞 기대값 전략입니다.</p><div class=\"scroll\"><table><tr><th>웨이브</th><th>tick</th><th>베팅</th><th>최종 주사위</th><th>족보</th><th>배당 + 추가 보상</th><th>골드 전후</th><th>남은 횟수</th><th>무료 타워</th></tr>")
                .Append(gambles.Length == 0 ? "<tr><td colspan=\"9\" class=\"empty\">도박 기록 없음</td></tr>" : gambles.ToString()).Append("</table></div></section>");
            html.Append("<section class=\"panel\"><h2>홀드·재굴림 과정</h2><div class=\"scroll\"><table><tr><th>웨이브</th><th>tick</th><th>단계</th><th>유지한 주사위</th><th>주사위 변화</th><th>남은 재굴림</th><th>주사위 편향</th></tr>")
                .Append(rolls.Length == 0 ? "<tr><td colspan=\"7\" class=\"empty\">재굴림 기록 없음</td></tr>" : rolls.ToString()).Append("</table></div></section>");
            html.Append("<section class=\"panel\"><h2>궁극기 사용 내역</h2><div class=\"scroll\"><table><tr><th>웨이브</th><th>tick</th><th>지휘관</th><th>궁극기 효과</th><th>사용 판단</th><th>게이지 전후</th><th>골드 전후</th></tr>")
                .Append(ultimates.Length == 0 ? "<tr><td colspan=\"7\" class=\"empty\">궁극기 사용 기록 없음</td></tr>" : ultimates.ToString()).Append("</table></div></section>");
            html.Append("<section class=\"panel\"><h2>선택한 카드·증강과 타워 강화</h2><div class=\"scroll\"><table><tr><th>웨이브</th><th>tick</th><th>선택</th><th>적용 결과</th></tr>")
                .Append(choices.Length == 0 ? "<tr><td colspan=\"4\" class=\"empty\">선택 기록 없음</td></tr>" : choices.ToString()).Append("</table></div></section>");
            html.Append("<section class=\"panel\"><h2>최종 타워·증강</h2><p>적용 증강: ").Append(E(result.activeRules == null ? "없음" : string.Join(", ", result.activeRules.Select(x => x.ToString()).ToArray())))
                .Append("</p><div class=\"scroll\"><table><tr><th>타워 ID</th><th>종류</th><th>슬롯</th><th>티어</th><th>총 투자</th></tr>");
            if (board?.entries != null) foreach (var tower in board.entries)
                html.Append("<tr><td>").Append(tower.id).Append("</td><td>").Append(E(tower.faction))
                    .Append("</td><td>").Append(tower.slot).Append("</td><td>").Append(tower.tier)
                    .Append("</td><td>").Append(E(tower.invested)).Append("</td></tr>");
            if (board?.entries == null || board.entries.Length == 0) html.Append("<tr><td colspan=\"5\" class=\"empty\">남은 타워 없음</td></tr>");
            html.Append("</table></div></section>");
            html.Append("<section class=\"panel\"><h2>행동 기록</h2><div class=\"scroll\"><table><tr><th>tick</th><th>행동</th><th>베팅</th><th>홀드 마스크</th><th>index</th><th>제안 ID</th><th>결과</th><th>사유</th></tr>");
            if (actions?.entries != null) foreach (var action in actions.entries)
                html.Append("<tr><td>").Append(action.tick).Append("</td><td>").Append(E(action.id))
                    .Append("</td><td>").Append(E(action.stake))
                    .Append("</td><td>").Append(action.id == "reroll_gamble" ? action.holdMask.ToString() : "—")
                    .Append("</td><td>").Append(action.index).Append("</td><td>").Append(action.expectedId)
                    .Append("</td><td>").Append(action.accepted ? "수락" : "거부").Append("</td><td>")
                    .Append(E(action.reason)).Append("</td></tr>");
            html.Append("</table></div></section>");
            html.Append("<section class=\"panel\"><h2>주요 이벤트</h2><p class=\"muted\">카드·증강·도박 선택 및 웨이브 클리어 이벤트. 전체 타격을 포함한 원본은 아래 파일에서 볼 수 있습니다.</p><div class=\"scroll\"><table><tr><th>ID</th><th>웨이브</th><th>tick</th><th>종류</th><th>값</th></tr>")
                .Append(notable.Length == 0 ? "<tr><td colspan=\"5\" class=\"empty\">주요 이벤트 없음</td></tr>" : notable.ToString()).Append("</table></div></section>");
            html.Append("<section class=\"panel\"><h2>원본 기록</h2>");
            foreach (var name in new[] { "result.json", "actions.json", "events.json", "config.json", "replay.json" })
                html.Append("<p><a href=\"").Append(name).Append("\">").Append(name).Append("</a></p>");
            html.Append("</section></main></body></html>");
            File.WriteAllText(Path.Combine(folder, "batch-detail.html"), html.ToString());
        }

        private static void Metric(StringBuilder html, string label, string value)
            => html.Append("<div class=\"metric\"><small>").Append(E(label)).Append("</small><strong>").Append(E(value)).Append("</strong></div>");

        private static string E(string text) => WebUtility.HtmlEncode(text ?? "");

        private static string Dice(int[] values) => values == null ? "—" : string.Join(" · ", values.Select(x => x.ToString()).ToArray());

        private static string Damage(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "—";
            var parts = raw.Split(new[] { "*2^" }, StringSplitOptions.None);
            if (parts.Length != 2 || !double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var mantissa)
                || !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var exponent)) return raw;
            var value = mantissa * Math.Pow(2, exponent);
            return double.IsNaN(value) || double.IsInfinity(value) ? raw : value.ToString("N2", CultureInfo.InvariantCulture);
        }

        private static string Status(string status)
        {
            switch (status)
            {
                case "defeat": return "패배";
                case "completed": return "완료";
                case "wave_cap": return "웨이브 상한";
                case "tick_limit": return "단계 제한";
                case "event_limit": return "이벤트 제한";
                case "wall_timeout": return "시간 제한";
                case "invalid_input": return "잘못된 입력";
                case "execution_error": return "실행 오류";
                default: return status;
            }
        }
    }
}
