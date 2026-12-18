# 세미콜론 팀 공용 프로젝트 안내

이 파일 하나로 저장소 구조, 담당 범위, 실행 방법, GitHub 공유 절차를 확인할 수 있다. 팀원의 AI도 이 파일과 AI_START_HERE.md, AGENTS.md, Documentation/STATUS.md를 먼저 읽는다.

## 한 저장소, 한 Unity 프로젝트

세 사람은 같은 Unity 프로젝트를 GitHub에서 공유한다. 각자 자기 브랜치와 자기 게임 폴더에서 작업하고 Pull Request로 main에 합친다. Unity Editor는 6000.7.0f1이다. 게임은 PC Host 1명과 Quest Client 1명의 LAN 세션을 사용한다. 기본 포트는 UDP 7777이다.

| 담당 | 게임 | 전용 폴더 | 네임스페이스 | 권장 브랜치 |
|---|---|---|---|---|
| 조장 | PC–VR 협동 점프맵 | Assets/Games/JumpMap | Semicolon.Games.JumpMap | game/jumpmap |
| 팀원 2 | PC–VR 협동 퍼즐 | Assets/Games/Puzzle | Semicolon.Games.Puzzle | game/puzzle |
| 팀원 3 | PC–VR 대결 총 게임 | Assets/Games/Shooter | Semicolon.Games.Shooter | game/shooter |

각 전용 폴더에 Scenes, Scripts, Prefabs, Art가 있다. 게임 콘텐츠는 아직 비어 있다. 기존 Assets/Game/Scenes/TestRoom.unity는 공통 연결과 상호작용을 살펴보는 예제다. Assets/Core는 세 게임이 함께 쓰는 연결 코드다.

    UnityProject/
    ├── Assets/
    │   ├── Core/                    공통 연결·플레이어·UI
    │   ├── Game/                    기존 TestRoom 예제
    │   ├── Games/
    │   │   ├── JumpMap/             조장
    │   │   ├── Puzzle/              팀원 2
    │   │   └── Shooter/             팀원 3
    │   └── Settings/                URP와 Build Profiles
    ├── Packages/                    Unity 패키지 버전
    ├── ProjectSettings/             Unity 프로젝트 설정
    ├── Documentation/               상세 기술 문서
    ├── AI_START_HERE.md             AI 인수인계
    ├── AGENTS.md                    AI 작업 규칙
    └── TEAM_GUIDE.md                이 파일

Library, Temp, Logs, Builds, UserSettings, APK와 로컬 계정 정보는 GitHub에 올리지 않는다. Unity의 모든 .meta 파일은 Scene·Prefab 참조를 유지하는 데 필요하므로 같이 올린다.

## 공통 기능의 현재 범위

Quest APK의 접속 화면, 손 키패드 선택, PC–Quest 연결 성공은 확인되었다. 기본 Bootstrap Scene에 NetworkManager가 한 개 있고 Host 화면에서 현재 LAN IP와 접속 인원을 볼 수 있다. PC용 CoopPlayer의 기본 이동 코드와 TestRoom 예제가 있다.

Quest 게임 플레이용 VR 플레이어, 이동·잡기·사격, 머리·손 네트워크 동기화는 아직 없다. 세 게임이 필요한 기능을 구현해야 한다. 특히 Shooter는 협동 게임과 승리 조건이 다르므로 게임 전용 상태·점수·피격 판정을 Shooter 폴더에 둔다. 접속 세션의 PC Host–Quest Client 역할은 유지한다. 컨트롤러 입력, 게임 Scene 전환, 2인 동기화 성공은 별도 확인이 필요하다.

## 작업 경계와 합치는 규칙

