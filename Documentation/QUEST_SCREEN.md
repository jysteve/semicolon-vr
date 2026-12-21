# Quest 접속 화면

Android/Quest의 Bootstrap Scene을 실행하면 시선 앞 약 1.35m에 3D 접속 패널이 표시되고 그 월드 위치에 고정된다. 숫자와 `.`으로 PC의 현재 LAN IPv4를 입력하고 **CONNECT**를 누른다. `<`는 한 글자 삭제, **STOP**은 연결 종료다. 기본 포트는 UDP 7777이다. 맵 선택 및 게임 메뉴는 시선 앞에 고정되어 머리의 위아래 회전을 따라가며, 맵 오브젝트에 가려지지 않는다.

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
6. 게임 중 왼손의 Quest 메뉴 집기 제스처 또는 왼쪽 컨트롤러 메뉴 버튼으로 옵션을 연다. 화면의 **MENU** 버튼도 사용할 수 있다. **RESUME**은 닫기, **MAP SELECT**는 맵 선택 화면으로 돌아가기, **RESTART**는 점프맵 다시 시작이다.

어느 단계가 실패했는지 기록하고 Console 및 Quest 로그를 확인한다. 새 APK의 왼손 메뉴 제스처와 2인 Scene 전환은 실기기 검증 대기 중이다.
