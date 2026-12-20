using UnityEngine;
public sealed partial class GameClock {
    static Texture2D dusk,dawn;
    void DrawBookend(bool won){
        if(!dusk) dusk=Resources.Load<Texture2D>("HeroUI/Dusk");
        if(!dawn) dawn=Resources.Load<Texture2D>("HeroUI/Dawn");
        var portrait=WorldArt.Get(won?HeroLook("Hero"):"Hero");

        GUI.DrawTexture(new Rect(0,0,960,600),won?dawn:dusk);
        if(won)WorldArt.Center("DemonKingFallen",842,386,109);
        Box(699,447,76,6,"100E1B");
        GUI.DrawTexture(new Rect(655,294,160,160),portrait);
        Trim(48,52,526,381,"211E2B");
        if(!won){
            Glyph(false,35,23,56,58,82,81,32);
            Label(122,84,"해뜰 마을     /     모험의 시작",17,"FFD074");
            Label(83,128,"빨리감기 히어로",43,"6A4547");
            Label(80,124,"빨리감기 히어로",43,"FFE1A1");
            Label(83,199,$"{Rules.startAge}세의 용사, {Rules.ageLimit}세가 되기 전에 마왕을 물리치세요.",17,"FFF1DC");
            Box(84,241,456,2,"624653");
            Label(83,263,"해뜰 마을에 아침이 밝았습니다.",19,"FFE1A1");
            Label(83,304,"오늘은 마을에서 가장 어린 검사가",17,"C6E6E4");
            Label(83,334,"처음으로 검을 드는 날입니다.",17,"C6E6E4");
        } else {
            DrawBadge(Achievements.Get("victory"),82,80);
            Label(124,83,Route=="마왕전 체험"?"마왕전 체험 완료":"모험 완료    /    "+Route,17,"FFD074");
            Label(80,126,"마왕을 쓰러뜨렸다!",35,"FFE1A1");
            Label(83,191,$"승리 {VictoryAge}세       최연소 {BestAge}세       훈련 {Training}년",18,"FFF1DC");
            Box(84,236,456,2,"624653");
            Label(83,252,"경로별 최연소 기록",16,"8EF3EE");
            for(int n=0;n<paths.Length;n++){
                int y=290+n*37;
                if(paths[n]==Route) Box(80,y-2,462,34,"443046");
                Label(94,y,paths[n],16,"FFF1DC");
                Label(412,y,records[n]>0?records[n]+"세":"미달성",16,"FFD074");
            }
        }
        Trim(50,468,174,50,"FFCA68","FFE1A1");
        Label(68,479,won?"R   다시 시작":"Enter   새 게임",18,"452A40");
        Trim(234,468,212,50,"211E2B");
        Label(253,479,"C   자동 저장 이어하기",16,"FFE1A1");
        Trim(456,468,265,50,"211E2B");
        Label(476,479,"F   저장 슬롯과 마왕전 체험",16,"FFE1A1");
        Label(54,540,noticeTime>0?notice:won?"Esc   타이틀로":"Esc   종료",16,"FFE1A1");
        if(!won && noticeTime<=0) Label(208,540,PathRecords(),14,"A2E2D8");
    }
}

