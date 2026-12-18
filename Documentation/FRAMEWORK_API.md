# 공통 API와 한계

- `SessionController.StartHost/StartClient/Stop`: UDP 7777 LAN 세션 시작·종료. PC Host, Quest Client 구조다.
- `CoopPlayer`: 기본 네트워크 플레이어. 현재 입력과 이동은 PC 역할만 구현한다. Quest 게임 플레이 리그는 없다.
- `NetworkButton.PressRpc`: 소유권 없이 서버에 버튼 요청. 현재 서버 검사는 연결 여부만 확인하므로 새 게임은 거리·권한·상태 검사를 추가해야 한다.
- `NetworkDoor.Toggle/SetOpen`: 서버에서 문 상태 변경.
- `CoopGameState.Begin/Win/Lose/Restart`: 서버에서 게임 단계 변경. Begin은 2인 접속을 요구한다.

위 코드는 예제와 연결 토대다. PC–Quest 연결 성공은 사용자가 확인했다. 게임 Scene 전환과 2인 동기화 성공은 아직 확인되지 않았다.
