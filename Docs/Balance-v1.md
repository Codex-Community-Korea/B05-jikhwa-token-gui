# 빨리감기 히어로 · 밸런스 v1.0 인수인계

## 적용 범위

Unity 6000.3.28f1 프로젝트 Hero의 Assets/Core만 갱신했다. 현재 사본에는 Assets/Main.unity와 Core가 있고, 별도 Assets/World, WorldLab, WorldView, HudView가 없다. 외부 월드나 UI를 새로 만들지 않았다. Main 장면, 기존 .meta, 패키지, 공용 설정, 기존 Windows 배포본은 유지했다. 배포본 README의 공격 주기와 부화 시점은 이전 버전 기준이다.

## 설정 변경

1. Unity의 Project 창에서 Assets/Core/Resources/FastForwardBalance.asset을 선택한다.
2. 재생을 멈춘 상태에서 Inspector 값을 바꾸고 저장한 뒤 Main에서 새 게임을 시작한다. 수치만 바꿀 때 스크립트나 장면 연결을 수정할 필요가 없다.
3. 공용 설정은 HeroBalance.Current 또는 GameClock.Rules로 읽는다. Resources 경로에 FastForwardBalance라는 이름의 에셋은 하나만 둔다. 에셋과 새 파일의 .meta도 함께 공유한다.
4. 변경 후에는 초기 능력치와 경계 연도, 저장 복원을 확인한다. 다른 수명이나 최대 체력을 설정하면 예전 저장의 나이·체력·E가 새 허용 범위를 벗어날 수 있다. 기존 저장을 덮어쓰기 전에 새 슬롯에서 확인한다.

| 그룹 | 필드와 초기값 | 단위 및 동작 |
|---|---|---|
| 플레이어 | startAge 18, ageLimit 80, maxHP 100, initialAttack 20, initialSpeed 5 | 80세 도달 시 종료. 이동 속도는 초당 월드 단위 |
| 성장 | attackPerYear 1, speedLossPercent 1 | 훈련한 해만 공격 증가. 속도는 경과 1년마다 시작 속도의 1%씩 감소 |
| 조작 | attackCooldown 0.5, rollCooldown 1.5, rollDuration 0.3 | 실제 초. 구르기 시작부터 재사용까지 1.5초 |
| 시간 | yearsPerSecond 2, secondsPerYear 1, slowRate 0.25 | Q로 연도와 계절을 선택. 매년 E 1초. E는 적과 투사체에만 적용 |
| 슬라임 | slimeHP 40, slimeDamage 8, splitEvery 10, slimeCap 8 | 생존 개체만 분열 |
| 골렘 | golemHP 200, golemDamage 25, immuneUntilCracked 켬, crackYear 30, crackedHP 1 | 30년 경과 시 면역 해제와 HP 1. 공격은 미구현 |
| 해골 궁수 | archerHP 60, archerDamage 12, archerPeriod 1.5 | 적 시간 기준 첫 발과 반복 주기 |
| 용 | eggHP 20, hatchYear 20, youngHP 120, adultYear 40, adultHP 240, adultDamage 30 | 세계 시작부터 20년과 40년, 기본 나이 38세와 58세. 살아 있을 때만 다음 단계 최대 체력으로 전환 |
| 마왕 | bossHP 1000, bossBasic 20, bossSpecial 35 | 기존 돌진과 탄막에 각각 적용 |

기존 명검 +10, 수정 +5, 시험 화살과 수정 수호자 피해 20, 구르기 무적 0.32초는 유지했다. 속도 11.05로 0.3초 구르면 3.315만큼 이동한다. 종료 후 0.5초 안에 Z를 새로 누르면 경로에서 0.6 이내의 적마다 일반 공격력만큼 한 번 피해를 준다. 일반 전투의 피격 무적과 기존 마을 사건의 날짜는 변경하지 않았다.

## 현서님과 공유할 인터페이스

