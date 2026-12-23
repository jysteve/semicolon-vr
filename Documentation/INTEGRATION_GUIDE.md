# 한 저장소에서 세 게임 통합하기

[TEAM_GUIDE.md](../TEAM_GUIDE.md)가 담당 폴더, 브랜치, GitHub 절차의 기준이다.

- 조장: Assets/Games/JumpMap — PC–VR 협동 점프맵
- 팀원 2: Assets/Games/Puzzle — PC–VR 협동 퍼즐
- 팀원 3: Assets/Games/Shooter — PC–VR 대결 총 게임

각 팀은 하나의 Unity 프로젝트를 Clone하고 자기 브랜치에서 자기 폴더를 수정한다. Assets/Core, Packages, ProjectSettings, Assets/Settings, Bootstrap Scene은 공통 파일이다. 변경이 필요하면 별도 Pull Request로 영향과 검증을 기록한다. Unity .meta 파일을 항상 커밋한다.

게임별 Scene은 자기 폴더의 Scenes에 만든다. Build Profiles에 등록하고 Bootstrap은 첫 Scene으로 둔다. PC가 Bootstrap에서 Host를 시작한 뒤 Quest의 맵 선택 패널로 시험한다. 새 맵을 추가할 때는 Quest 패널의 선택 항목과 `CoopPlayer.RequestSceneRpc`의 서버 허용 목록도 함께 갱신한다. 새 네트워크 Prefab은 NetworkObject를 붙이고 공통 NetworkManager의 등록 목록을 확인한다. 서버에서 상호작용 권한과 게임 상태를 검증한다.

Shooter의 승패·점수·피격 규칙은 협동 예제 CoopGameState와 다르다. Shooter 폴더의 게임 전용 코드로 구현하고 공통 세션 역할만 재사용한다. 게임 Scene에 두 번째 NetworkManager를 만들지 않는다.

세 Pull Request를 main에 합친 뒤 각 게임의 Scene 전환, 네트워크 Prefab 생성, PC–Quest 동기화, 게임 종료 후 정리를 실제 기기에서 다시 확인한다. 기존 TestRoom은 참고용 예제다. Semicolon > Build Test Room은 기존 Scene/Prefab 및 빌드 목록을 재생성하므로 실행하지 않는다.
