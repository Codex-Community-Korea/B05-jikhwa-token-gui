# 웹 배포

웹 버전은 설치 없이 PC와 모바일 브라우저에서 실행됩니다. Unity 6000.3.28f1과 Web Build Support 모듈로 빌드합니다.

## 1. 빌드

Unity 편집기에서 이 프로젝트를 닫은 뒤 저장소 최상위 폴더에서 실행합니다.

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe" -batchmode -nographics -quit -projectPath . -buildTarget WebGL -executeMethod ReleaseWeb.Build -logFile Logs/web.log
```

자동 검사 7종을 통과해야 `Build/Web`이 만들어집니다. 로그 마지막에 `WEB_OK`가 있으면 성공입니다.

| 메서드 | 하는 일 |
|---|---|
| `ReleaseWeb.Check` | 검사만 실행 |
| `ReleaseWeb.Package` | 검사 없이 빌드만 실행 |
| `ReleaseWeb.Build` | 검사 후 빌드 |

카카오톡 등의 링크 미리보기에는 절대 주소가 필요합니다. 기본값은 이 저장소의 GitHub Pages 주소입니다. 다른 곳에 올릴 때는 빌드 전에 `HERO_SITE_URL` 환경 변수를 실제 주소로 지정하세요.

## 2. 내 컴퓨터에서 확인

`index.html`을 더블클릭하면 실행되지 않습니다. 로컬 서버로 엽니다.

```powershell
python -m http.server 8765 --directory Build/Web
```

그다음 http://localhost:8765 에 접속합니다.

## 3. 공개

**GitHub Pages**

```powershell
pwsh Tools/publish-pages.ps1
```

`Build/Web`을 `gh-pages` 브랜치에 올립니다. 실행할 때마다 이 브랜치를 커밋 하나로 교체하므로 저장소에 빌드가 쌓이지 않습니다. 처음 한 번은 저장소 관리자가 Settings → Pages에서 Source를 `Deploy from a branch`, Branch를 `gh-pages`와 `/ (root)`로 지정해야 합니다.

**itch.io**

`Build/Web` 안의 파일을 zip으로 묶어 올리고 "This file will be played in the browser"를 선택합니다. 화면 크기는 1152 × 720을 권장하고 Mobile friendly와 Fullscreen button을 켭니다.

서버의 압축 설정은 필요 없습니다. 게임이 직접 압축을 풉니다.

## 알아 둘 점

- 저장과 업적은 브라우저에 보관합니다. 사이트 데이터를 지우거나 비공개 창을 닫으면 사라지고, 다른 기기로 옮겨지지 않습니다.
- 게임 주소의 경로가 바뀌면 이전 주소의 저장을 읽지 못합니다. 배포 주소는 처음부터 정해 두세요.
- 웹 버전에는 WorldLab 시험 장면과 테스트용 실행 인자가 들어가지 않습니다.
- 새 한글 문구에 드문 글자를 썼다면 `Tools/make_font.py`로 폰트를 다시 만드세요. 사용법은 파일 첫머리에 있습니다.

## 캐릭터와 풍차 그림 다시 만들기

걷기와 숨쉬기 동작, 주민, 풍차 날개, 모래시계는 도트 배열에서 만듭니다. 색이나 모양을 고친 뒤 아래 명령을 실행하면 `Assets/Core/Resources/HeroUI`의 그림이 바뀝니다. Python 표준 라이브러리만 사용합니다.

```
python Tools/make_hero.py
python Tools/make_mill.py
python Tools/make_relic.py
```
