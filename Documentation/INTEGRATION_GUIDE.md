# 세 게임 통합 기준

## 팀에 나눌 때

1. 모두 같은 공유본에서 시작한다. Git을 사용할 경우 각 팀 복사본에서 첫 커밋을 만들고 해시를 기록한다. 공유본 자체에 커밋이 들어 있다고 가정하지 않는다.
2. `Assets/Core`는 한 벌로 유지한다. Core 변경이 필요하면 이유와 영향 범위를 조장에게 알려 공동으로 반영한다.
3. 각 팀은 자기 프로젝트의 `Assets/Game` 아래에서 개발한다. 네임스페이스는 `Semicolon.Games.Puzzle`, `Semicolon.Games.JumpMap`, `Semicolon.Games.Game03`처럼 다르게 정한다.
4. 패키지, Input Action, Tag/Layer, Physics Layer, Player/Quality/Graphics 설정 변경은 `Documentation/GAME_CHANGES.md`에 정확한 값을 적는다.
5. 게임 Scene에 NetworkManager를 추가하지 않는다. 공통 Bootstrap에서 Host의 Network SceneManager로 게임 Scene을 연다.
6. `Semicolon > Build Test Room`은 기존 Scene과 Prefab을 다시 생성한다. 팀 작업 중 실행하지 않는다.

## 조장이 합칠 때

1. 각 팀의 Unity 버전, `Packages/manifest.json`, `ProjectSettings`, `GAME_CHANGES.md`를 비교한다.
2. 통합 프로젝트의 Core 한 벌을 유지하고 팀별 Core 변경은 선별해서 반영한다.
3. 팀별 `Assets/Game` 내용을 `.meta`와 함께 통합 프로젝트의 `Assets/Games/Puzzle`, `Assets/Games/JumpMap`, `Assets/Games/Game03`으로 옮긴다. 이는 최종 통합 위치이며, 팀별 개발 위치는 `Assets/Game`이다.
4. GUID 충돌을 확인한다. 참조가 깨지지 않게 Unity에서 이동하거나 `.meta`를 보존하고 참조를 검증한다.
5. 패키지와 ProjectSettings는 파일 전체 덮어쓰기 대신 필요한 항목을 병합한다.
6. 새 네트워크 Prefab을 공통 NetworkManager 목록에 합치고 NetworkObject와 GUID를 확인한다.
7. 각 게임 Scene을 Build Profiles에 추가한다. Bootstrap을 첫 Scene으로 유지하고 Host에서 네트워크 Scene 전환을 실행한다.
8. 이전 Scene의 NetworkObject와 이벤트 구독이 남지 않는지 확인한다. PC–Quest 실기기에서 Scene 전환과 상호작용을 재검증한다.

`Assets/Game/Scenes/TestRoom.unity`는 예제다. 실제 게임 Scene으로 교체할 수 있다.
