# 직화토큰구이

**Campus War: AI Game Build** · 2026년 12월 20일 · 서울대학교 39동

| 조 | 팀 번호 | 팀명 |
|---|---|---|
| B조 | B05 | 직화토큰구이 |

이 저장소에 팀의 게임 소스를 올려 주세요.

## 빨리감기 히어로

18세에 시작해 80세가 되기 전에 마왕을 쓰러뜨리는 키보드 전용 2D 액션 RPG입니다. 시간을 감을수록 이동이 느려지고, 허수아비를 베면서 보낸 해에만 공격력이 오릅니다.

### 사계절 통합판

[Windows 실행판 다운로드](Releases/FastForwardHero-Windows.zip) 후 압축을 모두 풀고 FastForwardHero.exe를 실행하세요.

[프롤로그 영상 21초](Releases/Hero-Prologue.mp4)

Unity Hub에서 저장소 최상위 폴더를 열고 Assets/Main.unity를 실행합니다. Windows 통합판은 Unity 6000.3.28f1에서 검사했습니다.

새 게임에서 프롤로그가 자동 재생됩니다. Z로 다음 장면을 보고 Esc로 영상만 건너뛸 수 있습니다. 첫 시간 이동은 Q로 열고 1년 뒤를 선택한 후 Z로 확정하세요. 수련장에서는 허수아비를 Z로 벤 뒤 곁에서 Q로 수련 기간을 정합니다.

| 입력 | 동작 |
|---|---|
| 방향키 / Shift | 이동 / 달리기 |
| Z | 바라보는 방향으로 공격, 대화, 건물 입장, 메뉴 확인 |
| Space | 구르기 종료 후 0.5초 내에 Z를 새로 누르면 궤적 베기 |
| Q | 시간 선택 화면에서 좌우로 계절, 위아래로 연도 선택. Z로 확정하고 Esc로 취소 |
| E / H | 감속 / 회복약 |
| Tab / F1 | 수첩과 지도 / 도움말 |
| F / Esc | 저장 메뉴 열기. 자동 저장 한 칸과 수동 저장 세 칸 지원 |
| M / F11 | 소리 / 전체 화면 전환 |

### 통합 범위

- 1c74a21의 사계절, 실내 배경, 전용 용의 둥지, 지도 전환과 조작 변경을 반영했습니다.
- 광장 남쪽 떡집은 30년 후 약초상으로 바뀝니다. 편지 표시가 있는 주민 집 14곳에서는 Z로 문을 두드릴 수 있습니다.
- 이끼 숲 서쪽의 치유초로 기사를 도우면 동료가 됩니다. 수련생과 검술 사범, 주민 세대와 지역 풍경도 시간에 따라 변합니다.
- 연속 공격의 세 번째 타격은 회전 베기입니다. 감속 중 쌓은 피해는 감속이 끝날 때 한꺼번에 들어갑니다.

### 빌드

Windows Build Support 설치 후 Unity 배치 모드에서 `-executeMethod ReleaseHero.Build`를 호출하면 검사 후 프로젝트 상위 Windows 폴더에 64비트 실행판을 만듭니다. 사계절 통합판의 검사 514건이 통과했습니다.

### 이전 화면 검사 기록

자동 재생 프롤로그와 사계절 통합 이전의 화면 185장입니다. 무손실 WebP로 보관했습니다. 현재 실행판과 배경 및 조작 표시가 다릅니다.

[마을과 숲](Docs/HeroArt/ScreenChecks/Screens-1.zip) · [성채와 둥지, 동굴](Docs/HeroArt/ScreenChecks/Screens-2.zip) · [주민과 실내, 동료](Docs/HeroArt/ScreenChecks/Screens-3.zip) · [시간과 출입구](Docs/HeroArt/ScreenChecks/Screens-4.zip) · [대화와 메뉴](Docs/HeroArt/ScreenChecks/Screens-5.zip)
