using UnityEngine;
public sealed partial class GameClock {
    static Texture2D dusk,dawn;
    // The younger the winner, the better the rank. The next goal is always one step away.
    static readonly int[] rankAges={22,29,49,69};
    static readonly string[] rankNames={"S","A","B","C","D"};
    static readonly string[] rankTitles={"시간을 앞지른 영웅","젊은 영웅","황금기의 영웅","세월의 영웅","마지막 모험"};
    static readonly string[] rankColors={"FFD774","8EE6A8","7FC8F5","C9A6F0","E8A07C"};
    bool newBest;
    public static int RankOf(int age){
        int i=0;
        while(i<rankAges.Length && age>rankAges[i])i++;
        return i;
    }
    public static string NextGoal(int best){
        int rank=RankOf(best);
        return rank>0?$"{rankAges[rank-1]}세 이하로 이겨서 {rankNames[rank-1]}등급":
            best>Rules.startAge?$"{best-1}세에 이겨서 기록 깨기":"가장 젊은 기록! 인연 다섯 명 모두 만나기";
    }
    void DrawVictory(){
        if(!dawn) dawn=Resources.Load<Texture2D>("HeroUI/Dawn");
        GUI.DrawTexture(ScreenRect,dawn,ScaleMode.ScaleAndCrop);
        WorldArt.Center("DemonKingFallen",842,386,109);
        Box(699,447,76,6,"100E1B");
        DrawHero(new Rect(655,294,160,160),AgeLook(Age),Vector2.right,IdlePose(Time.unscaledTime));
        Trim(48,52,526,381,"211E2B");
        DrawBadge(Achievements.Get("victory"),82,72);
        Label(124,75,Route=="마왕전 체험"?"마왕전 체험 완료":"모험 완료    /    "+Route,17,"FFD074");
        Label(80,108,"마왕을 쓰러뜨렸다!",30,"FFE1A1");
        int rank=RankOf(VictoryAge);
        Trim(80,158,156,92,"30283F","CA9557");
        CenterText(158,195,VictoryAge+"세",44,"FFF1DC");CenterText(158,234,"승리 나이",14,"C7C0D6");
        Trim(246,158,92,92,"30283F",rankColors[rank]);
        CenterText(292,195,rankNames[rank],48,rankColors[rank]);CenterText(292,234,"등급",14,"C7C0D6");
        Label(354,162,rankTitles[rank],18,rankColors[rank]);
        Label(354,191,newBest?"최연소 신기록!":$"최연소 기록  {BestAge}세",17,newBest && Mathf.Repeat(Time.unscaledTime,1)<.6f?"FFFBD8":"FFD074");
        Label(354,220,$"만난 인연  {BondCount} / {BondTotal}",17,"9EE8CD");
        // Every rank on the hero's whole life, with this win and the best one marked.
        const int left=84,wide=456;
        float At(int age)=>Mathf.Round(wide*Mathf.Clamp01((age-Rules.startAge)/(float)Rules.Lifetime));
        Box(left-3,268,wide+6,22,"0C0B16");
        for(int i=0;i<rankNames.Length;i++){
            float x=i==0?0:At(rankAges[i-1]+1),end=i<rankAges.Length?At(rankAges[i]+1):wide;
            Box(left+x,271,end-x-1,16,rankColors[i]+(i==rank?"FF":"70"));
            CenterText(left+(x+end)/2,279,rankNames[i],13,"241629");
        }
        if(BestAge>0 && BestAge!=VictoryAge)Box(left+At(BestAge)-1,265,3,28,"FFFFFF");
        Box(left+At(VictoryAge)-3,263,7,32,"2A2030");Box(left+At(VictoryAge)-1,265,3,28,"FFD774");
        Label(left,300,"다음 도전",16,"FFCC74");Label(left+82,300,NextGoal(BestAge),16,"8EF3EE");
        Box(84,332,456,2,"624653");
        Label(84,341,"길별 최연소 기록",14,"C7C0D6");
        for(int n=0;n<paths.Length;n++){
            int x=84+n%2*230,y=366+n/2*30;
            if(paths[n]==Route)Box(x-4,y-3,222,27,"443046");
            Label(x+4,y,paths[n],15,"FFF1DC");
            Label(x+150,y,records[n]>0?records[n]+"세":"미달성",15,"FFD074");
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
        CenterText(268,560,noticeTime>0?notice:"A D  선택          J  확인",15,"FFE1A1");
    }
    void ShareResult(){
        string text=$"빨리감기 히어로 — {VictoryAge}세에 마왕을 쓰러뜨렸다! ({rankNames[RankOf(VictoryAge)]}등급)\n경로: {Route} · 인연 {BondCount}/{BondTotal} · 훈련 {Training}년 · 처치 {Kills}";
        HeroShare.Send(text);
        Notify(Application.isMobilePlatform?"공유할 앱을 골라 주세요.":"결과를 복사했습니다. 원하는 곳에 붙여 넣으세요.");
    }
}
