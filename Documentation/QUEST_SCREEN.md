# Quest 접속 화면

Android/Quest의 접속 키패드, 맵 선택 화면, 게임 메뉴는 모두 Quest 카메라 앞 약 1.35m에 고정된다. 고개를 돌리거나 맵에 들어갔다 나오더라도 현재 화면을 따라간다. 숫자와 `.`으로 PC의 현재 LAN IPv4를 입력하고 **CONNECT**를 누른다. `<`는 한 글자 삭제, **STOP**은 연결 종료다. 기본 포트는 UDP 7777이다.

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
5. Quest에 나타나는 맵 선택 패널에서 **JUMP MAP** 또는 **TEST ROOM**을 손으로 집어 선택한다. 호스트가 Scene 이름과 연결된 사용자를 검사한 뒤 양쪽 Scene을 전환한다. PC 화면의 `Scene` 표시로 전환을 확인한다.
6. 게임 중 왼손 손바닥을 자신에게 향한 채 검지와 엄지를 집거나 왼쪽 컨트롤러의 메뉴 버튼으로 옵션을 열고 닫는다. **RESUME**은 닫기, **MAP SELECT**는 맵 선택 화면으로 돌아가기, **RESTART**는 양쪽 플레이어가 현재 게임을 다시 로드하는 기능이다. 옵션 선택은 손 조준·집기 또는 컨트롤러 조준·트리거로 수행할 수 있다. 일반 핀치 선택은 조준 방향을 유지하고 손가락의 관절을 시각적으로 표시한다.

장면 전환, 헤드셋 재착용, 앱 복귀 시 OpenXR 손 추적 장치를 다시 확인한다. Unity Editor의 로컬 호스트에서 JumpMap 재로드 완료를 확인했다. Quest의 왼쪽 컨트롤러 메뉴 입력과 손 추적 복구, 두 명의 동시 재시작은 실기기 검증이 필요하다.
