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
- Core 변경: Bootstrap의 SessionHud에 2인 연결 후 Host가 Network SceneManager로 BattleArena를 여는 항목 추가. 기존 TestRoom 항목 유지.
- 맵: 플레이 영역 36 x 26m 유지. PC 기본 캡슐 높이보다 높은 2.36m 엄폐물 8개(그중 2개는 90도 회전)와 중앙 엄폐물 3개, 500 x 500m 밝은 흰색 바깥 데크, 민트색 포인트, 계단식 외곽, 부유 큐브·구체, 안개 조명.
- 중앙 비콘과 상단 캡에 BoxCollider를 유지해 플레이어 및 투사체 충돌이 일어나도록 수정.
- 엄폐물 높이 2.36m, 중앙 엄폐물 3개 추가. 흰색 배경 데크는 500 x 500m 렌더 전용(플레이 영역과 충돌 경계는 36 x 26m 유지).
- `PCPlayerController`: C키 누르는 동안 캡슐과 카메라를 낮추고 이동 속도를 3m/s로 제한. 마우스 감도를 0.12로 낮춤.
- `BattleArenaHud`: 대전 HUD 프레임, 양쪽 실제 체력바와 피해 잔상 애니메이션, 작은 라운드 점수 및 승리 원 3개, 플레이어별 원형 아이템 슬롯 3개, 역할별 쿨타임 HUD를 런타임 생성. 바는 fill 영역의 실제 폭을 애니메이션하며 PC 대쉬 쿨타임을 읽고 VR 오른쪽 트리거 공격 쿨타임을 표시. 한쪽 체력이 0이 되면 승/패 문구와 승자 원을 점등.
- 기본 PC 대쉬 쿨타임 3초. VR 기본 공격이 PC에 적중하면 PC 체력 25 감소. 투사체가 엄폐물/바닥에 맞거나 경기장 경계 밖으로 나가면 VR 체력 10 감소. VR 체력은 100에서 시작. 다음 라운드는 4초 뒤 양쪽 체력 회복 및 스폰 재배치로 시작하며, 3점 승리 시 각 역할 화면에 최종 승패를 표시.
- 맵에 발광 사이버 간판과 네온 인레이 추가.
- HUD MonoScript의 GUID를 Scene 참조와 맞춰 Missing Script를 방지. PC·Quest 실기기 렌더링 및 호스트 권한 동기화는 미검증. 라운드 점수는 Scene-local prototype이며, 아이템 효과/선택과 네트워크 동기화는 미구현.
- PC 피격 판정: `PCHealth`가 CharacterController 크기에 맞춘 Trigger Capsule을 준비하고, `VRCombatTester`의 스윕 판정이 Trigger를 포함해 가장 가까운 충돌체를 검사하도록 수정.
- 패키지 / ProjectSettings / Core 변경: 없음.
- 검증: Unity Editor에서 `BattleArena`를 열고 생성 메뉴로 Scene을 저장한 뒤 배치를 확인. Play 모드, PC–Quest 피격 판정, 네트워크 동기화는 미확인.
- 아이템 선택 프로토타입: PC/VR 역할별 10개 카탈로그, 미보유 후보 3개 무작위 제시, 30초 선택 제한과 자동 선택, 최대 2개 보유 및 중복 방지. 대쉬 팩과 반응형 코어는 서로 동시에 제안·보유하지 않도록 처리.
- 아이템 효과: PC 피해 감소, 최대 체력, 대쉬/웅크림/좌우 이동, 접근 경고, 라운드당 2회 보호막, 첫 피격 시 VR 피해. VR 피해량, 속도, PC 전용 확대 피격 반경, 쿨타임, 조준 안정화, 0.5초 유도, 빗나간 피해 보정을 전투 처리에 연결. 방어막이 탄을 막으면 VR은 빗나감 페널티를 받음.
- 아이템 검증: `Assembly-CSharp.csproj` 빌드 오류 0개. Unity Play 모드에서 각 아이템의 실제 동작과 PC–Quest 간 선택 동기화는 미검증.
- 아이템 검증 보강: PC 역할은 `F1`로 VR 테스트 HUD를 전환 가능. 선택된 아이템은 양 역할 슬롯에 상징으로 표시되며, 패자/승자에게 각각 선택/상대 선택 결과 문구를 보여줌. 카탈로그 10개씩 및 효과 연결 정적 검사 통과. 실제 Play 모드 발동 및 Quest 연동은 여전히 미검증.

