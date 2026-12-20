# 현서에게 전달할 14:30 Core 연결 규격

기준 Core는 9721313을 포함한 integration/core-prep, 검사한 WorldLab은 0b6fc2a다. Unity 6000.3.28f1에서 두 프로젝트를 함께 검사했다. [준비 브랜치](https://github.com/Codex-Community-Korea/B05-jikhwa-token-gui/tree/integration/core-prep)의 검사 기준은 코드 12e928c다. 통합 전 원격 main과 World의 변경 사항을 다시 비교한다.

## 통합 순서

1. 두 사람이 사용할 별도 통합 브랜치에서 Core 준비 커밋과 codex/worldlab을 합친다. Core의 기존 Main을 유지한다. World의 .meta와 Packages의 uGUI 2.0.0 의존성까지 포함한다.
2. Unity가 World 스크립트와 uGUI를 정상 인식하면 Windows 플랫폼과 웹 배포 시 Web 프로필 각각의 Scripting Define Symbols에 HERO_WORLD를 추가한다. 이 기호가 없으면 WorldBridge는 컴파일 대상에서 빠지고 Core 단독 화면을 사용한다.
3. Assets/Main.unity에 Assets/World/Prefabs/Village.prefab과 HUD.prefab을 한 번씩 배치한다. WorldLab 장면의 임시 캐릭터, 테스트 입력, 저장 컴포넌트는 복사하지 않는다.
4. 기존 GameClock 오브젝트에 WorldBridge를 하나 붙인다. clock은 기존 GameClock, village는 Village 루트의 WorldView, hud는 HUD 루트의 HudView, villageCamera는 기존 직교 Main Camera에 연결한다. HUD와 Village는 활성 상태를 유지한다. Show Debug는 켜 둔다. 기존 UnityEvent에 중복으로 Inspector 리스너를 달지 않는다.
5. Core의 필드 좌표는 중앙 (0,0), 960×600 기준 유닛당 50픽셀이다. 이 버전은 정렬용 고정 카메라 한 개를 쓴다. VillageCamera의 추적과 동시에 쓰지 않는다. 추적을 채택할 경우 플레이어뿐 아니라 적, 허수아비, 화살, 피격 좌표를 함께 투영해야 한다. GameClock.CameraTarget은 현재 hero Transform이다. 발 위치 피벗과 맵 충돌은 별도로 확인한다.
6. 실제 Main을 저장하기 전 Play에서 아래 판정표를 확인한다. 검증용 WorldPrefabCheck.Run은 저장하지 않은 장면을 교체하므로 사본에서만 실행한다. 이 검사는 프리팹을 직접 생성하므로 이미 배치한 Main에 중복 실행하지 않는다.

## 이벤트와 상태 소유권

|Core 입력|World 처리|규칙|
|---|---|---|
|GameClock.Years, Age|읽기 전용|경과 연수와 표시 나이를 구분한다. 기본 시작 18세, Q 0.5초에 1년이다.|
|StatsChanged(int age,int attack,int speed,float reserve)|HudView.Render|속도는 %, 잔량은 초다. 바인딩 시 RefreshStats로 초기화한다.|
|YearAdvanced(int years)|WorldBridge에서 WorldSnapshot을 WorldView.Restore로 투영|Core 전투가 먼저 진행된다. World에서 별도로 분열과 부화를 실행하지 않는다.|
|EnemyDefeated(string id)|CoreWorldState.Map → WorldView.RecordDefeat|이미 처리된 경우 Core 상태로 재동기화한다.|
|WorldReset()|WorldView.AdvanceYear(0)|새 게임 시에만 초기화한다.|
|WorldRestored()|WorldView.Restore → StatsChanged|저장 시점 생존 목록을 덮어쓰고 연도 이벤트를 재생하지 않는다.|
|AgeReached(int), LifetimeEnded()|필요할 때 기존 표시와 중복 여부 확인|70·75·79세 도달, 수명 종료에만 발생한다.|
|DamageText(string,Vector2,int), Immune(string,Vector2)|기본 Core 피드백 유지|같은 피해 숫자를 두 번 표시하지 않는다.|

## 적 ID 대응

|Core|World|
|---|---|
|slime-N, N은 0부터|forest-slime-(N+1)|
|egg, dragon|forest-dragon 한 개체|
|golem|castle-golem|
|archer, warden, demon-king 및 알 수 없는 값|World로 보내지 않고 Core에서 유지|

## 저장과 호환성

- 저장 주체는 Hourglass 하나다. 자동 저장과 3개 슬롯은 기존 키를 사용한다. PlayerState + Arena.Capture() 한 쌍으로 저장하고 RestoreRun으로 연수를 검사한 뒤 복원한다. 별도 WorldLabSaves에 중복 저장하지 않는다.
- WorldSnapshot은 elapsedYears, slimes, nextSlimeId, dragonDefeated, golemDefeated를 전달한다. WorldProgress의 직렬화 필드 이름을 바꿀 경우 어댑터와 테스트도 함께 수정한다. WorldLab 자체 파일을 가져오는 마이그레이션은 없다.
- 이전 플레이어 단독 데이터는 개체 이력이 없으므로 연수가 다르면 기본 전투 상태를 해당 연도까지 재구성한다. 일반 저장 복원에는 RestorePlayer 단독 호출을 쓰지 않는다.
- Core는 기본 20년에 부화, 40년에 성체가 된다. WorldProgress.DragonHatched는 30년이므로 20~29년의 표시와 판정에는 GameClock.DragonStage를 읽는다. 통합 판정은 경과 20년 부화, 40년 성체로 고정한다. World 원본은 그대로 유지한다. 슬라임 10년마다 최대 8마리, 골렘 균열 30년은 현재 동일하다.

## 통합 현장 판정

- [ ] 첫 실행에서 타이틀과 메뉴 위에 HUD가 나타나지 않고, 마을에 캐릭터와 HUD가 하나씩 보인다.
- [ ] 훈련 없이 Q 5초 후 청록 지붕과 28세, 공격 20, 이동 90%, E 10초가 보인다.
- [ ] 새 게임에서 매년 훈련하며 Q 5초 후 E 3초를 쓰면 28세, 공격 30, 이동 90%, E 7초다.
- [ ] 슬라임·알 처치, 30년 골렘 제거 후 정문, 이전 저장 두 번 복원과 새 게임을 차례로 검사한다.
- [ ] 세 슬롯을 교대로 복원하고 실제 재실행 후에도 HP·좌표·훈련·적·마을이 함께 복원되는지 확인한다.
- [ ] 마을 ↔ 숲 이동, 충돌, 보스전과 실제 제출 해상도를 확인한다. 문제가 생기면 WorldBridge를 비활성화하고 Core 기본 화면으로 돌아간다. 프리팹이 남아 있으면 HUD와 Village도 비활성화한다.


