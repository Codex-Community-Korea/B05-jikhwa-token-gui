using UnityEngine;

public sealed partial class GameClock {
    // Points are measured on the displayed art. The same anchor drives interaction, map and sign.
    public static readonly Vector2 Yard=new Vector2(0,-6);
    public static readonly Vector2 SmithSpot=new Vector2(-7.84f,-4.45f);
    public static readonly Vector2 BankSpot=new Vector2(-1.7f,3.1f);
    public static readonly Vector2 MedicSpot=new Vector2(3.5f,-3.8f);
    public static readonly Vector2 ChildSpot=new Vector2(-4f,0);
    public bool InYard {get;private set;}
    static Vector2 Pixel(Vector2 p)=>new Vector2(480+p.x*50,300-p.y*50);
    public struct Door {
        public int room,to;
        public string label;
        public Vector2 point;
        public Door(int room,int to,float x,float y,string label){
            this.room=room; this.to=to; this.label=label;
            var m=FieldLimit(room);
            point=new Vector2((x-.5f)*(2*m.x+1.92f),(.5f-y)*(2*m.y+1.32f));
        }
    }
    public static readonly Door[] Doors={
        new Door(1,2,.5f,.5f,"이끼 숲"){point=new Vector2(FieldLimit(1).x,1.2f)},
        new Door(2,1,.135f,.802f,"해뜰 마을"),
        new Door(2,7,.687f,.655f,"수정 동굴"),
        new Door(2,5,.913f,.217f,"용의 둥지"),
        new Door(7,2,.053f,.50f,"이끼 숲"),
        new Door(5,2,.432f,.686f,"이끼 숲"),
        new Door(5,4,.86f,.29f,"무너진 성"),
        new Door(4,5,.5f,.86f,"용의 둥지"),
        new Door(4,3,.09f,.406f,"성채 외벽"),
        new Door(4,6,.506f,.38f,"정문"),
        new Door(4,6,.842f,.363f,"약속의 옆문"),
        new Door(3,4,.155f,.625f,"무너진 성"),
        new Door(3,6,.9f,.518f,"마왕의 방"),
        new Door(1,5,.6084f,.404f,"돌다리 → 둥지"),
        new Door(2,4,.348f,.536f,"나무길 → 성"),
        new Door(3,6,.42f,.19f,"무너진 틈")
    };
    bool Locked(Door d)=>d.label=="무너진 틈"?Years<40:d.room==1 && d.to==5 ? Years<5 :
        d.room==2 && d.to==4 ? Years<30 :
        d.room==4 && d.to==6 && (d.label=="정문"?Arena.Count(4)>0:!SideOpen);
    bool FindDoor(out Door found){
        foreach(var door in Doors)
            if(door.room==Arena.Room && Near(door.point)){found=door;return true;}
        found=default;return false;
    }
    // At the ruined castle, keep the feet on the landing below the door sill.
    static Vector2 CastleFloor(int room,Vector2 pos){
        if(room==4){
            float top=pos.x>9.6f?2.65f:2.32f;
            pos.y=Mathf.Min(pos.y,top);
        }else if(room==3 && pos.x>6)pos.y=Mathf.Min(pos.y,Mathf.Max(-.24f,6-(pos.x-6)*2));
        return pos;
    }
    Vector2 arrivalInput,arrivalPoint;
    bool AutoTravel(Vector2 move){
        if(Inside)return false;
        // Holding a direction across a load must not send the player straight back.
        if(arrivalInput!=Vector2.zero && Vector2.Distance(hero.position,arrivalPoint)<2.7f && Vector2.Dot(move.normalized,arrivalInput)>.98f)return false;
        arrivalInput=Vector2.zero;
        Vector2 p=hero.position;
        if(InYard && Vector2.Distance(p,HallExit)<.8f){
            SwitchHall();
        }else{
            if(InYard || !FindDoor(out var d) || Locked(d))return false;
            if(d.room==1 && d.to==2){
                if(p.x<d.point.x-.08f || Mathf.Abs(p.y-d.point.y)>.95f)return false;
            }else if(Vector2.Distance(p,d.point)>.85f)return false;
            Travel();
        }
        arrivalPoint=hero.position;
        arrivalInput=move.normalized;
        return true;
    }
    string LockHint(Door door){
        if(door.label=="무너진 틈")return $"성벽 붕괴까지 {40-Years}년";
        if(door.room==1)return $"복구까지 {5-Years}년 · 동쪽 이끼 숲으로 우회 가능";
        if(door.room==2)return $"성장까지 {30-Years}년 · 북동쪽 용의 둥지로 우회 가능";
        return door.label=="정문"?(Arena.Cracked?"금이 간 골렘을 베거나 50년째까지 기다리세요.":$"골렘에 금이 가려면 {Rules.crackYear-Years}년 남았습니다."):
            HelpYear<0?"어린 시절 꼬마와 맺은 약속이 필요합니다.":$"약속까지 {20+HelpYear-Years}년 남았습니다.";
    }
    void Travel(){
        if(InYard || Ended || title || Journal || Slots.Open || !FindDoor(out var door) || Locked(door))return;
        if(door.to==6) Route=door.label=="무너진 틈"?"무너진 틈":door.room==3?"궁수의 외벽":door.label=="정문"?"골렘의 정문":"약속의 옆문";
        Discharge();
        if(Ended)return;
        SelectRoom(door.to);
        // One-way shortcuts land just inside the ordinary entrance.
        if(door.room==1 && door.to==5)hero.position=Vector2.MoveTowards(Doors[5].point,Vector2.zero,1.9f);
        if(door.room==2 && door.to==4)hero.position=Vector2.MoveTowards(Doors[7].point,Vector2.zero,1.9f);
        foreach(var other in Doors){
            if(other.room!=door.to || other.to!=door.room)continue;
            hero.position=Vector2.MoveTowards(other.point,Vector2.zero,1.75f);
            break;
        }
        noticeTime=0;Checkpoint();
        if(door.to==6 && Route=="약속의 옆문" && Years>=60 && heard.Add("heirGate"))LifeTalk(true);
        if(door.to==6 && Route=="약속의 옆문") Notify(Years>=60?"스승님과의 약속을 지켰습니다.":"약속했잖아요. 제가 열어 드린다고.");
    }
    static void Board(Vector2 foot,string text,int icon=-1,bool locked=false){
        float w=32+text.Length*15+(icon>=0?24:0);
        float x=Mathf.Round(foot.x-w/2), y=Mathf.Round(foot.y-43);
        Box(foot.x-6,y+17,12,28,"251621");Box(foot.x-4,y+19,8,24,"85442D");Box(foot.x-3,y+22,2,19,"CA8854");
        Box(x+3,y-2,w-6,35,"20131C");Box(x,y+1,w,29,"20131C");
        Box(x+2,y+3,w-4,25,"8C4932");Box(x+4,y,w-8,4,"EBB771");
        Box(x+4,y+5,w-8,21,"593027");Box(x+4,y+26,w-8,3,"A45E39");
        for(int i=0;i<2;i++){float u=i==0?x+6:x+w-10;Box(u,y+13,4,5,"211622");Box(u,y+13,3,3,"E7AF66");}
        if(icon>=0) DrawItem((ItemArt)icon,(int)x+12,(int)y+4,23);
        Label(x+(icon>=0?37:14),y+3,text,14,locked?"FF9781":"FFF0BB");
    }
    void Signs(){
        foreach(var d in Doors){
            if(d.room!=Arena.Room)continue;
            var p=Pixel(d.point);
            if(d.room==2 && d.to==4){
                if(!trees)trees=Resources.Load<Texture2D>("TownYears");
                int stage=TreeStage;
                float size=stage<2?75:138;
                if(trees)GUI.DrawTextureWithTexCoords(new Rect(p.x-size/2,p.y-size,size,size),
                    trees,new Rect((stage%2)*.5f+.003f,stage<2?.553f:.02f,.494f,stage<2?.445f:.525f));
            }
            if(d.room==1 && d.to==5){
                for(int i=-3;i<=3;i++){
                    if(Locked(d) && Mathf.Abs(i)<2)continue;
                    Box(p.x+12*i-6,p.y-14,12,29,"483632");
                    Box(p.x+12*i-5,p.y-13,10,25,"B4A085");
                    Box(p.x+12*i-5,p.y-13,10,4,"E9CD99");
                }
            }
            float side=d.point.x>0?-1:1;
            string sign=Locked(d) && d.room==1?$"다리 · {5-Years}년":Locked(d) && d.room==2?$"나무 · {30-Years}년":d.label;
            Board(p+new Vector2(side*93,d.to==2 && d.room==1?-18:19),sign,-1,Locked(d));
            for(int i=0;i<5;i++)Box(p.x-9+i*4,p.y+18+Mathf.Min(i,4-i)*3,4,4,Locked(d)?"CA7562":"FFE18B");
            if(d.label=="약속의 옆문" && SideOpen)AgeSprite("NpcGuard",Years>=40 && Years<50?1:0,Pixel(sideGuard).x,p.y-8,54);
        }
    }
    void TrainingGround(){
        // A fixed room, using the same combat coordinates as the practice lane.
        Box(32,394,896,416,"231927");
        for(int row=0;row<16;row++){
            for(int i=0;i<9;i++){
                int px=37+i*112-(row%2)*56,py=491+row*20;
                Box(px,py,110,19,(row+i)%3==0?"915338":"844831");
                Box(px,py,110,2,"AB6944");Box(px+8,py+9,33,2,"703827");
                Box(px+84,py+6,12,2,"713925");
            }
        }
        Box(32,394,896,94,"392233");
        for(int i=0;i<14;i++){
            int u=32+i*64;
            Box(u+3,396,60,82,"68352C");Box(u+5,396,4,80,"93523B");
            Box(u+32,399,2,74,"502930");
        }
        Box(32,477,896,13,"291927");Box(32,479,896,4,"BF7643");
        foreach(int u in new[]{42,234,702,894}){
            Box(u,394,26,110,"251829");Box(u+4,394,18,105,"984634");Box(u+6,394,4,105,"D37D47");
            Box(u,481,26,6,"DCAC61");
        }
        foreach(int u in new[]{320,640}){
            Box(u-22,395,44,87,"4B2028");Box(u-18,395,36,82,"AD3534");
            Box(u-16,462,32,4,"F3BE61");DrawItem(ItemArt.Sword,u-16,427,32);
        }
        Board(new Vector2(480,482),"수련장",(int)ItemArt.Sword);
        Box(347,531,327,133,"452333");Box(351,535,319,125,"A03F36");
        Box(357,541,307,113,"EBAD5D");Box(361,545,299,105,"863032");
        Box(80,511,101,135,"321C28");Box(87,518,87,119,"160F21");
        Box(80,641,101,7,"DEA15F");Board(new Vector2(130,553),"나가기");
        for(int i=0;i<3;i++)Box(99+i*5,590-i*5,5,6+i*10,"FFCE73");
        for(int i=0;i<2;i++){
            int u=790+i*51;
            Box(u,534,9,89,"3B2124");Box(u+2,534,4,86,"CA8041");
        }
        for(int i=0;i<3;i++){
            Box(781,542+i*24,79,7,"38202B");Box(786,541+i*24,63,3,"D6E3D7");Box(834,537+i*24,4,13,"FFC760");
        }
        int x=558,y=600;
        Box(x-21,y+19,42,7,"65402D");Box(x-5,y-33,10,57,"45242B");Box(x-2,y-29,5,52,"BA7042");
        Box(x-32,y-15,64,8,"4B2A28");Box(x-30,y-14,60,4,"C68847");
        for(int i=-2;i<=2;i++)Box(x+i*6-2,y-18,5,29+(i&1)*4,flash>0?"FFF1BC":"DBA14A");
        Box(x-15,y-9,30,7,"A7372C");Box(x-7,y-13,14,15,"A7372C");Box(x-4,y-10,8,9,"FFE8A5");
        Box(x-11,y-36,22,17,"603224");Box(x-9,y-35,18,14,"F9C56D");
        Box(x-6,y-30,3,4,"351D20");Box(x+4,y-30,3,4,"351D20");
        Box(x-17,y-40,34,6,"6C342A");Box(x-10,y-49,20,9,"B66A36");Box(x-14,y-40,28,3,"FFCA64");
        if(StudentHere)DrawStudent();
        if(ArrowPractice)HeroFX.Draw(HeroFX.Kind.Arrow,new Vector2(480+ArrowX*50,300-Lane*50),64,fxFrame,180);
    }
}
