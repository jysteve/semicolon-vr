# 게임별 변경 기록 양식

- 담당 게임 / 네임스페이스:
- 시작 템플릿 버전 / 첫 Git 커밋(사용한다면):
- Scene 경로 및 Build Profiles 등록 여부:
- 추가 Network Prefab과 등록 위치:
- 추가 패키지와 정확한 버전:
- 변경한 ProjectSettings 항목과 값:
- 추가 Input Action, Tag, Layer:
- Core 변경 내용과 통합 영향:
- PC Editor에서 직접 확인한 기능:
- Quest에서 직접 확인한 기능:
- 미확인 기능 및 재현 가능한 오류:

## BattleArena 프로토타입 변경 (2026-12-22)

- 담당 게임 / 네임스페이스: BattleArena 테스트. 기존 플레이어 스크립트는 전역 네임스페이스 사용.
- Scene 경로: `Assets/Game/Scenes/BattleArena.unity` (Editor Build Settings에 등록, Bootstrap은 첫 Scene 유지).
- 맵: 플레이 영역 36 x 26m 유지. PC 기본 캡슐 높이보다 높은 2.36m 엄폐물 8개(그중 2개는 90도 회전)와 중앙 엄폐물 3개, 500 x 500m 밝은 흰색 바깥 데크, 민트색 포인트, 계단식 외곽, 부유 큐브·구체, 안개 조명.
- 중앙 비콘과 상단 캡에 BoxCollider를 유지해 플레이어 및 투사체 충돌이 일어나도록 수정.
- 엄폐물 높이 2.36m, 중앙 엄폐물 3개 추가. 흰색 배경 데크는 500 x 500m 렌더 전용(플레이 영역과 충돌 경계는 36 x 26m 유지).
- `PCPlayerController`: C키 누르는 동안 캡슐과 카메라를 낮추고 이동 속도를 3m/s로 제한. 마우스 감도를 0.12로 낮춤.
- `BattleArenaHud`: 양쪽 체력바, 라운드 점수, 빈 원형 아이템 슬롯과 역할별 쿨타임 HUD를 런타임 생성. PC 대쉬 쿨타임을 읽고, VR 오른쪽 트리거 공격과 1.5배 공격속도 쿨타임을 표시. 라운드·아이템 수집 및 VR 체력 gameplay 데이터는 아직 미구현이며 표시값은 기본값.
- HUD MonoScript의 GUID를 Scene 참조와 맞춰 Missing Script를 방지. 실제 PC·Quest HUD 표시 및 라운드/아이템/VR 체력 연동은 미검증.
- PC 피격 판정: `PCHealth`가 CharacterController 크기에 맞춘 Trigger Capsule을 준비하고, `VRCombatTester`의 스윕 판정이 Trigger를 포함해 가장 가까운 충돌체를 검사하도록 수정.
- 패키지 / ProjectSettings / Core 변경: 없음.
- 검증: Unity Editor에서 `BattleArena`를 열고 생성 메뉴로 Scene을 저장한 뒤 배치를 확인. Play 모드, PC–Quest 피격 판정, 네트워크 동기화는 미확인.
