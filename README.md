# 세미콜론 PC–Quest 협동 게임 공통 프로젝트

**먼저 [AI_START_HERE.md](AI_START_HERE.md)를 읽으세요.** 팀원과 AI가 같은 구조로 세 게임을 개발하고 나중에 통합하기 위한 Unity 프로젝트입니다.

- Unity Editor: **6000.7.0f1**
- PC: Host, Quest 2: LAN Client, 기본 포트: **UDP 7777**
- 시작 Scene: `Assets/Core/Networking/Bootstrap.unity`
- 예제 Scene: `Assets/Game/Scenes/TestRoom.unity`

Quest APK의 키패드 표시, 손으로 키패드 선택, PC–Quest 연결 성공을 사용자가 확인했습니다. **게임 Scene 전환과 2인 게임 플레이 동기화는 아직 확인되지 않았습니다.** 게임용 VR 이동·잡기·네트워크 리그도 아직 구현되지 않았습니다. 이 구분을 유지하며 개발해 주세요.

Unity Hub에는 이 `UnityProject` 폴더를 추가합니다. 첫 실행 때 Unity가 `Library`를 다시 만들며 패키지를 가져옵니다. **`Semicolon > Build Test Room`은 기존 Scene/Prefab을 다시 생성하므로 새 프로젝트를 열 때 실행하지 마세요.**

문서: [시작](Documentation/GETTING_STARTED.md) · [Quest 접속 화면](Documentation/QUEST_SCREEN.md) · [개발 규칙](Documentation/DEVELOPMENT_GUIDE.md) · [통합 규칙](Documentation/INTEGRATION_GUIDE.md) · [현재 상태](Documentation/STATUS.md)
