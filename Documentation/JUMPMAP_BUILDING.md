# 점프맵 탑 제작 안내

현재 `Assets/Games/JumpMap/Scenes/JumpMap.unity`에는 시험용 두 섬만 있다. 탑의 층과 구간 조각은 아직 만들지 않았다. 아래 순서로 직접 제작하면 PC가 구간 입구를 지날 때 VR 관찰 위치가 바뀌도록 연결할 수 있다.

1. Unity의 Project 창에서 `Assets/Games/JumpMap/Scenes/JumpMap.unity`를 복제해 백업을 만든다. 실제 작업은 **원본 `JumpMap.unity`**를 열어 진행한다. Quest의 `JUMP MAP` 버튼은 이 원본 Scene을 로드한다. `Semicolon > Build Jump Map`은 기존 점프맵 Scene을 재생성하므로 맵 편집 후 실행하지 않는다.
2. 탑의 바닥, 벽, 계단, 난간을 구간별 부모 GameObject 아래에 만든다. PC가 밟거나 부딪히는 표면에는 `BoxCollider` 또는 알맞은 Collider를 붙인다. 바닥 Collider의 `Is Trigger`는 끈다.
3. 구간마다 입구에 빈 GameObject를 만들고 `BoxCollider`의 `Is Trigger`를 켠다. PC 캐릭터가 통과할 만큼 입구 폭과 높이를 준다. 여기에 `JumpMapSection` 컴포넌트를 붙인다.
4. `Section Index`에는 0, 1, 2…처럼 **서로 다른 번호**를 입력한다. `Map`에는 Scene의 `JumpMapState`에 붙은 `JumpMapBridge`를 연결한다.
5. 같은 구간에 빈 GameObject `VR Station`을 만든다. VR 사용자가 맵을 관찰할 **리그 원점**에 배치하고, 파란색 Z 화살표가 도울 구간을 향하게 돌린다. `JumpMapSection`의 `Vr Station`에 연결한다. Quest 사용자의 실제 머리 높이는 리그 원점에 더해진다.
6. 손으로 길을 만들 위치에 빈 GameObject `Hand Target`을 놓는다. 이 위치는 손 발판 **중심 높이**다. 위쪽 표면은 중심보다 약 0.125m 높다. Z 화살표는 길의 앞쪽, X 화살표는 좌우를 향하게 한다. `Hand Target`에 연결한다. `Hand Area Half Size`는 손이 놓일 좌우·앞뒤 범위를 미터 단위로, `Hand Motion Scale`은 실제 손 이동의 가상 공간 배율로 조정한다.
7. 구간마다 PC가 손 발판이나 다리를 기다릴 수 있는 안전한 바닥을 둔다. VR 위치가 바뀌는 순간 PC가 손 발판 위에 있으면 전환을 미루므로, 입구 트리거 뒤에는 손 발판에서 내려올 자리가 필요하다.
8. 맵 전체를 완성한 뒤 출발 위치, 목표 트리거, 낙하 복귀 지점, 다리 위치를 새 탑에 맞춰 조정한다. 현재 `JumpMapBridge`의 출발·결승 및 기본 다리 좌표는 시험용 두 섬에 맞춰져 있다. 이 단계는 탑 배치를 본 뒤 게임 로직과 함께 연결해야 한다.

PC Host는 `Bootstrap`에서 시작한다. Quest가 `JUMP MAP`을 선택하면 둘 다 같은 Scene을 로드한다. PC가 구간 입구에 닿으면 호스트가 PC 역할을 확인하고 VR에 구간 번호를 동기화한다. Quest는 짧게 화면을 어둡게 한 다음 해당 `VR Station`으로 이동한다. PC는 제자리에 머물며 계속 조작할 수 있다.

손 추적 중 PC 화면에는 흰색 손 모양 두 개가 손바닥 위치를 따라 표시된다. 각 손가락은 Quest의 관절 네 위치를 받아 세 구간이 따로 움직인다. 이 손은 충돌 판정용 손 발판과 별도의 표시물이다. 손을 집으면 발판은 사라지지만 손 모양은 계속 보인다. 손 추적이 끊기면 약 0.3초 뒤 손 모양과 발판이 사라진다.

구간 오브젝트를 Scene에 넣기 전에는 구간 전환이 일어나지 않는다. Quest APK와 PC–Quest 2인 실기기 테스트는 이번 작업에서 진행하지 않았다.
