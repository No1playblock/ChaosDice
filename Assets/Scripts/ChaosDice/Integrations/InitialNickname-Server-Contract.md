# 최초 닉네임 서버 계약

클라이언트 구현은 `IInitialNicknameBackend` → `PlayFabInitialNicknameBackend`로 분리한다.
화면은 SDK를 참조하지 않으며, 완료 상태는 로컬 캐시/로그인 환경설정으로 판단하지 않는다.
서버 함수는 이 체크아웃에 없으며, 이 작업에서 배포하지 않았다.

## 읽기

Client `GetUserReadOnlyData`, Keys:

- `NicknameSetupComplete`: 문자열 `true` 또는 `false` (누락은 미완료)
- `InitialNickname`: 서버가 확정한 원래 이름, 앞뒤 공백 제거 후 2~12자

완료 마커가 true인데 `InitialNickname`이 없으면 `GetAccountInfo`의 타이틀 표시명을 읽는다.
완료 마커/이름이 잘못되었거나 통신에 실패하면 계정 진입을 막고 다시 확인한다.
기존 GPGS 자동 이름만 있고 완료 마커가 없는 계정은 이름 입력이 필요하다.

## 쓰기

Client `ExecuteCloudScript`의 **현재 live revision**에 다음 함수를 둔다.
이름/대소문자: `SetInitialNickname`.

```json
{ "Nickname": "냥냥이" }
```

플레이어 ID는 인증된 `currentPlayerId`에서 얻는다. 인자로 플레이어 ID나 완료 마커를 받지 않는다.
성공/다른 기기에서 먼저 완료한 경우 응답:

```json
{ "Status": "Success", "NicknameSetupComplete": true, "Nickname": "냥냥이" }
```

이미 완료했다면 Status는 `AlreadySet`, Nickname은 현재 서버의 확정 이름이다.
입력 거부는 `{ "Status": "Rejected", "NicknameSetupComplete": false }`.
그 외 오류/누락/불완전 응답은 클라이언트에서 저장 실패이며 캐시를 갱신하지 않는다.

## 서버 구현에 필요한 보장

1. trim, 2~12자, 줄바꿈/제어 문자 차단, 금칙어 정책을 서버에서도 검증한다.
2. 계정 단위 원자적인 최초 설정 예약/잠금을 사용한다. 단순한 GetUserReadOnlyData →
   UpdateUserTitleDisplayName → UpdateUserReadOnlyData 순서는 동시 요청을 막지 못한다.
   CloudScript가 사용하는 외부 저장소 또는 Azure 서비스의 조건부 쓰기/트랜잭션이 필요하다.
3. 이미 완료한 계정은 기존 확정 이름을 반환한다. 이름을 덮어쓰지 않는다.
4. 미완료 계정의 첫 유효한 이름을 예약하고 서버 권한으로 타이틀 표시명을 저장한다.
   이어 서버 `UpdateUserReadOnlyData`로 InitialNickname과 NicknameSetupComplete=true를 함께 기록한다.
   두 API 사이 실패 시 예약된 동일 이름으로 복구한다. 완료 마커를 먼저 기록하지 않는다.
5. 모든 저장과 read-back이 확인된 후만 성공을 반환한다. timeout 재시도는 멱등적이어야 한다.
6. 클라이언트가 완료 상태나 표시명을 바꿀 수 없게 API 접근 정책에서 직접
   Client/UpdateUserTitleDisplayName을 차단한다. ReadOnlyData는 서버만 쓰며 UpdateUserData에 마커를 두지 않는다.

## PlayFab 담당자의 적용 항목

- 위 계약의 서버 함수와 원자적 예약/복구 저장소를 구현하고 `SetInitialNickname`을 live revision으로 게시.
- 서버만 사용할 키/권한은 서버 환경에 둔다. Unity 코드/설정에 타이틀 시크릿을 넣지 않는다.
- Client/GetUserReadOnlyData, Client/GetAccountInfo, Client/ExecuteCloudScript의 인증 계정 호출을 허용하고
  Client/UpdateUserTitleDisplayName 우회를 차단한다. 다른 기존 API 정책은 유지한다.
- 타이틀 표시명 중복 허용 여부를 확인하고, 문서의 중복 허용 요구를 두 계정으로 검증한다.
- 신규/기존 자동 이름 계정, 완료 계정, 동시 두 기기, 서버 중간 실패/재시도를 검증한다.

### 아직 해결해야 할 정책 충돌

PlayFab 공식 UpdateUserTitleDisplayName(Client 및 Admin)은 3~25자이다.
따라서 UI의 2~12자 입력 전체를 그대로 타이틀 표시명에 쓰는 계약은 2자에서 충돌한다.
클라이언트는 요청대로 2~12자를 유지했다. 서버 담당자는 2자 지원에 대한 표시명 매핑 정책 또는
최소 3자 요구로의 명시적인 설계 변경을 결정해야 한다. 임의 문자 추가는 구현하지 않았다.

- [표시명 API](https://learn.microsoft.com/en-us/rest/api/playfab/client/account-management/update-user-title-display-name?view=playfab-rest)
- [읽기 전용 플레이어 데이터](https://learn.microsoft.com/en-us/gaming/playfab/player-progression/player-data/)

## 클라이언트 연결과 검증 경계

- 저장된 SampleScene의 ChaosDiceCanvas/NicknameSetup에 UGUI/TMP 시트가 있다.
- 런타임 부트스트랩은 유효한 PlayFab 세션에서 서버 상태를 읽으며, 세션이 없으면 기존 게스트 흐름을 유지한다.
- 기존 GPGS → PlayFab 서비스의 성공 이벤트에서 같은 흐름을 실행한다. 새로운 로그인 UI/자동 로그인은 추가하지 않았다.
- 서버 확인 중/미완료/실패 시 scrim이 계정 화면 조작을 차단한다. 완료 시 해제한다.
- 처음 입력은 비어 있고, 실패하면 보존한다. 저장 중 중복 입력/제출 차단, 15초 timeout 및 늦은 콜백 차단.
- Android Back은 키보드를 닫고 필수 시트는 닫지 않는다.
- 키보드/안전 영역 대응은 별도 SafeViewport와 ScrollingContent만 조절한다. 기존 카드의 Inspector 값은 건드리지 않는다.
- 작은 높이는 시트 안에서만 스크롤한다. 실제 Android 키보드/접근성 QA는 별도로 필요하다.
- 프로필 EDIT NAME, 기존 게임 흐름, UI 레이아웃, SFX는 변경하지 않았다. 커밋하지 않았다.

재사용 스프라이트: friendaddSheet/panel_bottom_sheet_9slice.png,
friendaddSheet/panel_friend_code_input_9slice.png, Main/Final/button_game_start.png,
AvatarCatalog 기본 대박 고양이 원형 초상화. 현 패널은 바닥 모서리가 각진 기존 bottom-sheet 형태다.
정확한 C-01 네 모서리 32px 패널이 필요하면 아트 담당 경로
`D:/UnityProject/CodexAsset/UIMockup/NicknameSetup/panel_nickname_setup_9slice.png`에 텍스트 없는
독립 패널을 준비하고 Card.sprite만 교체한다. 새 그림은 생성하지 않았다.
