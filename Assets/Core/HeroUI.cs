using UnityEngine;

public sealed partial class GameClock {
    // Icon rectangles use top-left pixels in the team's original HUD and stats art.
    static Texture2D hudSource,statsSource;
    static void Glyph(bool heart,int sx,int sy,int sw,int sh,int x,int y,int size){
        if(Event.current.type!=EventType.Repaint) return;
        if(!hudSource) hudSource=Resources.Load<Texture2D>("HeroUI/HudFrame");
        if(!statsSource) statsSource=Resources.Load<Texture2D>("HeroUI/StatsBar");
        var tex=heart?hudSource:statsSource;
        if(!tex) return;
        GUI.DrawTextureWithTexCoords(new Rect(x,y,size,size),tex,
            new Rect((float)sx/tex.width,1f-(float)(sy+sh)/tex.height,(float)sw/tex.width,(float)sh/tex.height));
    }
    internal static void Trim(int x,int y,int w,int h,string fill,string rim="BA8758"){
        Box(x+6,y,w-12,h,"0C0B16");Box(x,y+6,w,h-12,"0C0B16");
        Box(x+7,y+2,w-14,h-4,rim);Box(x+2,y+7,w-4,h-14,rim);
        Box(x+8,y+4,w-16,h-8,fill);Box(x+4,y+8,w-8,h-16,fill);
    }
    static void Meter(int x,int y,int w,float value,string color,string light){
        Box(x,y,w,14,"0C0B16"); Box(x+2,y+2,w-4,10,"42354B");
        int n=Mathf.RoundToInt((w-4)*Mathf.Clamp01(value));
        if(n>0){Box(x+2,y+2,n,10,color);Box(x+2,y+2,n,3,light);}
        for(int i=1;i<10;i++) Box(x+2+i*(w-4)/10,y+2,1,10,"211E2B");
    }
    void DrawStatus(){
        if(externalStats && !Ended && !Journal && !Slots.Open){
            // World HUD supplies age, attack, speed and reserve. Keep health, meters and inventory.
            var previous=GUI.matrix;
            GUI.matrix=previous*Matrix4x4.Translate(Vector3.right*HeaderInset);
            Trim(29,4,730,86,"211E2B");
            Glyph(true,24,23,40,36,43,14,30);
            Label(80,14,$"체력 {HP}/{Rules.maxHP}",15,"FFF1DC");
            Meter(183,20,154,(float)HP/Rules.maxHP,HP*4<=Rules.maxHP?"CB382B":"D63448","FF9070");
            Glyph(false,35,23,56,58,355,13,30);
            Meter(393,20,94,(float)Progress,"BF5B2A","FFCA51");
            Glyph(false,683,22,54,60,504,13,30);
            Meter(544,20,184,Reserve/Mathf.Max(.01f,Rules.Lifetime*Rules.secondsPerYear),"398AA5","8EF3EE");
            Box(45,45,698,1,"574151");
            DrawItemBar();
            GUI.matrix=previous;
            return;
        }
        Trim(29,4,902,86,"211E2B");
        Glyph(true,24,23,40,36,43,14,30);
        Label(80,14,$"체력 {HP}/{Rules.maxHP}",15,"FFF1DC");
        Meter(183,20,154,(float)HP/Rules.maxHP,HP*4<=Rules.maxHP?"CB382B":"D63448","FF9070");
        Glyph(false,35,23,56,58,355,13,30);
        Label(389,13,$"{Age}세",17,Age>=Rules.ageLimit-5?"FF956D":"FFE1A1");
        Meter(448,20,94,(float)Progress,"BF5B2A","FFCA51");
        Glyph(false,683,22,54,60,560,13,30);
        Label(594,14,$"E  감속 {Reserve:0.0}초",15,"89EFEA");
        Meter(719,20,184,Reserve/Mathf.Max(.01f,Rules.Lifetime*Rules.secondsPerYear),"398AA5","8EF3EE");
        Box(45,45,870,1,"574151");
        DrawItemBar();
        Label(736,48,$"공격 {Attack}    이동 {Speed}%",14,"FFE1A1");
    }
    void DrawDefeat(){
        Box(32,94,896,416,"100E1BC4");
        Trim(195,141,570,302,"211E2B");
        Box(227,195,506,2,"704449");
        Label(235,158,"빨리감기 히어로    /    모험 종료",18,"FFE1A1");
        DrawBadge(Achievements.Get("fallen"),238,222);
        Label(287,214,HP<=0?"쓰러졌습니다":"수명이 다했습니다",27,"FF9577");
        Label(237,268,$"{names[Arena.Room]}     {Age}세     훈련 {Training}년     처치 {Kills}",17,"FFF1DC");
        Box(227,316,506,2,"574151");
        Label(236,334,"R  다시 시작       C  자동 저장 이어하기",18,"FFE1A1");
        Label(236,381,"F  저장 슬롯       Esc  타이틀로",17,"9DE2D9");
    }
}
