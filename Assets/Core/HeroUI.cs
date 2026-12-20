using UnityEngine;

public sealed partial class GameClock {
    // Icon rectangles use top-left pixels in the team's original HUD and stats art.
    static Texture2D hudSource,statsSource;
    static void Glyph(bool heart,int sx,int sy,int sw,int sh,int x,int y,int size){
        if(Event.current.type!=EventType.Repaint) return;
        if(!hudSource) hudSource=WorldArt.Get("HudFrame");
        if(!statsSource) statsSource=WorldArt.Get("StatsBar");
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
    bool helpOpen;
    string Goal(){
        if(Inside)return buildings[interior]+"  ·  Enter로 이용";
        if(InYard)return ArrowPractice?"화살을 피해 구르기":Training==0?"허수아비로 검술 수련하기":"왼쪽 출구로 마을 돌아가기";
        if(Crystal && !Reward && (Arena.Room==1 || Arena.Room==7))return "마을 약사에게 보상 받기";
        switch(Arena.Room){
            case 1:return Training==0?"서쪽 수련장에서 검술 배우기":"마을 동쪽 끝에서 이끼 숲으로";
            case 2:return "북동쪽 용의 둥지로 이동";
            case 3:return "오른쪽 성문 통과하기";
            case 4:return Arena.Count(4)>0?"골렘을 피해 외벽 길 찾기":"열린 정문으로 들어가기";
            case 5:return "북동쪽 아치 너머 성으로";
            case 7:return Crystal?"이끼 숲으로 돌아가기":"수정 수호자 처치하기";
            default:return "마왕 쓰러뜨리기";
        }
    }
    void DrawHelp(){
        Box(ScreenRect.x,ScreenRect.y,ScreenRect.width,ScreenRect.height,"080714B8");
        Trim(180,89,600,426,"211E2B");
        Label(216,115,"조작법",24,"FFE1A1");
        Label(614,122,"F1  /  Esc   닫기",15,"B8CFDC");
        Box(216,162,528,2,"775947");
        string[] keys={"WASD","방향키  /  J","Space","Q  /  E","Enter  /  H","Tab  /  F  /  M","수련장"};
        string[] actions={"이동","방향 공격  /  바라보는 쪽 베기","구르기","빨리감기  /  저장한 시간으로 감속","주민과 대화  /  회복약 사용","수첩과 지도  /  저장 슬롯  /  음소거","허수아비 앞 J + Q 수련  /  T 회피 훈련"};
        for(int i=0;i<keys.Length;i++){
            Label(217,178+i*36,keys[i],16,"FFCC78");
            Label(380,178+i*36,actions[i],16,"FFF1DC");
        }
        Box(216,438,528,1,"775947");
        Label(217,455,$"훈련 {Training}년     공격 {Attack}     이동 {Speed}%     {(Blade?"명검":"일반 검")}     수명 {Rules.ageLimit}세",15,"89EFEA");
    }
    void DrawStatus(){
        float hp=(float)HP/Rules.maxHP;
        if(hp<=.25f && !Ended && !Journal && !Slots.Open && !helpOpen){
            for(int i=0;i<10;i++){
                int d=i*3;
                string red="E02839"+Mathf.RoundToInt((10-i)*(9+3*Mathf.Sin(Time.unscaledTime*4))).ToString("X2");
                ScreenRim(d,3,red);
            }
        }
        var anchor=GUI.matrix;
        if((HeroPoint-Scroll).y<110 && speech.Count==0)
            GUI.matrix=anchor*Matrix4x4.Translate(new Vector3(0,392,0));
        Trim(16,9,435,69,"1C192CED","80604D");
        Trim(460,9,225,69,"1C192CED","80604D");
        Trim(694,9,250,69,"1C192CED","80604D");
        Glyph(true,24,23,40,36,32,16,28);
        Label(68,15,$"{HP}/{Rules.maxHP}",18,hp<=.25f?"FF8879":"FFF1DC");
        Meter(34,54,138,hp,"D63448","FF9070");
        Box(195,19,2,51,"735947");
        Label(213,15,"현재 목표",14,"FFCA74");
        Label(213,44,Goal(),15,"FFF1DC");
        var old=GUI.matrix;
        if(winding){
            float t=Mathf.Repeat(Time.unscaledTime*1.6f,1);
            RotateLocal(180*Mathf.SmoothStep(0,1,t),new Vector2(488,36));
        }
        int r=winding?23:16;
        Glyph(false,35,23,56,58,488-r,36-r,r*2);
        GUI.matrix=old;
        Label(519,12,$"{Age}세",19,Age>=Rules.ageLimit-5?"FF956D":"FFE1A1");
        Label(519,44,$"감속 {Reserve:0.0}초",15,"89EFEA");
        if(winding || Slowing)Label(602,15,Slowing?"감속 중":"빨리감기",15,"FFCA51");
        DrawItem(ItemArt.Coin,715,15,23);
        Label(744,14,$"금화 {Gold}",15,"FFE1A1");
        DrawItem(ItemArt.Potion,715,45,23,Potions>0);
        Label(744,44,$"약 {Potions}",15,"A5EBDA");
        Label(850,28,"F1 도움말",14,"B8CFDC");
        GUI.matrix=anchor;
    }
    void DrawDefeat(){
        Box(ScreenRect.x,ScreenRect.y,ScreenRect.width,ScreenRect.height,"100E1BC4");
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
