# JumpMap 작업 기록

## 2026-12-18: PC–VR 협동 다리 첫 버전

- Scene: `Assets/Games/JumpMap/Scenes/JumpMap.unity`
- 네트워크: Scene에 배치한 `NetworkObject` 하나가 다리의 X 위치와 완료 상태를 동기화한다. 새 네트워크 Prefab 등록은 필요 없다.
- 조작: Quest 컨트롤러가 다리 Collider를 가리킨 상태에서 트리거를 누르고 손을 옆으로 움직인다. PC는 기존 `CoopPlayer` 이동과 점프로 건넌다.
- PC가 낙하하면 시작점으로 되돌아온다.
- 다리가 비켜 있을 때 PC가 우회하지 못하도록 섬 사이를 5m로 벌리고 다리의 대기 위치를 섬 밖으로 옮겼다.
- 호스트 판정: VR 클라이언트의 요청만 받고, 다리 위치 범위를 검사하며 이동 속도를 제한한다. PC 플레이어가 결승 구역에 들어왔을 때만 완료한다.
- 공통 변경: 없음. 빌드 Scene 목록에 `JumpMap`을 추가했다. 패키지 변경 없음.
- 검증: Unity 6000.7.0f1 배치 컴파일과 Scene 생성 성공. Scene과 세 Material의 `.meta` 파일 생성 및 Build Settings 등록 확인. PC Editor 플레이와 Quest 실기기 플레이는 아직 실행하지 않았다.
- 미확인: Quest 2 컨트롤러 실기기 입력, PC–Quest 2인 동기화, PC 결승 실제 플레이. PC 캐릭터의 낙하 후 재시작은 아직 없다.
