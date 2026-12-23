# Unity 처음 시작하는 사람을 위한 점프맵 제작 안내

이 프로젝트에는 PC 캐릭터의 이동·점프·달리기, Quest 손 추적과 협동 기능이 준비되어 있다. 내부가 비어 있는 사각 탑과 바닥, 입구, 상단 도착 발판을 만들어 두었다. 탑의 네 벽 안쪽을 따라 위로 올라가는 발판과 장애물을 직접 만들어 보자.

## 1. 프로젝트와 맵 열기

1. Unity Hub를 실행한다.
2. `Projects`에서 `semicolon-vr`를 클릭한다. 목록에 없다면 `Add` 또는 `Open`을 눌러 `semicolon-vr` 폴더를 선택한다. Editor 버전은 `6000.7.0f1`이다.
3. Unity가 열리면 에셋을 불러오고 스크립트를 컴파일하는 시간이 걸린다. 진행 창이 사라질 때까지 기다린다.
4. Unity 상단 메뉴의 `Semicolon > Open Jump Map Preview`를 누른다. 아래쪽 Project 창에서 `Assets > Games > JumpMap > Scenes > JumpMap`을 더블클릭해도 된다.
5. Hierarchy에서 `Tower Foundation`을 찾아 클릭한다. 마우스를 Scene 창 위에 놓고 `F`를 누르면 탑 전체가 화면에 들어온다.

작업은 원본 `JumpMap.unity`에서 진행한다. 백업하려면 Project 창에서 Scene을 선택하고 Mac은 `Cmd+D`, Windows는 `Ctrl+D`로 복제할 수 있다. Quest에서 `JUMP MAP`을 누르면 이름이 `JumpMap`인 원본을 연다. **`Semicolon > Build Jump Map`은 기존 Scene을 재생성하므로 맵 제작 중에는 사용하지 않는다.**

## 2. Unity 화면과 조작법 이해하기

| 창 | 어떤 곳인가? |
|---|---|
| Hierarchy (기본 배치 왼쪽) | 열린 맵의 바닥, 탑, 발판 등 모든 오브젝트 목록 |
| Scene (가운데) | 맵을 제작하고 여러 방향에서 살펴보는 3D 작업 공간 |
| Game (Scene 옆 탭) | 플레이어에게 실제로 보이는 게임 화면 |
| Inspector (오른쪽) | 선택한 오브젝트의 위치, 크기, 색, 충돌 설정 |
| Project (아래) | Scene, Material, Script 등 프로젝트 파일 목록 |
| Console (아래쪽 탭) | 실행하면서 발생한 메시지와 오류 확인 |

Scene 창 위에서 아래 조작을 사용한다.

| 조작 | 방법 |
|---|---|
| 화면 확대·축소 | 마우스 휠 |
| 시점 이동 | 가운데 마우스 버튼을 누른 채 드래그 |
| 시점 회전 | 오른쪽 마우스 버튼을 누른 채 드래그 |
| 비행하듯 이동 | 오른쪽 마우스 버튼을 누른 상태에서 WASD |
| 선택한 오브젝트 보기 | 오브젝트를 선택하고 Scene 창 위에서 `F` |
| 오브젝트 이동 | `W`를 눌러 이동 도구 선택 |
| 오브젝트 회전 | `E`를 눌러 회전 도구 선택 |
| 오브젝트 크기 조절 | `R`을 눌러 크기 도구 선택 |
| 작업 되돌리기 | Mac `Cmd+Z`, Windows `Ctrl+Z` |
| Scene 저장 | Mac `Cmd+S`, Windows `Ctrl+S` |

## 3. 이미 만들어 둔 탑 확인하기

Hierarchy에서 `Tower Foundation` 왼쪽의 작은 화살표를 눌러 자식 오브젝트를 펼친다.

```text
JumpMap
├─ Tower Foundation
│  ├─ Ground Floor    (바닥)
│  ├─ North Wall      (북쪽 벽)
│  ├─ West Wall       (서쪽 벽)
│  ├─ East Wall       (동쪽 벽)
│  ├─ South Wall Left (남쪽 입구 왼쪽 벽)
│  ├─ South Wall Right (남쪽 입구 오른쪽 벽)
│  ├─ Entrance Header (입구 위 벽)
│  ├─ Top Landing     (상단 도착 발판)
│  └─ Course          (직접 만드는 코스)
├─ Start
├─ Finish Island
├─ VR Movable Bridge
├─ VR Station
├─ Finish Trigger
├─ JumpMapState
└─ Sun
```

