# 빨리감기 히어로 음원 목록

## 현재 실행본

기준은 원격 9721313를 반영한 integration/core-prep이다. Unity 프로젝트 및 관련 outputs ZIP의 WAV, OGG, MP3, AIFF, FLAC, M4A, MOD, IT, S3M, XM 파일을 조사했다. 프로젝트에 들어 있는 독립 음원 파일은 0개다. Unity가 빌드 안에 패킹한 데이터를 개별 원본 파일로 세지 않았다.

아래 18개는 Assets/Core/HeroScore.cs의 AudioClip.Create와 SetData로 생성한다. Assets/Core/HeroAudio.cs에서 재생한다. 클립 이름은 파일명이 아니다. 생성 코드와 신호 검사는 확인했으며 외부 음원 사용권 증빙이나 작곡 권리 문서는 발견하지 못했다. 라이선스 미확인은 사용 허가 판정을 의미하지 않는다.

|파일명|런타임 이름|경로 및 생성 함수|용도|유형|라이선스 확인|
|---|---|---|---|---|---|
|없음|Hero score 0|Assets/Core/HeroScore.cs · Music(0)|타이틀·마을|런타임 합성|미확인|
|없음|Hero score 1|Assets/Core/HeroScore.cs · Music(1)|숲·동굴|런타임 합성|미확인|
|없음|Hero score 2|Assets/Core/HeroScore.cs · Music(2)|궁수·골렘·용 구역|런타임 합성|미확인|
|없음|Hero score 3|Assets/Core/HeroScore.cs · Music(3)|마왕전|런타임 합성|미확인|
|없음|Hero effect 0|Assets/Core/HeroScore.cs · Effect(0)|기본 공격|런타임 합성|미확인|
|없음|Hero effect 1|Assets/Core/HeroScore.cs · Effect(1)|플레이어 피격|런타임 합성|미확인|
|없음|Hero effect 2|Assets/Core/HeroScore.cs · Effect(2)|일반 처치·알림|런타임 합성|미확인|
|없음|Hero effect 3|Assets/Core/HeroScore.cs · Effect(3)|연도 진행·훈련 진행|런타임 합성|미확인|
|없음|Hero effect 4|Assets/Core/HeroScore.cs · Effect(4)|마왕 처치|런타임 합성|미확인|
|없음|Hero effect 5|Assets/Core/HeroScore.cs · Effect(5)|구르기|런타임 합성|미확인|
|없음|Hero effect 6|Assets/Core/HeroScore.cs · Effect(6)|유효 타격|런타임 합성|미확인|
|없음|Hero effect 7|Assets/Core/HeroScore.cs · Effect(7)|방어·면역|런타임 합성|미확인|
|없음|Hero effect 8|Assets/Core/HeroScore.cs · Effect(8)|감속 시작|런타임 합성|미확인|
|없음|Hero effect 9|Assets/Core/HeroScore.cs · Effect(9)|보스 경고|런타임 합성|미확인|
|없음|Hero effect 10|Assets/Core/HeroScore.cs · Effect(10)|업적 획득|런타임 합성|미확인|
|없음|Hero effect 11|Assets/Core/HeroScore.cs · Effect(11)|패배|런타임 합성|미확인|
|없음|Hero effect 12|Assets/Core/HeroScore.cs · Effect(12)|감속 종료|런타임 합성|미확인|
|없음|Hero effect 13|Assets/Core/HeroScore.cs · Effect(13)|메뉴 전환|런타임 합성|미확인|

## 별도 로컬 오디오 프로젝트

audiomanager-1-audiomanager-2-bgm-sfx와 unity-2d-core-world-ui-npc의 outputs/Hero 기준이다. Assets/Core/AudioManager.cs가 Resources.Load로 찾는 아래 이름은 경로 참조만 존재한다. 실제 파일, 확장자, 라이선스는 확인되지 않았다. 실제 음원 수에 합산하지 않는다.

|파일명 후보|예상 경로|용도|유형|라이선스 확인|
|---|---|---|---|---|
|Main (확장자 미상)|Assets/**/Resources/HeroAudio/Main|메인 BGM|파일 참조만 있음|미확인|
|FastClock (확장자 미상)|Assets/**/Resources/HeroAudio/FastClock|빨리감기 시계|파일 참조만 있음|미확인|
|SeniorClock (확장자 미상)|Assets/**/Resources/HeroAudio/SeniorClock|75세 이상 시계|파일 참조만 있음|미확인|
|Attack (확장자 미상)|Assets/**/Resources/HeroAudio/Attack|공격|파일 참조만 있음|미확인|
|Hit (확장자 미상)|Assets/**/Resources/HeroAudio/Hit|피격|파일 참조만 있음|미확인|
|Monster (확장자 미상)|Assets/**/Resources/HeroAudio/Monster|처치|파일 참조만 있음|미확인|
|Year (확장자 미상)|Assets/**/Resources/HeroAudio/Year|연도|파일 참조만 있음|미확인|
|Clear (확장자 미상)|Assets/**/Resources/HeroAudio/Clear|승리|파일 참조만 있음|미확인|
|Roll (확장자 미상)|Assets/**/Resources/HeroAudio/Roll|구르기|파일 참조만 있음|미확인|
|Training (확장자 미상)|Assets/**/Resources/HeroAudio/Training|훈련|파일 참조만 있음|미확인|
|Save (확장자 미상)|Assets/**/Resources/HeroAudio/Save|저장|파일 참조만 있음|미확인|
|Load (확장자 미상)|Assets/**/Resources/HeroAudio/Load|로드|파일 참조만 있음|미확인|
|GameOver (확장자 미상)|Assets/**/Resources/HeroAudio/GameOver|패배|파일 참조만 있음|미확인|

별도 로컬 프로젝트에는 대체 합성음도 있다. 새 브랜치는 기존 14개 효과음 체계를 유지하며 이 대체 음원을 동시에 재생하지 않는다.

|파일명|클립 이름|경로|용도|유형|라이선스 확인|
|---|---|---|---|---|---|
|없음|Hero0|Assets/Core/HeroAudio.cs · InitAudio|공격|로컬 대체 합성음|미확인|
|없음|Hero1|Assets/Core/HeroAudio.cs · InitAudio|피격|로컬 대체 합성음|미확인|
|없음|Hero2|Assets/Core/HeroAudio.cs · InitAudio|처치|로컬 대체 합성음|미확인|
|없음|Hero3|Assets/Core/HeroAudio.cs · InitAudio|연도·훈련|로컬 대체 합성음|미확인|
|없음|Hero4|Assets/Core/HeroAudio.cs · InitAudio|승리|로컬 대체 합성음|미확인|
|없음|Hero5|Assets/Core/HeroAudio.cs · InitAudio|구르기|로컬 대체 합성음|미확인|

## 취합 결과

기존 지역별 BGM 전환, 감속 피치, M 음소거와 합성음을 유지했다. FFH.Bgm과 FFH.Sfx 설정 키, SetBgmVolume 및 SetSfxVolume을 기존 재생기에 반영했다. 로컬 전용 시계 루프, 저장·로드 전용 클립은 소스가 없어 재생 검증과 이식에서 제외했다. 별도 AudioManager를 중복 배치하지 않는다. 레벨별 청감과 최종 스피커 출력은 수동 확인 대상이다.

