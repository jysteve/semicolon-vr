# Quest 접속 화면

Android/Quest의 Bootstrap Scene을 실행하면 처음 바라보는 방향 약 1.7m 앞에 3D 접속 패널이 생성된다. 그 위치는 공간에 고정된다. 숫자와 `.`으로 PC의 현재 LAN IPv4를 입력하고 **CONNECT**를 누른다. `<`는 한 글자 삭제, **STOP**은 연결 종료다. 기본 포트는 UDP 7777이다.

손 조준 후 엄지·검지 집기, 또는 컨트롤러 조준 후 트리거 입력을 처리하는 코드가 있다. APK를 Quest 2에 설치해 키패드가 표시되는 것은 확인했다. **손으로 키패드를 선택하고 PC–Quest에 연결하는 것은 사용자가 확인했다.** 컨트롤러 선택, 게임 Scene 전환, 2인 게임 동기화는 아직 미확인이다.

## Editor 화면 미리보기

1. Bootstrap Scene의 Hierarchy에서 NetworkManager를 선택한다.
2. Inspector의 Quest Connection Panel에서 `Preview In Editor`를 켠다.
3. Play 후 Game 창을 클릭한다. 마우스로 키를 누르고 방향키로 가상 시점을 돌린다. W/A/S/D 이동, Q/E 높이 조절도 가능하다.
4. 끝나면 `Preview In Editor`를 다시 끈다.

미리보기는 Quest 손 추적을 재현하지 않는다.

## 실기기 연결 시험

1. Quest와 PC를 같은 LAN에 연결한다. Quest 개발자 모드와 USB 디버깅을 허용한다.
2. [BUILD_GUIDE.md](BUILD_GUIDE.md)에 따라 APK를 빌드·설치·실행한다.
3. PC의 Unity Editor에서 Bootstrap Scene을 Play하고 **Start PC Host**를 누른다.
4. 화면의 **Host IP**를 Quest 패널에 입력해 **CONNECT**를 누른다. 플레이어 수가 2로 바뀌는지 확인한다.
5. Host의 Scene 칸에 TestRoom 또는 등록한 게임 Scene 이름을 입력하고 **Load Scene**을 눌러 양쪽 전환과 동기화를 확인한다.

어느 단계가 실패했는지 기록하고 Console 및 Quest 로그를 확인한다. 사용자 확인 범위는 손 키패드 입력과 PC–Quest 연결까지다.
