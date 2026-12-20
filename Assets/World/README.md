# 빨리감기 히어로 · WorldLab

Unity 6000.4.5f1의 2D 환경에서 확인했다. Unity UI(uGUI)와 Physics 2D를 사용한다.

## 독립 실행

1. Unity에서 `Assets/World/Scenes/WorldLab.unity`를 열고 Play를 누른다.
2. Game 창을 16:9로 두고 WASD 또는 방향키로 임시 캐릭터를 움직인다. 숫자 1은 광장, 2는 성, 3은 민가, 4는 언덕, 5는 지붕이 변하는 집으로 이동한다.
3. Tab으로 테스트 버튼을 열거나 닫는다. 아래 버튼으로 두 상태를 오간다. 에디터에서는 WorldLab Controls의 World Lab Test 컴포넌트 메뉴로도 호출할 수 있다.

| 버튼 | 경과 연수 | 나이 | 공격력 | 이동 속도 | E 잔량 | 지붕 |
| --- | --- | --- | --- | --- | --- | --- |
| 시작 상태 | 0 | 18 | 20 | 100% | 0초 | 주황색 |
| 10년 후 | 10 | 28 | 20 | 90% | 10초 | 청록색 |

훈련하지 않은 경우의 예시다. 10년 후를 여러 번 눌러도 같은 상태가 유지된다.

## 세계 변화와 저장 테스트

Play 모드에서 Hierarchy의 `WorldLab Controls`를 선택하고 `World Lab Test` 컴포넌트 메뉴를 연다. 30년 후, 적 제거, 현재 상태 출력, 저장, 불러오기를 실행할 수 있다. 결과는 Console에 나온다.

1. 시작 상태로 초기화하고 10년 후로 진행한다. `Save Slot`을 1로 두고 저장한다.
2. 30년 후로 진행하면 슬라임 최대 8마리, 용 부화, 골렘 균열 상태가 된다. 골렘 제거 후 정문 개방 상태를 확인한다.
3. 슬롯 1을 두 번 불러온다. 두 번 모두 28세, E 10초, 저장 위치, 슬라임 2마리, 알, 닫힌 정문으로 돌아온다.
4. 시작 상태에서 알과 슬라임을 제거한 후 30년을 진행한다. 둘 다 돌아오지 않으며 골렘에 균열이 생긴다.

슬롯은 1~3번이다. 기존 기록을 교체할 때에는 `Overwrite Slot`을 체크하고 저장한다. 이 체크는 저장 시도 후 해제된다. WorldLab 기록은 `Application.persistentDataPath/WorldLabSaves`를 사용한다.

## Main에 연결

1. `World` 폴더와 모든 .meta 파일을 함께 가져온다. 패키지를 쓸 경우 Assets 메뉴의 Import Package → Custom Package로 가져온다.
2. `Prefabs/Village.prefab`과 `Prefabs/HUD.prefab`을 Main에 배치한다. Main 카메라에 VillageCamera를 붙이고 Map에 Village/Kingdom의 SpriteRenderer, Target에 플레이어 발 위치의 Transform을 연결한다. 카메라 위치는 한 컴포넌트에서만 제어한다. WorldLab의 임시 캐릭터와 테스트 버튼은 가져오지 않는다.
3. GameClock의 Inspector에서 아래 이벤트에 각 프리팹 루트를 연결한다. 이벤트가 보내는 인수를 받도록 Dynamic 목록에서 선택한다.

| 이벤트 | 메서드 | 인수 순서 |
| --- | --- | --- |
| YearAdvanced | WorldView.AdvanceYear | 시작 후 총 경과 연수(int) |
| StatsChanged | HudView.Render | 나이(int), 공격력(int), 이동 속도 퍼센트(int), E 초(float) |

새 게임에서는 주황색 지붕으로 시작한다. 같은 마을 인스턴스를 재사용할 때는 AdvanceYear(0)을 호출한다. 시작 능력치는 StatsChanged로 보낸다. 첫 합동 테스트에서는 훈련 없이 Q를 5초 누르고 표의 10년 후 행과 비교한다.

전투에서는 개체 ID와 함께 `WorldView.RecordDefeat`를 호출한다. `WorldProgress`에서 살아 있는 슬라임 ID, 알과 용, 골렘, 정문 상태를 읽을 수 있다. `ProgressChanged`를 받은 쪽에서 생존 ID 기준으로 이미 배치된 개체를 갱신한다. 로드에서는 `WorldView.Restore`로 저장 세계를 적용한 뒤 Core의 위치, 체력, 훈련 연수, E와 HUD를 복원한다.

## 맵과 카메라 기준

마을은 1420 × 1024 도트이며 16도트가 Unity 1단위다. 16:9 화면에는 640 × 360도트가 보인다. 직교 카메라의 Size는 11.25이며 1920 × 1080에서는 한 도트가 화면 3 × 3픽셀을 차지한다. 다른 해상도에서는 같은 세로 시야를 유지하며 가로 시야는 화면 비율을 따른다. 카메라는 발 위치를 추적하며 맵 경계에서 멈춘다.

다리 세 곳 양끝에 BoxCollider2D 트리거와 Spawn 지점이 있다. 임시 캐릭터는 건물과 물을 통과해 화면 구도를 확인할 수 있다. 실제 플레이어 충돌, Q 입력, 시간 계산과 전투는 WorldLab에 포함되지 않는다.
