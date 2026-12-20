# 빨리감기 히어로 · 영구 업적 연동 안내

## 현서님이 연결할 부분

기존 Main의 GameClock을 Inspector에서 참조한 뒤 clock.Achievements를 사용한다. 새 GameObject를 만들거나 매니저를 별도로 생성하지 않는다. UI는 ScriptableObject를 직접 표시하지 않고 조회용 스냅샷을 사용한다. 잠긴 히든 업적의 이름과 설명이 가려지며 스냅샷은 변경 후 새로 조회한다.

| API | UI에서 사용할 값 |
|---|---|
| GetAll(), GetByCategory(AchievementCategory) | 등록 순서대로 AchievementView 배열 반환 |
| Get(id) | Id, Name, Description, Category, Grade, Hidden, Unlocked, FirstUnlockedUtc, Hint, ExtraHint. 없는 ID는 null |
| CompletionRate, UnlockedCount | 전체 30개 기준 비율 0~1, 획득 개수. 비율은 P0 등으로 표시 |
| Unlocked | Action<AchievementView>. 처음 해금되어 저장됐을 때 한 번만 호출. 같은 틱에 여러 개면 팝업을 순서대로 표시 |
| Changed | Action. 목록과 카운터를 새로 조회하는 용도. 최초 표시 시에도 직접 조회 |
| GetHint(id), GetHint(id,true) | 히든 기본 힌트, 추가 힌트. 미공개 또는 잘못된 요청은 null. 3회 클리어부터 추가 힌트 공개 |
| GetEndingIds(), EndingName(id) | 획득 엔딩 ID 사본 및 한글명 |
| YoungestClearAge, OldestClearAge | 정규 클리어 기준 최연소·최고령. 기록 없으면 0 |
| RunsStarted, FailedRuns, TotalClears | 새 게임 수, 한 번 이상 패배한 판 수, 서로 다른 판의 클리어 수 |
| Tracking, RunToken, TookDamage, Trained, UsedSlow | 현재 집계 여부, 판 식별자, 회차별 기록. 회차 UI는 새 게임·로드 직후에도 조회 |
| StorageError, Flush() | 저장 이상 표시 및 재시도. 오류 시 임의 초기화 금지 |

```csharp
[SerializeField] GameClock clock;
AchievementManager manager;
void OnEnable(){
    manager=clock.Achievements;
    manager.Unlocked+=ShowToast;
    manager.Changed+=Refresh;
    Refresh();
}
void OnDisable(){
    if(manager==null) return;
    manager.Unlocked-=ShowToast;
    manager.Changed-=Refresh;
}
void Refresh(){
    var rows=manager.GetAll();
    var percent=manager.CompletionRate.ToString("P0");
    // 목록과 달성률을 화면 컴포넌트에 적용
}
void ShowToast(AchievementView item){
    // 팝업 대기열에 item.Id, item.Name, item.Grade 추가
}
```

업적 창, 팝업, 초기화 버튼은 추가하지 않았다. 중복 방지를 위해 목록 갱신이나 로드 시 보상을 지급하지 않는다. 보상이 필요하면 Unlocked에 한 번만 연결한다. 실제 금화·아이템 보상은 팀 기획이 정해지지 않아 추가하지 않았다. 최초 시각은 기기 시계 기준 UTC ISO 8601이다.

## 엔딩 규칙 초안

팀의 엔딩 연출이 붙기 전까지 나이를 먼저 확인하고, 나머지는 진입로를 본다. 한 판에 한 엔딩만 기록한다.

| ID | 이름 | 조건 |
|---|---|---|
| dawn | 새벽의 영웅 | 23세 이하 |
| twilight | 황혼의 영웅 | 60세 이상 |
| wall | 바람을 가른 검 | 24~59세, 궁수의 외벽 |
| gate | 무너진 장벽 | 24~59세, 골렘의 정문 |
| promise_gate | 지켜진 약속 | 24~59세, 약속의 옆문 |

엔딩 배열 첫 두 항목은 어린 나이와 고령용이다. 나머지 항목은 route와 정확히 일치해야 한다. 팀 판정이 생기면 승리 전에 EndingResolver에 (age,route) => endingId 함수를 연결한다. 연출 종료까지 미루려면 null을 반환하는 함수를 넣고, 승리한 판의 토큰을 보관한 뒤 다른 판을 시작하기 전에 ReportEnding(token,id)를 한 번 호출한다. 엔딩을 이미 받았거나 승리 전이거나 다른 회차면 거절한다. 진입로가 없는 중간 연령은 승리만 기록한다. 추가 NPC 이벤트는 ReportNpc(eventId)로 알릴 수 있다.

## 저장과 판정

