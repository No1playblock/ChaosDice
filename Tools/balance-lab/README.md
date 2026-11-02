# Balance Lab — 1단계

Unity **6000.4.7f1** Editor에서 실제 전투 컴포넌트를 고정 간격으로 진행하는 로컬 검증 도구다.
AI·네트워크·패키지 설치·운영 계정·메타 보상은 사용하지 않는다.

## 실행

1. 이 프로젝트를 Unity에서 열고 컴파일 완료 후 **Edit Mode**를 유지한다.
2. **Tools → ChaosDice → Balance Lab → Run Wave One Example**을 누른다.
3. Console의 `[BalanceLab] Result:` 경로에서 결과를 읽는다.

기본 입력: `D:/UnityRepository/ChaosDice/tools/balance-lab/examples/wave-one.json`.
다른 입력은 **Run Config JSON...**, 재실행은 **Replay Saved Run...**에서 이전 실행의 `replay.json`을 고른다.
씬을 열거나 저장하거나 재작성하지 않는다. 실행은 preview scene 안의 새 컴포넌트만 사용한다.

코드에서 실행할 수도 있다. Assets 밖의 C#을 컴파일하는 방식이 아니다.

```csharp
ChaosDice.BalanceLab.LabMenu.Run("tools/balance-lab/examples/wave-one.json");
```

출력은 매번 새로운 `D:/UnityRepository/ChaosDice/TestResults/balance-lab/<UTC>-<GUID>/`에 저장한다.
기존 결과는 덮어쓰지 않는다. 저장 중 디스크 오류는 예외로 보고되므로 파일이 불완전하면 성공으로 취급하지 않는다.

| 파일 | 내용 |
| --- | --- |
| input.json | 제출한 원본 JSON |
| config.json | 실제 적용한 버전으로 고정한 설정 |
| replay.json | 다시 실행할 설정 및 예정 행동 전체 |
| actions.json | 실행된 행동의 수락 여부·거부 사유, 입력 순번 |
| events.json | 관측 이벤트, 단조 증가 ID, 논리 tick, 원인 범위 ID |
| result.json | 종료·경제·체력·처치·피해·타워 상태·증강 telemetry 횟수·비교 digest |
| metadata.json | 비교에서 제외하는 실행 ID·실제 시각·입력 경로 |

잘못된 JSON/스키마는 `invalid_input` 및 원본 입력을 기록한다. 적용 불가능한 설정에는 `config.json`이 없을 수 있다.
`LabRunner` 인스턴스는 1회용이며 각 실행은 새 인스턴스를 만든다.

## 입력 계약 v1

샘플 JSON에 전체 필드가 있다. `gameVersion`/`rulesVersion`의 `current`는 최초 실행 때만 현재 값으로 해석한다.
재생 파일에는 Unity/게임 버전 및 Core·실행기 소스·CSV·웨이브 JSON·적 prefab·패키지 설정의 SHA-256 지문이 들어간다.
다른 버전에서 재생하면 `invalid_input`으로 거부한다. 지문은 git 커밋을 대신한 현재 dirty 작업 트리의 식별자다.

- 맵은 `lab-six-slot-v1` 한 가지다. 슬롯은 BoardSystem 기본 6슬롯, 경계 y=-2.1937225의 고정 기준 배치다.
  현재 SampleScene Inspector 배치가 그대로 재현된다는 의미는 아니다. 맵 확장은 후속 작업이다.
- 웨이브 범위 1..100, tickSeconds .01.. .1, 최대 100,000 tick/1,000,000 이벤트/120초.
  준비 단계도 tick을 소비한다. 같은 tick의 행동은 JSON 배열 순서로 실행한다. 스폰/이동 후 전투 순서다.
- `normal`: 웨이브1, 골드150, 체력100, 빈 타워·증강으로 시작한다. 웨이브1/7/15/20에는 실제 증강 제안에서 선택해야 한다.
  선택한 지휘관의 기본 능력과 궁극기를 포함한 전투/카드/자동 도박 부분집합의 합법성을 검증한다. 완전한 계정/실서비스 플레이 검증이 아니다.