| 읽을 대상 | 계약 |
|---|---|
| GameClock.YearAdvanced(int) | 누적 경과 연수. 새 해마다 1회. 세계 규칙 적용 후 전송. 복원 시 재전송하지 않음 |
| GameClock.StatsChanged(int,int,int,float) | 나이, 공격력, 이동 속도 백분율, 남은 E 초. 시작, 연도 진행, E 사용, 능력치 변경, 복원 시 갱신 |
| GameClock.HP, MoveSpeed, WorldRate, Years, Training | 현재 체력, 실제 이동 속도, 적 시간 배율, 경과 연수, 훈련 연수. StatsChanged에는 체력이 포함되지 않음 |
| GameClock.EnemyDefeated(string) | slime-번호, archer, golem, egg, dragon, demon-king, warden. 두 용 단계는 기존 dragon ID를 함께 사용 |
| GameClock.Arena.Stage | PracticeArena.DragonStage의 Absent, Egg, Young, Adult. 표시에는 이 값을 우선 사용 |
| Arena.GolemImmune, Cracked, Count(room), TryGetHealth(id,out hp,out max) | 면역, 균열, 생존 수, 현재 및 최대 체력. 사망한 ID 조회는 false |
| Arena.Step(dt,player), LastDamage | 기존 bool 반환 유지. 이번 계산의 피해량은 LastDamage. 같은 계산에 여러 발이 닿으면 가장 큰 값 한 건만 적용 |
| CapturePlayer(), RestorePlayer(state), Arena.Capture(), Arena.Restore(json,expectedYear) | 저장 시 플레이어와 전투 상태를 함께 기록. 유효성을 확인한 뒤 전투 상태를 먼저 복원하고 플레이어를 복원해 표시를 갱신 |

현재 Core의 PracticeArena가 분열·균열·성장과 적 생존을 계산한다. 월드 쪽에서는 YearAdvanced를 시각 갱신에 사용하고 같은 적을 다시 생성하지 않는다. 복원 직후에는 Stage와 생존 상태를 다시 조회한다. 향후 월드 담당 코드로 소유권을 옮길 때는 한쪽의 생성 처리를 먼저 비활성화한다. 기존 저장에서 생존한 적은 체력 비율을 올림해 새 최대 체력으로 환산하고 사망한 적은 되살리지 않는다. 원본 저장 키와 슬롯 형식은 유지한다.

## TODO 및 확인할 결정

- 골렘의 공격 시점, 범위, 예고 동작은 미구현이다. golemDamage 25만 준비했다. 접촉 피해를 임의로 추가하지 않았다.
- 어린 용은 기존 화염 패턴과 기존 피해 20을 사용한다. youngDamage와 전용 패턴 여부를 팀에서 확정한다.
- 마왕의 돌진을 기본, 부채꼴 탄막을 특수로 분류했다. 반대로 결정하면 두 수치를 조정한다.
- 현서님 월드의 연령별 용 그림과 외부 HUD 바인딩, 실제 1000 HP 마왕전의 소요 시간 및 난이도는 통합 플레이테스트 대상이다.

## 확인 결과

Unity 배치 모드에서 HeroCheck.Run의 검사 129건을 통과했다. 목록은 Balance-v1-tests.txt에 있다. 기존 테스트의 23세와 60세 승리 기록은 첫 공격 이후 직접 피격 호출로 처치 이벤트를 검사하므로 사람의 실제 완주 결과를 뜻하지 않는다. 기존 저장 호환은 생성한 이전 형식의 테스트 데이터로 확인했다.

실제 설정에 대한 초기 상태 검사를 거친다. 값이 v1.0과 다를 때 고정 기대값 회귀 검사는 메모리의 기본 프로필로 수행한다. 추가로 임시 난이도에서 분열 주기, 개체 수, 용 성장과 균열이 서로 독립적인지 검사한 뒤 실제 에셋으로 복귀한다. 테스트는 Main 장면을 새로 열므로 별도 작업 사본에서 실행한다.
