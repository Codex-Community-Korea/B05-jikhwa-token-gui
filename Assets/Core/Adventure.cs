using UnityEngine;

public sealed partial class GameClock
{
    public int Gold {get; private set;}=12;
    public int Potions {get; private set;}=1;
    public int Deposit {get; private set;}=-1;
    public int Kills {get; private set;}
    public bool Crystal {get; private set;}
    public bool Reward {get; private set;}
    public bool Journal {get;private set;}
    public int Balance=>Deposit<0?0:10+5*((Years-Deposit)/10);
    static Vector2 banker=>BankSpot;
    static Vector2 medic=>MedicSpot;
    float stepTime;
    bool muted;
    const string MuteKey="FastForwardHero.Mute";
    void NewRun(){
        interior=edgeLevel=gelQuest=0;
        KnightYear=-1; Ally=Herb=false; Gold=12; Potions=1; Kills=0; Deposit=-1;
        Reward=Crystal=Journal=false;
    }
    public void UsePotion(){
        if(Ended || Slots.Open || Journal || title) return;
        if(HP==Rules.maxHP){ Notify("이미 체력이 가득 찼습니다."); return; }
        if(Potions==0){ Notify("회복약이 없습니다. 마을 약사를 찾아가세요."); return; }
        Potions--;
        int restore=Mathf.Min(40,Rules.maxHP-HP);
        HP+=restore;
        if(feedback) feedback.Heal();
        Notify($"체력 +{restore}    /    남은 회복약 {Potions}개");
    }
    void Collect(string id){
        if(id=="demon-king") return;
        int amount=id=="dragon"?24:id=="warden"?16:id=="archer"?12:id=="egg"?4:6;
        Gold+=amount;
        Kills++;
        if(id=="warden"){
            Crystal=true;
            Publish();
            Notify($"수정 수호자를 쓰러뜨렸습니다! 별빛 수정 획득    공격 +{Rules.crystalBonus}    금화 +16");
        }else Notify($"금화 +{amount}    /    보유 {Gold}    /    처치 {Kills}");
    }
    bool VisitMarket(){
        if(Near(banker)){
            if(Deposit>=0){
                int value=Balance;
                Gold+=value; Deposit=-1;
                Notify($"원금과 이자를 찾았습니다. 금화 +{value}");
            }else if(Gold<10) Notify("예금하려면 금화 10개가 필요합니다.");
            else{
                Deposit=Years; Gold-=10;
                Notify("금화 10개를 맡겼습니다. 10년마다 5개씩 늘어납니다. Enter로 찾으세요.");
            }
            return true;
        }
        if(!Near(medic)) return false;
        if(Crystal && !Reward){
            Reward=true; Gold+=12; Potions+=2;
            Notify("수정 동굴을 구해 주셨군요! 보상으로 금화 12개와 회복약 2개를 드릴게요.");
        }else if(Gold<Price) Notify("회복약 하나에 금화 "+Price+"개가 필요합니다.");
        else{ Gold-=Price; Potions++; Notify($"회복약을 샀습니다. H로 사용하세요.    보유 {Potions}개"); }
        return true;
    }
    void Checkpoint(){
        if(Application.isPlaying && Route!="마왕전 체험" && !Slots.Checkpoint(this))
            Notify("자동 저장에 실패했습니다. F로 직접 저장하세요.");
    }
    public void Notebook(){
        if(!title && !Ended && !Slots.Open){mapOpen=false; journalPage=0; Journal=!Journal;Slowing=false;}
    }
    void DrawJournal(){
        if(mapOpen){DrawAtlas();return;}
        if(journalPage!=0){ DrawBadgePage(); return; }
        Box(32,511,896,40,"211E2B");
        Label(252,518,"Enter   마을 지도         좌우 방향키   업적 도감 보기",17,"FFE1A1");
        Box(67,86,826,430,"111C30");
        Box(67,86,826,5,"F3CA78");
        Label(97,105,"모험 수첩    /    "+names[Arena.Room],23,"FFD077");
        Label(678,112,"Tab 또는 Esc   닫기",16,"BDE4E2");
        Label(97,154,"해뜰 마을   >   이끼 숲   >   용의 둥지   >   무너진 성   >   마왕의 방",18,"FFFFFF");
        Label(97,186,"5년  마을 북동쪽 돌다리 → 둥지     /     30년  숲 서쪽 나무 → 성     /     마왕의 방은 귀환 불가",16,"A9CACF");
        Box(95,224,766,1,"355064");
        string sword=Blade?$"명검 장착   공격 +{Rules.bladeBonus}":ForgeYear<0?"대장간에 검 맡기기":SinceForge>=40?"수령 기한 종료":SinceForge<20?$"완성까지 {20-SinceForge}년":$"수령 가능   {40-SinceForge}년 후 소멸";
        string promise=SideOpen?"옆문 열림":HelpYear>=0?$"옆문까지 {20+HelpYear-Years}년":Years>=20?"약속 기한 종료":"꼬마 돕기   38세 전";
        Label(97,240,"대장간    "+sword,16,"FFF2C2");
        Label(97,278,"약속       "+promise,16,"FFF2C2");
        Label(97,316,"정문       "+(Arena.Count(4)==0?"열림":Arena.Cracked?"골렘을 공격하세요":$"균열까지 {Rules.crackYear-Years}년"),16,"FFF2C2");
        Label(97,354,"약사       "+(Reward?"보상 수령 완료":Crystal?"마을로 돌아가 보상 받기":"수정 수호자 처치하기"),16,"FFF2C2");
        DrawJournalItems();
        Label(502,316,$"남은 수명 {Rules.ageLimit-Age}년    훈련 {Training}년",16,"A5EBDA");
        Label(502,354,$"처치 {Kills}     M  효과음  {(muted?"꺼짐":"켜짐")}",16,"A5EBDA");
        Box(95,398,766,1,"355064");
        Label(97,417,"마을 "+Town+" · 회복약 "+Price+"금     /     "+KnightStatus+"     /     마왕 "+(Years>=30?"8방향 폭발":Years>=20?"십자 폭발":"기본 돌진")+"",15,"C8D7E1");
        Label(97,453,"지역 이동 시 자동 저장됩니다. 시작 화면 또는 패배 화면에서 C로 이어 하세요.",15,"C8D7E1");
    }
    static void Vendor(int x,string name,string color){
        Box(x-18,259,36,7,"203D3C");
        Box(x-13,239,26,23,color); Box(x-10,224,20,17,"FFD19B");
        Box(x-16,219,32,9,color); Box(x-9,212,18,8,color);
        Box(x-5,231,3,4,"312636"); Box(x+4,231,3,4,"312636");
        Box(x-25,266,50,24,"1A2D39"); Label(x-16,266,name,14,"FFEAA2");
    }
    void Cavern(){
        Box(32,94,896,416,"282342");
        for(int i=0;i<14;i++){
            int x=50+i*63;
            for(int j=0;j<2;j++){
                int y=j==0?142:473;
                int h=20+(i*17+j*13)%30;
                Box(x,y-h/2,38,h,"443969");
                Box(x+8,y-h/2-9,20,h+16,"6257A1");
                Box(x+12,y-h/2-10,6,h,"9C9AFF");
            }
        }
        for(int i=0;i<8;i++) Box(246+i*65,313,22,3,"645F89");

        Box(40,100,280,58,"172637");
    }

