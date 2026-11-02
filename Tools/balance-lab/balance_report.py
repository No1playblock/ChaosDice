"""Build a readable, self-contained HTML view of a Balance Lab run."""

import argparse
from collections import Counter, defaultdict
from datetime import datetime
from decimal import Decimal, localcontext
from html import escape
import json
from pathlib import Path
import re
import webbrowser


DEFAULT_RESULTS = Path(__file__).resolve().parent.parent.parent / "TestResults" / "balance-lab"


def read_json(run: Path, name: str):
    return json.loads((run / name).read_text(encoding="utf-8-sig"))


def latest_run(results: Path) -> Path:
    runs = [p for p in results.iterdir() if p.is_dir() and (p / "result.json").is_file()]
    if not runs:
        raise FileNotFoundError(f"No completed run in {results}")
    return max(runs, key=lambda p: (p / "result.json").stat().st_mtime)


def tag(value) -> str:
    return escape(str(value), quote=True)


def fmt(value) -> str:
    return "—" if value is None or value == "" else str(value)


def damage_text(exact) -> str:
    match = re.fullmatch(r"(-?\d+)\*2\^(-?\d+)", str(exact or ""))
    if not match:
        return fmt(exact)
    with localcontext() as context:
        context.prec = 18
        value = Decimal(match.group(1)) * (Decimal(2) ** int(match.group(2)))
        return format(value, ".6g")


def event_payload(event):
    try:
        return json.loads(event.get("value", ""))
    except (TypeError, ValueError):
        return {}


