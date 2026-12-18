# 세미콜론 공통 Unity 프로젝트: AI·팀원 인수인계

이 문서는 **공유본을 받은 팀원의 AI가 먼저 읽을 문서**다. 사람과 AI 모두 [TEAM_GUIDE.md](TEAM_GUIDE.md)도 읽어라. `README.md`, `AGENTS.md`, `Documentation/STATUS.md`도 함께 읽어라. 과거 계획서의 목표를 현재 구현 완료로 해석하지 말고, 실제 파일과 검증 상태를 확인하라.

## 프로젝트 목표와 작업 경계

- PC 1명이 Host, 독립 실행형 Meta Quest 2 사용자 1명이 Client가 되는 LAN 게임의 공통 토대다. 점프맵·퍼즐은 협동이고 총 게임은 대결이다. 기본 포트는 UDP `7777`이다.
- 세 사람은 **한 GitHub 저장소의 한 Unity 프로젝트**를 공유한다. 작업 폴더는 Assets/Games/JumpMap(조장), Assets/Games/Puzzle(팀원 2), Assets/Games/Shooter(팀원 3)이다. 각자 브랜치에서 작업하고 Pull Request로 main에 합친다.
- 공통 기능은 `Assets/Core`, 각 게임의 Scene·스크립트·Prefab·리소스는 자기 `Assets/Games/<게임>`에 둔다. 기존 `Assets/Game`은 TestRoom 예제다. 팀원은 공통 Core를 임의로 복제하거나 게임 Scene에 `NetworkManager`를 추가하지 않는다.
- 이 템플릿은 **완성된 VR 게임이 아니다.** Quest의 접속 키패드는 있지만 게임 플레이용 VR 플레이어, 잡기·이동·순간이동, 손/머리 네트워크 동기화는 아직 없다.

## 고정 환경

| 항목 | 버전 또는 설정 |
|---|---|
| Unity Editor | `6000.7.0f1` (`ProjectSettings/ProjectVersion.txt`) |
| 렌더링 | URP `17.7.0` |
| 입력 | Unity Input System `6.7.0` |
| 네트워크 | Netcode for GameObjects `3.2.1`, Unity Transport `2.6.0` |
| Quest XR | XR Plug-in Management `6.0.0`, OpenXR `1.19.0`, XR Hands `1.7.2` |
| 시작 Scene | `Assets/Core/Networking/Bootstrap.unity` |
| 예제 Scene | `Assets/Game/Scenes/TestRoom.unity` |

정확한 의존성 목록은 `Packages/manifest.json`과 `Packages/packages-lock.json`을 따른다. 다른 버전을 무심코 설치하거나 Package 파일을 통째로 덮어쓰지 않는다. XR Interaction Toolkit은 이 프로젝트에 설치돼 있지 않다.

## 현재 구현과 확인 범위

| 기능 | 상태 |
|---|---|
| PC Host 시작, Quest Client 접속 코드, 2인 역할 승인 | 구현됨. Quest 손 입력으로 PC Host 연결 성공을 사용자가 확인함 |
| PC `CoopPlayer` 이동·점프·시점·E 상호작용 | 코드와 Prefab 있음. 게임 플레이 실기기 검증은 제한적 |
| 예제 버튼·문·게임 단계 | 코드와 TestRoom Scene 있음. PC–Quest 동기화 실측은 미확인 |
| Quest 접속 키패드 | APK 빌드·Quest 2 설치·화면 표시 확인 |
| Quest 손 조준·집기, 컨트롤러 트리거 | 손으로 키패드 선택 성공을 사용자가 확인함. 컨트롤러 트리거는 미확인 |
| Quest 게임 플레이용 VR 리그·이동·잡기 | 미구현 |
| PC용 독립 실행 파일 | 미빌드 |

기존 Quest 손 입력과 연결의 마지막 확인일은 2026-12-17이고, 공유 구조와 Unity 배치 컴파일 확인일은 2026-12-18이다. 마지막 APK는 접속 패널을 처음 보는 방향 앞의 공간에 고정한다. Unity Editor 미리보기는 키보드로 가상 시점을 움직이고 마우스로 키패드를 누를 수 있지만 실제 Quest 손 추적을 재현하지 않는다. 빌드와 실기기 확인 이력은 `Documentation/STATUS.md`를 참조한다.

## 핵심 파일과 호출 흐름

