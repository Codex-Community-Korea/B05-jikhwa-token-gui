using UnityEngine;
using static WorldArt;
public sealed partial class GameClock {
    static readonly string[] steps={"Walk0","Walk1","Walk2","Walk3"};
    string HeroLook(string key)=>key+(Age>=75?"Age75":Age>=58?"Age58":Age>=38?"Age38":"");
    void DrawWorldHero(float x,float y){
        string art=stepTime>0 && roll<=0?steps[(int)(stepTime*10)%4]:"Hero";
        var tint=GUI.color;
        if(hurt>0) GUI.color=new Color(1,.56f,.54f,1);
        bool flip=(slash>0?slashDir:facing).x<0;
        if(roll<=0 && (Arena.Room==2 || Arena.Room==5)){
            var rect=DotRect(new Rect(x-32,y-36,64,64),40,40);
            GUI.DrawTextureWithTexCoords(rect,Get(HeroLook(art)),flip?new Rect(1,0,-1,1):new Rect(0,0,1,1));
        }else Center(HeroLook(art),x,y-4,64,flip);
        GUI.color=tint;
    }
    void VillageArt(){
        FieldImage("Kingdom");
        RoadEnds(-618,-456,2196f/2840,1516f/2048);
        foreach(var house in Current.houses){
            var key=house.key=="Garden" && Years>=10?"GardenTen":house.key;
            var tex=Get(key);
            float px=-618+house.x*2196f/2840, py=-456+house.y*1516f/2048;
            if(key=="Forge" && ForgeYear>=0 && SinceForge>=40)
                AgeSprite(key,2,px,py,Mathf.Round(tex.height*.74f));
            else {
                float h=Mathf.Round(tex.height*.74f),w=Mathf.Round(h*tex.width/tex.height);
                GUI.DrawTexture(new Rect(Mathf.Round(px-w/2),Mathf.Round(py-h/2),w,h),MapImage(key));
            }
            if(Season!=3 && Years>=10 && key!="GardenTen") Ivy(px-tex.width*.23f,py-tex.height*.19f);
            ShopSign(key,px,py);
        }
        TownTrees(); DrawStall();
        bool gone=ForgeYear>=0 && SinceForge>=40;
        var forge=Pixel(smith);var kid=Pixel(child);
        if(!gone) Center("NpcBlacksmith",forge.x+27,forge.y-12,58);
        if(Years<10)Center("NpcChild",kid.x,kid.y-1,45);
        else if(StudentHere)GUI.DrawTexture(new Rect(kid.x-26,kid.y-39,60,Decade==4?62:58),ActorFrame(Decade==4?3:2));
        else AgeSprite("NpcGuard",Years>=60?0:Years>=50?2:Years>=40?1:0,kid.x,kid.y-9,56);
        for(int i=0;i<(Years>=40?5:1);i++){
            int x=110+i*21;
            Box(x,449,15,18,"554557");Box(x+2,446,11,16,"A89EA0");Box(x+6,449,3,10,"685C6D");Box(x+4,452,7,2,"685C6D");
        }
    }
    static void Tag(float x,float y,string text){
        float w=18+text.Length*15;
        Box(x-w/2,y,w,24,"211E2BE8"); Label(x-w/2+7,y-1,text,14,"FFE1A1");
    }
    // The crossing connects the western stairs to the archers' landing.
    static void Rampart(){
        for(int x=177;x<865;x+=86){
            Box(x,357,16,72,"241E26");Box(x+3,357,9,68,"684034");
            Box(x+4,357,3,68,"986345");
            for(int k=0;k<16;k++){
                Box(x+12+k*3,400-k*3,8,12,"2D2026");Box(x+13+k*3,402-k*3,6,6,"86513B");
            }
        }
        Box(161,269,710,105,"211B28");
        for(int i=0;i<39;i++){
            int x=165+i*18,y=273+(i*7%3);
            Box(x,y,17,85,"5D3831");Box(x,y,16,80,i%3==0?"85523B":"966349");
            Box(x,y,3,80,"AB7750");Box(x+7,y+12+i%7*4,2,22,"68402F");
            Box(x+6,y+5,4,4,"412D30");Box(x+6,y+69,4,4,"412D30");
        }
        Box(161,360,710,9,"644131");Box(161,360,710,3,"AB7750");
        for(int i=0;i<9;i++){
            int x=175+i*85;
            Box(x,242,18,44,"2F2330");Box(x+3,246,12,37,"734633");Box(x+3,245,12,6,"D69459");
            Box(x+2,255,14,6,"392F35");Box(x+4,256,10,2,"A79A88");
            if(i==8)continue;
            for(int j=0;j<14;j++){
                int y=253+j*(14-j)/5;
                Box(x+17+j*5,y,6,6,"39232A");Box(x+17+j*5,y+1,6,2,"C89359");
            }
        }
    }
    void WorldField(int room){
        switch(room){
            case 1: VillageArt();break;
            case 2: FieldImage("ForestMap");break;
            case 3: FieldImage("RuinsApproach",.005f,.08f,.55f,.54f);Rampart();break;
            case 4: FieldImage("RuinsApproach");break;
            case 5: FieldImage("DragonRoost");break;
            case 6: if(!drawingMini)break;GUI.DrawTextureWithTexCoords(new Rect(32,94,896,416),MapImage("RuinsApproach"),new Rect(.26f,.234f,.48f,.396f));Box(32,94,896,416,"25102E94");break;
        }
    }
    bool mapOpen,showFuture;
    static readonly string[] districts={"Village","Castle","Gate","Plaza","Wall","Hill","House","River","ForestLabel"};
    static readonly Vector2[] pins={new Vector2(1311,1060),new Vector2(1310,302),new Vector2(1310,506),new Vector2(1200,980),new Vector2(102,552),new Vector2(1727,720),new Vector2(1010,1630),new Vector2(2030,1014),new Vector2(2778,968)};
    int district;
    void DrawAtlas(){
        Box(0,0,960,600,"100E1BF8");
        Trim(17,18,769,563,"211E2B");
        const float s=.265625f;
        GUI.DrawTexture(new Rect(24,27,2840*s,2048*s),MapImage("Kingdom"));
        RoadEnds(24,27,s,s);
        foreach(var p in Current.houses){
            string key=p.key=="Garden" && showFuture?"GardenTen":p.key;
            var tex=Get(key);
            GUI.DrawTexture(new Rect(24+(p.x-tex.width/2f)*s,27+(p.y-tex.height/2f)*s,tex.width*s,tex.height*s),MapImage(key));
            ShopSign(key,24+p.x*s,27+p.y*s,s/.74f);
        }
        var pt=pins[district]*s+new Vector2(24,27);
        Box(pt.x-6,pt.y-6,12,12,"211E2B");Box(pt.x-4,pt.y-4,8,8,"FFCA51");
        Trim(790,18,162,563,"211E2B");
        Label(807,35,"마을 지도",21,"FFE1A1");
        Draw(districts[district],801,87,138,38);
        if(district==8) Draw("Crossing",803,140,136,76);
        else Center(showFuture?"GardenTen":"Garden",870,191,104);
        Draw(showFuture?"RoofTen":"RoofStart",846,253,48,24);
        Draw(showFuture?"StartIdle":"StartSelected",813,292,112,39);
        Draw(showFuture?"TenSelected":"TenIdle",813,336,112,39);
        Label(807,398,"상하   장소 이동",14,"FFE1A1");
        Label(807,430,"좌우   시점 비교",14,"FFE1A1");
        Label(807,462,"Z   수첩",14,"FFE1A1");
        Label(807,494,"Tab   닫기",14,"FFE1A1");
        Label(807,536,"미리보기 전용",14,"9FE3E2");
    }
}
