# Quest 2 단독 실행 점검표

현재 Quest 2 실기 항목은 모두 **미확인**이다. PC에만 생성되는 선실과 엔딩 카메라는 단독형 헤드셋의 성능 측정 대상과 분리한다. PC의 콘솔 미리보기는 양안 검사가 아니다.

## 측정 조건

- [ ] 같은 소스의 PC 호스트와 Quest 2 Android 클라이언트를 LAN으로 연결한다. 기기 OS, 앱 버전, 재생 빈도와 측정 시간을 기록한다. Link 대신 헤드셋에서 APK를 직접 실행한다.
- [ ] [Meta 공식 성능 기준](https://developers.meta.com/vr/blog/gdc-2026-day-1-hands-agents-performance/)에 따라 72Hz에서 72fps 이상, 프레임 예산 약 13.9ms를 확인한다. 다른 주파수의 예산은 1000을 Hz로 나눈 값이다. CPU와 GPU 시간을 따로 기록한다.
- [ ] 측정용 개발 빌드에서 Unity Profiler 대상을 Android 기기로 선택한다. CPU Usage, Rendering, Memory와 지원되는 GPU 지표를 저장한다. 기기에서 GPU 시간이 제공되지 않으면 Meta 성능 도구로 보완한다. 일반 배포 빌드에서도 재검사한다.
- [ ] 준비 화면, 밸브, 전원, 항로, 연속 오답, 결과와 재시작을 각각 기록한다. 15분 이상 반복한 후 최저 FPS, CPU·GPU 프레임 시간, 프레임 누락, 발열 저하를 비교한다.

## 렌더링

- [ ] [Unity Rendering Profiler](https://docs.unity3d.com/6000.0/Documentation/Manual/ProfilerRendering.html)로 Draw Calls, Batches, SetPass, 삼각형·정점 수, 그림자 캐스터 수를 화면별로 기록한다. 고정 드로우콜 상한을 추정하지 않고 프레임 예산을 넘는 지점을 실측한다.
- [ ] Frame Debugger로 실시간 그림자 패스, 투명 글자·포인터와 링의 겹침, 후처리 패스 유무를 확인한다. 퍼즐 방향광 그림자는 껐으며 공통 URP는 유지했다.
- [ ] 머티리얼 공유와 글꼴 아틀라스, 384×96 항로 아틀라스, 재시작 후 메모리 증가와 GC 할당을 확인한다.
- [ ] 양안에서 카드 테두리, 어두운 남색의 색 띠와 검은색 뭉개짐, 시안·오렌지 발광, 작은 한글·숫자·별·방향 구분을 확인한다. 헤드셋과의 거리와 시야 가장자리에서 잘림을 기록한다.
- [ ] 손 집기와 트리거로 모든 버튼을 누른다. 조준점과 충돌 영역, 성공 링·오답 버튼 반응, 고개를 돌릴 때 콘솔 고정 상태와 불편감을 확인한다. 위험 칸은 PC만 볼 수 있어야 한다.

## 조장 협의 필요

- 공통 씬 목록에 Bootstrap과 TestRoom 순서를 유지하여 PuzzleStation을 등록한다. 공통 프로필과 기존 씬 목록은 변경하지 않았다.
- Android와 Meta Quest 프로필의 m_Development는 0이다. 전시 직전에 실제 선택한 PC·Android 프로필에서 Development Build가 꺼졌는지 확인한다. 성능 측정용 개발 빌드를 전시하지 않는다.
- 공통 카메라와 URP, 렌더러, 후처리, 품질·XR 설정 변경은 조장과 별도로 협의한다.