- `injected`: custom 시작 골드/체력/첫 웨이브/타워·증강을 허용하고 milestone 증강 제안은 생략한다.
  **정상 플레이에서 그 조합을 획득할 수 있다는 증거가 아니다.** initialTowers는 기본 단계 타워이며 초기 강화 조작은 없다.
- `allowedTowers`: `Alley`, `Sniper`(표시명 Magician), `Witch` 중 허용 범위.
  `allowedRules`: 실제 RuleId 배열. 빈 배열은 증강 선택 금지. 제안은 실제 전체 풀을 유지하므로 허용된 제안이 없으면 진행할 수 없다.
  허용 범위를 벗어난 강제 시작 값은 잘못된 입력이다.

| 행동 ID | 조건 / 인자 |
| --- | --- |
| select_rule | 실제 열린 증강 제안의 `index`(0..2). `expectedId`로 RuleId 일치 검증 가능 |
| draw | 준비 단계에서 실제 카드 뽑기 비용을 지불하여 소환/강화 카드 제안 열기 |
| select_card | 실제 열린 소환/강화 제안의 `index`. `expectedId`는 그 제안의 Id |
| gamble | 준비 단계에서 양의 정수 `stake`를 걸고 실제 자동 주사위 굴림/정산 수행 |
| begin_gamble | `stake`를 지불하고 실제 수동 굴림을 시작해 첫 주사위를 기록 |
| reroll_gamble | `holdMask`의 하위 5비트로 유지할 주사위를 지정하고 재굴림. 비트 0은 1번 주사위 |
| settle_gamble | 현재 주사위를 실제 게임 정산 경로로 확정 |
| activate_ultimate | 지휘관 게이지가 충분할 때 실제 궁극기 활성화 |
| start_wave | 증강·카드 선택이 끝난 준비 단계에서 전투 시작 |

`expectedId=-1`은 해당 index를 선택한다. 동일 지문·시드·이전 행동으로 재생하며 실제 제안은 이벤트에도 기록한다.
골드 부족, 전투 중 구매, 없는 행동/인덱스/제안 ID, 열리지 않은 제안 선택은 거부하고 비용을 추가 지불하지 않는다.
불법 행동이 있어도 실행은 계속되어 이후 정상 행동을 함께 검증할 수 있다.

## 실제 로직과 격리

- 스폰/웨이브: `ChaosDiceDefaults.CreateWave`, 적 prefab의 `EnemyPrefabProfile`, `WaveSystem.AdvanceWave`.
- 전투: `TowerCombat.AdvanceCombat`, `EnemyStatusSystem`, 실제 `RuleDraftSystem`/behavior dispatcher.
- 카드: `TowerUpgradeSystem.BeginDraft/SelectOption` 및 BoardSystem. 런타임과 동일한 OnTowerRoll trigger를 호출한다.
- 보상/누수/클리어: `RunSettlement`를 GameLoopManager와 공유한다. 별도의 피해·보상·스폰 계산기를 만들지 않았다.
- 점수의 피해량은 현재 게임 ScoreSystem과 동일하게 **과잉 피해도 포함한 타격량**이다.
  contribution_Damage 이벤트는 남은 HP로 제한된 실효 피해여서 두 값이 다를 수 있다.
- PlayerPrefs pending 저장은 실행기 인스턴스에서 Configure 전에 비활성화한다. GameLoopManager, SaveManager,
  PlayFab, 메타 진행, ObjectPoolManager는 생성하지 않는다. 기존 오브젝트 풀을 쓰지 않는다.
- 기존 Core static event 구독은 동기 실행 범위에서 격리한 뒤 원래 delegate 그대로 복원한다.
  Unity Random 상태, SlotLayout 배열/원점, 웨이브 progression 캐시를 복원하고 컴포넌트·preview scene을 폐기한다.
  편집 중인 UI와 저장된 씬을 건드리지 않는다. 외부 스레드에서 이 API를 호출하지 않는다.

## 재현성과 제한

