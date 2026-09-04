# ChaosDice

> 세로 원핸드 모바일 타워디펜스 × 야추(주사위 족보) 도박 경제.
> 웨이브마다 주사위를 굴려 족보를 맞추고, 그 결과로 얻은 골드를 타워 강화에 건다.
> **도박이 곁다리 미니게임이 아니라 경제의 심장**인 구조.

<!-- TODO: 아래 3줄을 채우세요 -->
[▶ 플레이 영상 (60초)](링크) · [📱 APK 다운로드](링크) · [📄 설계 문서](링크)

![CI](배지-URL) <!-- TODO: GitHub Actions 붙인 뒤 -->

<!-- TODO: 스크린샷 3장 (전투 / 야추 굴림 / 타워 강화) 가로 배치 -->

---

## 프로젝트 성격

솔로 개발. **설계 문서 → 아키텍처 결정(ADR) → 구현 → 검증**을 한 사이클로 돌리는 방식으로
5개월간 개발했습니다. 이 리포는 그중 클라이언트 코드에 해당합니다.

| | |
|---|---|
| 엔진 | Unity 6000.4.7f1 |
| 언어 | C# |
| 렌더 | URP · UGUI (UI Toolkit은 의도적으로 기각 — [ADR-0002](#설계-문서)) |
| 입력 | Input System (Legacy Input Manager 금지) |
| 빌드 | Android / IL2CPP / AAB |
| 규모 | 게임 코드 74파일 · 51.8k LOC · 커밋 134 |
| 테스트 | 45파일 · 테스트 어트리뷰트 333개 (EditMode + PlayMode) |

---

## 이 리포에서 봐주셨으면 하는 것

### 1. 어셈블리 경계로 의존성 방향을 강제했습니다

```
ChaosDice.Core  ──(참조 없음)──▶  UI를 모른다
      ▲
      │ 단방향
ChaosDice.UI    ──참조──▶  ChaosDice.Core
```

`asmdef`를 나눠 **UI가 Core를 알지만 Core는 UI를 모르는** 관계를 컴파일 타임에 고정했습니다.
"규칙으로 지키자"가 아니라 **어기면 빌드가 깨지도록** 만든 것이 핵심입니다.
부수 효과로 UI만 고쳤을 때 Core가 재컴파일되지 않아 이터레이션이 빨라집니다.

### 2. 연출은 이벤트 버스로 분리했습니다

```csharp
// Core: "무슨 일이 일어났는지"만 알린다. 누가 듣는지 모른다.
GameCueBus.Emit(CueKind.TowerCrit, worldPos, magnitude: 1.4f);
```

전투 로직은 **VFX·SFX의 존재를 모릅니다.** 연출 레이어가 `GameCueBus`를 구독해서
파티클과 사운드를 붙입니다. 덕분에 연출을 통째로 들어내도 게임이 돌아가고,
전투 로직 테스트가 연출 없이 가능합니다.

싱글톤은 사용하지 않았습니다(0개). 시스템 간 결합은 이벤트와 명시적 주입으로만 이뤄집니다.

### 3. 밸런스 값은 코드에 없습니다

```
Assets/StreamingAssets/Balance/
├── tower_database.csv       # 타워 스탯·성장 계수
├── enemy_database.csv       # 적 스탯·웨이브 스케일
├── rule_database.csv        # 증강(룰) 72종
└── commander_database.csv   # 커맨더 궁극기·패시브
```

수치를 고치는 데 재빌드가 필요 없습니다. 밸런스 설계는 별도 시뮬레이터로
검증한 뒤 CSV에 반영합니다.

### 4. 테스트가 실제로 겪은 버그에서 나왔습니다

커버리지 숫자를 채우는 테스트가 아니라, **한 번 당한 사고를 다시 당하지 않으려고**
쓴 테스트들입니다. 대표 2개:

**`MonoScriptIntegrityTests`** — 모든 `MonoBehaviour` 타입에 대해 대응 `MonoScript`가
정확히 1개인지 리플렉션 + `AssetDatabase`로 검사합니다.
→ 아래 "겪은 문제 ①"의 재발 방지선.

**`StaticEventResetTests`** — 14개 시스템의 static 이벤트를 전부 열거해서, 리셋 훅이
**모든** 이벤트를 실제로 해제하는지 리플렉션으로 검증합니다. 이벤트를 새로 추가하고
리셋에 빠뜨리면 테스트가 깨집니다.
→ 아래 "겪은 문제 ②"의 재발 방지선.

> **테스트 구성에 대한 정직한 메모**: 45개 파일 중 상당수는 구현 지시서 준수 여부를
> 소스 텍스트로 확인하는 "지시서 테스트"입니다. 순수 동작 단위 테스트는 그보다 적습니다.
> 이 구분을 흐리지 않으려고 여기 적어둡니다.

---

## 겪은 문제와 해결

포트폴리오용으로 고른 게 아니라, 실제로 며칠씩 잡아먹은 것들입니다.

### ① 클래스명 ≠ 파일명이 씬을 5개월간 조용히 깼다

**증상**: 인스펙터에서 설정한 값이 런타임에 반영되지 않음. 에러는 없음.

**원인**: 일부 파일에서 클래스명과 파일명이 달랐습니다. Unity는 `MonoBehaviour`
스크립트 참조를 **파일 기준 GUID + 클래스명**으로 복원하는데, 이게 어긋나면서
씬의 컴포넌트 참조가 `Missing` 상태가 됐습니다(14건). 그런데 코드에 있던
`GetOrAdd<T>()` 헬퍼가 런타임에 컴포넌트를 새로 붙여버려서 **게임은 정상 동작**했습니다.
씬에서 설정한 값만 조용히 버려진 것입니다. 에러가 안 나니 아무도 몰랐습니다.

**해결**: 파일명 정규화 + `MonoScriptIntegrityTests`로 회귀 차단.

**배운 것**: "동작한다"와 "의도대로 동작한다"는 다릅니다. 우회로가 존재하면
버그는 증상을 숨깁니다.

### ② Domain Reload를 끈 상태의 static 이벤트 55개

**증상**: 두 번째 Play부터 이벤트 핸들러가 중복 실행.

**원인**: 이터레이션 속도를 위해 Enter Play Mode Options에서 Domain Reload를
꺼둔 상태였습니다. 이 경우 **static 필드가 Play 종료 후에도 살아남습니다.**
프로젝트 전체에 보호되지 않은 static 이벤트가 55개 있었고, Play를 반복할수록
구독이 누적됐습니다.

**해결**: 시스템별 리셋 훅 + `StaticEventResetTests`로 누락 차단.

**배운 것**: 에디터 설정 하나가 코드의 수명 가정을 바꿉니다.
"에디터에서만 나는 버그"는 대개 에디터 설정이 원인입니다.

### ③ `sortingOrder = 15`인데 화면에 안 보였다

**증상**: 타워 장판 이펙트가 5개월간 한 번도 보이지 않음. 정렬 값은 명세대로 15.

**원인**: 값은 맞았지만 **그 값이 놓일 구조가 없었습니다.** 배경 캔버스가 분리되지
않아서 `15`가 "엔티티보다 아래"가 아니라 "캔버스 전체보다 아래"로 해석됐습니다.
더 나쁜 건, 검증용 프로브가 **아무것도 안 보이는 화면에서 `PASS sortingOrder=15`를
출력**하고 있었다는 점입니다. 값만 읽고 실제 가시성은 확인하지 않는 검증이었습니다.

**해결**: 캔버스 계층 분리 + 정적 값 대신 **실제 화면에서 판정하는 오라클**로 검증 교체.

**배운 것**: 정렬 값 명세는 그 값이 놓일 구조까지 말해야 합니다.
그리고 **틀린 검증은 검증이 없는 것보다 나쁩니다** — 없으면 의심이라도 하니까요.

---

## 코드 맵

| 영역 | 대표 파일 | 역할 |
|---|---|---|
| 게임 루프 | `GameLoopManager` `WaveSystem` | 준비 ↔ 전투 페이즈, 웨이브 진행 |
| 도박 | `YahtzeeGambleSystem` | 주사위 굴림 · 족보 판정 · 배당 |
| 전투 | `TowerCombat` `EnemyStatusSystem` `BaseHPSystem` | 타겟팅 · 투사체 · 상태이상 |
| 성장 | `TowerUpgradeSystem` `RuleDraftSystem` | 개체 강화 3택1 · 증강 드래프트 |
| 증강 효과 | `RuleBehaviors.*.cs` (7분할) | 룰 효과를 도메인별로 분리 |
| 경제 | `EconomySystem` `ChuruWallet` | 골드 · 플레이 게이팅 재화 |
| 메타 | `MetaProgressionManager` `SaveManager` `PlayRecordSystem` | 영구 강화 · 저장 · 전적 |
| 연출 | `GameCueBus` `AudioSystem` `ObjectPoolManager` | 이벤트 기반 VFX/SFX · 풀링 |
| UI | `ChaosDiceRuntimeUI.*.cs` (partial 분할) | UGUI 런타임 구성 |

`RuleBehaviors`와 `ChaosDiceRuntimeUI`는 `partial`로 도메인별 분할했습니다.
전자는 증강 72종을 Board/Defense/Economy/Payout/Risk/Tower/Yacht로 나눈 것입니다.

---

## 빌드 / 실행

```bash
git clone https://github.com/No1playblock/ChaosDice.git
```

1. Unity Hub에서 **6000.4.7f1**로 열기
2. `Assets/Scenes/` 의 메인 씬 열고 Play
3. Android 빌드: `File > Build Settings > Android` (IL2CPP / ARM64)

테스트: `Window > General > Test Runner` → EditMode / PlayMode 각각 실행

---

## 설계 문서

이 게임은 코드보다 문서가 먼저 나왔습니다. 아키텍처 결정 22건(ADR)이
근거·대안·기각 사유와 함께 남아 있습니다.

<!-- TODO: 문서 리포를 공개할지 결정한 뒤 링크 -->

특히 참고할 만한 것:
- **ADR-0001** 이벤트 버스 — 왜 직접 참조 대신 버스인가
- **ADR-0002** UGUI 채택 — Unity 공식 권장(UI Toolkit)을 **의도적으로 기각**한 근거
- **ADR-0016** 타워 타겟팅 범위 질의 — `Physics.RaycastAll` 금지 결정
