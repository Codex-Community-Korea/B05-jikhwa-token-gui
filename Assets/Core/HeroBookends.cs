using UnityEngine;
public sealed partial class GameClock {
    static Texture2D dusk,dawn;
    void DrawVictory(){
        if(!dawn) dawn=Resources.Load<Texture2D>("HeroUI/Dawn");
        var portrait=WorldArt.Get(HeroLook("Hero"));

        GUI.DrawTexture(ScreenRect,dawn,ScaleMode.ScaleAndCrop);
        WorldArt.Center("DemonKingFallen",842,386,109);
        Box(699,447,76,6,"100E1B");
        GUI.DrawTexture(new Rect(655,294,160,160),portrait);
        Trim(48,52,526,381,"211E2B");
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
        Trim(50,468,174,50,"FFCA68","FFE1A1");
        Label(68,479,"R   다시 시작",18,"452A40");
        Trim(234,468,212,50,"211E2B");
        Label(253,479,"C   자동 저장 이어하기",16,"FFE1A1");
        Trim(456,468,265,50,"211E2B");
        Label(476,479,"F   저장 슬롯",16,"FFE1A1");
        CenterText(480,550,noticeTime>0?notice:$"왕실의 보물 포함   금화 {Gold:N0}     ·     공격력 {AttackText}     ·     X   타이틀로",16,"FFE1A1");
    }
}
