# 현재 상태 (2026-12-18)

## 점프맵 후속 개발

Quest 실기기 캡처에서 IP 키패드 배경이 일부 버튼을 가리고 글자가 검게 보이는 문제를 확인했다. UI 렌더링 순서와 글꼴 알파 처리를 수정하고, 헤드셋 복귀 및 추적 원점 초기화 때 IP 패널을 시선 앞에 다시 배치하도록 했다. Android APK 빌드는 성공했으며 새 APK 설치 및 재착용 실기기 확인은 USB 재연결을 기다리고 있다.

Quest의 다섯 손가락 관절을 PC Host의 흰 손 모양에 각각 반영하도록 수정했다. Unity Editor C# 컴파일과 Android APK 빌드 성공. Quest 2에 설치해 앱 실행을 확인했다. PC 화면의 손가락 표시 및 네트워크 동기화는 2인 플레이에서 확인해야 한다.

탑 조각 제작 전까지의 기반으로 `JumpMapSection` 입구 트리거, 호스트 판정, Quest 관찰 위치 이동과 짧은 암전, PC 화면의 흰 양손 표시를 추가했다. Unity 6000.7.0f1 배치 모드 컴파일은 성공했다. 탑 조각이나 구간 트리거는 아직 Scene에 배치하지 않았다. 이번 변경으로 Quest APK를 빌드하지 않았고 새 구간 전환의 2인 실기기 검증도 하지 않았다. 맵 제작 방법은 [JUMPMAP_BUILDING.md](JUMPMAP_BUILDING.md)에 있다.

후속 요청에 따라 Quest 게임 UI의 시선 고정·항상 앞 렌더링과 왼손 메뉴 제스처, PC 캐릭터 표시·Shift 달리기·Scene 로드 후 시작점 배치를 수정했다. Unity Editor에서 PC Host의 네트워크 JumpMap 로드, 맵 표시와 W키 이동을 확인하고 새 Quest APK를 빌드했다. Quest가 USB로 연결되지 않아 새 빌드의 메뉴 제스처와 PC–VR 동시 Scene 이동은 아직 확인하지 않았다.

사용자 실기기 확인: 이전 Quest APK에서 손 추적과 맵 진입이 작동했다. 게임 UI가 시야 오른쪽에 잘려 보이는 문제가 있어 게임 중 중앙 메뉴로 수정했다. IP 입력 패널은 월드 위치에 고정하고 다른 패널은 시야를 따라오게 했다. 새 APK 빌드는 성공했으며 Quest USB 연결이 끊겨 설치 및 `MENU` → `MAP SELECT` 복귀 검증은 대기 중이다.

Quest 재착용 후 UI가 멀어지는 문제를 줄이기 위해 UI를 현재 머리 위치 기준으로 갱신한다. 손 조준 입력은 Meta Aim과 XR Hands 관절을 사용한다. PC Host 시작 후 Quest 패널에서 JumpMap 또는 TestRoom을 선택하도록 바꿨고, PC가 점프맵 끝에 도달하면 호스트가 완료를 판정한다. Unity Editor C# 컴파일과 `QuestJumpMap.apk` 빌드, Quest 2 설치는 성공했다. **새 APK로 Quest 재착용·손 추적·2인 Scene 전환·점프맵 완료를 실기기에서 확인한 결과는 아직 없다.** 아래 표는 이전 공유본의 검증 기록이다.

이 문서는 공유 시점의 검증 범위를 기록한다. 목표와 구현 상태는 [AI_START_HERE.md](../AI_START_HERE.md)에도 요약되어 있다.

| 항목 | 확인 결과 |
|---|---|
| Unity Editor | 6000.7.0f1에서 원본 프로젝트를 열고 C# 컴파일 오류가 없는 것을 확인 |
| Quest APK | Android ARM64/IL2CPP 빌드 성공, Quest 2에 설치·실행, 접속 키패드 화면 확인 |
| Quest 손 입력 | OpenXR 손 추적 및 집기 코드·설정 있음. 손으로 키패드 선택 성공을 사용자가 확인 |
| Quest 컨트롤러 | 포인터·트리거 코드 있음. 실제 버튼 선택 성공은 미확인 |
| PC 호스트 화면 | Bootstrap Scene과 Host UI 구현. PC–Quest 연결 성공을 사용자가 확인 |
| LAN | Mac과 Quest의 양방향 ping 확인. 이후 사용자가 앱에서 PC–Quest 연결 성공을 확인 |
| 게임 Scene | TestRoom 예제와 버튼·문 코드 있음. JumpMap·Puzzle·Shooter 폴더는 빈 작업 공간. 2인 동기화 실측은 미확인 |
| PC 독립 앱 | 미빌드 |
| VR 게임 플레이 | Quest 플레이어 리그, 이동·잡기, 머리·손 동기화 미구현 |

Quest APK는 접속 패널의 시험용이다. PC 호스트는 Unity Editor의 Play 모드에서 시작한다. 2026-12-17 사용자 보고로 손 입력과 PC–Quest 연결 성공을 확인했다. 연결 시 Host 플레이어 수가 2가 되는지 등 상세 로그는 이 공유본에 보존되지 않았다.

원본 작업 Mac에서 Unity의 생성 캐시가 여러 차례 중복 파일로 손상되었다. 작업 환경에서는 `Library`를 사용자별 로컬 캐시 위치에 두어 다시 컴파일했다. 공유본에 `Library`는 포함되지 않으며, 받는 사람의 Unity가 새로 생성한다. PC 렌더러의 SSAO 오류는 기능을 비활성화하여 해결했다. 이는 전달되는 `Assets/Settings/PC_Renderer.asset`에 반영되어 있다.

2026-12-18에 세 게임의 전용 폴더를 만들고 PC Host의 Scene 이름 입력 기능을 추가했다. 이 코드 변경은 Unity 6000.7.0f1 배치 모드에서 C# 컴파일 성공을 확인했다. Scene 선택 화면 조작과 실기기 Scene 전환은 아직 확인하지 않았다.

남은 주요 작업: 컨트롤러 입력, 네트워크 Scene 전환 및 2인 게임 동기화 확인, 각 팀의 게임에 필요한 VR 플레이어·상호작용 구현, 최종 통합 시험.
