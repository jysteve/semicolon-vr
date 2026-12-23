# Shooter 작업 기록

- 담당자:
- Scene 경로:
- 새 Network Prefab 및 공통 등록 필요 사항:
- 새 패키지/ProjectSettings/Core 변경:
- PC Editor에서 확인한 기능:
- Quest에서 확인한 기능:
- 미확인 기능과 오류:

## BattleArena 통합

- `game/battle` 브랜치의 경기장 Scene, 재질, PC 이동·대시·웅크리기, VR 아바타·투사체 프로토타입, HUD를 원래의 `Assets/Game` 경로와 Unity GUID로 가져왔다.
- Bootstrap의 기존 NetworkManager와 Quest 맵 선택을 사용한다. BATTLE을 선택하면 두 기기가 BattleArena로 이동하며 왼쪽 컨트롤러 메뉴에서 RESTART, MAP SELECT, RESUME을 선택할 수 있다.
- 배틀 전용 Scene의 PC 컨트롤러를 Host에서 사용한다. PC의 위치·회전·체력·웅크리기와 대시 쿨다운, Quest의 머리·손 자세 및 공격 요청을 네트워크로 연결했다. 투사체 생성과 피해는 Host에서 처리한다. Quest 카메라는 공통 카메라를 사용하며 퇴장 시 이전 원점으로 복원한다.
- Unity Editor에서 컴파일, 단독 Host의 배틀 진입/재시작, 실제 투사체 적중 후 100 → 90 HP, Bootstrap·퍼즐·점프맵 전환을 확인했다. 실제 두 기기의 동기화와 Quest 손 입력은 미검증이다.
- 팀원 프로토타입의 PC 공격, VR 피해, 아이템 수집, 라운드 점수·승패 규칙은 아직 완성되지 않았다.


## BattleArena 최종본 통합

- `origin/game/battle`의 `0bf30ca` 변경을 `Assets/Game`에 반영했다. 팀원 최종본의 경기장, 캐릭터, 장비 아이콘, 2분 제한 라운드, 3승제, 20종 강화 장비, 음악과 효과음이 포함된다.
- 공통 Quest 접속 및 맵 선택, 왼쪽 시스템 메뉴와 재시작·퇴장 흐름에 연결했다. Battle 전용 HUD는 기존 Quest 카메라에 고정하고, 공통 메뉴가 열리면 숨긴다. 공통 손 시각과 추적을 그대로 사용하며 오른손 핀치로 발사, 왼손 일반 핀치로 수류탄을 요청할 수 있다. 컨트롤러에서는 오른쪽 트리거와 그립을 사용한다.
- 기존 로컬 BattleArenaSession을 팀원 최종본의 BattleArenaNetworkSession으로 교체했다. 호스트가 전투 판정, 점수 및 라운드 초기화를 담당하며 Quest는 머리와 손 자세, 공격 및 장비 선택을 전송한다.
- Unity Editor에서 컴파일, PC Host의 BattleArena 진입, 양쪽 승패와 장비 선택, 다음 라운드 초기화, 공통 Bootstrap 복귀를 확인했다. 실제 Quest 기기에서는 아직 테스트하지 않았다.
- 별도 Unity Editor VR 미리보기 클라이언트와 PC Host 간 실제 Netcode 세션에서 VR 맵 선택, 단일 Quest 카메라와 HUD, 공통 메뉴 표시 시 Battle HUD 숨김, 발사 RPC, 패배 장비 선택, 다음 라운드 동기화, 공통 메뉴 복귀 및 추적 원점 복원을 확인했다.


- 공통 Quest 손 복구 개선에 맞춰 Battle에서도 기존 정렬 후 머리 자세 보고가 잠시 늦을 때 최신 손 입력을 처리하고 유효하게 추적되는 컨트롤러만 사용한다. 실제 Quest 재착용은 미검증이다.