논리 시계는 tick×tickSeconds를 TowerCombat에 주입한다. 런타임 기본 시계는 Time.time을 유지한다.
관측 digest에는 실제 시각/경로/실행 ID가 없으며, 결과 상태·행동·이벤트 순서를 포함한다.
시드만으로 결정론적이라고 주장하지 않는다. 이 실행기는 지휘관의 도박·궁극기 로직을 사용하지만 Update/렌더/물리/풀링은 실행하지 않으며,
엔진·플랫폼 차이와 컬렉션 순회 변경은 실제 반복 비교로 확인해야 한다.
풀을 연결하지 않아 `IsTowerAttackPending`의 애니메이션 대기 조건도 실행하지 않는다.
렌더링 쪽 난수 소비와 실제 Update 호출 순서는 이 고정 실행과 다를 수 있어, 현재 결과만으로 실제 화면의 DPS/시드를 재현했다고 판단하면 안 된다.

RuleTel 발행 횟수를 효과별 `telemetryCount`로 센다. 수동/침묵 효과와 모든 behavior 호출 횟수를 뜻하지 않는다.
causeId는 동기 action/kill/clear/step 범위다. projectile별 완전한 원인 추적은 아직 없다.
종료는 completed/defeat/tick_limit/event_limit/wall_timeout/invalid_input/execution_error로 구분한다.
제한 초과는 **이상 후보**이며 무한 루프 확정이 아니다. 실제 wall timeout은 단계 사이에서 검사한다.
하나의 게임 함수 자체가 반환하지 않는 경우를 중단하는 별도 프로세스 watchdog은 아직 없다.

## 검사

Unity Test Runner의 EditMode에서 `ChaosDice.Tests.BalanceLabTests`를 실행한다.
정상 실행/정확한 이벤트 재생, 잘못된 행동·제안·버전 거부, 골드 부족, tick/이벤트/시간 제한,
실행 오류 기록, 독립된 스폰·피해·보상 기준, 기존 구독/난수/배치/PlayerPrefs 보존을 검사한다.
시간 제한과 오류 예외 경로는 테스트에서 주입한 시계로 검증한다.

```powershell
python tools/balance-lab/compare_runs.py <첫-실행-폴더> <재생-폴더>
```

비교 도구는 저장된 관측만 비교하고 게임 계산을 복제하지 않는다. exit 0은 일치, 1은 불일치다.
예상 기준: 무타워 W1은 비둘기3+다람쥐2, 누수5, 체력95, 골드180.
단일 타격 기준은 HP3 적에게 피해10 → 처치1, 피해 점수10, 보상7이다.
실제 검증 결과와 변경 기록의 권위 문서는 `D:/UnityProject/my-game/production/`에 둔다.

다음 단계는 이 기반의 랜덤·규칙 탐색과 후보 리포트다. 이번 구현에 AI/API나 자동 탐색은 포함하지 않는다.

## 결과를 보기 쉽게 열기

Windows에서는 `Tools/balance-lab/open_latest_report.cmd`를 더블클릭한다. 가장 최근에 완료된 실행을 찾아 해당 실행 폴더에 `report.html`을 만들고 브라우저에서 연다. 원본 JSON은 변경하지 않는다.

리포트는 종료 상태, 체력·골드·처치·피해 등 핵심 수치, 수락·거부된 행동과 사유, 최종 타워·증강, 검색·종류별 필터가 있는 이벤트 표를 보여준다. 반복되는 `step` 이벤트는 표에서 숨기지만 원본 `events.json`에는 남아 있다. 각 실행의 `report.html`을 다시 열면 같은 결과를 볼 수 있다.

특정 실행을 보려면 그 실행 폴더를 `open_latest_report.cmd`에 끌어다 놓거나 다음 명령을 쓴다.

```powershell
& 'C:/Users/JG_HAN/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe' 'Tools/balance-lab/balance_report.py' 'TestResults/balance-lab/<실행-폴더>' --open
```

`balance_report.py`는 Python 3 표준 라이브러리만 사용한다. 최신 실행은 인자 없이 실행한다. JSON 기록은 실행기 그대로이며, HTML은 기록을 요약해 읽기 쉽게 보여주는 뷰다.

## 패배까지 자동 플레이