## BattleArena 네트워크 동기화 (2026-12-23)

- `Assets/Game/Scenes/BattleArena.unity`의 `ArenaBlockout` scene object에 `NetworkObject`와 `BattleArenaNetworkSession`을 붙였다. Bootstrap의 기존 `NetworkManager` 및 Host `Load Battle Arena` 경로를 사용하며 Core와 패키지 설정은 바꾸지 않았다.
- Host 권한: PC 위치, VR 위치/포즈 검증, 투사체 발사 속도·충돌·피해, 체력, 라운드 점수와 결과를 Host에서 판정한다. 클라이언트가 보낸 피해·속도 값은 사용하지 않고 Host 보유 아이템으로 다시 계산한다.
- 동기화: PC 캐릭터의 위치·회전, VR 리그 위치·회전과 머리/양손 포즈, 양쪽 체력, PC 최대 체력, 라운드 승수, 아이템 후보 3개 및 패자 선택 결과를 복제한다. 발사 요청의 서버 쿨타임, 범위·방향 검사를 적용한다. 투사체 확대 아이템은 PC 히트박스에만 적용하고 엄폐 충돌 반경은 기본값으로 둔다. 서버가 충돌/피해를 처리하고 장식용 투사체는 양쪽 화면에서 보이게 복제한다.
- Quest 입력: 라운드 사이 VR 패자는 오른쪽 컨트롤러 스틱 좌우로 후보를 바꾸고 오른쪽 트리거로 선택한다. VR 없는 PC 테스트에서는 VR 클라이언트가 방향키/A·D 후 Enter로 선택할 수 있다.
- Quest 클라이언트 역할은 기존 SessionController의 `VR` 승인에 따른다. PC Host / PC 테스트 클라이언트(키보드 VR 시뮬레이터)를 사용할 수 있도록 `VRCombatTester`의 키보드 테스트를 유지했다. Quest OpenXR의 머리·손 포즈는 로컬 리그에서 읽어 서버로 전송한다.
- 검증: Unity 6000.7.0f1 에디터에서 스크립트 가져오기/컴파일 확인(컴파일 오류 0, 경고 6) 및 `Assembly-CSharp.csproj` 빌드 확인(오류 0, 경고 7). Battle Arena 메뉴로 Scene을 다시 저장했고, Scene YAML에서 `NetworkObject`와 `BattleArenaNetworkSession` 참조를 확인했다. PC 두 인스턴스 LAN, Quest LAN, 컨트롤러, 지연/패킷 손실, 전체 라운드 플레이는 이 환경에서 실기기 검증하지 않았다.
- 남은 기기 검증: PC에서 Host 시작 → 다른 PC 빌드에서 `Connect Client`(로컬 simulator 테스트) 또는 Quest 앱에서 PC Host IP와 UDP 7777로 접속 → Host가 BattleArena Scene을 연 뒤 이동, VR pose, 발사/피격, 아이템, 라운드 결과를 양쪽 화면에서 확인한다. `SessionHud`는 Bootstrap에만 두며 게임 Scene에 NetworkManager를 추가하지 않는다.

## BattleArena 연출 개편 (2026-12-23)

- 라운드 점수 아래에 2분 제한시간을 표시한다. 각 라운드 시작 시 120초로 초기화하고 종료 후에는 멈춘다. 시간이 다 될 때 양쪽이 살아 있으면 VR을 패배 처리하여 기존 점수·아이템 선택·3승 종료 흐름으로 진행한다. 온라인 제한시간과 판정은 호스트가 관리하며 남은 시간을 복제한다. 실제 PC–Quest 동시 플레이에서의 타이머 표시는 미검증이다.

