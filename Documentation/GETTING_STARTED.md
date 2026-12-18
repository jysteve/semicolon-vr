# 시작 가이드

1. 압축을 영문·숫자 경로에 풀고 Unity Hub에 `UnityProject` 폴더를 추가한다.
2. Unity Editor **6000.7.0f1**로 연다. 첫 실행의 패키지 다운로드와 `Library` 생성이 끝날 때까지 기다린다.
3. Console의 컴파일 오류를 확인하고 `Assets/Core/Networking/Bootstrap.unity`를 연다.
4. Play를 누르고 Game 창의 **Start PC Host**를 누른다. Host IP와 플레이어 수가 표시된다.
5. Quest 연결 시험은 [QUEST_SCREEN.md](QUEST_SCREEN.md)를 따른다. 두 명이 연결되면 호스트의 Scene 칸에 TestRoom 또는 빌드 목록의 자기 게임 Scene 이름을 입력하고 **Load Scene**을 눌러 전환을 확인한다.

`Semicolon > Build Test Room`은 Bootstrap, TestRoom, CoopPlayer Prefab을 다시 생성해 기존 작업을 덮어쓸 수 있다. 프로젝트를 여는 절차에 포함하지 않는다.

세 팀은 [TEAM_GUIDE.md](../TEAM_GUIDE.md)의 전용 폴더에서 작업한다. TestRoom의 PC 조작 코드는 WASD 이동, 마우스 시점, Space 점프, E 상호작용을 사용한다. Quest의 게임 플레이용 이동·잡기는 아직 구현되지 않았다. PC–Quest 접속 성공은 사용자가 확인했다. Scene 전환과 2인 동기화는 아직 확인되지 않았다.