`Tower Foundation`은 탑을 정리하는 부모 오브젝트다. 월드 위치는 `(0, 0, 20)`이다. 자식 오브젝트의 Position은 부모를 기준으로 한 좌표다.

| 오브젝트 | Position X, Y, Z | Scale X, Y, Z |
|---|---|---|
| Ground Floor | 0, 0, 0 | 18, 1, 18 |
| North Wall | 0, 12.5, 8.75 | 18, 24, 0.5 |
| West Wall | -8.75, 12.5, 0 | 0.5, 24, 17 |
| East Wall | 8.75, 12.5, 0 | 0.5, 24, 17 |
| South Wall Left | -5.75, 12.5, -8.75 | 6.5, 24, 0.5 |
| South Wall Right | 5.75, 12.5, -8.75 | 6.5, 24, 0.5 |
| Entrance Header | 0, 14, -8.75 | 5, 21, 0.5 |
| Top Landing | 0, 24.75, 7 | 17, 0.5, 3 |

탑 안쪽 공간은 17m × 17m이고, 벽 두께는 0.5m다. 위에서 내려다보면 네 벽이 사각형을 이룬다. 남쪽 벽 중앙의 5m 폭 입구를 통해 들어간다. 벽이 편집 시야를 가리면 Hierarchy에서 해당 벽 이름 왼쪽의 눈 아이콘을 클릭해 Scene 창에서 잠시 숨길 수 있다. 다시 누르면 보인다. Inspector에서 오브젝트의 활성화 체크박스를 끄면 게임에서도 사라지므로 편집할 때는 눈 아이콘을 사용한다.

Inspector의 `Transform`에서 Position은 위치, Rotation은 회전, Scale은 크기를 뜻한다. X는 좌우, Y는 높이, Z는 앞뒤 방향이다. Unity의 기본 Cube는 한 변이 1m이므로 Scale이 `(3, 0.3, 2)`면 가로 3m, 두께 0.3m, 세로 2m인 발판이다.

기존 Start와 Finish Island, VR Movable Bridge는 협동 기능을 시험하던 공간이고 탑 바닥과 이어져 있다. 현재 결승 판정은 기존 Finish Trigger에서 일어난다. 실제 탑의 출발·결승 판정은 코스를 완성한 뒤 연결한다.

## 4. 첫 발판 직접 만들기

이미 `Course`를 만들었다면 5번부터 진행한다.

1. Hierarchy의 `Tower Foundation`을 마우스 오른쪽 버튼으로 클릭한다.
2. `Create Empty`를 선택한다. 빈 오브젝트가 만들어진다.
3. 이름을 `Course`로 바꾼다. Inspector 상단 이름 칸을 사용하면 된다.
4. Inspector의 Transform에서 Position과 Rotation을 각각 `(0, 0, 0)`, Scale을 `(1, 1, 1)`로 맞춘다. 이 오브젝트 아래에 발판을 모아 둘 것이다.
5. `Course`를 오른쪽 클릭하고 `3D Object > Cube`를 선택한다.
6. 이름을 `Step 01`로 바꾼다.
7. Inspector의 Transform에 다음 수치를 입력한다. Scene에서 이동 도구를 드래그해서 조절해도 된다.

| Transform 항목 | X | Y | Z |
|---|---:|---:|---:|
| Position | 3.5 | 0.9 | -7.3 |
| Rotation | 0 | 0 | 0 |
| Scale | 2 | 0.3 | 2.4 |

이 발판은 탑 안쪽 남쪽 벽을 따라 바닥에서 조금 높은 위치에 놓인다.

## 5. 발판을 복제하며 탑을 돌아 올라가기

첫 발판을 선택한 상태에서 Mac `Cmd+D`, Windows `Ctrl+D`를 누르면 복제본이 만들어진다. 이름을 `Step 02`로 바꾸고 위치·크기를 입력한다.

