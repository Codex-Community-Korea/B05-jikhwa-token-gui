# 빨리감기 히어로 통합 준비 결과

13:15 원격 기준 feature/hero-badges-fx 9721313과 WorldLab 0b6fc2a를 검사했다. 코드 확정 커밋은 12e928c다. 별도 복제본의 integration/core-prep에서만 수정했다. main, World 파일, 기존 작업 프로젝트와 원격 브랜치는 수정하지 않았다. 이후 추가되는 원격 커밋은 검증 범위 밖이다.

## 위험별 판정

|위험|상태|수정 파일과 조치|확인 결과|남은 위험|
|---|---|---|---|---|
|분산본 취합|부분 해결|HeroAudio.cs, TimeFeedback.cs, PracticeArena.cs, GameClock.cs에 음량 키, 시간 연출, 타격 정지, 넉백과 경고 이벤트를 이식했다. 동일한 HeroBalance.cs와 FastForwardBalance.asset은 유지했다.|합성음 18종의 파형 검사, BGM 재생 플래그, 시간 연출 검사 11건 통과|외부 시계, 저장 및 로드 전용 파일 없음. 실제 청감과 음량 변경 후 재실행은 미검증|
|화면과 게임 로직 결합|해결 및 테스트 완료|CoreRenderer.cs가 OnGUI를 소유하고 CoreView.cs에 그리기를 옮겼다. HeroUI.cs는 World 연결 시 중복 수치와 HUD 영역을 비운다.|Windows에서 렌더러 생성 및 1152×720 HUD 경계 검사 통과|CoreView는 상태 읽기를 위해 GameClock의 partial class를 유지한다. 전체 화면 육안 검수는 남음|
|시간과 나이 중복 계산|해결 및 테스트 완료|GameClock.cs가 연도, 나이와 훈련, E의 기준이다. WorldBridge.cs가 Core 결과를 복사한다.|무훈련 및 훈련 10년, 감속 후 7초, 79세 정지 옵션, 80세 종료 검사 통과|기본 밸런스 이외의 World 호환은 미검증|
|적 ID 불일치|해결 및 테스트 완료|CoreWorldState.cs, PracticeArena.cs, WorldBridge.cs에서 슬라임 번호 및 알·용·골렘 ID를 대응시켰다.|실제 프리팹에서 슬라임·알 제거와 골렘 정문 개방, 두 번 복원 통과|추가 ID는 Core에만 유지한다. 새 적을 자동 매핑하지 않는다.|
|부화 기준|현서와 협의 필요|GameClock.DragonStage를 노출하고 Core의 20년 부화와 40년 성체를 유지했다.|20년 어린 용 검사 통과|WorldProgress.DragonHatched는 여전히 30년이다. 20~29년에 이 속성을 직접 읽지 않도록 합의해야 한다.|
|저장 주체 중복|해결 및 테스트 완료|Hourglass.cs, GameClock.RestoreRun, CoreWorldState.cs로 플레이어와 전투 연도를 함께 검증한 뒤 WorldView.Restore 호출|혼합 연도 거부, 반복 복원, 연도 재발행 방지, 업적 세션 간 동일 타임스탬프 확인|실제 Windows 3슬롯 교차 저장 후 재시작은 미검증. 독립 WorldLab 파일은 이관하지 않음|
|HUD·카메라·마을|수정 완료, 통합 테스트 필요|WorldBridge.cs, HeroUI.cs, CoreView.cs를 연결하고 WorldPrefabCheck.cs로 원본 프리팹 인스턴스 검사|에디터 10건 통과. 검증용 Windows 32프레임에서 HUD 28·30·90%·7, 마을 렌더 텍스처 색상 64종 이상, HUD 우측 189px와 Core 시작 244.8px 확인|실제 Main 배치, 카메라 이동 방식, 충돌과 다른 화면 비율은 별도 확인 필요. 숨김 창 전체 캡처는 실패하여 화면 합성 결과는 육안 미확인|
|컴파일 및 회귀|해결 및 테스트 완료|Editor/ReleaseHero.cs, BridgeCheck.cs, TimeCheck.cs와 기존 검사 초기화 호출 수정|Unity 6000.3.28f1에서 216 + 11 + 9건 통과, 프리팹 10건, 세션 2건 별도 통과. 배지 30, 연출 11, 아이템 5, HUD 리소스 확인|자동 검사 범위 밖의 수동 완주는 남음|
|Windows 사용자 플레이|부분 해결|Windows/FastForwardHero.exe는 Core 단독 실행본이다. 검증용 임시 장면만 World와 함께 빌드했다.|Core 입력 초기화와 프로세스 응답 확인. 검증용 실행본은 정상 종료 코드 0|Core 숨김 창은 종료 메시지를 받지 못해 테스트 프로세스를 정리했다. 실제 키 입력과 전체 엔딩은 미검증|
|외부 음원 및 라이선스|미해결|Audio.md에 파일과 런타임 이름을 분리했다.|독립 음원 파일 0개. 로컬 참조 13개, 대체 합성음 6개를 구분했다.|사용권 증빙 미확인. 외부 리소스가 확보되기 전 별도 오디오 관리자를 켜지 않는다.|

## 검증과 인수인계

첫 컴파일의 Snapshot 이름 중복은 ProjectWorld로 변경했다. 에디터에서 SendMessage로 수명주기 메서드를 호출할 때 발생한 ShouldRunBehaviour 단언은 InitializeCore와 Bind, Unbind 직접 호출로 교체했다. 이후 최종 검사에서 해당 단언, C# 컴파일 오류, 예외가 검출되지 않았다. Verification.txt는 최종 로그에서 판정 행을 발췌했다.

Core 단독 프로젝트는 Hero 폴더다. Core 빌드 실행은 Windows 폴더 전체가 필요하다. 전달용 브랜치는 integration/core-prep이다. 웹 준비 사항은 WebGL.md에 정리했다. World-Handoff.md에 실제 장면 연결 순서와 판정표가 있다. World 테스트는 별도 임시 프로젝트에서 HERO_WORLD를 정의하고 원본 World 프리팹을 생성해 실행했다. 테스트 전용 자동 종료 스크립트와 장면은 배포본과 브랜치에 넣지 않았다.

14:30에는 통합 브랜치 생성, Main 연결, 키보드 조작 및 화면 확인을 먼저 한다. 15:00까지 저장·로드와 용의 20~29년 표시를 확인하고 15:40까지 마왕전 완주를 목표로 한다. 16:00부터 실행본을 동결 후보로 두고 16:45까지 진행을 막는 문제에 집중한다.
