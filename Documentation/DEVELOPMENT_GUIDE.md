# 팀원 개발 가이드

[TEAM_GUIDE.md](../TEAM_GUIDE.md)를 먼저 읽는다. 모두 한 GitHub 저장소의 한 Unity 프로젝트를 사용한다. 각자 game/jumpmap, game/puzzle, game/shooter 브랜치에서 지정된 Assets/Games 폴더를 개발하고 Pull Request로 main에 합친다.

Assets/Core의 Bootstrap Scene과 NetworkManager는 한 벌이다. 게임별 Scene에 복제하지 않는다. 새 네트워크 Prefab은 NetworkObject를 붙이고 공통 등록 목록을 확인한다. 클라이언트 요청은 Host에서 거리·권한·게임 진행 상태를 재검사한다.

자기 게임 폴더의 CHANGELOG.md에 추가 Scene/Prefab, 패키지·설정 요청, Editor·PC·Quest에서 직접 확인한 기능과 미확인 기능을 적는다. 새 Scene을 Build Profiles에 등록한다. 현재 Quest 게임 플레이용 리그, 이동·잡기·사격과 머리·손 동기화는 아직 제공되지 않는다.