Unity Edit Mode에서 **Tools → ChaosDice → Balance Lab → Auto Play Until Defeat**를 누른다. 입력 예시는 `Tools/balance-lab/examples/auto-survival.json`이다. 독립된 preview scene에서 웨이브를 이어 실행하며 실제 증강 제안·카드 제안과 구매/선택 경로를 사용한다. 준비 단계에서 제안된 증강 중 전투·경제 우선순위로 하나를 고르고, 웨이브당 최대 3회 카드 뽑기를 시도한다. 타워가 적을 때는 소환을, 그 다음에는 피해·공격 속도 강화를 우선한다. 남은 도박 충전을 사용하고 실제 수동 주사위 홀드·재굴림 경로에서 보유 증강의 조건을 평가한다. 궁극기는 커맨더의 효과에 맞춰 굴림 전 또는 정산 직전에 사용한다. 이는 **고정 규칙 휴리스틱**이며 AI나 최적 전략이 아니다. 화면 연출·풀링은 실행하지 않는다.

체력이 0이면 `defeat`로 종료한다. 100웨이브까지 살아남으면 `wave_cap`으로 구분한다. 100,000 tick, 1,000,000 이벤트, 120초의 제한에 먼저 도달하면 각각의 제한 종료 사유를 기록하므로 패배로 해석하지 않는다. 한 게임 함수가 반환하지 않는 경우를 강제로 중단하는 별도 watchdog은 없다.

자동 실행의 `actions.json`에는 실제 선택 시점과 제안 ID가, `events.json`에는 `card_selected`의 카드 전체 옵션·대상 타워·전후 티어·투자액, `rule_selected_detail`의 증강 이름·효과, 각 `hit`의 타워·적·원시 피해·실효 피해·치명타·DOT 정보가 저장된다. `result.json`에는 최대 **단일 원시 타격량**과 최대 **단일 실효 피해**를 각각 출처와 함께 기록한다. 원시 타격량은 실제 ScoreSystem처럼 과잉 피해를 포함하고, 실효 피해는 적의 남은 HP로 제한된다. 두 최대값은 서로 다른 타격에서 나올 수 있다.

`replay.json`에는 자동 선택을 고정된 행동 목록으로 펼쳐 저장한다. **Replay Saved Run...**에서 이 파일을 골라 재실행할 수 있다. `Tools/balance-lab/open_latest_report.cmd`로 HTML 요약을 열면 웨이브별 스폰·처치·누수, 선택한 카드·증강, 최대 피해의 출처를 볼 수 있다. 다른 게임 버전이나 규칙 지문에서는 재생을 거부한다.


## 여러 판 실행하기

Unity Edit Mode에서 **Tools → ChaosDice → Balance Lab → Auto Play Multiple Runs...**를 연다. **실행할 판 수**에 1~100을 입력하고 **시작 시드**를 정한 뒤 **실행**을 누른다. 예를 들어 3판과 시드 20261021이면 20261021, 20261022, 20261023으로 각각 새 초기 상태에서 실행한다. 최근 입력값은 다음에 창을 열 때 유지된다. 기존 한 판 메뉴는 그대로 사용할 수 있다.

진행 중 **중단**을 누르면 이미 끝난 판과 요약은 남는다. 현재 판을 처리하는 동안에는 그 판이 끝나야 중단된다. 에디터 창을 닫아도 같은 방식으로 중단된다. 에디터가 Play Mode로 전환되거나 컴파일을 시작하면 배치를 실패 상태로 종료한다.

모든 판이 끝나면 기본 브라우저에서 `TestResults/balance-lab/batches/<실행 ID>/summary.html`이 자동으로 열린다. 창의 **요약 HTML 열기** 버튼으로 다시 열 수 있으며, 실행 중에는 현재까지 완료된 판을 볼 수 있다. 화면 상단에서 **1판·2판… 탭**을 누르면 해당 판의 웨이브별 진행, 카드·증강 선택과 타워 강화 전후, 최고 타격의 출처, 최종 타워, 행동 기록을 같은 화면에서 확인한다. 각 탭의 내용은 해당 판 폴더의 `batch-detail.html`에 저장되며 Python 없이 로컬 브라우저에서 열린다. `summary.json`은 판별 핵심 값을 기계가 읽을 수 있는 형태로 저장한다. 각 판의 `runFolder`에는 기존처럼 `input.json`, `config.json`, `actions.json`, `events.json`, `replay.json`, `result.json`이 따로 남는다. 기존 `Tools/balance-lab/open_latest_report.cmd`의 개별 상세 리포트도 사용할 수 있다.