1. 자기 게임의 Scene, Script, Prefab, Art는 자기 전용 폴더에 둔다. 각 폴더의 CHANGELOG.md에 작업 내용과 테스트 결과를 적는다.
2. Assets/Core, Packages, ProjectSettings, Assets/Settings 및 공통 Bootstrap Scene을 바꿔야 하면 조장에게 먼저 변경 이유와 영향을 알리고 별도 Pull Request로 검토한다. 게임 Scene에 두 번째 NetworkManager를 만들지 않는다.
3. NetworkObject가 필요한 Prefab은 공통 NetworkManager의 Prefab 등록을 확인한다. 클라이언트 요청의 거리·권한·승패 판정은 Host에서 검사한다.
4. 새 Scene을 Build Profiles에 추가하고 Bootstrap을 첫 Scene으로 유지한다. 두 명이 연결되면 PC Host 화면의 Scene 칸에 Scene 이름을 넣고 Load Scene을 누른다. Scene 이름이 빌드 목록에 없으면 Console에 경고가 남는다.
5. 같은 Unity Scene이나 공통 설정을 두 사람이 동시에 수정하면 충돌 해결이 어렵다. 게임별 Scene은 자기 폴더에 따로 만들고, 공통 파일 변경은 담당자와 조율한다.
6. Semicolon > Build Test Room은 Bootstrap, TestRoom, CoopPlayer Prefab과 빌드 Scene 목록을 다시 만든다. 팀 작업 중 실행하지 않는다.
7. Pull Request에는 변경 파일, 추가 패키지/설정, 새 Scene/Prefab, Editor 컴파일 결과, PC와 Quest에서 직접 확인한 범위를 적는다. 확인하지 않은 기능은 미확인으로 남긴다.

## 각 팀원의 시작 순서

1. GitHub 초대를 수락하고 저장소를 영문 경로의 동기화되지 않는 로컬 폴더에 Clone한다. Unity가 생성하는 Library 캐시를 클라우드 동기화 폴더에 두지 않는다.
2. Unity Hub에 Clone한 UnityProject 폴더를 추가하고 Editor 6000.7.0f1로 연다. Quest 빌드 담당자는 Android Build Support, SDK/NDK, OpenJDK도 설치한다.
3. 첫 에셋 가져오기가 끝나면 Console 오류를 확인한다. Bootstrap Scene을 열어 PC Host를 시험한다.
4. 자기 브랜치를 만들고 자기 게임 폴더에서 Scene과 코드를 만든다. .meta 파일도 커밋한다.
5. 작업을 Push하고 Pull Request를 main으로 보낸다. 조장이 검토한 뒤 합친다. 합친 후 각 팀원은 main의 최신 변경을 자기 브랜치에 가져온다.

## 조장이 GitHub 저장소를 만드는 순서

공유용 UnityProject 폴더가 저장소의 최상위 폴더다. 원본 작업 폴더 전체나 TeamShare의 상위 폴더를 게시하지 않는다. 공유용 폴더에는 필요한 Assets, Packages, ProjectSettings와 문서만 있다.

1. GitHub 웹사이트에서 New repository를 열고 예를 들어 semicolon-vr 이름의 비공개 저장소를 만든다. 이미 로컬 파일이 있으므로 웹에서 README, .gitignore, License 초기화는 선택하지 않는다.
2. 공유용 UnityProject 폴더에서 다음 명령을 실행한다. 이 폴더에 준비된 main 커밋이 있을 때는 remote 연결과 push만 하면 된다.

        git remote add origin https://github.com/내계정/semicolon-vr.git
        git push -u origin main

3. GitHub의 해당 저장소에서 Settings > Collaborators > Add people로 팀원 두 명의 GitHub 계정을 초대한다. 팀원이 초대를 수락해야 Clone과 Push가 가능하다.
4. 팀원에게 저장소 링크와 담당 폴더를 전달한다. 각자 game/jumpmap, game/puzzle, game/shooter 브랜치에서 작업하고 Pull Request로 합친다.
5. 비공개 GitHub Free 저장소에서는 브랜치 보호 기능을 사용할 수 없는 경우가 있다. 이 경우에도 main 직접 수정 대신 Pull Request로 검토하는 팀 규칙을 지킨다.

GitHub 공식 안내: [기존 프로젝트 게시](https://docs.github.com/en/desktop/adding-and-cloning-repositories/adding-an-existing-project-to-github-using-github-desktop?platform=mac), [새 저장소 만들기](https://docs.github.com/en/repositories/creating-and-managing-repositories/creating-a-new-repository), [협업자 초대](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/repository-access-and-collaboration/inviting-collaborators-to-a-personal-repository), [브랜치 보호 제공 범위](https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-protected-branches/about-protected-branches).

## 현재 검증 범위

2026-12-18 기준으로 폴더와 문서를 공유 구조로 정리했다. Quest 손 입력과 PC–Quest 연결은 사용자가 확인했다. 새 게임 폴더는 빈 작업 공간이며, 새 Scene 선택 UI는 Unity 6000.7.0f1 배치 컴파일에 성공했다. 화면 조작과 세 게임의 Scene 전환·게임 동기화는 아직 확인되지 않았다. 최신 기록은 Documentation/STATUS.md를 따른다.
