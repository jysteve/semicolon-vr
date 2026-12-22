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