- `BattleArena.unity`에 `ArenaStage` 외형을 메시 에셋으로 굽고 저장했다. 이제 편집 모드 Scene 뷰에서도 사이버 경기장을 확인할 수 있고, 실행할 때 저장된 메시를 재사용한다. Unity 메뉴 `Semicolon > Battle Arena > Clear Design Preview`로 미리보기를 지우고 `Bake Design Into Scene`으로 다시 생성한다. 이 메뉴는 `Build Test Room`과 별개이며 36 × 26m 경기장, 500 × 500m 데크, 엄폐물 및 경계 Collider는 유지한다.
- 굽힌 메시와 마감 재질은 `Assets/Game/Generated/ArenaPreview`에 저장했다. `.meta` GUID를 함께 유지한다.
- `ArenaMesh`가 장갑판, 바닥, 관중석과 도시를 정점 색상의 메시로 묶는다. 전용 URP 셰이더와 그림·음원은 `Assets/Game/Resources/ApexArena`에 있다. 공통 Core, 프로젝트 설정과 패키지 버전은 변경하지 않았다.
- PC의 Vector는 흰색과 시안 바이저, VR의 Bastion은 보라색 중장갑과 주황색 렌즈로 구분한다. 보행 속도로 팔·다리를 움직이고 VR의 양팔은 손 위치를 따른다. 플레이어는 첫 라운드에도 서로 마주 본다. PC 카메라 높이를 CharacterController 중심 기준으로 환산했다.
- HUD에 캐릭터 초상화, 체력 잔상, 3승 표시, 장비 2칸, 역할별 재사용 대기시간이 표시된다. 장비 20종은 선택 화면과 보유 칸에 같은 그림을 쓴다. 라운드 결과 1.35초 후에 선택 시간 30초가 시작되고 결정 후 3초 동안 고른 장비를 강조한다. 네트워크 점수는 기존 호스트 판정을 표시한다.
- 단독 실행에서 자동 역할인 경우 F1 키로 PC와 VR 카메라 및 HUD를 바꾼다. VR 시뮬레이터는 IJKL 이동, U/O 회전, T 발사, 좌우 방향키와 Enter로 선택한다. XR에서는 머리 앞의 월드 공간 Canvas를 사용한다.
- 새 음악 `Overtime.wav`는 148 BPM, 32마디, 약 51.9초인 스테레오 루프다. `BattleArenaAudio.backgroundMusic`을 지정하면 그 클립이 우선한다. 발사, 충돌, 빗나감, 대시, 점프, 장비 확정, 승리, 패배 소리 8종을 별도 WAV로 만들었다. 재생용 AudioSource 12개를 순환 사용하며 결과 표시 시 배경음을 잠시 줄인다.
- Quest 착용 시 가독성, 시야와 손 추적, PC–Quest 동시 플레이, 기기별 성능 및 실제 음량은 미검증이다.
- `Assembly-CSharp.csproj` 컴파일 오류 0개, 경고 7개. 별도 복사본에서 Unity 6000.7.0f1 편집기와 Direct3D 11로 아래 장면을 렌더링해 확인했다. 촬영용으로 카메라, 캐릭터 위치, 체력과 결과 상태를 설정했으며 실제 매치 플레이 기록은 아니다.

[경기장](ApexCourt.png) · [캐릭터](ApexRivals.png) · [HUD](ApexView.png) · [라운드 종료](ApexResult.png) · [장비 선택](ApexGear.png)

## Quest에서 이전 화면이 표시되는 문제 점검
- 현재 작업 프로젝트와 별도 Git 저장소 `semicolon-vr`의 게임 파일 3개를 동기화했다. 차이는 PC 기본 속도와 투사체 속도였으며, 이것을 이전 맵 표시의 원인으로 단정하지 않는다.
- Core 변경(조장 공유 대상): SemicolonQuestBuild에 `Semicolon > Battle Arena > Build Quest APK` 메뉴 추가. Bootstrap과 BattleArena를 명시적으로 포함해 Builds/BattleArenaQuest.apk를 생성한다. 기존 TestRoom 생성 메뉴는 실행하지 않았다.
- PC는 Bootstrap에서 Start PC Host, Quest는 PC의 LAN IP로 접속, 2인 연결 후 PC에서 Load Battle Arena를 선택한다.
- Git 브랜치를 바꾸거나 PC 파일을 수정해도 설치된 Quest APK는 갱신되지 않는다. 위 APK를 다시 설치해야 한다.
- 점검 당시 ADB 연결 기기 없음. 새 APK 빌드, 설치, 실제 Quest 씬 전환은 미검증이다. 패키지/Editor 버전 변경 없음.

## 최신 Quest APK 빌드 결과 (2026-12-23)
- 현재 작업본을 영문 임시 경로에서 Unity 6000.7.0f1 Android ARM64/IL2CPP로 빌드 성공. Bootstrap과 BattleArena 포함.
- 산출물: Builds/BattleArenaQuest.apk (빌드 결과물은 커밋하지 않음).
- 설치 시 ADB가 unauthorized를 반환해 기기 내 USB 디버깅 재허용 필요. 설치 및 실제 Quest 실행/대전은 미확인.