다음 값을 사용하면 탑의 모서리를 돌아가는 짧은 연습 경로를 만들 수 있다. `Course`의 Transform은 4단계에서 설정한 값을 유지한다.

| 이름 | Position X, Y, Z | Scale X, Y, Z |
|---|---|---|
| Step 01 | 3.5, 0.9, -7.3 | 2, 0.3, 2.4 |
| Step 02 | 6.1, 1.6, -7.3 | 2.4, 0.3, 2.4 |
| Step 03 | 7.3, 2.3, -4.8 | 2.4, 0.3, 2 |

다음 발판들은 높이(Y)를 조금씩 올리면서 동쪽 벽, 북쪽 벽, 서쪽 벽, 남쪽 벽의 안쪽을 돌아가도록 배치한다. 처음에는 연속 발판 사이의 높이 차이를 약 0.5~0.8m로, 가장자리 사이의 수평 간격을 약 0.3~1m로 잡고 실제 플레이로 조정한다. 발판은 벽에 붙여도 되고 내부 공간에 띄워 배치해도 된다.

- 좁고 긴 발판은 Scale의 X 또는 Z를 늘리고 다른 축을 줄인다.
- 회전된 발판은 Inspector의 Rotation Y를 입력하거나 `E`로 돌린다.
- 중간에는 PC가 멈춰 설 수 있는 큰 발판을 만든다.
- VR 사용자가 손으로 도울 구간에는 PC가 혼자 건너기 어려운 빈 공간을 남긴다. 달리기와 점프를 함께 사용해도 건너기 어려운지 확인한다.

## 6. 발판 충돌 확인하기

`3D Object > Cube`로 만든 오브젝트에는 기본적으로 `Box Collider`가 붙는다. Collider는 플레이어가 바닥을 통과하지 않고 그 위에 설 수 있게 해 주는 충돌 범위다.

1. 발판을 클릭하고 Inspector에서 `Box Collider`를 찾는다.
2. 컴포넌트 왼쪽 상단 체크가 켜져 있는지 확인한다.
3. `Is Trigger` 체크를 끈 상태로 둔다. 밟는 발판은 실제 충돌이 필요하다.
4. Collider가 없는 다른 모델이면 Inspector 맨 아래 `Add Component`를 누르고 `Box Collider` 또는 해당 모양에 맞는 Collider를 검색해 추가한다.

일반 바닥과 계단에는 Rigidbody를 추가할 필요가 없다. PC 캐릭터에 이미 CharacterController가 있다.

## 7. 발판 색깔 바꾸기

1. Project 창에서 `Assets > Games > JumpMap > Art` 폴더를 연다.
2. 폴더 빈 공간을 우클릭하고 `Create > Material`을 선택한다.
3. 이름을 예를 들어 `StepGreen`으로 정한다.
4. Material을 클릭한다. Inspector의 Shader가 `Universal Render Pipeline/Lit`이면 `Base Map` 옆 색상 칸으로 색을 선택할 수 있다.
5. Project 창의 Material을 Scene 안의 발판 위로 드래그한다. 여러 발판에 같은 Material을 적용할 수 있다.

## 8. 맵을 다 만든 뒤 협동 구간 연결하기

먼저 탑의 전체 길을 만든 뒤 이 단계로 넘어간다. 구간은 PC가 VR의 도움을 받아 넘어가는 하나의 도전 장소를 뜻한다. VR의 손바닥과 손가락에 충돌 판정이 있어서 두 손을 연결하는 등 여러 방식으로 스스로 길을 만들어야 하는 장소를 설계할 수 있다.

