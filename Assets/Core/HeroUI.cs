using UnityEngine;

public sealed partial class GameClock {
    // Icon rectangles use top-left pixels in the team's original HUD and stats art.
    static Texture2D hudSource,clockCutout;
    static void Heart(){
        if(Event.current.type!=EventType.Repaint)return;
        if(!hudSource)hudSource=WorldArt.Get("HudFrame");
        GUI.DrawTextureWithTexCoords(new Rect(32,16,28,28),hudSource,
            new Rect(24f/hudSource.width,1-59f/hudSource.height,40f/hudSource.width,36f/hudSource.height));
    }
    static Texture2D ClockFace(){
        if(clockCutout)return clockCutout;
        var raw=WorldArt.Get("StatsBar");
        const int width=56,height=58;
        var px=raw.GetPixels(35,raw.height-23-height,width,height);
        // The original clock has a solid gold rim. Clear the margin outside it row by row.
        for(int y=0;y<height;y++){
            int a=y*width,b=a+width-1;
            while(a<=b && px[a].r<.53f)px[a++]=Color.clear;
            while(b>=a && px[b].r<.53f)px[b--]=Color.clear;
        }
        clockCutout=new Texture2D(width,height,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
        clockCutout.SetPixels(px);clockCutout.Apply(false,true);
        return clockCutout;
    }
    void YearBar(int x,int y,int w){
        int unit=w/4;
        for(int i=0;i<4;i++){
            float fill=Mathf.Clamp01((float)Progress*4-i);
            int col=x+i*unit;
            Box(col,y,unit-2,14,"0D0D1C");
            Box(col+2,y+2,unit-6,10,"494153");
            if(fill>0)Box(col+2,y+2,Mathf.Round((unit-6)*fill),10,seasonColors[i]);
            if(i==Season)Box(col+2,y+2,unit-6,3,seasonColors[i]);
        }
    }
    internal static void SlowMeter(int x,int y,int w,double value,int years,bool active=false){
        float fraction=Mathf.Clamp01((float)value/Mathf.Max(.001f,years*Rules.secondsPerYear));
        Meter(x,y,w,fraction,active?"40DBE9":"299ABA",active?"D3FFFF":"83F0ED");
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
        if(Inside)return buildings[interior]+"  ·  Z로 이용";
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
        string[] keys={"방향키  /  Shift","Z","Space","Q  /  E","Z  /  H","Tab  /  F  /  M","수련장"};
        string[] actions={"이동  /  달리기","바라보는 방향으로 공격","구르기 종료 후 0.5초 안에 Z로 궤적 베기","연도와 계절 선택  /  감속 게이지 사용","대화 · 입장 · 확인  /  회복약 사용","수첩과 지도  /  저장 슬롯  /  음소거","허수아비를 벤 뒤 Q 수련  /  T 회피 훈련"};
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
        if((HeroPoint-Scroll).y<110)
            GUI.matrix=anchor*Matrix4x4.Translate(new Vector3(0,392,0));
        Trim(16,9,435,69,"1C192CED","80604D");
        Trim(460,9,225,69,"1C192CED","80604D");
        Trim(694,9,250,69,"1C192CED","80604D");
        Heart();
        Label(68,15,$"{HP}/{Rules.maxHP}",18,hp<=.25f?"FF8879":"FFF1DC");
        Meter(34,54,138,hp,"D63448","FF9070");
        Box(195,19,2,51,"735947");
        Label(213,15,"현재 목표",14,"FFCA74");
        Label(213,44,Goal(),15,"FFF1DC");
        GUI.DrawTexture(new Rect(469,16,26,27),ClockFace());
        Label(499,15,$"{Age}세",16,Age>=Rules.ageLimit-5?"FF956D":"FFE1A1");
        YearBar(544,23,96);
        CenterText(657,29,seasonNames[Season],14,seasonColors[Season]);
        Label(477,44,Slowing?"감속 중":"감속",14,Slowing?"CCFFFF":"89EFEA");
        SlowMeter(544,51,128,Reserve,Years,Slowing);
        DrawItem(ItemArt.Coin,715,15,23);
        Label(744,14,$"금화 {Gold}",15,"FFE1A1");
        DrawItem(ItemArt.Potion,715,45,23,Potions>0);
        Label(744,44,$"약 {Potions}",15,"A5EBDA");
        Label(850,28,"F1 도움말",14,"B8CFDC");
        GUI.matrix=anchor;
    }
}
