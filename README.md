## Mac 플레이테스트

[Mac 실행본 다운로드](https://github.com/Codex-Community-Korea/B05-jikhwa-token-gui/raw/refs/heads/codex/mac-village-integration/Releases/HeroMac.zip) · [타이틀](Docs/MacPlaytest/Title.png) · [수련장 입장](Docs/MacPlaytest/Hall.png) · [조작법](Docs/MacPlaytest/PLAY.md) · [마을 실행 화면](Docs/MacPlaytest/Village.png) · [프롤로그](Docs/MacPlaytest/Intro.png) · [변경 기록](Assets/World/PlanAdditions.md)

Unity 6000.4.5f1에서 빌드했다. 타이틀에서 방향키와 Z 또는 마우스로 새 게임, 이어하기, 설정, 종료를 선택한다. 마을에서 건물 이름이 보이면 입구에서 Z로 들어간다. 타이틀에서 F8을 누르면 WorldLab으로 이동하고 다시 F8을 누르면 돌아온다. 기존 Windows 빌드와 저장 위치가 다르다.

방향키로 이동하고 Shift로 달린다. Z로 공격하며, 구르기가 끝난 뒤 0.5초 안에 Z를 다시 누르면 [이동 궤적을 벤다](Docs/MacPlaytest/Cut.png). Q를 누르면 [계절과 이동 연도](Docs/MacPlaytest/Jump.png)를 고를 수 있다. [이끼 숲](Docs/MacPlaytest/Return.png) 북동쪽 돌문을 통과하면 [용의 둥지](Docs/MacPlaytest/Nest.png)로 이어진다.

마을 실내와 시간 선택, 프롤로그와 수련장 튜토리얼, 지형 미니맵, NPC 세대교체, 지역별 시간 변화와 3단계 마왕전을 통합했다. Esc로 튜토리얼을 건너뛰고 자유 이동 중 F1로 도움말을 볼 수 있다. P 또는 F11로 전체화면을 전환한다. 숲으로 가려면 다리를 건너 마을 동쪽 길 끝까지 이동한다. [변경 기록](Assets/World/PlanAdditions.md)을 참고한다. 아래 Windows 배포 정보는 이전 버전 기준이다.

# 직화토큰구이

**Campus War: AI Game Build** · 2026년 12월 20일 · 서울대학교 39동

| 조 | 팀 번호 | 팀명 |
|---|---|---|
| B조 | B05 | 직화토큰구이 |

이 저장소에 팀의 게임 소스를 올려 주세요.

## 빨리감기 히어로

18세에 시작해 80세가 되기 전에 마왕을 쓰러뜨리는 키보드 전용 2D 액션 RPG입니다. 시간을 감을수록 이동이 느려지고, 허수아비를 벤 뒤 곁에서 Q로 수련한 해에 공격력이 오릅니다.

### 최신 Windows 실행판

[빨리감기 히어로 다운로드](Releases/FastForwardHero-StoryYears-Windows.zip) 후 압축을 모두 풀고 FastForwardHero.exe를 실행하세요.

[마을의 시간 변화와 대화 화면](Docs/HeroArt/StoryYears)에서 초상화, 성문, 수련장과 대장간의 변화를 볼 수 있습니다.

### 이전 Windows 배포본 실행

1. Unity Hub에서 이 저장소의 최상위 폴더를 프로젝트로 추가합니다. 사용한 버전은 Unity 6000.3.28f1입니다.
2. Assets/Main.unity를 열고 Play를 누릅니다. Windows에서는 맑은 고딕을 사용합니다.
3. Enter로 시작합니다. 대화 중 Enter는 문장 전체 보기와 다음 대사, Esc는 건너뛰기 또는 거래 취소입니다. 광장 서쪽 수련장 문으로 걸어 들어가 Q와 오른쪽 방향키로 허수아비를 공격하세요. T로 회피 훈련을 켜고 끕니다. 지역 출입구에서는 자동으로 이동합니다.
4. 마을 왼쪽에서 검을 맡기거나 꼬마를 돕고, 오른쪽 이끼 숲과 용의 둥지를 지나 성으로 갑니다. 외벽은 처음부터, 정문은 30년 뒤 골렘을 쓰러뜨리면, 옆문은 꼬마를 돕고 20년이 지나면 열립니다.

| 입력 | 동작 |
|---|---|
| WASD / 방향키 / J | 이동 / 지정 방향 연속 공격 / 전방 공격 |
| Space / H | 구르기 / 회복약 |
| Q / E | 1초당 2년 감기 / 축적한 시간으로 적과 투사체를 25% 속도로 감속 |
| Enter / Tab | 대화 또는 확인 / 모험 수첩 |
| F / Esc | 모래시계 열기·닫기 / 취소 |
| C / R | 시작·패배 화면에서 자동 저장 복원 / 승패 화면에서 재시작 |
| M | 음악과 효과음 함께 음소거 또는 해제 |

모래시계에서 위아래로 슬롯, 좌우로 저장·불러오기를 선택합니다. 하단의 23세와 60세 마왕전 체험은 영구 업적에서 제외됩니다. 업적은 수동 슬롯 3칸과 지역별 자동 저장에서 분리됩니다.

### 통합 범위

- Assets/Core/Resources/FastForwardBalance.asset에서 v1.0 전투 수치를 조절합니다. 용은 20년 뒤 부화해 40년 뒤 성장합니다. 마왕 체력은 1,000입니다.
- Assets/Core/Resources/HeroAchievements.asset에 일반 20개, 히든 9개, 최종 1개를 등록했습니다. 엔딩 분류는 연령과 진입로를 조합한 임시 규칙입니다.
- HeroScore와 HeroAudio는 직접 합성한 배경음 4곡과 효과음 14종을 재생합니다. 지역 이동 시 음악이 교차하고 감속과 메뉴에 따라 음향이 변합니다.
- HeroFeedback은 기존 판정에서 타격 불꽃과 실제 피해량, 방어, 피격과 감속 표시, 업적 알림을 그립니다. 팀 UI에서 업적 알림을 맡게 되면 HeroAudio의 OnAward에서 임시 알림 호출을 제거해 중복을 피하세요.
- 현재 그래픽은 Core의 임시 표현입니다. 별도 World 프리팹, 최종 업적 목록 화면과 엔딩 연출은 이 브랜치에 없습니다. 골렘 공격력은 설정만 있고 공격 동작은 미구현입니다.

### 검증과 빌드

Unity의 배치 모드에서 -executeMethod ReleaseHero.Build를 호출하면 기존 기능 129건, 업적 63건, 사운드·타격 21건을 검사하고 프로젝트 상위의 Windows 폴더에 64비트 Mono 실행본을 만듭니다. 저장되지 않은 장면이 없는 별도 작업 사본에서 실행하세요. Windows Build Support가 필요합니다. 실행 파일과 Unity 캐시는 저장소에 포함하지 않습니다. WebGL 실기 검증은 남아 있습니다.

[밸런스 구조](Docs/Balance-v1.md) · [업적과 UI 연결](Docs/Achievements.md) · [통합 검사 결과](Docs/Integration-tests.txt)
