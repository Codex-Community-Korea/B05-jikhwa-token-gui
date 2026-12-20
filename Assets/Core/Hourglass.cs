using UnityEngine;
using static GameClock;

// Title, defeat and pause share the same four entries. Slot zero is read-only autosave.
// Existing manual keys keep their original zero-based numbering.
public sealed class Hourglass {
    [System.Serializable]
    class Save {
        public int version;
        public PlayerState player;
        public string arena;
    }
    readonly string prefix;
    readonly Save[] entries=new Save[4];
    readonly bool[] invalid=new bool[4];
    int row,column,confirm=-1;
    bool overwrite;
    string message="";
    public bool Open {get; private set;}
    public Hourglass(string prefix="FastForwardHero.Practice.v1."){ this.prefix=prefix; }
    string Key(int i)=>prefix+(i==0?"auto":(i-1).ToString());
    public void Toggle(bool loadOnly=false){
        Open=!Open;confirm=-1;overwrite=false;message="";
        row=loadOnly?0:1;column=1;
        if(Open)InspectSaves();
    }
    public void InspectSaves(){
        for(int i=0;i<entries.Length;i++){
            entries[i]=null;
            invalid[i]=PlayerPrefs.HasKey(Key(i));
            if(!invalid[i])continue;
            try{
                var s=JsonUtility.FromJson<Save>(PlayerPrefs.GetString(Key(i)));
                if(s!=null && s.version==1 && s.player!=null && s.player.Valid &&
                    new PracticeArena().Restore(s.arena,s.player.years)){
                    entries[i]=s;invalid[i]=false;
                }
            }catch(System.ArgumentException){}
        }
    }
    public string Describe(int i){
        var p=entries[i]?.player;
        if(p==null)return invalid[i]?"읽을 수 없는 기록":"비어 있음";
        return $"{Rules.startAge+p.years}세    체력 {p.hp}    금화 {p.gold}";
    }
    public bool ReadSlot(GameClock g,int i){
        if(i<0 || i>=entries.Length || !g.hero)return false;
        var s=entries[i];
        if(s==null || !s.player.Valid || !g.Arena.Restore(s.arena,s.player.years) || !g.RestorePlayer(s.player))return false;
        Open=false;confirm=-1;return true;
    }
    bool Write(GameClock g,int index){
        var s=new Save{version=1,player=g.CapturePlayer(),arena=g.Arena.Capture()};
        try{
            PlayerPrefs.SetString(Key(index),JsonUtility.ToJson(s));
            PlayerPrefs.Save();
        }catch(PlayerPrefsException){message="저장할 수 없습니다.";return false;}
        entries[index]=s;invalid[index]=false;
        return true;
    }
    public bool Checkpoint(GameClock g){
        if(g.Ended || Open || g.title || g.Route=="마왕전 체험")return false;
        return Write(g,0);
    }
    public bool Continue(GameClock g){
        if(Open)return false;
        InspectSaves();
        return ReadSlot(g,0);
    }
    public bool Store(GameClock g,int i){
        if(!Open || i<0 || i>2 || g.Ended || g.title)return false;
        if(confirm!=i && PlayerPrefs.HasKey(Key(i+1))){
            confirm=i;overwrite=false;return false;
        }
        if(!Write(g,i+1))return false;
        confirm=-1;message="저장 완료";return true;
    }
    public bool Load(GameClock g,int i)=>Open && i>=0 && i<3 && ReadSlot(g,i+1);
    public void Navigate(GameClock g,int dx,int dy,bool accept,bool back){
        if(!Open)return;
        if(confirm>=0){
            if(back){confirm=-1;return;}
            if(dx!=0)overwrite=dx<0;
            if(accept){
                if(overwrite) Store(g,confirm);
                else confirm=-1;
                overwrite=false;
            }
            return;
        }
        if(back){Toggle();return;}
        if(dy!=0){row=(row+dy+entries.Length)%entries.Length;message="";}
        if(dx!=0){column=dx<0?0:1;message="";}
        if(g.Ended || g.title || row==0)column=1;
        if(!accept)return;
        if(column==0)Store(g,row-1);
        else if(!ReadSlot(g,row))message=invalid[row]?"저장 데이터를 읽을 수 없습니다.":"저장된 기록이 없습니다.";
    }
    static Texture2D timerIcon;
    static Texture2D SandTimer(){
        if(timerIcon)return timerIcon;
        string[] rows={
            ".###########.",
            "#hgggggggggb#",
            ".#bbbbbbbbb#.",
            ".#wtttttttc#.",
            ".#cwgggggtc#.",
            "..#chhhggc#..",
            "...#cgggc#...",
            "....#tgt#....",
            "...#ctgtc#...",
            "..#wttgttc#..",
            ".#cwthggttc#.",
            ".#chgggggbc#.",
            ".#bbbbbbbbb#.",
            "#hgggggggggb#",
            ".###########."
        };
        timerIcon=new Texture2D(13,15,TextureFormat.RGBA32,false){ filterMode=FilterMode.Point };
        for(int y=0;y<15;y++)for(int x=0;x<13;x++){
            var tint=rows[y][x] switch{
                '#'=>"140F20",'h'=>"FFF0AA",'g'=>"FFBB51",'b'=>"A55730",
                't'=>"41657B",'c'=>"9CD8DB",'w'=>"F6FFFF",_=>"00000000"
            };
            ColorUtility.TryParseHtmlString("#"+tint,out var color);
            timerIcon.SetPixel(x,14-y,color);
        }
        timerIcon.Apply(false,true);return timerIcon;
    }
    static bool Choice(int x,int y,int width,string text,bool active){
        var e=Event.current;
        bool hover=new Rect(x,y,width,40).Contains(e.mousePosition);
        Trim(x,y,width,40,active?"FFCA68":"30293B",hover||active?"FFE1A1":"685C6D");
        CenterText(x+width/2,y+19,text,16,active?"452A40":"E8D6C1");
        if(!hover || e.type!=EventType.MouseDown || e.button!=0)return false;
        e.Use();return true;
    }
    public void Draw(GameClock g){
        var v=ScreenRect;
        Box(v.x,v.y,v.width,v.height,"0C0B16C8");
        if(confirm>=0){
            Trim(165,204,630,190,"211E2B");
            CenterText(480,255,"이 기록을 덮어쓸까요?",24,"FFF1DC");
            if(Choice(205,315,240,"덮어쓰기",overwrite))Navigate(g,-1,0,true,false);
            else if(Choice(515,315,240,"취소",!overwrite))Navigate(g,1,0,true,false);
            return;
        }
        Trim(96,111,768,378,"211E2B");
        for(int i=0;i<entries.Length;i++){
            int y=132+i*78;
            bool selected=row==i;
            Trim(116,y,728,70,selected?"3C2C40":"292536",selected?"FFCA51":"574151");
            GUI.DrawTexture(new Rect(144,y+13,39,45),SandTimer());
            var p=entries[i]?.player;
            if(i==0)Label(198,y+22,"자동 저장",16,"FFCC74");
            int x=i==0?290:198;
            Label(x,y+(p==null?21:9),Describe(i),17,p==null?"B8ADBC":"FFF1DC");
            if(p!=null){
                int season=Mathf.Clamp((int)(p.progress*4),0,3);
                Label(x,y+35,$"{seasonNames[season]}    이동 {Rules.SpeedPercent(p.years)}%    감속",14,"85E1D4");
                SlowMeter(x+159,y+43,100,p.reserve,p.years);
            }
            if(i>0 && !g.Ended && !g.title && Choice(591,y+15,106,"저장",selected && column==0)){
                row=i;Navigate(g,-1,0,true,false);return;
            }
            if(Choice(709,y+15,115,"불러오기",selected && column==1)){
                row=i;Navigate(g,1,0,true,false);return;
            }
        }
        if(message!="")Label(135,449,message,16,"FFCE86");
        if(Choice(709,440,115,"돌아가기",false))Toggle();
    }
}
