using UnityEngine;

public sealed partial class GameClock {
    // Points are measured on the displayed art. The same anchor drives interaction and the map.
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
        new Door(2,5,.919f,.201f,"용의 둥지"),
        new Door(7,2,.053f,.50f,"이끼 숲"),
        new Door(5,2,.134f,.784f,"이끼 숲"),
        new Door(5,4,.859f,.231f,"무너진 성"),
        new Door(4,5,.5f,.86f,"용의 둥지"),
        new Door(4,3,.09f,.406f,"성루 계단"),
        new Door(4,6,.506f,.38f,"정문"),
        new Door(4,6,.842f,.363f,"약속의 옆문"),
        new Door(3,4,.5f,.94f,"무너진 성"){point=new Vector2(0,-8.8f)},
        new Door(3,6,.9f,.518f,"마왕성 안쪽"){point=new Vector2(7.1f,3.4f)},
        new Door(1,5,.6084f,.404f,"돌다리 → 둥지"),
        new Door(2,4,.348f,.536f,"나무길 → 성"),
        new Door(3,6,.42f,.19f,"무너진 틈"){point=new Vector2(-7.1f,3.4f)}
    };
    bool Locked(Door d)=>d.room==3 && d.to==6 && d.label!="무너진 틈"?Arena.Count(3)>0:d.label=="무너진 틈"?Years<40:d.room==1 && d.to==5 ? Years<5 :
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
        }else if(room==3){
            pos.y=Mathf.Clamp(pos.y,-8.85f,3.65f);
            if(pos.y< -3.15f && Mathf.Abs(pos.x)>1.48f)pos.y=-3.15f;
        }else if(room==6)pos.y=Mathf.Clamp(pos.y,-5.85f,3.5f);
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
            if(Application.isPlaying && (d.room==2 && d.to==5 || d.room==5 && d.to==2)){
                jump=JumpMode.CrossOut;
                darkness=0;
                arrivalInput=move.normalized;
                return true;
            }
            Travel();
        }
        arrivalPoint=hero.position;
        arrivalInput=move.normalized;
        return true;
    }
    string LockHint(Door door){
        if(door.label=="무너진 틈")return $"성벽 붕괴까지 {40-Years}년";
        if(door.room==3)return $"궁수 {Arena.Count(3)}명을 쓰러뜨리면 열립니다";
        if(door.room==1)return $"복구까지 {5-Years}년 · 동쪽 이끼 숲으로 우회 가능";
        if(door.room==2)return $"성장까지 {30-Years}년 · 북동쪽 용의 둥지로 우회 가능";
        return door.label=="정문"?(Arena.Cracked?"금이 간 골렘을 베거나 50년째까지 기다리세요.":$"골렘에 금이 가려면 {Rules.crackYear-Years}년 남았습니다."):
            HelpYear<0?"어린 시절 꼬마와 맺은 약속이 필요합니다.":$"약속까지 {20+HelpYear-Years}년 남았습니다.";
    }
    void Travel(){
        if(InYard || Ended || title || Journal || Slots.Open || !FindDoor(out var door) || Locked(door))return;
        if(door.to==6) Route=door.label=="무너진 틈"?"무너진 틈":door.room==3?"궁수의 외벽":door.label=="정문"?"골렘의 정문":"약속의 옆문";
        if(door.to==6)scoutSupport=Route=="약속의 옆문" && Years>=30;
        Discharge();
        if(Ended)return;
        SelectRoom(door.to);
        // One-way shortcuts land just inside the ordinary entrance.
        if(door.room==1 && door.to==5)hero.position=Doors[5].point+new Vector2(1.72f,1.13f);
        if(door.room==2 && door.to==4)hero.position=Vector2.MoveTowards(Doors[7].point,Vector2.zero,1.9f);
        if(door.to!=3)foreach(var other in Doors){
            if(other.room!=door.to || other.to!=door.room)continue;
            // Offsets follow the bends in each road, measured from the arch to the landing.
            if(other.room==5 && other.to==2)hero.position=other.point+new Vector2(1.72f,1.13f);
            else if(other.room==2 && other.to==5)hero.position=other.point+new Vector2(-.52f,-1.58f);
            else if(other.room==5 && other.to==4)hero.position=other.point+new Vector2(-1.37f,-1.18f);
            else hero.position=Vector2.MoveTowards(other.point,Vector2.zero,1.75f);
            break;
        }
        noticeTime=0;Checkpoint();
        if(door.to==6 && Route=="약속의 옆문" && Years>=60 && heard.Add("heirGate"))LifeTalk(true);
        if(door.to==6 && Route=="약속의 옆문") Notify(Years>=60?"스승님의 지도가 길을 밝혀 주었습니다.":"마을 정찰대가 찾아낸 수로로 잠입했습니다.");
    }
    void DrawPassages(){
        foreach(var d in Doors){
            if(d.room!=Arena.Room)continue;
            var p=Pixel(d.point);
            if(d.room==2 && d.to==4){
                int stage=TreeStage;
                float size=stage<2?75:138;
                SeasonTree(new Rect(p.x-size/2,p.y-size,size,size),
                    new Rect((stage%2)*.5f+.003f,stage<2?.553f:.02f,.494f,stage<2?.445f:.525f));
            }
            if(d.room==1 && d.to==5){
                for(int i=-3;i<=3;i++){
                    if(Locked(d) && Mathf.Abs(i)<2)continue;
                    Box(p.x+12*i-6,p.y-14,12,29,"483632");
                    Box(p.x+12*i-5,p.y-13,10,25,"B4A085");
                    Box(p.x+12*i-5,p.y-13,10,4,"E9CD99");
                }
            }
            if(d.label=="약속의 옆문" && SideOpen)AgeSprite("NpcGuard",Years>=40 && Years<50?1:0,Pixel(sideGuard).x,p.y-8,54);
        }
    }
    void TrainingGround(){
        if(!trainingRoom)trainingRoom=Resources.Load<Texture2D>("HeroUI/TrainingRoom");
        DrawRoomBase(80,380,800,452);
        DrawLiving(new Rect(80,380,800,451.2f),trainingRoom,new Rect(0,0,1,1),true,true);
        for(int i=0;i<3;i++) Box(119+i*5,627-i*5,5,6+i*10,"FFCE73");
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
