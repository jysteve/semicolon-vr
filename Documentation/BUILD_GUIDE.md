# 빌드 가이드

## Quest 접속 화면

1. Unity 6000.7.0f1에 Android Build Support, SDK/NDK, OpenJDK를 설치한다.
2. [OPENXR_SETUP.md](OPENXR_SETUP.md)의 Android OpenXR 설정을 확인한다.
3. File > Build Profiles에서 `Assets/Settings/Build Profiles/Meta Quest.asset` 프로필을 선택한다. Bootstrap이 첫 Scene이고 TestRoom이 다음 Scene인지 확인한다.
4. Android ARM64/IL2CPP APK를 빌드한다. 원본 작업본의 `Builds/QuestTest.apk` 빌드는 성공했고 Quest 2 설치·접속 키패드 표시를 확인했다.
5. 개발자 모드와 USB 디버깅이 허용된 Quest를 연결했다면 프로젝트의 `Tools/install-quest.sh`를 사용할 수 있다. 이 스크립트는 프로젝트의 `Builds/QuestTest.apk`를 기대한다. 공유본에는 APK가 없으므로 먼저 빌드한다.

기존 `Builds/QuestTest.apk`는 이전 코드로 만든 파일일 수 있다. Quest 맵 선택과 손 다리 기능을 시험할 때는 Unity 메뉴 **Semicolon > Build Quest JumpMap APK**로 `Builds/QuestJumpMap.apk`를 새로 빌드하고 설치한다. Quest 게임 플레이용 독립 이동·잡기는 아직 없다.

## PC 호스트

현재 확인된 실행 방법은 Unity Editor에서 Bootstrap Scene을 열고 Play > Start PC Host를 누르는 것이다. macOS/Windows 독립 앱은 아직 빌드·검증하지 않았다. 독립 앱을 빌드할 때도 Bootstrap을 첫 Scene으로 유지한다. Quest와 같은 LAN에서 UDP 7777 통신이 가능해야 한다.
