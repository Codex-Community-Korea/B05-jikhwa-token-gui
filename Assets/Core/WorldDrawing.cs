using UnityEngine;
using static WorldArt;
public sealed partial class GameClock {
    static readonly string[] steps={"Walk0","Walk1","Walk2","Walk3"};
    void DrawWorldHero(float x,float y){
        string art=stepTime>0 && roll<=0?steps[(int)(stepTime*10)%4]:"Hero";
        art+=Age>=75?"Age75":Age>=58?"Age58":Age>=38?"Age38":"";
        var tint=GUI.color;
        if(hurt>0) GUI.color=new Color(1,.56f,.54f,1);
        Center(art,x,y-4,64,(slash>0?slashDir:facing).x<0);
        GUI.color=tint;
    }
    void VillageArt(){
        Field("Kingdom",.222f,.395f,.465f,.306f);
        Center("Forge",224,209,96);
        Center(Years<10?"Garden":"GardenTen",392,193,99);
        Center("Guild",645,186,111);
        Center("Alchemy",798,186,114);
        Center("Fountain",490,219,56);
        bool gone=ForgeYear>=0 && SinceForge>=40 && !Blade;
        if(!gone) Center("NpcBlacksmith",230,238,56);
        Center(Years<20?"NpcChild":"NpcGuard",380,Years<20?245:239,Years<20?43:56);
        DrawItem(ItemArt.Coin,665,234,30);
        DrawItem(ItemArt.Potion,783,234,30);
        Tag(230,268,gone?"빈 대장간":"대장간");
        Tag(380,268,Years<20?"꼬마":"성문지기");
        Tag(680,268,"은행"); Tag(798,268,"약사");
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
            case 2: Field("ForestMap",.06f,.19f,.77f,.635f);break;
            case 3: Field("RuinsApproach",.005f,.08f,.49f,.405f);break;
            case 4: Field("RuinsApproach",0,.07f,1,.825f);break;
            case 5: Field("ForestMap",.43f,.11f,.565f,.465f);break;
            case 6: Field("RuinsApproach",.26f,.37f,.48f,.396f);Box(32,94,896,416,"25102E94");break;
        }
    }
    bool mapOpen,showFuture;
    static readonly string[] districts={"Village","Castle","Gate","Plaza","Wall","Hill","House","River","ForestLabel"};
    static readonly Vector2[] pins={new Vector2(1311,1060),new Vector2(1310,302),new Vector2(1310,506),new Vector2(1200,980),new Vector2(102,552),new Vector2(1727,720),new Vector2(1010,1630),new Vector2(2030,1014),new Vector2(2730,920)};
    int district;
    void DrawAtlas(){
        Box(0,0,960,600,"100E1BF8");
        Trim(17,18,769,563,"211E2B");
        const float s=.265625f;
        Draw("Kingdom",24,27,2840*s,2048*s);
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
