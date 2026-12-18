# 현재 상태 (2026-12-18)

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
