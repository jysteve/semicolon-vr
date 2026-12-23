# PC–VR 협동 점프맵

초보자를 위한 [점프맵 탑 제작 안내](../../../Documentation/JUMPMAP_BUILDING.md)에 Unity 화면 조작, 발판 제작 실습과 협동 구간 설정 방법을 정리했다. `JumpMap.unity`의 `Tower Foundation`은 바닥 18m × 18m, 높이 24m 외벽, 내부 17m × 17m의 열린 공간, 입구와 상단 도착 발판으로 구성된다. 탑의 벽 안쪽을 따라 점프 경로를 직접 설계한다. 기존 시험용 두 섬과 다리도 남아 있다.

담당자는 이 폴더 안에서 게임 Scene, Script, Prefab, Art를 만든다. C# 네임스페이스는 Semicolon.Games.JumpMap를 사용한다. 게임 Scene은 Scenes 안에 만들고 Build Profiles에 추가한다. PC가 Bootstrap에서 Host를 시작하면 Quest에서 `JUMP MAP`을 선택한다.

공통 연결 코드는 Assets/Core에 한 벌만 둔다. Bootstrap Scene과 NetworkManager를 복제하지 않는다. 새 네트워크 Prefab을 만들면 NetworkObject와 등록 목록을 확인한다. 공통 설정 변경이 필요하면 Pull Request에서 조장과 상의한다.

## PC 단독 맵 테스트

1. 작업한 씬을 저장하고 `Semicolon > Play Jump Map (PC Only)`를 선택한다. 로컬 PC 한 명으로 Bootstrap을 시작하고 점프맵을 자동으로 불러온다.
2. Game 창에서 WASD로 이동하고, 마우스로 시점을 조작하며 Space로 점프, Shift로 달린다.
3. VR 도움이 필요한 공백 이후부터 시험하려면 Play 중 Esc를 눌러 마우스를 풀고 Hierarchy나 Scene에서 발판을 선택한다. `Semicolon > PC Test - Move to Selected Platform`을 누른 뒤 Game 창으로 돌아간다.
4. Unity 상단의 Play 버튼을 다시 눌러 편집 모드로 돌아간다. 시험 중 플레이어 이동은 저장된 맵 씬을 변경하지 않는다.

## 첫 플레이 버전

`Scenes/JumpMap.unity`는 PC가 발판을 오르며 VR의 도움을 받아 이동하는 협동 점프맵이다. 기존 이동식 다리는 플레이 중 비활성화한다. VR은 PC가 있는 구간에서 큰 손으로 직접 길을 만든다.

양손을 펼치면 모든 손가락 관절과 손바닥이 확대되어 실제 위치에 나타난다. PC 캐릭터는 손 위를 걷거나 점프할 수 있고, 손이 움직이면서 PC를 이동시킬 수도 있다. 손끼리 가까이 붙이면 사이의 짧은 틈이 연결된다. 손 추적이 끊길 때 잠깐 기존 손을 유지하여 일시적인 끊김에 대응한다. 구간 트리거가 없는 곳에서는 PC가 다른 장소에 착지했을 때 화면을 잠깐 어둡게 하고 VR 관찰 지점을 이동시킨다.

에디터 메뉴 `Semicolon > Open Jump Map Test`로 Bootstrap Scene을 열고 Play를 누른다. PC가 **Start PC Host**를 누르고 Quest가 접속한 뒤, Quest의 맵 선택 패널에서 **JUMP MAP**을 집어 선택한다. PC는 WASD 이동, 마우스 시점, Space 점프, Shift 달리기를 사용한다. VR 사용자는 양손을 펼쳐 PC의 발밑에 놓고 이어 길을 만든다. 왼손 손바닥을 자신에게 향한 채 엄지와 검지를 집거나 왼쪽 컨트롤러의 메뉴 버튼을 눌러 **RESTART** 또는 **MAP SELECT**를 고른다. `Semicolon > Open Jump Map Preview`는 맵 배치를 살펴보는 메뉴이며, 이 Scene을 직접 Play해서 Host를 시작하면 네트워크 Scene 오브젝트가 등록되지 않는다.

Scene은 `Semicolon > Build Jump Map`으로 재생성할 수 있다. 이 메뉴는 **점프맵 Scene을 덮어쓰므로** 수동으로 Scene을 수정한 뒤에는 실행하지 않는다. 공통 Bootstrap과 TestRoom은 건드리지 않는다.
