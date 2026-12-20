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
    Vector2 IndoorFloor(Vector2 p){
        p.x=Mathf.Clamp(p.x,-7,7);
        float x=480+p.x*50;
        // Keep feet clear of the beds, writing chairs, forge and marble counters.
        float limit=interior switch{
            1=>x<220 || x>755?328:315,
            2=>x<210?342:x>725?326:318,
            3=>x<405 || x>560?326:305,
            _=>x<255 || Mathf.Abs(x-540)<38?328:310
        };
        p.y=Mathf.Clamp(p.y,-3.42f,(322-limit)/50);
        return p;
    }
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
        if(p.y<=-2.76f && Mathf.Abs(p.x)<1.32f)return 3;
        if(p.y>=-1.05f)for(int i=0;i<3;i++)if(Mathf.Abs(p.x*50+480-ServiceX(i))<76)return i;
        return -1;
    }
    string IndoorHint(){
        if(noticeTime>0)return notice;
        int i=Station();
        if(i<0)return "위쪽 표시 앞에서 Z로 이용하세요.    /    아래쪽 문에서 Z로 나가기";
        if(i==3)return "Z   마을로 나가기";
        return "Z   "+(interior==1?SmithLabel(i):interior==2?MedicLabel(i):interior==3?BankLabel(i):places[4,i]);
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
    // One sheet of rooms, in reading order: home, forge, pharmacy, bank.
    static Texture2D rooms,trainingRoom;
    static readonly int[] tiles={0,1,2,3,0};
    static readonly int[,] counters={{0,0,0},{235,452,674},{248,476,747},{287,480,670},{188,524,798}};
    int ServiceX(int i)=>counters[interior,i];
    static void DrawRoomBase(int x,int y,int w,int h){
        var r=ScreenRect;
        Box(r.x,r.y+y-80,r.width,r.height+24,"201925");
        Box(x-10,y-7,w+20,h+20,"100D18");
        Box(x-5,y-4,w+10,h+10,"513744");
    }
    // Each row is one pixel high. The counter hides the lower body.
    static readonly string[] herbalist={
        "        #######",
        "      ##ttttttt##",
        "     #twwwwwwwwwt#",
        "    #twttttwwwwwtt#",
        "    #tt#ppp####ttt#",
        "   #tt#ppplpppp#tt#",
        "   #tg#pllpplppp#t#",
        "   #gg#pppspsspp#t#",
        "   #gyg#pssffffp#t#",
        "   #pgp#f#fff#ff#t#",
        "   #plp#f#fff#ff#p#",
        "   #pppsfrffffrf#lp#",
        "    #lp#sfffffs#pp#",
        "   #pp#tt#sss#tt#lp#",
        "   #lp#wwtygytww#pp#",
        "  #tp#ptwwtytwwtp#pt#",
        "  #tw#pptwwtwwtpp#wt#",
        "  #tt#lyppptpppyl#tt#",
        "  #ss#pppptytpppp#ss#",
        "  #ff#pppptytpppp#ff#",
        "  ###################"
    };
    static readonly string[] teller={
        "       ########",
        "     ##bbbbbbbb##",
        "    #bbdddbbddddb#",
        "    #bdddbbbbbbbdb#",
        "   #dbbb#ssssss#bb#",
        "   #bbb#sfffffff#b#",
        "    #bb#ffbbffbbfb#",
        "    #db#yyyy#yyyyy#",
        "    #sb#y#wfyfy#wy#",
        "    #fs#yyyyfsyyyy#",
        "     #sfffsfffsff#",
        "      #sffbbbbbf#",
        "     #yyssffffs#y#",
        "    #ynnny#ss#ynny#",
        "   #nnnyyn#ww#nyynn#",
        "  #ndnnnyn#tt#nynnnd#",
        "  #ndnn#yn#yy#ny#nnd#",
        "  #nnnn#yn#ww#ny#nnn#",
        "  #yyyy#ny#tt#yn#yyy#",
        "  #ffff#ny#yy#yn#fff#",
        "  ###################"
    };
    static readonly string[] clerkColors={"211527","E5B974","FFF1C6","714073","BD74B2","C97952","FFCF91","EC886B","468F61","FFCB54","302038","555071","363869"};
    static void DrawClerk(int x,bool medic){
        if(Event.current.type!=EventType.Repaint)return;
        var rows=medic?herbalist:teller;
        for(int j=0;j<rows.Length;j++){
            string row=rows[j];
            for(int k=0,end;k<row.Length;k=end){
                end=k+1;
                while(end<row.Length && row[end]==row[k])end++;
                int index="#twplsfrgybdn".IndexOf(row[k]);
                if(index>=0)Box(x-33+3*k,239+3*j,3*(end-k),3,clerkColors[index]);
            }
        }
    }
    static void ShopSign(int x,int y,bool active,string text){
        var style=new GUIStyle(GUI.skin.label){fontSize=16,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,padding=new RectOffset()};
        if(korean)style.font=korean;
        int half=Mathf.Max(50,Mathf.CeilToInt(style.CalcSize(new GUIContent(text)).x/2)+23);
        Trim(x-half,y,half*2,36,active?"6A3926":"422532",active?"FFDD82":"C88B52");
        foreach(int side in new[]{-1,1}){
            int pin=x+side*(half-13);
            Box(pin-2,y+16,5,5,"211527");Box(pin-2,y+15,4,4,active?"FFF1AC":"DFA55F");
        }
        style.normal.textColor=active?new Color32(255,240,157,255):new Color32(255,222,170,255);
        GUI.Label(new Rect(x-half,y,half*2,36),text,style);
    }
    void DrawInterior(){
        if(!rooms)rooms=Resources.Load<Texture2D>("HeroUI/Rooms");
        int tile=tiles[interior];
        DrawRoomBase(80,80,800,452);
        GUI.DrawTextureWithTexCoords(new Rect(80,80,800,451.2f),rooms,
            new Rect(tile%2*.5f, tile<2?.5f:0,.5f,.5f));
        if(interior==1 && !ForgeClosed) WorldArt.Center("NpcBlacksmith",ServiceX(0)+26,295,64);
        if(interior==2 || interior==3)DrawClerk(ServiceX(1),interior==2);
        int selected=Station();
        for(int i=0;i<3;i++){
            int x=ServiceX(i);
            if(selected==i){
                string label=interior==1 && i==0 && ForgeClosed?"편지":places[interior,i];
                Tag(x,interior==1 && i==0?187:207,label);
            }
            int y=interior==1 && i==0?225:(interior==2 || interior==3) && i==1?226:selected==i?246:267;
            for(int j=0;j<3;j++){
                int w=14-j*4;
                Box(x-w/2-2,y+j*3-1,w+4,6,"352431");
                Box(x-w/2,y+j*3,w,3,selected==i?"FFDD7B":"F2E4B2");
            }
        }
    }
}

