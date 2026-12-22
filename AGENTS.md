# 개발 규칙

- 이 프로젝트에서 작업을 시작하는 AI는 먼저 `AI_START_HERE.md`, `Documentation/STATUS.md`, `Documentation/INTEGRATION_GUIDE.md`를 읽고 현재 구현과 미검증 항목을 구분한다.
- `Semicolon > Build Test Room`은 기존 Scene과 Prefab을 다시 생성한다. 사용자의 명시적 요청 없이 실행하지 않는다.
- `Assets/Core`는 공통 코드, `Assets/Game`은 개별 게임 코드다. Core가 Game에 의존하지 않게 한다.
- 공통 코드 수정은 조장과 공유하고 변경 내용을 문서화한다.
- 네트워크 상태는 호스트에서 판정한다. 클라이언트 RPC는 서버에서 권한·거리 검사를 한다.
- 패키지 버전, Editor 버전, `.meta` 파일을 함께 관리한다.
- 새 Scene과 Prefab은 실제 에디터에서 열고 Console 오류를 확인한다.
- 검증하지 않은 Quest 기능이나 빌드를 완료로 표시하지 않는다.
- 비밀키, 개인 계정 정보, Library/Temp/Build 결과물은 커밋하지 않는다.
- 공통 NetworkManager는 Bootstrap Scene에 한 번만 둔다. 게임별 Scene에 복제하지 않는다.
- Git을 사용하는 팀은 첫 커밋을 기록하고 `Documentation/GAME_CHANGES.md`에 패키지·설정 차이를 적는다.
- 게임별 네임스페이스를 분리하고 `.meta`를 함께 이동해 Unity GUID 참조를 지킨다.