1. Hierarchy에서 `Course` 아래에 `Create Empty`로 `Section 01`을 만든다. Transform의 Scale은 `(1, 1, 1)`로 둔다.
2. 이 부모 아래에 `Entry Trigger`라는 빈 오브젝트를 만들고 PC가 협동 구간에 들어가는 발판 가까이에 배치한다.
3. `Entry Trigger`를 선택하고 Inspector의 `Add Component`에서 `JumpMapSection`을 검색해 추가한다. Box Collider가 자동으로 붙는다.
4. Box Collider의 `Is Trigger`를 켜고 `Size`를 입구 폭과 높이에 맞춰 설정한다. 예를 들어 `(3, 2, 1)`이다. PC가 이 범위를 통과할 때 구간 이동이 요청된다.
5. `JumpMapSection`의 `Section Index`에 `0`을 입력한다. 다음 구간에는 `1`, 그다음에는 `2`처럼 서로 다른 번호를 지정한다.
6. Hierarchy의 `JumpMapState`를 드래그해 Inspector의 `Map` 칸에 놓는다.
7. `Section 01` 아래에 `VR Station`이라는 빈 오브젝트를 만든다. 공백의 옆쪽 약 1.7~3m, 발판 표면보다 약 1.6~2.2m 위에 놓은 뒤 파란 Z 화살표가 공백을 수평으로 바라보도록 Rotation Y를 조정한다. VR 사용자가 제자리에서 팔을 뻗어 도움을 줄 수 있는 위치다.
8. `VR Station`을 드래그해 `Entry Trigger`의 `Vr Station` 칸에 놓는다.
9. `Section 01` 아래에 `Hand Target`이라는 빈 오브젝트를 만들고, 손 발판이 나타날 공간 가운데에 놓는다. 손 발판 윗면은 이 오브젝트의 Y보다 약 0.125m 높다. 파란 Z 방향은 PC의 진행 방향으로 맞춘다.
10. `Hand Target`을 드래그해 `Hand Target` 칸에 놓는다. `Hand Area Half Size`는 손을 놓을 좌우·앞뒤 범위이며, `Hand Motion Scale`은 손 움직임의 확대 정도를 조절한다. 기본값 `2`에서 실제 손과 추적 공간을 4.5배 크기로 표시한다. 필요한 길의 크기에 맞춰 범위를 조정한다.

PC가 입구 트리거를 지나면 Quest 화면이 잠깐 어두워지고 해당 VR Station으로 이동한다. PC가 손 발판 위에 서 있는 동안에는 전환을 미루므로 구간 입구 주변에 손에서 내려올 안전한 바닥을 확보한다.

구간을 직접 지정하지 않은 현재 맵은 시작 섬과 반대쪽 섬, `Tower Foundation/Course`의 발판을 기준으로 자동으로 협동 시점을 정한다. PC가 같은 발판 안에서 이동할 때는 시점을 유지하고, 다음 발판에 착지하면 다음 공백의 옆으로 이동한다.

## 9. 저장과 테스트

1. `Cmd+S` 또는 `Ctrl+S`로 Scene을 저장한다.
2. 실제 네트워크 테스트는 `Semicolon > Open Jump Map Test`를 눌러 `Bootstrap` Scene을 열고 진행한다.
3. Unity 상단의 재생 버튼(▶)을 누른다. Game 창에 `Start PC Host`가 표시되면 클릭한다.
4. Quest의 최신 게임 앱에서 Host IP를 입력하고 접속한 뒤 `JUMP MAP`을 누른다. PC와 Quest가 같은 Scene을 로드한다.
5. PC에서 WASD로 이동하고 마우스로 방향을 바꾸며 Space로 점프, Shift로 달린다. VR은 양손을 펼쳐 손 발판을 만들 수 있다.
6. 테스트가 끝나면 재생 버튼을 다시 눌러 Play 모드를 종료한다. Play 모드에서 바꾼 오브젝트의 값은 종료 시 원래대로 돌아오므로 제작은 Play 모드를 끈 상태에서 한다.

맵을 다 만들면 탑의 출발점과 옥상을 실제 게임의 출발·결승 지점으로 연결하고 낙하 복귀 위치, 각 구간의 VR 위치 및 네트워크 판정을 조정한다. 현재 탑의 기본 구조에는 Collider가 있으며 전체 코스와 Quest 2인 실기기 테스트는 후속 작업이다.

## 처음 시작할 때 할 일

- [ ] `Open Jump Map Preview`로 Scene 열기
- [ ] `Tower Foundation`을 선택하고 `F`로 탑 확인하기
- [ ] `Course`와 처음 세 발판 만들기
- [ ] 탑을 빙글빙글 돌면서 높이를 올리는 발판 추가하기
- [ ] VR 사용자가 도움을 줄 공간 확보하기
- [ ] 맵 저장하기
- [ ] 완성한 경로에 협동 구간·출발점·결승점을 연결하고 PC와 Quest에서 테스트하기
