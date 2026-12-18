# Quest 2 OpenXR 설정

프로젝트는 Unity 6000.7.0f1, OpenXR 1.19.0, XR Hands 1.7.2를 사용한다. Android OpenXR 로더와 자동 시작, Meta Quest Support, Oculus Touch Controller Profile, Hand Tracking Subsystem, Meta Hand Tracking Aim을 설정했다.

1. Unity에서 File > Build Profiles의 Meta Quest 프로필을 선택한다.
2. Edit > Project Settings > XR Plug-in Management의 Android 탭에서 OpenXR을 확인한다.
3. OpenXR의 Android 기능 목록에서 위 Quest·컨트롤러·손 추적 기능을 확인한다.
4. Project Validation의 Android 오류를 확인하고 필요한 설정을 해결한다.
5. 설정이 손상되었을 때만 `Semicolon > Configure Quest OpenXR` 메뉴를 사용하고 변경된 설정을 검토한다.

원본 APK는 빌드·Quest 2 실행·키패드 표시를 확인했고, 사용자가 손 키패드 입력과 PC–Quest 연결 성공을 확인했다. 컨트롤러 버튼 선택은 아직 미확인이다. Quest의 게임 플레이용 XR 리그는 별도 개발이 필요하다.