1. `Bootstrap.unity`에 공통 `NetworkManager`가 **하나** 있다. `SessionController`와 PC `SessionHud`, Quest `QuestConnectionPanel`도 여기에 붙어 있다.
2. `SessionHud.Start PC Host` → `SessionController.StartHost()` → Unity Transport가 모든 인터페이스에서 UDP `7777` 수신.
3. Quest 키패드에서 PC의 현재 LAN IPv4를 입력 → `SessionController.StartClient()` → 접속 데이터 `VR`을 보냄 → Host의 승인 콜백이 역할과 2인 제한을 검사.
4. 접속 후 Host의 Scene 입력 칸에 빌드 목록에 등록한 Scene 이름을 넣고 `Load Scene`을 누른다. 내부에서 NetworkManager.SceneManager.LoadScene을 호출한다. 기본 입력값은 TestRoom이다. 새 입력 UI는 Unity 6000.7.0f1 배치 컴파일에 성공했고 실제 화면 조작은 미확인이다.
5. `CoopPlayer.prefab`은 기본 플레이어다. 현재 PC 입력만 구현돼 있고 VR 역할은 표시만 된다.
6. `NetworkButton.PressRpc()`는 서버로 요청을 보낸다. 현재 서버는 연결 여부만 검사한다. 새 게임은 반드시 서버에서 거리·권한·진행 상태도 재검사한다.

자세한 API는 `Documentation/FRAMEWORK_API.md`, Scene과 통합 규칙은 `Documentation/INTEGRATION_GUIDE.md`에 있다.

## 받은 사람이 여는 순서

1. 압축을 풀 때 **영문·숫자 경로**를 사용한다. 한글 경로에서 Android 빌드 오류가 있었으므로 피한다.
2. Unity Hub에 압축 해제된 `UnityProject` 폴더를 추가하고 Editor `6000.7.0f1`로 연다. Quest 빌드가 필요하면 그 Editor에 Android Build Support, SDK/NDK, OpenJDK가 있어야 한다.
3. 첫 실행은 패키지 다운로드와 `Library` 생성 때문에 오래 걸릴 수 있다. `Library`는 공유본에 넣지 않는다. 컴파일 오류가 없는지 Console을 확인한다.
4. `Assets/Core/Networking/Bootstrap.unity`를 연다. **`Semicolon > Build Test Room`은 처음 실행할 필요가 없다.** 이 명령은 기존 Bootstrap·TestRoom·CoopPlayer Prefab을 다시 생성하므로 작업한 내용을 덮어쓸 수 있다.
5. PC 테스트는 Play → Game 창의 `Start PC Host`. Quest 테스트는 `Documentation/QUEST_SCREEN.md`와 `Documentation/BUILD_GUIDE.md`를 따른다. IP 주소는 실행 장소마다 달라지므로 예전 주소를 재사용하지 않는다.

## 팀원과 AI의 변경 규칙

- 게임별 네임스페이스를 분리한다: `Semicolon.Games.JumpMap`, `Semicolon.Games.Puzzle`, `Semicolon.Games.Shooter`.
- 게임 파일은 지정된 `Assets/Games/<게임>` 아래에 두고 `.meta`를 항상 함께 커밋한다. GUID가 바뀌면 Scene과 Prefab 참조가 깨질 수 있다.
- Core나 패키지·프로젝트 설정 변경이 필요하면 이유, 정확한 버전/값, 통합 영향, 시험 결과를 자기 게임 폴더의 CHANGELOG.md와 Pull Request에 기록하고 조장과 공유한다.
- 새 네트워크 Prefab은 `NetworkObject`를 붙이고 NetworkManager의 Prefab 등록 목록을 확인한다. 상태 변경의 최종 판정은 Host에서 한다.
- 새 Scene을 빌드 목록에 넣고, Bootstrap을 첫 Scene으로 유지한다. 새 Scene 안에 두 번째 NetworkManager를 만들지 않는다.
- 성공했다고 쓰기 전에 **어디서** 확인했는지 구분한다: Editor 컴파일, 에디터 2인 실행, Quest 화면, PC–Quest LAN 연결, 게임 동기화. 확인하지 않은 단계는 미확인으로 적는다.

## 조장에게 돌려줄 때

각자 자기 브랜치의 변경을 Pull Request로 공유한다. 게임 폴더의 CHANGELOG.md와 `.meta` 파일을 포함한다. 담당 게임 이름, 시작 템플릿 버전과 첫 Git 커밋(사용한다면), 추가 패키지·설정, Network Prefab, Scene 경로, PC/Quest에서 직접 확인한 결과를 함께 적는다. `Library`, `Temp`, `Logs`, `UserSettings`, 계정 정보와 개인 경로는 전달하지 않는다.