- PlayerPrefs 키 FastForwardHero.Achievements.v1 하나에 최초 날짜, 영구 기록, 엔딩과 회차 이력을 JSON으로 저장한다. 기존 슬롯과 자동 저장에는 업적 본문 대신 achievementRun 식별자만 추가한다. 기존 모래시계, 음소거, 종전 최연소·경로별 기록 키는 변경하지 않는다.
- 새 게임을 실제로 시작할 때 판을 만든다. 같은 판의 사망 후 재도전이나 과거 슬롯을 다시 열어도 피격, 훈련, 감속 사용 이력은 유지된다. 회복약으로 체력을 채워도 무피격으로 되돌아가지 않는다. 이미 이긴 판은 재클리어해도 횟수, 엔딩, 나이 기록을 다시 주지 않는다. 사망도 같은 판별로 한 번 센다.
- 영구 저장의 회차 이력은 판당 문자 하나로 유지한다. 첫 상태 변화와 해금 시 저장한다. 마왕전 체험, 식별자가 없는 구버전 저장, 다른 프로필에서 가져온 저장은 계속 플레이할 수 있으나 업적 집계에서는 제외한다. 새 게임으로 시작하면 정상 집계된다.
- ResetPermanentProgress(true)는 별도 확인을 받은 초기화 전용이다. false는 거절한다. 기존 모래시계 슬롯을 지우지 않는다. 초기화 직후부터 예전 회차로는 재획득할 수 없고 새 게임부터 다시 집계한다.
- WebGL에서도 쓸 수 있는 PlayerPrefs와 JsonUtility만 사용한다. 로컬 브라우저 저장이며 클라우드 동기화가 아니다. 사이트 데이터 삭제, 비공개 창, 저장 공간 제한에 유의한다. 실제 브라우저 검사는 별도다.

## 구현 파일 및 테스트

Assets/Core의 GameClock.cs에서 게임 시작, 불러오기, 피격, 감속 및 회차 토큰만 연결했다. 기존 OnGUI와 팀 UI는 변경하지 않았다. AchievementHooks.cs가 YearAdvanced, EnemyDefeated, NPC 상태 변화를 받아 처리한다. AchievementManager.cs는 영구 저장과 판정, AchievementCatalog.cs와 Resources/HeroAchievements.asset은 규칙을 담당한다. 변경해도 이미 배포한 ID는 유지한다. Editor/AchievementCheck.cs는 테스트 전용이다.

Unity Test Framework가 설치되지 않아 패키지를 변경하지 않고 Unity 6000.3.28f1 배치 모드로 검증했다. 별도 사본에서 -executeMethod AchievementCheck.All로 기본 129건과 업적 63건을 실행한다. 독립 실행 검사는 -executeMethod AchievementCheck.WriteSession과 AchievementCheck.ReadSession에 동일한 새 -achievementTestId GUID(N 형식)를 전달한다. 두 프로세스의 UTC 시각과 해금 여부가 일치했으며 테스트용 키만 정리했다. 일부 테스트는 적 처치를 직접 호출한다. 게임 전체를 사람이 완주한 결과는 아니다.

## 등록 목록 · 팀 내부 검토용

히든 조건이 노출되어 있으므로 게임 화면에는 이 표를 직접 표시하지 않는다.

