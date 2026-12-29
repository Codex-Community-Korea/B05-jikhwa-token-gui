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
    string Goal(){
        if(Inside)return buildings[interior];
        if(InYard)return ArrowPractice?"화살을 피해 구르기":Training==0?"빨리감기로 검술 수련하기":"왼쪽 출구로 마을 돌아가기";
        if(Arena.Room==1 && Herb)return "광장 동쪽 기사에게 치유초 전달";
        if(Crystal && !Reward && (Arena.Room==1 || Arena.Room==7))return "마을 약사에게 보상 받기";
        switch(Arena.Room){
            case 1:return Training==0?"서쪽 수련장에서 검술 배우기":BondHere>=0 && !Met(BondHere)?$"광장의 {bondList[BondHere].name} 만나기":"마을 동쪽 끝에서 이끼 숲으로";
            case 2:return "북동쪽 용의 둥지로 이동";
            case 3:return Arena.Waiting?"계단을 올라 성루로":Arena.Count(3)>0?"해골 궁수 포위망 돌파":"오른쪽 성문 통과하기";
            case 4:return Arena.Count(4)>0?"골렘을 피해 외벽 길 찾기":"열린 정문으로 들어가기";
            case 5:return "북동쪽 아치 너머 성으로";
            case 7:return Crystal?"이끼 숲으로 돌아가기":"수정 수호자 처치하기";
            default:return Arena.Waiting?"왕좌의 마왕에게 접근":"마왕 쓰러뜨리기";
        }
    }
    static readonly string[] controlKeys={"W A S D","J","X","K","구르기 직후 J","Q","E  /  H","Tab  /  F  /  M","T"};
    static readonly string[] controlActions={"이동 · 메뉴 선택","바라보는 방향으로 공격 · 대화 · 입장 · 확인","일시정지","바라보는 방향으로 구르기 · 메뉴에서 뒤로","0.25초 안에 누르면 지나온 길을 따라 베기","빨리감기 · 수련장 안에서만 수련 가능","감속 게이지 사용  /  회복약 사용","수첩과 지도  /  저장 슬롯  /  음소거","수련장에서 회피 훈련 시작 · 종료"};
    void DrawHelp(){
        Box(ScreenRect.x,ScreenRect.y,ScreenRect.width,ScreenRect.height,"080714B8");
        Trim(148,42,664,516,"211E2B");
        Label(186,65,"키 설명",25,"FFE1A1");
        Label(699,73,"K   뒤로",16,"B8CFDC");
        Label(300,75,"방향키 · Z · Space로도 조작할 수 있습니다",14,"B8CFDC");
        Box(186,115,588,2,"775947");
        for(int i=0;i<controlKeys.Length;i++){
            Label(195,130+i*35,controlKeys[i],17,"FFCC78");
            Label(368,130+i*35,controlActions[i],17,"FFF1DC");
        }
        Box(186,455,588,1,"775947");
        CenterText(480,484,EncounterTip(),16,"FFE0A1");
        CenterText(480,521,$"수련 {Training}년     공격력 {AttackText}     이동 {Speed}%     {(Blade?"명검":"일반 검")}     수명 {Rules.ageLimit}세",15,"89EFEA");
    }
    void DrawFieldNotice(){
        bool loot=lootTime>0;
        if(noticeTime<=0 && !loot)return;
        float heroY=(HeroPoint-Scroll).y;
        int y=heroY>=120 && heroY<300?395:202;
        if(noticeTime>0){
            bool titled=noticeHeading.Length>0;
            var style=TextStyle(titled?18:19,TextAnchor.MiddleCenter,true,false);
            style.normal.textColor=new Color(1,.94f,.83f);
            var content=new GUIContent(notice);
            int width=Mathf.Clamp(Mathf.CeilToInt(style.CalcSize(content).x)+64,322,730);
            int height=Mathf.Max(28,Mathf.CeilToInt(style.CalcHeight(content,width-40)));
            int h=height+(titled?61:27);
            int top=y-h/2-(loot?20:0);
            Trim(480-width/2,top,width,h,"211B2BF5","D6A05C");
            if(titled)CenterText(480,top+28,noticeHeading,23,"FFCB73");
            GUI.Label(new Rect(500-width/2,top+(titled?45:13),width-40,height),content,style);
            y=top+h+26;
        }
        if(loot){
            Trim(340,y-21,280,43,"191929F3","956C46");
            DrawItem(ItemArt.Coin,358,y-11,22);
            CenterText(423,y,$"금화 +{lootGold}",16,"FFD077");
            Box(476,y-10,2,20,"836350");
            CenterText(545,y,"공격력 +"+Tenths(lootKills),16,"98EDCD");
        }
    }
    static void StatusPanel(int x,int w,bool glass){
        if(glass)Box(x,9,w,69,"1C192C70");
        else Trim(x,9,w,69,"1C192CED","80604D");
    }
    void DrawStatus(){
        float hp=(float)HP/Rules.maxHP;
        if(hp<=.25f && !Ended && !Journal && !Slots.Open && !PauseOpen){
            for(int i=0;i<10;i++){
                int d=i*3;
                string red="E02839"+Mathf.RoundToInt((10-i)*(9+3*Mathf.Sin(Time.unscaledTime*4))).ToString("X2");
                ScreenRim(d,3,red);
            }
        }
        var anchor=GUI.matrix;
        bool under=(HeroPoint-Scroll).y<110 && speech.Count==0;
        // Thumb buttons fill the lower part of a touch screen, so the bar stays up and turns to glass there.
        bool glass=under && HeroPad.Shown;
        if(under && !glass)GUI.matrix=anchor*Matrix4x4.Translate(new Vector3(0,392,0));
        StatusPanel(16,435,glass);
        StatusPanel(460,225,glass);
        StatusPanel(694,250,glass);
        Heart();
        Label(68,15,$"{HP}/{Rules.maxHP}",18,hp<=.25f?"FF8879":"FFF1DC");
        Meter(34,54,138,hp,"D63448","FF9070");
        Box(195,19,2,51,"735947");
        if(Arena.Room==6 && !Arena.Waiting && !Ended)Arena.DrawBossStatus();
        else{
            Label(213,15,"현재 목표",14,"FFCA74");
            Label(213,44,Goal(),15,"FFF1DC");
        }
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
        Label(830,14,"공격 "+AttackText,15,"F3CB9B");
        Label(830,44,styleNames[Style],15,styleColors[Style]);
        GUI.matrix=anchor;
    }
}
