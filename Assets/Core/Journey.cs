using UnityEngine;

public sealed partial class GameClock
{
    public int HelpYear {get; private set;} = -1;
    public int ForgeYear {get; private set;} = -1;
    public bool Blade {get; private set;}
    public bool SideOpen => HelpYear>=0 && Years-HelpYear>=20;
    public string Route {get; private set;}="";
    int SinceForge => Years-ForgeYear;
    string notice="";
    float noticeTime;
    static readonly Vector2 smith=new Vector2(-5,1);
    static readonly Vector2 child=new Vector2(-2,1);
    static readonly string[] names={"","해뜰 마을","이끼 숲","성채 외벽","무너진 성","용의 둥지","마왕의 방","수정 동굴"};
    static readonly int[] previous={0,0,1,4,5,2,0,2};
    static readonly int[] next={0,2,5,6,0,4,0,0};
    void Notify(string text){
        PlayTone(2); notice=text; noticeTime=3.4f;
    }
    bool Near(Vector2 point)=>Vector2.Distance(hero.position,point)<1.4f;
    public void Interact(){
        if(Ended || Slots.Open || Arena.Room!=1) return;
        if(VisitMarket()) return;
        if(Near(child)){
            if(HelpYear>=0) Notify(SideOpen?"약속대로 성의 옆문을 열어 뒀어요.":$"제가 문을 열려면 {20-Years+HelpYear}년 더 기다려 주세요.");
            else if(Years>=20) Notify("성문지기와는 어릴 때부터 알던 사이만 약속을 맺을 수 있어요.");
            else{
                HelpYear=Years;
                Notify("잃어버린 열쇠를 찾아 주셨네요! 20년 뒤 제가 옆문을 열어 드릴게요.");
            }
        } else if(Near(smith)){
            if(Blade) Notify($"명검을 장착했습니다. 공격력 +{Rules.bladeBonus}");
            else if(ForgeYear<0){
                ForgeYear=Years;
                Notify("검을 맡겼습니다. 20년 뒤부터 40년이 되기 전에 찾으세요.");
            }else if(SinceForge>=40) Notify("대장간이 비어 있습니다. 맡긴 검은 사라졌습니다.");
            else if(SinceForge<20) Notify($"아직 담금질 중입니다. {20-SinceForge}년 뒤에 오세요.");
            else{ Blade=true; Notify($"명검을 받았습니다! 공격력 +{Rules.bladeBonus}"); Publish(); }
        }else Notify("마을 왼쪽의 대장간이나 꼬마에게 가까이 다가가세요.");
    }
    // Exits use the player's feet, independent of the character art.
    public void Travel(float horizontal,float vertical=0){
        if(Ended || Journal || Slots.Open) return;
        int room=Arena.Room;
        Vector2 p=hero.position;
        if(room==2 && vertical>0 && p.y>=3.44f && Mathf.Abs(p.x)<1.3f){
            SelectRoom(7); hero.position=new Vector2(-6.8f,0); noticeTime=0; Checkpoint(); return;
        }
        if(horizontal==0) return;
        if(horizontal<0 && p.x<=-7.94f && Mathf.Abs(p.y)<1 && previous[room]!=0){
            SelectRoom(previous[room]);
            hero.position=new Vector2(6.8f,room==3?2.25f:0);
            if(room==7) hero.position=new Vector2(0,2.5f);
            noticeTime=0; Checkpoint();
            return;
        }
        if(horizontal<0 || p.x<7.94f || room==6) return;
        int dest=next[room];
        if(room==4){
            if(noticeTime>0 && Mathf.Abs(p.y)<=1.25f && Arena.Count(4)>0) return;
            if(p.y>1.25f) dest=3;
            else if(p.y< -1.25f){
                if(!SideOpen){ if(noticeTime>0) return; Notify(HelpYear<0?"어린 시절 꼬마와 맺은 약속이 필요합니다.":$"약속까지 {20+HelpYear-Years}년 남았습니다."); return; }
                Route="약속의 옆문"; dest=6;
            } else{
                if(Arena.Count(4)>0){ Notify(Arena.Cracked?"금이 간 골렘을 한 번 베세요.":$"골렘에 금이 가려면 {Rules.crackYear-Years}년이 더 필요합니다."); return; }
                Route="골렘의 정문"; dest=6;
            }
        }else if(Mathf.Abs(p.y)>=1) return;
        if(room==3) Route="궁수의 외벽";
        if(dest==0) return;
        SelectRoom(dest);
        if(dest!=6) hero.position=new Vector2(-6.8f,0);
        noticeTime=0;
        Checkpoint();
        if(Route=="약속의 옆문") Notify("약속했잖아요. 제가 열어 드린다고.");
    }
    string Hint(){
        if(noticeTime>0) return notice;
        switch(Arena.Room){
            case 1:
                if(Near(banker)) return Deposit<0?"Enter   금화 10개 예금    /    10년마다 이자 5개":$"Enter   예금 찾기    /    현재 {Balance}개";
                if(Near(medic)) return Crystal&&!Reward?"Enter   수정 동굴 보상 받기":"Enter   회복약 구입   금화 6개    /    의뢰   수정 수호자 처치";
                if(Near(smith)) return Blade?$"명검 장착 중   +{Rules.bladeBonus}":ForgeYear<0?"Enter   검 맡기기    /    20년 후 수령":SinceForge>=40?"문을 닫은 대장간":SinceForge>=20?$"Enter   명검 받기    /    {40-SinceForge}년 뒤 소멸":$"명검 완성까지 {20-SinceForge}년";
                if(Near(child)) return HelpYear<0 && Years<20?"Enter   꼬마의 열쇠 찾아주기":"Enter   대화하기";
                return "허수아비 왼쪽에서 Q + 오른쪽 방향키로 훈련하세요. 오른쪽으로 걸으면 숲입니다.";
            case 7: return Crystal?"별빛 수정 획득! 마을 약사에게 보상을 받으세요.":"수호자가 빛나면 고리 모양 탄막을 피하세요. 왼쪽은 이끼 숲입니다.";
            case 2: return $"슬라임은 {Rules.splitEvery}년마다 분열합니다. 위로 가면 수정 동굴, 오른쪽은 용의 둥지입니다.";
            case 5: return $"알은 {Rules.startAge+Rules.hatchYear}세에 부화하고 {Rules.startAge+Rules.adultYear}세에 성체가 됩니다. 오른쪽 길은 성입니다.";
            case 4: return "오른쪽 위는 외벽, 가운데는 골렘의 정문, 아래는 약속의 옆문입니다.";
            case 3: return "궁수를 쓰러뜨리거나 화살을 피해 오른쪽 끝으로 달리세요.";
            default: return "붉은 돌진 경로를 피하고 탄막이 끝나면 공격하세요. E를 누르면 적이 느려집니다.";
        }
    }
    void Gate(float x,float y,string title,bool open=true){
        string c=open?"FFE291":"DF8894";
        Box(x-19,y-36,38,72,"192231");
        for(int i=-1;i<=1;i+=2) Box(x-21,y+32*i,42,5,c);
        Box(x-12,y-3,24,6,c);
        for(int i=0;i<5;i++) Box(x+(x>480?1:-1)*(10-i*2),y-2-i*2,4,4+i*4,c);
        float left=x>480?x-116:x+24;
        Box(left,y-17,92,32,"1C2639"); Label(left+6,y-13,title,15,c);
    }
    static void Pine(int x,int y,bool night){
        Box(x-6,y-22,12,27,"6F4839");
        for(int j=0;j<3;j++){
            int w=30-j*6;
            Box(x-w,y-34-j*16,w*2,20,night?"183D43":"286A51");
            Box(x-w+3,y-37-j*16,w*2-6,6,night?"2D675E":"68A759");
        }
    }
    void Landscape(){
        int room=Arena.Room;
        if(room==7){ Cavern(); return; }
        bool stone=room==3 || room==4 || room==6;
        string dark=room==6?"30213B":stone?"354058":room==1?"467657":"204449";
        string light=room==6?"402A48":stone?"414E64":room==1?"4C8059":"25534E";
        Box(32,94,896,416,dark);
        for(int i=0;i<28;i++) for(int j=0;j<13;j++){
            int x=32+i*32,y=94+j*32;
            Box(x,y,31,31,(i+j)%2==0?dark:light);
            if(!stone && (i*17+j*13)%13==0){
                Box(x+10,y+13,3,6,"83B976"); Box(x+16,y+10,3,9,"A9D081");
            }
        }
        if(stone){
            Box(36,253,888,94,room==6?"652E4B":"55394B");
            for(int i=-1;i<=1;i+=2){
                Box(36,300+i*42,888,3,"CE9461");
                for(int j=0;j<8;j++){
                    int x=75+j*113,y=300+i*166;
                    Box(x-17,y-13,34,36,"20293C"); Box(x-21,y-18,42,10,"61647B");
                    Box(x-9,y-31,18,18,"E86D45"); Box(x-5,y-37,10,19,"FFCD65");
                }
            }
        }else{
            for(int i=0;i<13;i++){
                Pine(67+i*68,177+(i%3)*10,room!=1);
                Pine(67+i*68,502-(i%3)*6,room!=1);
            }
        }
        if(room==1){
            string roof=Years<10?"B9503F":"395C99";
            Box(176,184,106,86,"C99A63"); Box(214,217,30,53,"472F31");
            for(int i=0;i<6;i++) Box(161+i*9,193-i*8,136-i*18,9,roof);
            Box(183,214,20,21,"FFE18D");
            bool gone=ForgeYear>=0 && SinceForge>=40 && !Blade;
            if(!gone){
                Box(216,237,28,28,"543747"); Box(218,223,24,18,"EDAF74");
                Box(215,219,30,9,"41333B"); Box(222,237,16,8,"FFFFFF");
            }
            Label(194,273,gone?"빈 대장간":"대장간",15,"FFF1B2");
            Box(368,240,24,22,Years<20?"F3BD44":"759CC6");
            Box(370,225,20,18,"FFCD90"); Box(368,220,24,10,Years<20?"A44234":"C3DDEC");
            Label(350,269,Years<20?"꼬마":"성문지기",15,"FFF1B2");
            for(int i=0;i<(Years>=40?5:1);i++){
                Box(648+i*30,189,18,26,"829590"); Box(652+i*30,185,10,8,"A1B2AA");
            }
        }
        if(room==1){ Vendor(680,"은행","E0AE4B"); Vendor(798,"약사","76CBBB"); }
        if(room==2){
            Box(416,97,128,42,"192231"); Label(428,104,"수정 동굴 ↑",17,"C7B3FF");
        }
        if(previous[room]!=0) Gate(58,300,"돌아가기");
        if(room==4){
            Gate(900,188,"외벽");
            Gate(900,300,"정문",Arena.Count(4)==0);
            Gate(900,412,"옆문",SideOpen);
            if(SideOpen){
                Box(767,400,23,27,"749AC4"); Box(768,385,21,16,"FFC991"); Box(764,380,29,10,"D2DFEE");
            }
        }else if(next[room]!=0) Gate(900,300,names[next[room]]);
        Box(40,100,280,58,"172637");
    }
}



