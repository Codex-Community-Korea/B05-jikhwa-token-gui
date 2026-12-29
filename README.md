# 직화토큰구이

**Campus War: AI Game Build** · 2026년 12월 20일 · 서울대학교 39동

| 조 | 팀 번호 | 팀명 |
|---|---|---|
| B조 | B05 | 직화토큰구이 |

## 빨리감기 히어로 · Windows와 Mac 통합판

18세에 모험을 시작해 80세가 되기 전에 마왕을 쓰러뜨리는 2D 액션 RPG입니다. 두 실행판은 같은 게임 소스와 에셋을 사용합니다.

웹 버전은 설치 없이 PC와 모바일 브라우저에서 실행됩니다. 빌드와 공개 방법은 [웹 배포 안내](Docs/Deploy.md)에 있습니다. 아래의 Windows와 Mac 파일은 이전 버전이며, 웹 버전에서 추가한 기능이 없습니다.

| 내려받기 | 실행 방법 | 파일 검증 |
|---|---|---|
| [Windows 64비트](https://github.com/Codex-Community-Korea/B05-jikhwa-token-gui/raw/refs/heads/codex/mac-village-integration/Releases/FastForwardHero-Windows.zip) | 새 폴더에 압축을 모두 풀고 **FastForwardHero.exe**를 실행하세요. 데이터 폴더와 DLL을 함께 두세요. | [SHA-256](Releases/FastForwardHero-Windows.sha256) |
| [Mac](https://github.com/Codex-Community-Korea/B05-jikhwa-token-gui/raw/refs/heads/codex/mac-village-integration/Releases/HeroMac.zip) | 압축을 풀고 **HeroMac.app**을 실행하세요. | [SHA-256](Releases/HeroMac.sha256) |

[이전 버전 프롤로그 영상](Releases/Hero-Prologue.mp4) · [플레이 안내](Docs/MacPlaytest/PLAY.md) · [변경 기록](Assets/World/PlanAdditions.md)

### 조작법

웹 버전 기준입니다. 이동은 왼손 WASD, 공격과 구르기는 오른손 J와 K로 합니다. 방향키, Z, Space도 그대로 쓸 수 있습니다. 새 게임에서 프롤로그가 자동 재생되며 J로 다음 장면을 보고 K로 건너뜁니다. 첫 시간 이동은 Q로 열고 1년 뒤를 선택한 후 J로 확정하세요.

| 입력 | 동작 |
|---|---|
| WASD / 방향키 | 이동, 방향 선택 |
| J / Z | 바라보는 방향으로 공격, 대화, 건물 입장, 메뉴 확인 |
| X | 일시정지. 저장 및 불러오기, 키 설명, 설정, 타이틀 선택. 메뉴에서는 취소 |
| K / Space | 구르기. 메뉴와 대화에서는 K가 뒤로 또는 건너뛰기. 구르기 종료 후 0.25초 안에 J를 새로 누르면 지나온 길을 따라 검기가 발동 |
| Q | 좌우로 계절, 위아래로 연도 선택(누르고 있으면 빠르게). J로 확정하고 K로 취소. 전환 장면에서 J를 누르고 있으면 빨라짐 |
| E / H | 감속 / 회복약 |
| Tab / F1 | 수첩과 지도 / 도움말 |
| F | 저장 및 불러오기. 자동 저장 한 칸과 수동 저장 세 칸 지원 |
| M / F11 또는 P | 소리 / 전체화면 전환 |

휴대폰에서는 가로 화면 왼쪽에 십자 패드, 오른쪽에 둥근 버튼이 나타납니다. 창이나 탭을 벗어나면 전투가 자동으로 일시정지됩니다.

### 탐험과 성장

- 나이에 따라 검술이 바뀝니다. 청년(18~37세)은 공격과 구르기가 빠르고, 장년(38~57세)은 칼끝이 멀리 닿으며 구른 뒤 검기가 1.5배, 노년(58세부터)은 느린 대신 3연타 마지막 피해가 3배입니다.
- 광장에는 정해진 나이에만 만날 수 있는 다섯 사람이 찾아옵니다. 시간을 감기 전에 Q 창에서 누구를 놓치는지 확인하세요. 만나면 모험 내내 쓰는 선물을 받습니다.
- 젊은 나이로 이길수록 등급이 높습니다(22세 이하 S, 29세 이하 A, 49세 이하 B, 69세 이하 C). 결과 화면과 타이틀에 다음 목표가 나옵니다.
- 수련장 안에서 Q로 보낸 해마다 공격력이 1 오릅니다. 적을 처치하면 공격력이 0.1씩 오르고 금화 보상이 표시됩니다. 시간 이동을 확정하면 해당 시점에 등장 가능한 일반 몬스터가 다시 나타납니다.
- 이끼 숲 북동쪽 돌계단 위에서 치유초를 찾아 마을 광장의 부상 기사에게 직접 전달하세요. 기사가 동행하며 활로 적을 자동 공격합니다.
- 광장 남쪽 떡집은 30년 후 약초상으로 바뀝니다. 주민 집 14곳에서는 J로 문을 두드릴 수 있습니다.
- 성문의 골렘은 가까이 가면 땅을 내리치고(피해 25), 중간 거리에서는 바위를 던집니다(피해 15). 붉은 원을 벗어나거나 구르기로 피하세요.
- 쓰러지면 바로 다시 도전을 눌러 마지막 자동 저장에서 이어 할 수 있습니다.
- 왼쪽 성루에는 해골 궁수 세 명이 있습니다. 마왕성 안에서는 왕좌에 다가가면 전투가 시작됩니다. 승리 후에는 왕궁에서 보물을 열고 동료들에게 인사한 뒤 남쪽 문으로 나갈 수 있습니다.

### 빌드

Unity 6000.3.28f1에서 저장소 최상위 폴더를 열고 Assets/Main.unity를 실행합니다. 배치 모드에서 각 메서드가 검사를 실행한 뒤 빌드합니다. Windows와 Mac에는 WorldLab 장면이 함께 들어갑니다.

| 대상 | Unity 배치 모드 인자 | 결과물 |
|---|---|---|
| Windows x64 · Windows Build Support (Mono) | `-buildTarget Win64 -executeMethod ReleaseHero.Build` | `../Windows/FastForwardHero.exe` 및 동일 폴더의 런타임 파일 |
| 웹 · Web Build Support | `-buildTarget WebGL -executeMethod ReleaseWeb.Build` | `Build/Web` · [상세 안내](Docs/Deploy.md) |
| Mac | `-buildTarget StandaloneOSX -executeMethod MacPlay.Build` | `Build/HeroMac.app` |

### 이전 화면 검사 기록

자동 재생 프롤로그와 사계절 통합 이전의 화면 185장입니다. 무손실 WebP로 보관했습니다. 현재 실행판과 배경 및 조작 표시가 다릅니다.

[마을과 숲](Docs/HeroArt/ScreenChecks/Screens-1.zip) · [성채와 둥지, 동굴](Docs/HeroArt/ScreenChecks/Screens-2.zip) · [주민과 실내, 동료](Docs/HeroArt/ScreenChecks/Screens-3.zip) · [시간과 출입구](Docs/HeroArt/ScreenChecks/Screens-4.zip) · [대화와 메뉴](Docs/HeroArt/ScreenChecks/Screens-5.zip)