    bool winding;
    static readonly string[] paths={"궁수의 외벽","골렘의 정문","약속의 옆문","무너진 틈"};
    readonly int[] records=new int[paths.Length];
    const string PathKey="FastForwardHero.RouteBest.";
    void ReadRecords(){
        for(int i=0;i<paths.Length;i++) records[i]=PlayerPrefs.GetInt(PathKey+i,0);
    }
    public void RecordPath(string route,int age){
        int i=System.Array.IndexOf(paths,route);
        if(i<0 || age<Rules.startAge || age>=Rules.ageLimit || (records[i]!=0 && records[i]<=age)) return;
        records[i]=age;
        if(Application.isPlaying){
            PlayerPrefs.SetInt(PathKey+i,age);
            PlayerPrefs.Save();
        }
    }
    public string PathRecords(){
        string text="길별 최연소    ";
        for(int i=0;i<paths.Length;i++) text+=paths[i]+"  "+(records[i]==0?"—":records[i]+"세")+"     ";
        return text;
    }
    public string NextChange(){
        int at=Rules.Lifetime;
        string what="수명 종료";
        void Consider(int year,string name){
            if(year<=Years || year>at || year>=Rules.Lifetime) return;
            if(year<at){what=name;at=year;}
            else what+=" · "+name;
        }
        if(ForgeYear>=0 && !Blade){
            Consider(ForgeYear+20,"명검 완성");
            Consider(ForgeYear+40,"대장장이 별세 · 검 소멸");
        }
        if(HelpYear>=0) Consider(HelpYear+20,"옆문 개방");
        if(HelpYear<0) Consider(20,"꼬마 성장");
        if(Arena.Count(4)>0) Consider(Rules.crackYear,"골렘 균열");
        if(Arena.Count(4)>0)Consider(50,"골렘 붕괴");
        if(Arena.Count(5)>0){ if(!Arena.Hatched)Consider(Rules.hatchYear,"용 부화"); Consider(Rules.adultYear,"성체 3연화염"); }
        int slimes=Arena.Count(2);
        if(slimes>0 && slimes<Rules.slimeCap) Consider((Years/Rules.splitEvery+1)*Rules.splitEvery,"분열");
        if(Deposit>=0) Consider(Deposit+10*((Years-Deposit)/10+1),"이자");
        Consider(10,"수련장에 청년 등장");
        Consider(30,"경비대장 취임 · 떡집 폐업");
        Consider(40,"외벽 통로 개방 · 검술 교실");
        Consider(50,"경비대장 은퇴");
        Consider(60,"제자의 첫 근무");
        Consider(5,"돌다리 복구");
        if(!Ally && KnightYear>=0)Consider(KnightYear+10,"기사 합류");
        Consider(10,"마을 번영 · 약값 4금");
        Consider(20,"마왕 십자 폭발");
        Consider(30,"마왕 8방향 폭발");
        if(!Crystal)Consider(40,"마을 쇠퇴 · 약값 10금");
        if(ForgeYear>=0 && Blade)Consider(ForgeYear+40,"대장장이 별세");
        Consider(30,"나무길 개방");
        Consider(50,"광장의 고목");
        Consider(40,"묘지 확장");
        return $"{at-Years}년 후   {what}";
    }
}
