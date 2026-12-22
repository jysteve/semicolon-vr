# 팀원 개발 가이드

[AI_START_HERE.md](../AI_START_HERE.md)와 [STATUS.md](STATUS.md)를 먼저 읽는다. 받은 템플릿을 각 팀이 별도 위치에 복사한다. Git을 쓰면 복사 직후 첫 커밋을 만들고 그 해시를 기록한다. 공유본 자체에 Git 기록이 있다고 가정하지 않는다.

공통 Bootstrap Scene과 NetworkManager는 복제하지 않는다. `Assets/Core`는 유지하고 게임별 Scene·코드·리소스를 `Assets/Game` 아래에 둔다. 공통 변경이 필요하면 [GAME_CHANGES.md](GAME_CHANGES.md)에 기록하고 조장과 공유한다. 게임별 네임스페이스를 사용하고 `.meta` 파일을 함께 보관한다.

새 네트워크 Prefab에 NetworkObject를 추가하고 NetworkManager의 Prefab 목록에 등록한다. 상태 판정은 Host에서 하며, 클라이언트 RPC 요청은 연결 여부 외에도 거리·권한·게임 진행 상태를 서버에서 검사한다. TestRoom의 버튼·문은 예제다. Quest용 게임 플레이 리그와 상호작용은 아직 없으므로 게임에서 사용하는 방식으로 구현하고 실제 기기에서 확인한다.

작업을 전달할 때 Scene·Network Prefab 목록, 패키지·ProjectSettings 차이, 테스트한 PC/Quest 기능과 미확인 기능을 [GAME_CHANGES.md](GAME_CHANGES.md)에 남긴다.
