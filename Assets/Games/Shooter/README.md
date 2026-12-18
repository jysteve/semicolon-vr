# PC–VR 대결 총 게임

담당자는 이 폴더 안에서만 게임 Scene, Script, Prefab, Art를 만든다. C# 네임스페이스는 Semicolon.Games.Shooter를 사용한다. 게임 Scene은 Scenes 안에 만든 뒤 Build Profiles에 추가하고, PC Host의 Scene 입력 칸에 Scene 이름을 넣어 시험한다.

공통 연결 코드는 Assets/Core에 한 벌만 둔다. Bootstrap Scene과 NetworkManager를 복제하지 않는다. 새 네트워크 Prefab을 만들면 NetworkObject와 등록 목록을 확인한다. 공통 설정 변경이 필요하면 Pull Request에서 조장과 상의한다.

이 폴더는 작업 공간이며 게임 콘텐츠는 아직 없다. 진행 기록은 이 폴더의 CHANGELOG.md에 작성한다.