| 번호 | 종류 | ID | 이름 | 획득 조건 | 카테고리 | 등급 | 기본 힌트 | 추가 힌트 |
|---|---|---|---|---|---|---|---|---|
| 1 | 일반 | first_step | 첫걸음 | 새 게임을 시작한다 | Journey | Bronze | 마을에서 시작하세요 | 타이틀에서 Enter를 누르세요 |
| 2 | 일반 | decade | 시간 여행자 | 28세에 도달한다 | Time | Bronze | 시간을 앞으로 보내세요 | Q로 10년을 보내세요 |
| 3 | 일반 | silver | 은빛 세월 | 58세에 도달한다 | Time | Bronze | 머리카락이 하얘질 때까지 | 40년을 보내세요 |
| 4 | 일반 | lesson | 첫 수련 | 훈련 1년을 마친다 | Time | Bronze | 허수아비를 찾아보세요 | Q를 누른 채 허수아비를 베세요 |
| 5 | 일반 | discipline | 십 년의 검 | 한 판에서 10년 훈련한다 | Time | Bronze | 꾸준히 검을 휘두르세요 | 훈련 10년을 채우세요 |
| 6 | 일반 | master | 검의 달인 | 한 판에서 30년 훈련한다 | Time | Bronze | 훈련에 청춘을 쓰세요 | 훈련 30년을 채우세요 |
| 7 | 일반 | slow | 찰나의 틈 | 축적한 시간을 실제로 소비한다 | Time | Bronze | 시간을 모은 뒤 써 보세요 | 잔량이 있을 때 E를 누르세요 |
| 8 | 일반 | slime | 초록빛 첫 승 | 슬라임을 처치한다 | Combat | Silver | 이끼 숲을 둘러보세요 | 슬라임 한 마리를 처치하세요 |
| 9 | 일반 | archer | 활시위가 멎다 | 해골 궁수를 처치한다 | Combat | Silver | 외벽을 지키는 적을 찾으세요 | 세 발의 화살을 피한 뒤 공격하세요 |
| 10 | 일반 | egg | 부화 전날 | 용의 알을 깬다 | Combat | Silver | 먼저 둥지로 향하세요 | 부화 전에 알을 깨세요 |
| 11 | 일반 | dragon | 불꽃을 넘어 | 어린 용이나 성체를 처치한다 | Combat | Silver | 알이 깨어나길 기다리세요 | 용의 화염을 피해 처치하세요 |
| 12 | 일반 | golem | 갈라진 돌 | 골렘을 처치한다 | Combat | Silver | 시간이 돌을 약하게 만듭니다 | 정문 골렘의 균열을 노리세요 |
| 13 | 일반 | warden | 동굴의 별 | 수정 수호자를 처치한다 | Combat | Silver | 숲의 북쪽을 살펴보세요 | 수정 동굴의 수호자를 물리치세요 |
| 14 | 일반 | promise | 작은 약속 | 꼬마를 돕는다 | Village | Silver | 마을에 도움이 필요한 아이가 있습니다 | 꼬마가 자라기 전에 대화하세요 |
| 15 | 일반 | order | 대장간의 불씨 | 검을 맡긴다 | Village | Silver | 마을 왼쪽을 찾아보세요 | 대장장이와 대화하세요 |
| 16 | 일반 | blade | 기다림의 명검 | 명검을 받는다 | Village | Silver | 검을 맡기고 다시 찾아가세요 | 맡긴 뒤 20년부터 40년 전까지 수령하세요 |
| 17 | 일반 | remedy | 약사의 감사 | 수정 동굴 의뢰 보상을 받는다 | Village | Silver | 동굴에서 돌아와 마을을 들르세요 | 수호자를 처치하고 약사에게 말을 거세요 |
| 18 | 일반 | scar | 첫 상처 | 실제 피해를 입는다 | Combat | Silver | 위험도 모험의 일부입니다 | 무적이 아닐 때 공격에 맞으세요 |
| 19 | 일반 | fallen | 다시 일어서기 | 체력이나 수명이 다해 패배한다 | Journey | Silver | 영웅의 여정이 멈추는 순간 | 체력 또는 수명이 다하는 순간입니다 |
| 20 | 일반 | victory | 마왕을 넘어서 | 정규 플레이에서 마왕을 처치한다 | Journey | Gold | 마왕의 방까지 도달하세요 | 체험이 아닌 새 게임에서 승리하세요 |
| 21 | 히든 | untouched | 먼지 한 점 없이 | 한 번도 피해를 받지 않고 승리한다 | Challenge | Gold | 몸에 흔적을 남기지 마세요 | 마을 화살을 포함해 실제 피해 0으로 승리하세요 |
| 22 | 히든 | untrained | 타고난 검객 | 훈련을 한 해도 하지 않고 승리한다 | Challenge | Gold | 허수아비가 꼭 필요할까요 | 훈련 연수 0으로 승리하세요 |
| 23 | 히든 | realtime | 흐르는 대로 | 슬로우모션을 쓰지 않고 승리한다 | Challenge | Gold | 모은 시간을 그대로 남겨 보세요 | 한 번도 E 잔량을 소비하지 마세요 |
| 24 | 히든 | youth | 새벽의 영웅 | 23세 이하에 승리한다 | Endings | Gold | 누구보다 일찍 도전하세요 | 23세를 넘기기 전에 승리하세요 |
| 25 | 히든 | elder | 황혼의 영웅 | 60세 이상에 승리한다 | Endings | Gold | 충분히 세월을 쌓으세요 | 60세가 지난 뒤 승리하세요 |
| 26 | 히든 | veteran | 세 번의 귀환 | 서로 다른 세 판을 클리어한다 | Challenge | Gold | 다른 생에서도 도전하세요 | 새 게임에서 시작한 세 판을 각각 클리어하세요 |
| 27 | 히든 | equipped | 별빛의 검 | 명검과 별빛 수정을 모두 지니고 승리한다 | Challenge | Gold | 마을과 동굴의 힘을 모으세요 | 명검과 별빛 수정을 갖고 마왕을 처치하세요 |
| 28 | 히든 | last_year | 마지막 한 해 | 수명 종료 직전 나이에 승리한다 | Challenge | Gold | 시계가 멈추기 직전입니다 | 수명이 1년 남은 상태에서 승리하세요 |
| 29 | 히든 | five_endings | 다섯 갈래의 전설 | 서로 다른 엔딩 5개를 수집한다 | Endings | Gold | 나이와 진입로를 바꿔 보세요 | 23세 이하와 60세 이상, 나머지 나이에서 세 길을 수집하세요 |
| 30 | 최종 | complete | 시간을 완성한 자 | 나머지 29개 업적을 전부 획득한다 | Completion | Platinum | 모든 여정을 기록하세요 | 일반 20개와 히든 9개를 모두 획득하세요 |

