using UnityEngine;
using static GameClock;

// Temporary practice menu. The shared world can use CapturePlayer/RestorePlayer directly.
public sealed class Hourglass {
    [System.Serializable]
    class Save {
        public int version;
        public PlayerState player;
        public string arena;
    }
    readonly string prefix;
    readonly Save[] slots=new Save[3];
    int confirm=-1;
    string message="";
    public bool Open {get; private set;}
    public Hourglass(string prefix="FastForwardHero.Practice.v1."){ this.prefix=prefix; }
    static int DemoYears(int i)=>Mathf.Clamp((i==1?23:60)-Rules.startAge,0,Rules.Lifetime-1);
    static string DemoText(int i)=>$"{Rules.startAge+DemoYears(i)}세   /   감속 {DemoYears(i)*Rules.secondsPerYear:0.#}초";
    static Save Demo(int i){
        int years=DemoYears(i);
        var arena=new PracticeArena();
        arena.AdvanceYear(years);
        arena.Enter(6);
        return new Save{version=1,arena=arena.Capture(),player=new PlayerState{
            route="마왕전 체험",years=years,training=years,reserve=years*Rules.secondsPerYear,hp=Rules.maxHP,arrow=8.5f,facing=Vector2.right}};
    }
    public void Toggle(){
        row=0; column=1; Open=!Open; confirm=-1; message="";
        if(!Open) return;
        for(int i=0;i<3;i++){
            slots[i]=null;
            string key=prefix+i;
            if(!PlayerPrefs.HasKey(key)){
                if(i>0) slots[i]=Demo(i);
                continue;
            }
            try {
                var s=JsonUtility.FromJson<Save>(PlayerPrefs.GetString(key));
                if(s!=null && s.version==1 && s.player!=null && s.player.Valid &&
                    new PracticeArena().Restore(s.arena,s.player.years)) slots[i]=s;
            } catch(System.ArgumentException){}
            if(slots[i]==null) message="저장 데이터를 읽을 수 없습니다. 다른 칸을 선택하세요.";
        }
    }
    // The title shows real saves only. Practice samples stay in the in-game menu.
    Save[] reads=new Save[4];
    public void InspectSaves(){
        for(int i=0;i<reads.Length;i++){
            string key=prefix+(i==0?"auto":(i-1).ToString());
            reads[i]=null;
            if(!PlayerPrefs.HasKey(key))continue;
            try{
                var s=JsonUtility.FromJson<Save>(PlayerPrefs.GetString(key));
                if(s!=null && s.version==1 && s.player!=null && s.player.Valid &&
                    new PracticeArena().Restore(s.arena,s.player.years))reads[i]=s;
            }catch(System.ArgumentException){}
        }
    }
    public string Describe(int i){
        var p=reads[i]?.player;
        return p==null?"비어 있음":$"{Rules.startAge+p.years}세    체력 {p.hp}    금화 {p.gold}";
    }
    public bool ReadSlot(GameClock g,int i){
        if(Open || i<0 || i>=reads.Length || !g.hero)return false;
        var s=reads[i];
        return s!=null && s.player.Valid && g.Arena.Restore(s.arena,s.player.years) && g.RestorePlayer(s.player);
    }
    public bool Checkpoint(GameClock g){
        if(g.Ended || Open || g.title || g.Route=="마왕전 체험") return false;
        var save=new Save{version=1,player=g.CapturePlayer(),arena=g.Arena.Capture()};
        try{
            PlayerPrefs.SetString(prefix+"auto",JsonUtility.ToJson(save));
            PlayerPrefs.Save();
            return true;
        }catch(PlayerPrefsException){ return false; }
    }
    public bool Continue(GameClock g){
        if(Open || !g.hero || !PlayerPrefs.HasKey(prefix+"auto")) return false;
        try{
            var s=JsonUtility.FromJson<Save>(PlayerPrefs.GetString(prefix+"auto"));
            return s!=null && s.version==1 && s.player!=null && s.player.Valid &&
                g.Arena.Restore(s.arena,s.player.years) && g.RestorePlayer(s.player);
        }catch(System.ArgumentException){ return false; }
    }
    public bool Store(GameClock g,int i){
        if(!Open || i<0 || i>2 || (g.Ended || g.title)) return false;
        if(confirm!=i && (slots[i]!=null || PlayerPrefs.HasKey(prefix+i))){
            confirm=i;
            return false;
        }
        var s=new Save{version=1,player=g.CapturePlayer(),arena=g.Arena.Capture()};
        try{
            PlayerPrefs.SetString(prefix+i,JsonUtility.ToJson(s));
            PlayerPrefs.Save();
        }catch(PlayerPrefsException){ message="저장할 수 없습니다."; return false; }
        slots[i]=s; confirm=-1; message="저장 완료   /   슬롯 "+(i+1);
        return true;
    }
    public bool Load(GameClock g,int i,bool original=false){
        if(!Open || !g.hero || i<0 || i>2 || (i==0 && original)) return false;
        var s=original?Demo(i):slots[i];
        if(s==null || !s.player.Valid || !g.Arena.Restore(s.arena,s.player.years)) return false;
        Open=false; confirm=-1;
        return g.RestorePlayer(s.player);
    }
    int row,column=1;
    bool overwrite;
    public void Navigate(GameClock g,int dx,int dy,bool accept,bool back){
        if(!Open) return;
        if(confirm>=0){
            if(back){ confirm=-1; return; }
            if(dx!=0) overwrite=dx<0;
            if(accept){
                if(overwrite) Store(g,confirm);
                else confirm=-1;
                overwrite=false;
            }
            return;
        }
        if(back){ Toggle(); return; }
        if(dy!=0){ row=(row+dy+4)%4; message=""; }
        if(dx!=0){ column=dx<0?0:1; message=""; }
        if((g.Ended || g.title) && row<3) column=1;
        if(!accept) return;
        if(row==3){ Load(g,column+1,true); return; }
        if(column==1){
            if(!Load(g,row)) message="빈 슬롯입니다. 다른 칸을 선택하세요.";
        }else{
            overwrite=false;
            Store(g,row);
        }
    }
    static void Choice(float x,float y,float width,string title,bool active){
        Trim((int)x,(int)y,(int)width,40,active?"FFCA68":"30293B",active?"FFE1A1":"685C6D");
        Label(x+12,y+7,title,16,active?"452A40":"E8D6C1");
    }
    public void Draw(GameClock g){
        Box(0,0,960,600,"0C0B16BA");
        Trim(90,78,780,448,"211E2B");
        Label(120,97,"모래시계    /    일시정지",22,"FFD074");
        Label(120,130,"방향키 선택      Enter 확인      Esc 뒤로      F 닫기",16,"ACD9EE");
        if(confirm>=0){
            Label(174,235,$"{confirm+1}번 슬롯에 현재 상태를 덮어쓸까요?",22,"FFFFFF");
            Choice(210,319,240,"덮어쓰기",overwrite);
            Choice(510,319,240,"취소",!overwrite);
            return;
        }
        for(int i=0;i<3;i++){
            int y=166+i*77;
            Trim(120,y,720,68,row==i?"3C2C40":"292536",row==i?"FFCA51":"574151");
            if(row==i) Box(126,y+14,4,40,"FFD074");
            var p=slots[i]?.player;
            Label(144,y+7,p==null?$"0{i+1}     비어 있음":$"0{i+1}     {Rules.startAge+p.years}세     체력 {p.hp}     공격 {Rules.Power(p.training,p.blade,p.crystal)}",17,"FFFFFF");
            if(p!=null) Label(202,y+34,$"이동 {Rules.SpeedPercent(p.years)}%      E {p.reserve:0.0}초",15,"85E1D4");
            if(!(g.Ended || g.title)) Choice(589,y+14,108,"저장",row==i && column==0);
            Choice(710,y+14,112,"불러오기",row==i && column==1);
        }
        Label(123,400,message!=""?message:(g.Ended || g.title)?"저장한 슬롯을 선택하세요.":"왼쪽 저장     오른쪽 불러오기     R 타이틀",16,"FFCE86");
        Label(123,456,"마왕전 체험",17,"FFFFFF");
        Choice(300,450,244,DemoText(1),row==3 && column==0);
        Choice(554,450,284,DemoText(2),row==3 && column==1);
    }
}



