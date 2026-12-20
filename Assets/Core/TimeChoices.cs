using UnityEngine;

public sealed partial class GameClock {
    public int KnightYear {get;private set;}=-1;
    public bool Herb {get;private set;}
    public bool Ally {get;private set;}
    public int Price=>Years<10?6:Years>=40 && !Crystal?10:4;
    string Town=>Price==6?"평온":Price==4?"번영":"쇠퇴";
    public static readonly Vector2 KnightSpot=new Vector2(2,1);
    public static readonly Vector2 HerbSpot=new Vector2(-10,-4);
    bool AtKnight=>!Inside && !InYard && Arena.Room==1 && !Ally && Near(KnightSpot);
    bool AtHerb=>Arena.Room==2 && !Herb && !Ally && Near(HerbSpot);
    string KnightStatus=>Ally?"기사 동행 · 공격 +5":Herb?"광장 동쪽 기사에게 약초 전달":KnightYear<0?"광장 동쪽 부상 기사":$"숲 서쪽 약초 또는 {10+KnightYear-Years}년";
    void JoinKnight(){
        Ally=true; Herb=false;
        Publish(); Notify("기사가 합류했습니다. 함께 베기   공격 +5");
    }
    bool KnightAction(){
        if(AtHerb){Herb=true;Notify("치유초를 얻었습니다. 마을 광장 동쪽 기사에게 전해 주세요.");return true;}
        if(!AtKnight)return false;
        if(Herb)JoinKnight();
        else{
            if(KnightYear<0)KnightYear=Years;
            Notify($"기사　이끼 숲 서쪽 입구 근처의 치유초를 구해 주세요. 혼자 회복하려면 {10+KnightYear-Years}년이 걸립니다.");
        }
        return true;
    }
    void DrawKnight(float x,float y){
        if(InYard || Inside || lesson>0 && lesson<8)return;
        if(Ally){
            WorldArt.Center("NpcGuard",x-(facing.x<0?-36:36),y+8,45,facing.x<0);
        }else if(Arena.Room==1){
            var p=Pixel(KnightSpot);
            WorldArt.Center("NpcWoundedKnight",p.x,p.y-2,51);
            Board(p+new Vector2(0,-31),AtKnight?"Enter · 치료":"부상 기사");
        }else if(Arena.Room==2 && !Herb){
            var p=Pixel(HerbSpot);
            Box(p.x-2,p.y-12,4,21,"9BCC56");
            Box(p.x-11,p.y-9,10,6,"48DA92");Box(p.x+2,p.y-15,9,7,"B1F688");
            Board(p+new Vector2(0,-22),AtHerb?"Enter · 채집":"치유초");
        }
    }
}
