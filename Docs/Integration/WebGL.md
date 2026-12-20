# Web 빌드 인수인계

## 준비 판정

현재 프로젝트는 Unity 6000.3.28f1 (8f082d2fe476)이다. 이 PC의 Hub 설치 폴더에서 6000.3.24f1과 6000.3.28f1에는 WebGLSupport가 없으며 6000.6.9f1에만 WebGLSupport, BuildTools, Variations가 있다. 현재 프로젝트 버전의 웹 빌드는 준비되지 않았다. 설치, 버전 변경, Web 빌드 및 브라우저 테스트는 수행하지 않았다.

## 빌드 순서

1. Unity Hub의 Installs에서 6000.3.28f1의 관리 메뉴를 열고 Add modules에서 Web Build Support를 설치한다. 6000.6.9f1의 모듈을 복사하거나 안정 프로젝트를 업그레이드하지 않는다. [Unity Hub 모듈 설치](https://docs.unity.com/en-us/hub/add-modules)
2. 별도 검증 사본에서 File → Build Profiles → Web 프로필을 선택하고 전환한다. Scene List에서 Assets/Main.unity 하나가 활성화돼 있는지 확인한다. 현재 ReleaseHero.Build는 Windows 전용이며 웹 빌드용으로 실행하지 않는다.
3. Core 단독이면 HERO_WORLD를 끈다. World를 합친 경우에만 uGUI와 프리팹, WorldBridge 참조를 확인하고 Web 대상에도 HERO_WORLD를 지정한다. 저장은 Core Hourglass만 사용한다.
4. 첫 검사는 Development Build와 Build And Run으로 진행한다. 실제 호스팅 서버에서도 검사한 뒤 제출 빌드는 Development Build를 끄고 별도 폴더에 만든다. [Unity 웹 빌드 파일](https://docs.unity3d.com/6000.0/Documentation/Manual/webgl-building.html)
5. 현재 기본 템플릿, 데이터 캐싱 켜짐, 스레드 꺼짐, 압축 해제 대체 기능 꺼짐이다. Web 프로필에서 실제 압축 방식을 확인한다. 압축 파일은 호스팅 응답의 Content-Encoding을 gzip 또는 br로 맞추고 WebAssembly는 application/wasm으로 제공한다. 서버 설정이 불가능하면 테스트용으로 압축 해제 또는 Decompression Fallback을 검토한다. 후자는 WebAssembly 스트리밍에 제약이 있다. [Unity 서버 설정](https://docs.unity3d.com/6000.0/Documentation/Manual/webgl-deploying.html)

## 브라우저에서 남은 검사

|항목|판정 기준|
|---|---|
|한글|GameClock.cs가 OS의 맑은 고딕과 Arial을 요청한다. 타이틀, 저장 메뉴, 수첩의 한글을 검사한다. 깨지면 사용권을 확인한 한글 폰트 포함을 검토한다.|
|오디오|첫 클릭 또는 Enter 이후 HeroScore 합성 BGM, 효과음, M 음소거와 감속 피치를 확인한다.|
|입력|캔버스 포커스, 방향키, Tab, Space, Esc, Q·E 동시 입력, 탭 전환 후 키 해제를 확인한다. 브라우저에서 Application.Quit에 의존하지 않는다.|
|저장|동일 배포 주소에서 세 슬롯을 교차 저장하고 새로고침 및 브라우저 재시작 후 업적과 개체 상태까지 확인한다. Windows 검사 결과와 구분한다.|
|월드와 화면|경과 20년 부화·40년 성체는 GameClock.DragonStage를 기준으로 한다. 16:9 및 16:10에서 월드·HUD 겹침과 카메라를 확인한다.|
|성능 및 배포|첫 로딩, 메모리 사용량, 마왕전 프레임, 브라우저 콘솔의 예외와 압축 오류를 확인한다.|
