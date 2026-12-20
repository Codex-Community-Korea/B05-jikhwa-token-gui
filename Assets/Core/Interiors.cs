using UnityEngine;

public sealed partial class GameClock {
    int interior;
    bool Inside=>interior!=0;
    static readonly string[] buildings={"","대장간","약국","은행","용사의 집"};
    public static readonly Vector2 HomeDoor=new Vector2(-3.12f,-9.68f);
    static Vector2 EntrancePoint(int id)=>id==1?smith:id==2?medic:id==3?banker:HomeDoor;
    int Entrance(){
        if(Arena.Room==1 && !Inside && !InYard)
            for(int i=1;i<=4;i++)if(Near(EntrancePoint(i)))return i;
        return 0;
    }
    static Vector2 IndoorFloor(Vector2 p)=>new Vector2(Mathf.Clamp(p.x,-7,7),Mathf.Clamp(p.y,-3,0.65f));
    void ChangeInterior(int id){
        hero.position=id==0?EntrancePoint(interior):new Vector2(0,-1.85f);
        interior=id;
        facing=id==0?Vector2.down:Vector2.up;
        roll=slash=flash=noticeTime=0;
        ClearCombat();
        if(feedback)feedback.ResetView();
    }
    int Station(){
        Vector2 p=hero.position;
        if(p.y<=-2.35f && Mathf.Abs(p.x)<1.6f)return 3;
        for(int i=0;i<3;i++)if(Near(new Vector2((i-1)*5,1)))return i;
        return -1;
    }
    string IndoorHint(){
        if(noticeTime>0)return notice;
        int i=Station();
        if(i<0)return "위쪽 세 곳에 다가가 Enter로 이용하세요.    /    아래쪽 문에서 Enter로 마을로 돌아갑니다.";
        if(i==3)return "Enter   마을로 나가기";
        return "Enter   "+(interior==1?SmithLabel(i):interior==2?MedicLabel(i):interior==3?BankLabel(i):places[4,i]);
    }
    void UseInterior(){
        int i=Station();
        if(i<0)return;
        noticeTime=0;
        if(i==3){ChangeInterior(0);return;}
        if(interior==1)SmithService(i);
        else if(interior==2 && i==0){
            Say($"약사　금화 {Price}개로 회복약 한 병을 사시겠어요?");
            pendingTrade=true;
        }
        else if(interior==2)MedicService(i);
        else if(interior==3 && (i==0 && Deposit<0 || i==2 && Deposit>=0)){
            Say(i==0?"은행원　금화 10개를 맡기시겠어요? 10년마다 이자 5개가 붙습니다.":$"은행원　원금과 이자까지 금화 {Balance}개를 모두 찾으시겠어요?");
            pendingTrade=true;
        }
        else if(interior==3)BankService(i);
        else if(i==0)ToggleMenu();
        else if(i==1){
            Say($"용사　{Age}세, 해뜰 마을. 검을 익힌 지 {Training}년. 지금까지 적 {Kills}마리를 쓰러뜨렸다.");
            if(HelpYear>=0)Say(SideOpen?"용사　그 작은 아이가 성문을 지키고 있다. 스무 해 전의 약속을 기억해 줬다.":$"용사　{Rules.startAge+HelpYear}세에 만난 아이가 언젠가 성문을 열어 주겠다고 했다.");
            if(ForgeYear>=0)Say(Blade?"용사　검을 쥐면 대장장이의 거친 손이 떠오른다.":ForgeClosed?"용사　식어 버린 화덕 옆에 편지 한 장만 남았다.":$"용사　{Rules.startAge+ForgeYear}세에 맡긴 검. 스무 해가 지나면 찾으러 가야지.");
            if(Crystal)Say("용사　수호자가 사라진 동굴에서 가져온 수정이 밤에도 빛난다.");
            if(gelQuest==2)Say("용사　약사가 내게 연고를 보여 주었다. 숲에서 묻혀 온 점액이 이렇게 쓰이다니.");
        }else{
            Say(Blade?"용사　명검을 진열했다. 자루가 내 손에 꼭 맞는다.":"용사　명검을 놓을 자리다. 대장간에 검을 맡겨 보자.");
            Say(Crystal?"용사　별빛 수정이 방 안을 은은하게 밝힌다.":"용사　빈 받침대다. 수정 동굴에서 빛나는 돌을 본 사람이 있다던데.");
        }
    }
    static readonly string[,] places={{"","",""},{"대장장이","모루 · 강화","추억"},{"회복약","약사","재료 의뢰"},{"예금","은행원 · 통장","출금"},{"저장 · 불러오기","일기","수집품"}};
    static readonly string[] rugs={"","A44532","267363","314E83","804764"};
    void DrawInterior(){
        string rug=rugs[interior];
        int selected=Station();
        Box(32,94,896,416,"211927");
        Box(68,106,824,366,"483035");
        for(int j=0;j<10;j++){
            int y=242+j*22;
            Box(70,y,820,20,j%2==0?"966144":"86543F");
            for(int x=98+j%3*64;x<886;x+=196)Box(x,y,3,20,"593839");
        }
        for(int x=72;x<890;x+=41){
            Box(x,112,38,124,"674040");Box(x,115,3,118,"805047");
        }
        Box(68,156,824,9,"382535");
        Trim(164,312,632,117,rug,"E3AC66");
        Box(178,324,604,3,"D69E58");Box(178,414,604,3,"D69E58");
        for(int x=198;x<=762;x+=47){
            Box(x,333,6,6,"F6CD83");Box(x,402,6,6,"F6CD83");
        }
        foreach(int x in new[]{105,355,605,855}){
            Box(x-13,169,26,84,"352737");Box(x-9,173,18,78,"965737");
            Box(x-17,192,34,30,"F0983F");Box(x-12,196,24,22,"FFE09C");
            Box(x-20,188,40,6,"33202E");Box(x-20,222,40,6,"33202E");
        }
        for(int i=0;i<3;i++){
            int x=230+i*250;
            Trim(x-86,178,172,91,"342538",selected==i?"FFE597":"B98857");
            Box(x-79,184,158,74,rug);
            Box(x-89,246,178,22,"523239");Box(x-92,238,184,10,"D49253");
            Box(x-90,248,180,4,"8B503A");
            if(interior==1 && i==0 && !ForgeClosed)WorldArt.Center("NpcBlacksmith",x,208,70);
            else if((interior==2 || interior==3) && i==1){
                if(!portraits[0])portraits[0]=Resources.Load<Texture2D>("DialogueA");
                GUI.DrawTextureWithTexCoords(new Rect(x-39,163,78,78),portraits[0],new Rect(interior==2?1f/3:0,0,1f/3,.5f));
            }else if(interior==4 && i==2){
                DrawItem(ItemArt.MasterBlade,x-56,190,44,Blade);DrawItem(ItemArt.StarCrystal,x+10,190,44,Crystal);
            }else if(interior==3 || interior==2 && i==0){
                for(int k=-1;k<=1;k++)DrawItem(interior==3?ItemArt.Coin:ItemArt.Potion,x-18+k*38,195+Mathf.Abs(k)*5,36);
            }else if(interior==1 && i==1){
                Box(x-25,220,50,15,"313042");Box(x-12,202,24,22,"686378");
                Box(x-44,194,88,15,"A6AEC0");DrawItem(CurrentSword,x-24,176,48);
            }else{
                Box(x-41,191,82,44,"562C33");
                for(int d=-1;d<=1;d+=2){
                    Box(x+(d<0?-37:2),187,35,42,"FFE4AB");
                    for(int n=0;n<4;n++)Box(x+(d<0?-32:7),196+n*7,23,2,"AF7850");
                }
            }
            Tag(x,selected==i?160:158,interior==1 && i==0 && ForgeClosed?"편지":places[interior,i]);
            if(selected==i)Box(x-70,266,140,4,"FFDF77");
        }
        Trim(396,446,168,60,rug,selected==3?"FFE597":"BA875A");
        Tag(480,476,"마을로 나가기");
    }
}
