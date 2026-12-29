using UnityEngine;

// This ending is distinct from the playable rooms. It never overwrites a pre-boss save.
public sealed partial class GameClock {
    enum Ceremony { None, FadeOut, Arrival, Offer, Present, Open, Farewell, White, Return }
    Ceremony ceremony;
    float ceremonyTime,festivalTime;
    const int KingsGift=1000;
    const int KingDots=52,ChestDots=59;
    internal bool Celebrating=>ceremony!=Ceremony.None;
    RenderTexture feast;
    bool previewFeast;
    Vector2 guestPosition;
    bool walking,walkingLeft;
    static readonly Vector2[] guests={
        new Vector2(315,302),new Vector2(650,321),new Vector2(279,437),
        new Vector2(754,431),new Vector2(190,266),new Vector2(480,159)
    };
    string GuestName(int i)=>i switch {
        0=>Ally?"기사":"부상 기사",1=>Decade==0?"아이":LifeName,
        2=>"대장장이",3=>"약사",4=>"은행원",_=>"국왕"
    };
    int NearestGuest(){
        for(int i=0;i<guests.Length;i++)
            if((guestPosition-guests[i]).sqrMagnitude<84*84)return i;
        return -1;
    }
    void FarewellTalk(int i){
        string line=i switch{
            0=>Ally?"마지막 화살을 쏠 때 손이 조금 떨렸습니다. 그래도 용사님 등 뒤라서 버틸 수 있었죠.":
                Herb?"치유초를 여기까지 가져오셨군요. 어서 이 붕대를 풀고 저도 박수를 치고 싶습니다.":"마을을 떠나실 때 한쪽 무릎도 못 펴던 놈이, 오늘은 여기까지 걸어왔습니다.",
            1=>Decade==0?(HelpYear>=0?"용사님! 오늘은 열쇠 안 잃어버렸어요. 이따 마을까지 제가 앞장설게요!":"왕관보다 그 검이 더 멋져요! 저도 내일부터 수련장에 갈래요."):
                SideOpen?"그날 가르쳐 주신 첫걸음이 수로 끝까지 이어졌네요. 돌아갈 때는 큰길로 같이 가요.":"내일 아침에 수련장에 들르세요. 다들 용사님 이야기를 듣고 싶어 해요.",
            2=>Blade?"내가 만든 검이 마왕까지 베어 냈구먼. 이리 주게. 오늘은 칼집에 자네 이름을 새겨 주지.":"검에 이가 꽤 나갔구먼. 맡겨 두게. 이번엔 스무 해씩 안 기다려도 되네.",
            3=>Crystal?"동굴에 별빛이 돌아왔어요. 오늘은 약 대신 차를 한 잔 드릴까요?":"오늘만큼은 약병을 내려놓으세요. 따뜻한 차를 끓여 뒀어요.",
            4=>Deposit>=0?$"맡기신 돈이 벌써 {Balance}닢입니다. 왕실의 보물은 따로 세어 드릴까요?":"저 상자를 여기까지 옮기는 데 장정 넷이 필요했다지요. 금화는 제가 세어 봤습니다.",
            _=>"길을 나서기 전에 그대의 이야기를 한 번 더 들려주겠나?"
        };
        Say(GuestName(i)+"　"+line);
        if(i==5)QueueEpilogue();
    }
    static bool FeastFloor(Vector2 point){
        if(point.x<123 || point.x>837 || point.y<164 || point.y>500 && Mathf.Abs(point.x-480)>54)return false;
        if(Mathf.Abs(point.x-480)<58 && Mathf.Abs(point.y-277)<51)return false;
        foreach(var p in guests)if((point-p).sqrMagnitude<44*44)return false;
        return true;
    }
    void WalkFeast(float dt,Vector2 move){
        walking=move.sqrMagnitude>.001f;
        if(move.x!=0)walkingLeft=move.x<0;
        var step=move*210*Mathf.Min(.1f,dt);
        var right=guestPosition+Vector2.right*step.x;
        if(FeastFloor(right))guestPosition=right;
        var down=guestPosition-Vector2.up*step.y;
        if(FeastFloor(down))guestPosition=down;
        if(guestPosition.y>=560)StageFeast(Ceremony.White);
    }
    void ReleaseFeast(){
        if(!feast)return;
        feast.Release();Destroy(feast);feast=null;
    }
    static readonly string[] petals={"FFC951","FF7976","F7EEE6","9DF3D2","FF9CB2"};
    void BeginCelebration(){
        ceremony=Ceremony.FadeOut;ceremonyTime=festivalTime=0;
        guestPosition=new Vector2(480,365);walking=walkingLeft=false;
        Slowing=false;attackHeld=false;
        speech.Clear();lastPortrait=-1;
    }
    void StageFeast(Ceremony next){
        ceremony=next;ceremonyTime=0;
        if(next==Ceremony.Open){
            if(!previewFeast)Gold+=KingsGift;
            PlayTone(4);
        }
        if(next==Ceremony.None){
            ReleaseFeast();
            previewFeast=false;
        }
    }
    void StepFeast(float dt,bool accept,bool back,Vector2 move){
        ceremonyTime+=dt;
        if(ceremony!=Ceremony.FadeOut)festivalTime+=dt;
        if(ceremony==Ceremony.Farewell){
            if(Reading(accept,back)){walking=false;return;}
            if(accept && NearestGuest()>=0){walking=false;FarewellTalk(NearestGuest());return;}
            WalkFeast(dt,move);return;
        }
        switch(ceremony){
            case Ceremony.FadeOut:
                if(ceremonyTime>=1.15f)StageFeast(Ceremony.Arrival);
                break;
            case Ceremony.Arrival:
                if(ceremonyTime>=2.5f || (accept && ceremonyTime>=.75f))StageFeast(Ceremony.Offer);
                break;
            case Ceremony.Offer:
                if(accept){StageFeast(Ceremony.Present);PlayTone(3);}
                break;
            case Ceremony.Present:
                if(ceremonyTime>=.85f)StageFeast(Ceremony.Open);
                break;
            case Ceremony.Open:
                if((accept || back || ceremonyTime>2.5f) && ceremonyTime>.45f)StageFeast(Ceremony.Farewell);
                break;
            case Ceremony.White:
                if(ceremonyTime>=1.05f){
                    if(!previewFeast){ClearStory();title=true;OpenFront(ResultPage);}
                    StageFeast(Ceremony.Return);
                }
                break;
            case Ceremony.Return:
                if(ceremonyTime>=.65f)StageFeast(Ceremony.None);
                break;
        }
    }
    static void WhiteCurtain(float opacity){
        var v=ScreenRect;
        Box(v.x,v.y,v.width,v.height,"FFFFFF"+Mathf.RoundToInt(255*Mathf.Clamp01(opacity)).ToString("X2"));
    }
    // The shop portraits normally end at the counter. Complete the robes for a standing guest.
    static readonly string[] apron={
        "    #plwwwyywwwlp#",
        "    #lpwwwwwwwwpl#",
        "   #plpwwwwwwwwplp#",
        "   #lppwwwwwwwwppl#",
        "  #lpppwwwwwwwwpppl#",
        "  #pppwwwwwwwwwwppp#",
        "  #pppyyyyyyyyyyppp#",
        "  ##################",
        "     #bb#    #bb#",
        "    #bbb#    #bbb#",
        "    #####    #####"};
    static readonly string[] coat={
        "    #nnnnywwynnnn#",
        "    #nnnnywwynnnn#",
        "   #nnnnnywwynnnnn#",
        "   #nnnny#bb#ynnnn#",
        "   #nnny#dbbd#ynnn#",
        "   #yyy#d#  #d#yyy#",
        "    ##ddd#  #ddd##",
        "     #bbb#  #bbb#",
        "     #bbb#  #bbb#",
        "    #bbbb#  #bbbb#",
        "    ######  ######"};
    static void DrawStandingClerk(Vector2 p,bool medic){
        var head=medic?herbalist:teller;
        var lower=medic?apron:coat;
        var rect=DotRect(new Rect(p.x,p.y-3,0,0),22,head.Length-1+lower.Length);
        float unit=rect.width/22;
        for(int j=0;j<head.Length-1+lower.Length;j++){
            string row=j<head.Length-1?head[j]:lower[j-head.Length+1];
            for(int i=0,end;i<row.Length;i=end){
                end=i+1;while(end<row.Length && row[i]==row[end])end++;
                int c="#twplsfrgybdn".IndexOf(row[i]);
                if(c>=0)Box(rect.x+i*unit,rect.y+j*unit,(end-i)*unit,unit,clerkColors[c]);
            }
        }
    }
    void DrawGuests(){
        for(int i=0;i<5;i++){
            var p=guests[i];
            WorldArt.Center("Shadow",p.x,p.y+22,15);
            if(i==0 && Ally)GUI.DrawTexture(DotRect(new Rect(p.x,p.y-5,0,0),30,32),ActorFrame(0));
            else if(i==0)GUI.DrawTexture(DotRect(new Rect(p.x,p.y,0,0),34,32),WorldArt.Get("NpcWoundedKnight"));
            else if(i==1){
                if(Decade==0)GUI.DrawTexture(DotRect(new Rect(p.x,p.y,0,0),20,28),WorldArt.Get("NpcChild"));
                else if(StudentHere)GUI.DrawTexture(DotRect(new Rect(p.x,p.y,0,0),30,32),ActorFrame(Decade==4?3:2));
                else AgeSprite("NpcGuard",Decade==5?2:0,p.x,p.y-4,58,true);
            }else if(i==2)GUI.DrawTexture(DotRect(new Rect(p.x,p.y-5,0,0),30,35),WorldArt.Get("NpcBlacksmith"));
            else DrawStandingClerk(p,i==3);
        }
        // A sill and two brass-capped jambs frame the only walkable exit.
        for(int side=-1;side<=1;side+=2){
            int x=480+side*76;
            Box(x-16,516,32,85,"261D29");Box(x-12,522,24,78,"916349");Box(x-7,526,9,74,"C69160");
            Trim(x-21,511,42,35,"795047","F1BD63");
        }
        Box(420,553,120,8,"61333A");Box(420,553,120,3,"E5B265");
        int bob=Mathf.RoundToInt(2*Mathf.Sin(festivalTime*4));
        for(int j=0;j<5;j++)Box(465+3*j,534+3*j+bob,30-6*j,3,"FFDF86");
    }
    void DrawFestival(){
        var window=ScreenRect;
        // Fixed-size pixel art, centred and extended into the overscan on wide displays.
        int cols=Mathf.CeilToInt(Screen.width/(float)DotSize);
        int rows=Mathf.CeilToInt(Screen.height/(float)DotSize);
        var floor=DotRect(window,cols,rows);
        if(!feast || feast.width!=cols || feast.height!=rows){
            ReleaseFeast();
            feast=new RenderTexture(cols,rows,0,RenderTextureFormat.ARGB32){filterMode=FilterMode.Point};
            var saved=RenderTexture.active;
            var art=Resources.Load<Texture2D>("HeroUI/Feast");
            var oldFilter=art.filterMode;
            art.filterMode=FilterMode.Bilinear;
            Graphics.Blit(art,feast);
            art.filterMode=oldFilter;
            RenderTexture.active=saved;
        }
        GUI.DrawTexture(floor,feast,ScaleMode.StretchToFill);
        float walk=ceremony==Ceremony.Arrival?Mathf.SmoothStep(0,1,ceremonyTime/2.2f):1;
        bool free=ceremony==Ceremony.Farewell || ceremony==Ceremony.White;
        float heroY=free?guestPosition.y:Mathf.Lerp(window.yMax+30,365,walk);
        float heroX=free?guestPosition.x:480;
        float kingY=Mathf.Lerp(94,159,walk);
        int frame=(int)(festivalTime*9);
        Rect Sprite(float x,float y,int n)=>DotRect(new Rect(x,y,0,0),n,n);
        void Spark(float x,float y,int width,int height,string color){
            var box=DotRect(new Rect(x,y,0,0),width,height);
            Box(box.x,box.y,box.width,box.height,color);
        }
        WorldArt.Center("Shadow",480,kingY+38,15);
        DrawFace(37,Sprite(480,kingY,KingDots));
        if(free)DrawGuests();
        WorldArt.Center("Shadow",heroX,heroY+22,14);
        GUI.DrawTextureWithTexCoords(Sprite(heroX,heroY-4,40),WorldArt.Get(HeroLook(walk<1 || walking?steps[frame%4]:"Hero")),
            walkingLeft?new Rect(1,0,-1,1):new Rect(0,0,1,1));
        if(ceremony==Ceremony.Present || ceremony==Ceremony.Open || free){
            bool open=ceremony!=Ceremony.Present;
            float giftY=Mathf.Lerp(205,277,open?1:Mathf.SmoothStep(0,1,ceremonyTime/.74f));
            WorldArt.Center("Shadow",480,giftY+39,21);
            DrawFace(open?39:38,Sprite(480,giftY,ChestDots));
            if(open)for(int i=0;i<12;i++){
                float a=i*Mathf.PI/6,t=Mathf.Repeat(ceremonyTime*1.2f+i*.37f,1);
                float x=480+Mathf.Cos(a)*(44+16*t),y=giftY+Mathf.Sin(a)*(41+10*t);
                int r=1+Mathf.RoundToInt(4*Mathf.Sin(t*Mathf.PI));
                Spark(x,y,r+2,1,"FFF99B");Spark(x,y,1,r+2,"FFFBD3");
            }
        }
        for(int i=0;i<35;i++){
            float x=window.x+Mathf.Repeat(i*137.43f+Mathf.Sin(i+festivalTime*2)*26,window.width);
            if(Mathf.Abs(x-480)<58)continue;
            float y=window.y+Mathf.Repeat(i*29.2f+festivalTime*(48+i%17*3),window.height);
            Spark(x,y,i%3==1?2:4,i%3==1?4:2,petals[i%petals.Length]);
        }
        if(ceremony==Ceremony.Offer){
            Trim(104,429,752,140,"211B2B","D9AA61");
            float kingSide=FaceDots*Mathf.Max(1,Mathf.RoundToInt(118*GUI.matrix.m00/FaceDots))/GUI.matrix.m00;
            DrawFace(36,new Rect(174-kingSide/2,499-kingSide/2,kingSide,kingSide));
            Label(258,444,"국왕",22,"FFCD73");
            Label(258,480,"용사여, 들리는가? 오늘 저 종은 그대를 위해 울리네.",18,"FFF1DC");
            Label(258,511,"왕실의 보물을 받아 주시오!",18,"FFF1DC");
            Label(732,529,"Z  받기",16,"9DE7CF");
        }
        if(ceremony==Ceremony.Open){
            Trim(293,432,374,104,"211B2BF8","E3B35F");
            CenterText(480,463,"왕실의 보물",23,"FFCE6F");
            CenterText(480,499,previewFeast?"미리보기   ·   금화 +1,000":$"금화 +{KingsGift:N0}     ·     처치 보상 공격력 +0.1",16,"FFF1DC");
            Trim(390,542,180,39,"211B2BF8","BD9358");
            CenterText(480,561,"Z   인사하러 가기",16,"FFF1DC");
        }
        if(ceremony==Ceremony.Arrival)FadeCurtain(1-ceremonyTime/.8f);
        if(ceremony==Ceremony.Farewell){
            if(ReadingDialogue)DrawStory();
            else{
                int guest=NearestGuest();
                string hint=guest>=0?GuestName(guest)+"     Z  대화":guestPosition.y>=465 && Mathf.Abs(guestPosition.x-480)<92?
                    (previewFeast?"아래로 나가면 플레이로 돌아갑니다.":"아래로 나가면 모험의 결과를 확인합니다."):
                    ceremonyTime<4?"다가가서 Z로 인사하세요. 아래쪽 문으로 나갈 수 있어요.":null;
                if(hint!=null){
                    int w=guest>=0?250:462;
                    Trim(480-w/2,23,w,46,"211B2BF8","CC945A");
                    CenterText(480,45,hint,16,"FFE1A1");
                }
            }
        }
        if(ceremony==Ceremony.White)WhiteCurtain(ceremonyTime/.85f);
    }
    static void FadeCurtain(float alpha){
        var v=ScreenRect;
        if(alpha>0)Box(v.x,v.y,v.width,v.height,"000000"+Mathf.RoundToInt(255*Mathf.Clamp01(alpha)).ToString("X2"));
    }
}
