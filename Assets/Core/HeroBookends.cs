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
        Label(53,447,$"왕실의 보물 포함   금화 {Gold:N0}     공격력 {AttackText}     처치 {Kills}",16,"FFE1A1");
        for(int i=0;i<resultNames.Length;i++){
            var area=new Rect(50+i*226,482,212,52);
            bool active=cursor==i,hover=area.Contains(Event.current.mousePosition);
            Trim((int)area.x,(int)area.y,212,52,active?"FFCA68":"211E2B",active || hover?"FFE1A1":"8A6A55");
            CenterText(area.center.x,area.center.y-1,resultNames[i],18,active?"452A40":"FFE1A1");
            if(hover && Event.current.type==EventType.MouseDown && Event.current.button==0){
                Event.current.Use();cursor=i;FrontInput(0,0,true,false);return;
            }
        }
        CenterText(268,560,noticeTime>0?notice:"방향키  선택          Z  확인",15,"FFE1A1");
    }
    void ShareResult(){
        string text=$"빨리감기 히어로 — {VictoryAge}세에 마왕을 쓰러뜨렸다!\n경로: {Route} · 훈련 {Training}년 · 처치 {Kills}";
        HeroShare.Send(text);
        Notify(Application.isMobilePlatform?"공유할 앱을 골라 주세요.":"결과를 복사했습니다. 원하는 곳에 붙여 넣으세요.");
    }
}