## 자동 도박

`auto-survival.json`은 `commanderId: -1`로 판마다 실제 커맨더 CSV 명단에서 한 명을 무작위 선택한다. 선택에는 해당 판의 시드만 사용하므로 같은 시드·버전이면 같은 커맨더다. 0~5를 지정하면 그 커맨더를 고정할 수 있다. 원본 `input.json`에는 `-1`, 실행에 적용한 `config.json`과 `replay.json`에는 선택된 ID, `result.json`과 각 판 상세 탭에는 ID·이름이 남는다. 준비 단계에서 일반적으로 카드 선택 후 남은 도박 충전을 사용한다. 오뚝이·장고·번개의 굴림 전 궁극기가 준비되면 카드 구매보다 먼저 궁극기를 발동하고 곧바로 도박을 시작해 준비 단계의 현재 골드로 베팅한다. `autoGamblesPerWave`(0~3)는 웨이브당 자동 시도 상한이며 기본값 3, `0`이면 자동 도박을 끈다. `autoGambleStakePercent`(1~100)는 그때의 골드에서 베팅할 비율이며 기본 예시는 25%다. 골드가 0이면 도박을 건너뛴다. 실제 충전은 시작 시 2회, 웨이브 클리어 때 2회 지급되고 최대 3회까지 이월된다. 설정 횟수가 남아 있어도 충전이 없으면 더 도박하지 않는다.

자동 실행은 실제 `YahtzeeGambleSystem.BeginManualRoll/RerollManual/ResolveManual`, `CommanderAbilitySystem`, `EconomySystem.TrySpendGold`와 증강 정산 경로를 사용한다. 시작 무료 재굴림은 기본 2회에 실제 커맨더·증강 보너스를 더한다. 가능한 홀드 마스크 32개와 다음 굴림의 모든 주사위 결과를 비교해 예상 점수가 가장 높은 선택을 하고, 현재 손패가 더 좋으면 재굴림을 멈춘다. 점수에는 게임의 `CalculateMultiplier/EvaluateRank`와 보유 주사위·족보 증강의 추가 효용을 반영한다. **한 번 앞 기대값 휴리스틱**이므로 여러 번의 재굴림과 이후 웨이브 전체에 대한 최적해는 아니다. 주사위로 새 증강 카드가 나오는 것은 아니며 이미 보유한 증강을 발동시키는 선택이다.

대박·럭키·노장은 관측한 손패가 각각 승리 족보, 높은 족보, 손실 예상일 때 정산 전에 궁극기를 쓴다. 오뚝이·장고는 추가 재굴림·6 편향을 굴림 전에 받고, 번개는 준비 단계의 연속 도박 전에 콤보를 올린다. `actions.json`/`replay.json`에는 `begin_gamble`, `reroll_gamble`의 홀드 마스크, `settle_gamble`, `activate_ultimate`가 순서대로 남는다. `events.json`에는 첫 주사위와 해당 굴림에 실제 적용된 주사위 눈 편향·확률, 재굴림 전후, 최종 족보·배당·환급·골드·궁극기 설명과 판단 이유를 기록한다. 상세 HTML의 홀드·재굴림 표에서도 편향을 확인할 수 있다. `result.json`과 HTML에는 재굴림 횟수와 홀드 과정도 표시한다. 기존 `gamble` 행동은 종전 자동 굴림 재생과 입력 호환을 위해 유지한다. 0/음수 베팅, 골드 초과, 충전 소진, 잘못된 홀드 마스크, 재굴림 횟수 초과, 게이지가 부족한 궁극기는 거부한다.

계정 메타 진행/지휘관 분기 강화는 포함하지 않는다. 홀드·베팅액·카드·증강 선택은 고정 휴리스틱이며 사람의 판단을 모사한 AI가 아니다. 시드를 고정해도 실제 화면 플레이와 난수 소비 순서가 같다는 뜻은 아니다. 정상 게임의 수동 굴림 API를 사용한 기준 시나리오 결과로 해석해야 한다.
