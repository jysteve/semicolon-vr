# PC–VR 협동 점프맵

담당자는 이 폴더 안에서만 게임 Scene, Script, Prefab, Art를 만든다. C# 네임스페이스는 Semicolon.Games.JumpMap를 사용한다. 게임 Scene은 Scenes 안에 만든 뒤 Build Profiles에 추가하고, PC Host의 Scene 입력 칸에 Scene 이름을 넣어 시험한다.

공통 연결 코드는 Assets/Core에 한 벌만 둔다. Bootstrap Scene과 NetworkManager를 복제하지 않는다. 새 네트워크 Prefab을 만들면 NetworkObject와 등록 목록을 확인한다. 공통 설정 변경이 필요하면 Pull Request에서 조장과 상의한다.

## 첫 플레이 버전

`Scenes/JumpMap.unity`는 PC가 두 섬 사이를 건너 결승점에 도달하는 협동 점프맵이다. 다리는 처음에 오른쪽에 주차되어 있다. Quest 사용자가 오른쪽 또는 왼쪽 컨트롤러로 다리를 가리키고 트리거를 누른 채 손을 옆으로 움직여 빈 길에 맞춘다. 호스트가 다리 위치와 결승 판정을 관리한다.

Bootstrap Scene에서 PC Host를 시작하고 Quest Client를 연결한 다음, PC Host의 Scene 입력 칸에 `JumpMap`을 입력해 로드한다. PC는 WASD 이동, 마우스 시점, Space 점프를 사용한다. 다리가 중앙에 충분히 맞춰진 뒤 PC가 끝 섬의 결승 구역에 들어오면 완료된다.

Scene은 `Semicolon > Build Jump Map`으로 재생성할 수 있다. 이 메뉴는 **점프맵 Scene을 덮어쓰므로** 수동으로 Scene을 수정한 뒤에는 실행하지 않는다. 공통 Bootstrap과 TestRoom은 건드리지 않는다.