def render(run: Path) -> str:
    result = read_json(run, "result.json")
    actions = read_json(run, "actions.json").get("entries", [])
    events = read_json(run, "events.json").get("entries", [])
    metadata = read_json(run, "metadata.json") if (run / "metadata.json").exists() else {}
    config = read_json(run, "config.json") if (run / "config.json").exists() else {}

    termination = result.get("termination", "unknown")
    status_text = {
        "completed": "완료", "defeat": "패배", "tick_limit": "단계 제한",
        "event_limit": "이벤트 제한", "wall_timeout": "시간 제한",
        "invalid_input": "잘못된 입력", "execution_error": "실행 오류",
        "wave_cap": "웨이브 상한", "strategy_stalled": "자동 전략 중단",
    }.get(termination, termination)
    status_class = "good" if termination == "completed" else "bad" if termination in ("defeat", "invalid_input", "execution_error") else "warn"
    wave = result.get("wave")
    start_gold = config.get("startingGold")
    start_hp = config.get("startingHp")
    rejected = [a for a in actions if not a.get("accepted")]
    interesting = [e for e in events if e.get("kind") != "step"]
    gambles = [e for e in events if e.get("kind") == "gamble_resolved"]
    rolls = [e for e in events if e.get("kind") in ("gamble_roll", "gamble_reroll")]
    ultimates = [e for e in events if e.get("kind") == "ultimate_activated"]
    kinds = Counter(e.get("kind", "unknown") for e in interesting)
    choices = []
    waves = defaultdict(Counter)
    for event in events:
        kind = event.get("kind", "")
        number = event.get("wave", 0)
        if kind in ("spawn", "kill", "leak", "wave_clear", "hit"):
            waves[number][kind] += 1
        elif kind == "gold_delta":
            try:
                waves[number]["gold"] += int(event.get("value", "0"))
            except ValueError:
                pass
        if kind in ("card_selected", "rule_selected_detail"):
            choices.append(event)
    board_raw = result.get("finalBoardJson") or "{}"
    try:
        board = json.loads(board_raw).get("entries", [])
    except (json.JSONDecodeError, TypeError, AttributeError):
        board = []

    metrics = [
        ("도달 웨이브", wave), ("클리어 웨이브", result.get("completedWave")),
        ("남은 체력", result.get("hp")),
        ("최종 골드", result.get("gold")), ("골드 변화", result.get("goldDelta")),
        ("처치", result.get("kills")), ("피해 점수", result.get("damage")),
        ("스폰", result.get("spawned")), ("누수", result.get("leaks")),
        ("타격 횟수", result.get("hits")),
        ("도박 횟수", result.get("gambles", 0)),
        ("재굴림 횟수", result.get("rerolls", 0)),
        ("지휘관", result.get("commanderName", "—")),
        ("궁극기 사용", result.get("ultimates", 0)),
        ("최종 궁극기 게이지", result.get("ultimateCharge", 0)),
        ("총 베팅", result.get("totalGambleStake", "0")),
        ("도박으로 돌려받은 골드", result.get("totalGambleReturn", "0")),
        ("최대 실효 피해", damage_text(result.get("maxEffectiveDamage"))),
        ("최대 원시 피해", damage_text(result.get("maxHitDamage"))),
        ("논리 tick", result.get("ticks")), ("거부된 행동", len(rejected)),
    ]
    metric_html = "".join(f'<div class="metric"><span>{tag(label)}</span><strong>{tag(fmt(value))}</strong></div>' for label, value in metrics)

    action_rows = "".join(
        f'<tr><td>{tag(a.get("tick", ""))}</td><td>{tag(a.get("id", ""))}</td>'
        f'<td>{tag(fmt(a.get("stake")))}</td>'
        f'<td>{tag(fmt(a.get("index")))}</td><td>{tag(fmt(a.get("expectedId")))}</td>'
        f'<td><span class="pill {"good" if a.get("accepted") else "bad"}">{"수락" if a.get("accepted") else "거부"}</span></td>'
        f'<td>{tag(a.get("reason", ""))}</td></tr>' for a in actions
    ) or '<tr><td colspan="7" class="empty">행동 기록 없음</td></tr>'

    gamble_rows = []
    for event in gambles:
        detail = event_payload(event)
        dice = " · ".join(map(str, detail.get("dice") or [])) or "—"
        rewards = f'{detail.get("payout", "0")} + 환급 {detail.get("refund", "0")} + 증강 {detail.get("ruleGoldReward", "0")}'
        gamble_rows.append(
            f'<tr><td>{tag(event.get("wave", ""))}</td><td>{tag(event.get("tick", ""))}</td>'
            f'<td>{tag(detail.get("stake", ""))}</td><td>{tag(dice)}</td>'
            f'<td>{tag(detail.get("rank", ""))} · {tag(detail.get("pattern", ""))}</td>'
            f'<td>{tag(rewards)}</td><td>{tag(detail.get("goldBefore", ""))}→{tag(detail.get("goldAfter", ""))}</td>'
            f'<td>{tag(detail.get("chargesBefore", ""))}→{tag(detail.get("chargesAfter", ""))}</td></tr>'
        )
    gamble_html = "".join(gamble_rows) or '<tr><td colspan="8" class="empty">도박 기록 없음</td></tr>'

    roll_rows = []
    for event in rolls:
        detail = event_payload(event)
        if event.get("kind") == "gamble_roll":
            held = "—"
            change = " · ".join(map(str, detail.get("dice") or []))
            remaining = detail.get("freeRerolls", 0)
            stage = "첫 굴림"
        else:
            before = detail.get("before") or []
            held = " · ".join(f"{i + 1}번:{face}" for i, face in enumerate(before)
                              if detail.get("holdMask", 0) & (1 << i)) or "전부 다시"
            change = " · ".join(map(str, before)) + " → " + " · ".join(map(str, detail.get("after") or []))
            remaining = detail.get("remaining", 0)
            stage = "재굴림"
        roll_rows.append(
            f'<tr><td>{tag(event.get("wave", ""))}</td><td>{tag(event.get("tick", ""))}</td>'
            f'<td>{tag(stage)}</td><td>{tag(held)}</td><td>{tag(change)}</td><td>{tag(remaining)}</td></tr>'
        )
    roll_html = "".join(roll_rows) or '<tr><td colspan="6" class="empty">재굴림 기록 없음</td></tr>'

    ultimate_rows = []
    for event in ultimates:
        detail = event_payload(event)
        ultimate_rows.append(
            f'<tr><td>{tag(event.get("wave", ""))}</td><td>{tag(event.get("tick", ""))}</td>'
            f'<td>{tag(detail.get("commanderName", ""))}</td><td>{tag(detail.get("abilityName", ""))} · {tag(detail.get("description", ""))}</td>'
            f'<td>{tag(detail.get("reason", ""))}</td>'
            f'<td>{tag(detail.get("chargeBefore", ""))}→{tag(detail.get("chargeAfter", ""))}</td>'
            f'<td>{tag(detail.get("goldBefore", ""))}→{tag(detail.get("goldAfter", ""))}</td></tr>'
        )
    ultimate_html = "".join(ultimate_rows) or '<tr><td colspan="7" class="empty">궁극기 사용 기록 없음</td></tr>'

    choice_rows = []
    axes = {0: "피해 D", 1: "공속 S", 2: "범위 M", 3: "사거리 R"}
    factions = {0: "Alley", 1: "Sniper", 2: "Witch"}
    for event in choices:
        detail = event_payload(event)
        if event.get("kind") == "rule_selected_detail":
            label = f'증강 #{detail.get("ruleId", "?")} · {detail.get("name") or "이름 없음"}'
            description = f'{detail.get("tier", "")} · {detail.get("domain", "")} · {detail.get("effect", "")}'
            target = "—"
        else:
            option = detail.get("option") or {}
            kind = option.get("Kind")
            if kind == 3:
                label = f'{factions.get(option.get("SummonFaction"), "타워")} 소환 · 카드 #{option.get("Id", "?")}'
            elif kind == 2:
                label = f'갈래 {option.get("BranchId", "?")} 선택 · 카드 #{option.get("Id", "?")}'
            else:
                gain = axes.get(option.get("GainAxis"), "강화")
                label = f'{gain} ×{option.get("GainAmount", "?"):.3g} · 카드 #{option.get("Id", "?")}' if isinstance(option.get("GainAmount"), (int, float)) else f'{gain} · 카드 #{option.get("Id", "?")}'
            loss = axes.get(option.get("LossAxis"))
            description = f'비용 {detail.get("cost", "?")}' + (f' · {loss} 감소' if loss else "")
            target = f'타워 #{detail.get("towerId", "?")} {detail.get("faction", "")} · 슬롯 {detail.get("slot", "?")} · 티어 {detail.get("tierBefore", "?")}→{detail.get("tierAfter", "?")}'
        choice_rows.append(f'<tr><td>{tag(event.get("wave", ""))}</td><td>{tag(event.get("tick", ""))}</td><td><b>{tag(label)}</b><br><small>{tag(description)}</small></td><td>{tag(target)}</td></tr>')
    choice_html = "".join(choice_rows) or '<tr><td colspan="4" class="empty">선택 기록 없음</td></tr>'
    wave_rows = "".join(
        f'<tr><td>{tag(w)}</td><td>{"클리어" if counts["wave_clear"] else "진행 중"}</td><td>{counts["spawn"]}</td><td>{counts["kill"]}</td><td>{counts["leak"]}</td><td>{counts["hit"]}</td><td>{counts["gold"]:+d}</td></tr>'
        for w, counts in sorted(waves.items()) if w > 0
    ) or '<tr><td colspan="7" class="empty">웨이브 기록 없음</td></tr>'
    best_hit = (f'웨이브 {result.get("maxHitWave", 0)} · tick {result.get("maxHitTick", 0)} · 타워 #{result.get("maxHitTowerId", 0)}'
                f' → 적 #{result.get("maxHitEnemyId", 0)} · 치명타 중첩 {result.get("maxHitCritStacks", 0)}'
                f' · DOT {"예" if result.get("maxHitIsDot") else "아니오"}') if result.get("hits") else "타격 기록 없음"
    best_effective = (f'웨이브 {result.get("maxEffectiveWave", 0)} · tick {result.get("maxEffectiveTick", 0)} · 타워 #{result.get("maxEffectiveTowerId", 0)}'
                      f' → 적 #{result.get("maxEffectiveEnemyId", 0)} · 치명타 중첩 {result.get("maxEffectiveCritStacks", 0)}'
                      f' · DOT {"예" if result.get("maxEffectiveIsDot") else "아니오"}') if result.get("hits") else "타격 기록 없음"

    event_rows = "".join(
        f'<tr class="event-row" data-kind="{tag(e.get("kind", ""))}" data-search="{tag(" ".join(str(e.get(k, "")) for k in ("kind", "value", "tick", "wave", "entityId", "causeId"))).lower()}">'
        f'<td>{tag(e.get("id", ""))}</td><td>{tag(e.get("tick", ""))}</td>'
        f'<td>{tag(e.get("wave", ""))}</td><td>{tag(e.get("kind", ""))}</td>'
        f'<td class="value">{tag(e.get("value", ""))}</td><td>{tag(e.get("entityId", ""))}</td>'
        f'<td>{tag(e.get("causeId", ""))}</td></tr>' for e in interesting
    ) or '<tr><td colspan="7" class="empty">관측 이벤트 없음</td></tr>'
    kind_options = "".join(f'<option value="{tag(kind)}">{tag(kind)} ({count})</option>' for kind, count in sorted(kinds.items()))
    kind_chips = "".join(f'<span class="chip">{tag(kind)} <b>{count}</b></span>' for kind, count in kinds.most_common())
    towers = "".join(
        f'<tr><td>{tag(t.get("id", ""))}</td><td>{tag(t.get("faction", ""))}</td><td>{tag(t.get("slot", ""))}</td>'
        f'<td>{tag(t.get("tier", ""))}</td><td>{tag(t.get("invested", ""))}</td></tr>' for t in board
    ) or '<tr><td colspan="5" class="empty">남은 타워 없음</td></tr>'
    effects = result.get("effects") or []
    effect_items = "".join(f"<li>{tag(json.dumps(x, ensure_ascii=False))}</li>" for x in effects) or "<li>발동 telemetry 없음</li>"
    limitations = "".join(f"<li>{tag(x)}</li>" for x in result.get("limitations", []))
    error = f'<div class="error"><b>오류 내용</b><p>{tag(result["error"])}</p></div>' if result.get("error") else ""
    timestamp = metadata.get("utc", "")
    try:
        timestamp = datetime.fromisoformat(timestamp.replace("Z", "+00:00")).astimezone().strftime("%Y-%m-%d %H:%M:%S %Z")
    except (ValueError, TypeError):
        pass

    return f'''<!doctype html>
<html lang="ko"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Balance Lab · {tag(run.name)}</title>
<style>
:root {{ color-scheme: dark; font-family: "Segoe UI", "Malgun Gothic", sans-serif; background: #0d1320; color: #ebf0fa; }}
* {{ box-sizing: border-box; }} body {{ margin: 0; }} main {{ max-width: 1260px; margin: auto; padding: 34px 24px 80px; }}
h1 {{ font-size: 2rem; margin: 8px 0; }} h2 {{ font-size: 1.25rem; margin: 0 0 16px; }} p {{ line-height: 1.55; }}
.eyebrow {{ color: #77d5c4; font-weight: 700; letter-spacing: .1em; text-transform: uppercase; font-size: .76rem; }}
.sub {{ color: #a6b4c9; overflow-wrap: anywhere; margin: 8px 0 22px; }}
.panel {{ background: #172235; border: 1px solid #293a51; border-radius: 18px; padding: 22px; margin-top: 20px; box-shadow: 0 8px 30px #070c1666; }}
.hero {{ display: flex; flex-wrap: wrap; align-items: center; gap: 14px; }} .hero h1 {{ margin-right: auto; }}
.pill {{ display: inline-block; border-radius: 999px; padding: 5px 11px; font-weight: 750; white-space: nowrap; }}
.good {{ color: #74efc0; background: #124d3b; }} .bad {{ color: #ffaca8; background: #5a272d; }} .warn {{ color: #ffe39a; background: #5a4722; }}
.metrics {{ display: grid; grid-template-columns: repeat(auto-fit,minmax(155px,1fr)); gap: 10px; }}
.metric {{ border-radius: 12px; background: #202f45; padding: 16px; min-height: 94px; }}
.metric span {{ display: block; color: #a9b9ce; font-size: .86rem; }} .metric strong {{ display: block; font-size: 1.65rem; margin-top: 6px; font-variant-numeric: tabular-nums; }}
.grid {{ display: grid; grid-template-columns: 1fr 1fr; gap: 20px; }} @media(max-width:850px) {{ .grid {{ grid-template-columns: 1fr; }} }}
.tablewrap {{ overflow-x: auto; max-height: 680px; }} table {{ width: 100%; border-collapse: collapse; text-align: left; font-size: .9rem; }}
th {{ position: sticky; top: 0; background: #243650; color: #bed0e7; z-index: 1; }} td, th {{ padding: 10px 11px; border-bottom: 1px solid #2a3b51; vertical-align: top; }}
tr:hover td {{ background: #24334a; }} .value {{ max-width: 520px; overflow-wrap: anywhere; font-family: Consolas, monospace; font-size: .82rem; }}
.empty,.muted {{ color: #9cabc0; }} .chips {{ display: flex; flex-wrap: wrap; gap: 8px; }}
.chip {{ background: #273c59; border-radius: 999px; padding: 5px 10px; font-size: .82rem; }} .chip b {{ color: #8de0d0; margin-left: 5px; }}
.controls {{ display: flex; flex-wrap: wrap; gap: 10px; margin: 17px 0; }} input,select {{ background: #0d192a; border: 1px solid #405574; border-radius: 8px; color: #ebf0fa; padding: 9px 12px; font: inherit; }}
input[type=search] {{ min-width: 220px; flex: 1; }} code {{ color: #b8e8d7; overflow-wrap: anywhere; }}
ul {{ padding-left: 20px; line-height: 1.65; }} .error {{ border-left: 4px solid #ed7e7e; padding: 10px 15px; background: #48252b; border-radius: 6px; }}
.files {{ display: flex; flex-wrap: wrap; gap: 12px; }} .files a {{ color: #8cded0; text-decoration: none; border: 1px solid #3b6670; padding: 8px 11px; border-radius: 8px; }} .files a:hover {{ background: #245166; }}
details summary {{ cursor: pointer; font-weight: 700; }} small {{ color: #98a9be; }}
</style></head><body><main>
<div class="eyebrow">CatsinoDefense · Balance Lab</div>
<div class="hero"><h1>웨이브 실행 결과</h1><span class="pill {status_class}">{tag(status_text)}</span>{'<span class="pill warn">이상 후보</span>' if result.get('anomalyCandidate') else ''}</div>
<p class="sub">실행 ID: {tag(run.name)}<br>실행 시각: {tag(timestamp)} · 모드: {tag(result.get('mode', ''))} · 시드: {tag(result.get('seed', ''))}</p>
{error}
<section class="panel"><h2>핵심 수치</h2><div class="metrics">{metric_html}</div>
<p class="muted">시작 상태: 체력 {tag(fmt(start_hp))} · 골드 {tag(fmt(start_gold))} · 맵 {tag(config.get('map', '—'))}</p></section>
<section class="panel"><h2>최고 타격</h2><div class="grid">
<div><p><strong style="font-size:2rem">{tag(damage_text(result.get('maxEffectiveDamage')))}</strong> <small>최대 실효 피해 · 남은 HP 기준</small></p><p>{tag(best_effective)}</p></div>
<div><p><strong style="font-size:2rem">{tag(damage_text(result.get('maxHitDamage')))}</strong> <small>최대 원시 피해 · 과잉 피해 포함</small></p><p>{tag(best_hit)}</p></div></div>
<details><summary>정확한 내부 수치</summary>최대 실효 <code>{tag(result.get('maxEffectiveDamage', '—'))}</code> · 최대 원시 <code>{tag(result.get('maxHitDamage', '—'))}</code> · 해당 타격의 실효 <code>{tag(result.get('maxHitEffectiveDamage', '—'))}</code></details></section>
<div class="grid"><section class="panel"><h2>웨이브별 진행</h2><div class="tablewrap"><table><thead><tr><th>웨이브</th><th>결과</th><th>스폰</th><th>처치</th><th>누수</th><th>타격</th><th>골드 변화</th></tr></thead><tbody>{wave_rows}</tbody></table></div></section>
<section class="panel"><h2>선택한 카드와 증강</h2><div class="tablewrap"><table><thead><tr><th>웨이브</th><th>Tick</th><th>선택</th><th>적용 대상</th></tr></thead><tbody>{choice_html}</tbody></table></div></section></div>
<section class="panel"><h2>도박 내역</h2><p class="muted">실제 수동 굴림 경로로 홀드·재굴림한 뒤 정산했습니다. 한 번 앞 기대값으로 기존 증강 발동을 고려합니다.</p><div class="tablewrap"><table><thead><tr><th>웨이브</th><th>Tick</th><th>베팅</th><th>최종 주사위</th><th>족보</th><th>배당 + 추가 보상</th><th>골드 전후</th><th>남은 횟수</th></tr></thead><tbody>{gamble_html}</tbody></table></div></section>
<section class="panel"><h2>홀드·재굴림 과정</h2><div class="tablewrap"><table><thead><tr><th>웨이브</th><th>Tick</th><th>단계</th><th>유지한 주사위</th><th>주사위 변화</th><th>남은 재굴림</th></tr></thead><tbody>{roll_html}</tbody></table></div></section>
<section class="panel"><h2>궁극기 사용 내역</h2><div class="tablewrap"><table><thead><tr><th>웨이브</th><th>Tick</th><th>지휘관</th><th>궁극기 효과</th><th>사용 판단</th><th>게이지 전후</th><th>골드 전후</th></tr></thead><tbody>{ultimate_html}</tbody></table></div></section>
<div class="grid"><section class="panel"><h2>행동 기록 <small>수락 {len(actions)-len(rejected)} · 거부 {len(rejected)}</small></h2>
<div class="tablewrap"><table><thead><tr><th>Tick</th><th>행동</th><th>베팅</th><th>선택 index</th><th>기대 ID</th><th>결과</th><th>사유</th></tr></thead><tbody>{action_rows}</tbody></table></div></section>
<section class="panel"><h2>최종 타워 · 증강</h2><p>적용 증강 ID: <b>{tag(', '.join(map(str, result.get('activeRules', []))) or '없음')}</b></p>
<div class="tablewrap"><table><thead><tr><th>ID</th><th>종류</th><th>슬롯</th><th>티어</th><th>투자액</th></tr></thead><tbody>{towers}</tbody></table></div>
<h3>효과 telemetry</h3><ul>{effect_items}</ul></section></div>
<section class="panel"><h2>관측 이벤트 <small>총 {len(events)}건 · step {len(events)-len(interesting)}건 숨김</small></h2>
<div class="chips">{kind_chips}</div><div class="controls"><select id="kind"><option value="">모든 이벤트</option>{kind_options}</select>
<input type="search" id="search" placeholder="종류, 값, tick, 원인 ID 검색"><span id="shown" class="muted"></span></div>
<div class="tablewrap"><table><thead><tr><th>이벤트 ID</th><th>Tick</th><th>웨이브</th><th>종류</th><th>값</th><th>개체 ID</th><th>원인 ID</th></tr></thead><tbody>{event_rows}</tbody></table></div>
<p class="muted">반복되는 step 이벤트는 가독성을 위해 숨겼습니다. 전체 기록은 events.json에 있습니다.</p></section>
<section class="panel"><h2>원본 파일</h2><div class="files">{''.join(f'<a href="{tag((run / name).as_uri())}">{tag(name)}</a>' for name in ('result.json','actions.json','events.json','config.json','replay.json') if (run / name).exists())}</div>
<p class="muted">게임 {tag(result.get('gameVersion', ''))} · 규칙 지문 <code>{tag(result.get('rulesVersion', ''))}</code><br>비교 digest <code>{tag(result.get('coreDigest', ''))}</code></p>
<details><summary>해석상의 한계</summary><ul>{limitations}</ul></details></section>
</main><script>
const rows=[...document.querySelectorAll('.event-row')],kind=document.getElementById('kind'),search=document.getElementById('search'),shown=document.getElementById('shown');
function filter(){{let count=0;const k=kind.value,q=search.value.trim().toLowerCase();for(const row of rows){{const visible=(!k||row.dataset.kind===k)&&(!q||row.dataset.search.includes(q));row.hidden=!visible;if(visible)count++;}}shown.textContent=`${{count}}건 표시`;}}
kind.addEventListener('change',filter);search.addEventListener('input',filter);filter();
</script></body></html>'''


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("run", nargs="?", type=Path, help="Run folder; defaults to the latest completed run")
    parser.add_argument("--results", type=Path, default=DEFAULT_RESULTS, help="Results root used for latest run")
    parser.add_argument("--output", type=Path, help="HTML output path")
    parser.add_argument("--open", action="store_true", help="Open the generated report in a browser")
    args = parser.parse_args()
    run = (args.run or latest_run(args.results)).resolve()
    if not run.is_dir():
        parser.error(f"Run directory does not exist: {run}")
    output = args.output or run / "report.html"
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_text(render(run), encoding="utf-8")
    print(output.resolve())
    if args.open:
        webbrowser.open(output.resolve().as_uri())


if __name__ == "__main__":
    main()
