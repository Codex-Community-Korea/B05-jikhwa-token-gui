using UnityEngine;
using static WorldArt;
public sealed partial class GameClock {
    static readonly string[] steps={"Walk0","Walk1","Walk2","Walk3"};
    string HeroLook(string key)=>key+(Age>=75?"Age75":Age>=58?"Age58":Age>=38?"Age38":"");
    void DrawWorldHero(float x,float y){
        string art=stepTime>0 && roll<=0?steps[(int)(stepTime*10)%4]:"Hero";
        var tint=GUI.color;
        if(hurt>0) GUI.color=new Color(1,.56f,.54f,1);
        Center(HeroLook(art),x,y-4,64,(slash>0?slashDir:facing).x<0);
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
            else Center(key,px,py,Mathf.Round(tex.height*.74f));
        }
        TownTrees();
        Board(Pixel(HomeDoor)+new Vector2(72,8),"용사의 집");
        Board(Pixel(HallDoor)+new Vector2(82,5),"수련장",(int)ItemArt.Sword);
        bool gone=ForgeYear>=0 && SinceForge>=40;
        var forge=Pixel(smith);var kid=Pixel(child);
        if(!gone) Center("NpcBlacksmith",forge.x+27,forge.y-12,58);
        if(Years<20)Center("NpcChild",kid.x,kid.y-(Years<10?1:4),Years<10?45:50);
        else AgeSprite("NpcGuard",Years>=50?2:0,kid.x,kid.y-9,56);
        Board(forge+new Vector2(-42,12),gone?"빈 대장간":"대장간",(int)ItemArt.Sword);
        Board(kid+new Vector2(-60,13),Years<20?"꼬마":Years>=50?"노경비병":"성문지기");
        Board(Pixel(banker)+new Vector2(54,8),"은행",(int)ItemArt.Coin);
        Board(Pixel(medic)+new Vector2(58,8),"약국",(int)ItemArt.Potion);
        for(int i=0;i<(Years>=40?5:1);i++){
            int x=110+i*21;
            Box(x,449,15,18,"554557");Box(x+2,446,11,16,"A89EA0");Box(x+6,449,3,10,"685C6D");Box(x+4,452,7,2,"685C6D");
        }
    }
    static void Tag(float x,float y,string text){
        float w=18+text.Length*15;
        Box(x-w/2,y,w,24,"211E2BE8"); Label(x-w/2+7,y-1,text,14,"FFE1A1");
    }
    void WorldField(int room){
        switch(room){
            case 1: VillageArt();break;
            case 2: FieldImage("ForestMap");break;
            case 3: FieldImage("RuinsApproach",.005f,.08f,.55f,.54f);break;
            case 4: FieldImage("RuinsApproach");break;
            case 5: FieldImage("ForestMap",.38f,.03f,.62f,.66f);break;
            case 6: Field("RuinsApproach",.26f,.37f,.48f,.396f);Box(32,94,896,416,"25102E94");break;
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
        Draw("Kingdom",24,27,2840*s,2048*s);
        RoadEnds(24,27,s,s);
        foreach(var p in Current.houses){
            string key=p.key=="Garden" && showFuture?"GardenTen":p.key;
            var tex=Get(key);
            Draw(key,24+(p.x-tex.width/2f)*s,27+(p.y-tex.height/2f)*s,tex.width*s,tex.height*s);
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
        Label(807,462,"Enter   수첩",14,"FFE1A1");
        Label(807,494,"Tab   닫기",14,"FFE1A1");
        Label(807,536,"미리보기 전용",14,"9FE3E2");
    }
}
