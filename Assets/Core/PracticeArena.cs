using UnityEngine;
using System.Collections.Generic;
using static GameClock;

// Independent encounter sandbox. Only the active room runs combat.
public sealed class PracticeArena
{
    public int Room {get; private set;} = 1;
    public bool Cracked {get; private set;}
    public bool Hatched {get; private set;}
    public event System.Action<string> Defeated;
    public event System.Action<Vector2> Vanished;
    public Vector2 BossPoint {
        get {
            foreach(var m in mobs) if(m.room==6) return ScreenPoint(m.Position);
            return Vector2.zero;
        }
    }
    [System.Serializable]
    class Mob {
        public int room,hp,max;
        public string id;
        public Vector2 p;
        public float flash;
        [System.NonSerialized] public Vector2 recoil;
        public Vector2 Position => p+recoil;
        public Mob(int room,string id,int health,Vector2 pos){
            this.room=room; this.id=id; hp=max=health; p=pos;
        }
    }
    [System.Serializable]
    struct Shot { public Vector2 p,v; public bool fire; public float delay; }
    readonly List<Mob> mobs=new List<Mob>();
    readonly List<Shot> shots=new List<Shot>();
    int serial,year;
    public int SimulatedYears => year;
    public CoreWorldState ProjectWorld(int years){
        if(year!=years) throw new System.InvalidOperationException("Core year mismatch");
        var state=new CoreWorldState{elapsedYears=years,nextSlimeId=serial+2,
            dragonDefeated=Count(5)==0,golemDefeated=Count(4)==0};
        foreach(var mob in mobs)
            if(mob.room==2 && CoreWorldState.Slime(mob.id,out int n)) state.slimes.Add(n);
        return state;
    }
    float timer;
    Vector2 target;
    public int Projectiles => shots.Count;
    public int Count(int room) => mobs.FindAll(m=>m.room==room).Count;
    public bool Clear => mobs.Count==0;
    [System.Serializable]
    class Snapshot {
        public int room,serial,year,version;
        public bool cracked,hatched;
        public Pattern phase;
        public float timer;
        public Vector2 target,destination;
        public List<Mob> mobs;
        public List<Shot> shots;
    }
    public string Capture(){
        return JsonUtility.ToJson(new Snapshot{
            version=2,room=Room,serial=serial,year=year,cracked=Cracked,hatched=Hatched,
            phase=Phase,timer=timer,target=target,destination=destination,mobs=mobs,shots=shots
        });
    }
    public bool Restore(string data,int expectedYear){
        Snapshot s;
        try { s=JsonUtility.FromJson<Snapshot>(data); }
        catch(System.ArgumentException){ return false; }
        if(s==null || s.year!=expectedYear || s.room<1 || s.room>7 ||
            s.mobs==null || s.shots==null || !s.mobs.Exists(m=>m!=null && m.id=="demon-king") ||
            s.mobs.Exists(m=>m==null || m.max<=0 || m.hp<=0 || m.hp>m.max)) return false;
        Room=s.room; serial=s.serial; year=s.year;
        Cracked=s.cracked; Hatched=s.hatched; Phase=s.phase;
        timer=s.timer; target=s.target; destination=s.destination;
        mobs.Clear(); mobs.AddRange(s.mobs);
        if(s.version<2 && Count(7)==0) SpawnWarden();
        shots.Clear(); shots.AddRange(s.shots);
        ApplySavedBalance();
        return true;
    }
    public PracticeArena(){ Reset(); }
    public void Reset(){
        serial=year=0;
        Hatched=Cracked=false;
        mobs.Clear();
        mobs.Add(new Mob(2,"slime-0",Rules.slimeHP,new Vector2(4,0)));
        mobs.Add(new Mob(3,"archer",Rules.archerHP,new Vector2(5,0)));
        mobs.Add(new Mob(4,"golem",Rules.golemHP,new Vector2(3,0)));
        mobs.Add(new Mob(5,"egg",Rules.eggHP,new Vector2(4,0)));
        mobs.Add(new Mob(6,"demon-king",BossHealth,new Vector2(5,0)));
        SpawnWarden(); Enter(1);
    }
    public void Enter(int room){
        if(room==6) Begin(Pattern.Watch,.65f);
        Room=room; shots.Clear(); if(room!=6) timer=room==3?Rules.archerPeriod:1.6f; target=Vector2.zero;
    }
    public void AdvanceYear(int elapsed){
        while(year<elapsed){
            year++;
            if(year%Rules.splitEvery==0) SplitSlimes();
            if(year==Rules.crackYear){
                Cracked=true;
                var golem=mobs.Find(m=>m.room==4);
                if(golem!=null) golem.hp=golem.max=Rules.crackedHP;
            }
            if(year==Rules.hatchYear || year==Rules.adultYear){
                var dragon=mobs.Find(m=>m.room==5);
                if(dragon==null) continue;
                Hatched=true;
                dragon.id="dragon"; // preserve the existing defeat ID at both stages
                dragon.hp=dragon.max=Adult?Rules.adultHP:Rules.youngHP;
                if(Room==5 && !Adult) timer=1.6f;
            }
        }
    }
    void SplitSlimes(){
        var parents=mobs.FindAll(m=>m.room==2);
        int n=parents.Count;
        foreach(var m in parents){
            if(n++>=Rules.slimeCap) break;
            var p=m.p+new Vector2(-.9f,serial%2==0?1:-1);
            p.x=Mathf.Clamp(p.x,-7,7); p.y=Mathf.Clamp(p.y,-3,3);
            mobs.Add(new Mob(2,"slime-"+(++serial),Rules.slimeHP,p));
        }
    }
    public enum DragonStage { Absent, Egg, Young, Adult }
    public bool Adult => Hatched && year>=Rules.adultYear;
    public DragonStage Stage => !mobs.Exists(m=>m.room==5)?DragonStage.Absent:
        !Hatched?DragonStage.Egg:Adult?DragonStage.Adult:DragonStage.Young;
    public bool GolemImmune => Rules.immuneUntilCracked && !Cracked && mobs.Exists(m=>m.room==4);
    public int LastDamage {get; private set;}
    public bool TryGetHealth(string id,out int hp,out int max){
        var mob=mobs.Find(m=>m.id==id);
        hp=mob?.hp??0; max=mob?.max??0;
        return mob!=null;
    }
    // Update only surviving enemies. Retain health fraction without replaying events on load.
    void ApplySavedBalance(){
        Cracked=year>=Rules.crackYear;
        Hatched=year>=Rules.hatchYear && mobs.Exists(m=>m.room==5);
        foreach(var m in mobs){
            int capacity=m.max;
            switch(m.room){
                case 2: capacity=Rules.slimeHP; break;
                case 3: capacity=Rules.archerHP; break;
                case 4: capacity=Cracked?Rules.crackedHP:Rules.golemHP; break;
                case 5:
                    m.id=Hatched?"dragon":"egg";
                    capacity=!Hatched?Rules.eggHP:Adult?Rules.adultHP:Rules.youngHP;
                    break;
                case 6: capacity=Rules.bossHP; break;
            }
            if(capacity==m.max) continue;
            m.hp=Mathf.Clamp(Mathf.CeilToInt((float)m.hp*capacity/m.max),1,capacity);
            m.max=capacity;
        }
        if(Room==3) timer=Mathf.Min(timer,Rules.archerPeriod);
    }
    public event System.Action<Vector2,int> Struck;
    public event System.Action<string,Vector2,int,bool,bool> Impact;
    public void Slash(Vector2 pos,Vector2 dir,int power){
        for(int i=mobs.Count-1;i>=0;i--){
            var m=mobs[i];
            if(m.room!=Room) continue;
            var d=m.Position-pos;
            if(d.magnitude>2.1f || (d.magnitude>=.25f && Vector2.Dot(d.normalized,dir)<.42f)) continue;
            m.flash=.14f;
            if(Room==4 && GolemImmune){ Impact?.Invoke(m.id,m.Position,0,true,false); Struck?.Invoke(m.Position,0); continue; }
            Struck?.Invoke(m.Position,Mathf.Min(m.hp,power));
            var point=m.Position;
            m.recoil=(d.sqrMagnitude>.0001f?d.normalized:dir.normalized)*.3f;
            m.hp-=power;
            Impact?.Invoke(m.id,point,power,false,m.hp<=0);
            if(m.hp>0) continue;
            mobs.RemoveAt(i);
            Vanished?.Invoke(point);
            Defeated?.Invoke(m.id);
        }
        if(mobs.TrueForAll(m=>m.room!=Room)) shots.Clear();
    }
    public enum Pattern { Watch, Warn, Charge, Aim, Recover }
    public Pattern Phase {get; private set;}
    Vector2 destination;
    int BossHealth=>Rules.bossHP;
    void Begin(Pattern phase,float duration){
        Phase=phase;
        timer=duration;
    }
    bool BossStep(Mob m,float dt,Vector2 player){
        timer-=dt;
        Vector2 delta=player-m.Position;
        Vector2 dir=delta.sqrMagnitude<.001f?Vector2.left:delta.normalized;
        switch(Phase){
            case Pattern.Watch:
                if(timer<=0){
                    var end=player+dir*1.55f;
                    destination=new Vector2(Mathf.Clamp(end.x,-7.7f,7.7f),Mathf.Clamp(end.y,-3.25f,3.25f));
                    Begin(Pattern.Warn,.95f);
                }
                break;
            case Pattern.Warn:
                if(timer<=0) Begin(Pattern.Charge,0);
                break;
            case Pattern.Charge:
                m.p=Vector2.MoveTowards(m.p,destination,14*dt);
                if(m.p==destination) Begin(Pattern.Aim,.85f);
                return (m.Position-player).magnitude<.73f;
            case Pattern.Aim:
                if(timer<=0){
                    for(int i=-4;i<=4;i++){
                        Vector2 v=Quaternion.Euler(0,0,15*i)*dir;
                        shots.Add(new Shot{p=m.Position,v=v*5.4f});
                    }
                    Begin(Pattern.Recover,1.65f);
                }
                break;
            case Pattern.Recover:
                if(timer<=0) Begin(Pattern.Watch,.65f);
                break;
        }
        return false;
    }
    void DrawBoss(Mob m){
        var p=ScreenPoint(m.Position);
        float x=p.x,y=p.y;
        string status=Phase==Pattern.Warn?"회피 준비":Phase==Pattern.Charge?"돌진":
            Phase==Pattern.Aim?"탄막 9발":Phase==Pattern.Recover?"반격 기회":"경계";
        Box(346,101,566,51,"20192F");
        Label(360,103,$"마왕      {m.hp} / {BossHealth}",17,"FFF1BC");
        Label(746,103,status,17,Phase==Pattern.Recover?"72FFE0":"FFA68A");
        Box(360,134,536,7,"52334D");
        Box(360,134,536f*m.hp/BossHealth,7,"ED587A");
        if(Phase==Pattern.Warn || Phase==Pattern.Charge){
            var line=ScreenPoint(destination)-p;
            var matrix=GUI.matrix;
            RotateLocal(Mathf.Atan2(line.y,line.x)*Mathf.Rad2Deg,p);
            ColorUtility.TryParseHtmlString("#FF394C",out var red);
            red.a=.32f;
            GUI.color=red;
            GUI.DrawTexture(new Rect(x,y-36,line.magnitude,72),Texture2D.whiteTexture);
            GUI.color=Color.white;
            for(int i=-1;i<=1;i+=2) Box(x,y+35*i,line.magnitude,3,"FF865B");
            for(float d=12;d<line.magnitude;d+=24) Box(x+d,y-2,10,4,"FFF0AF");
            GUI.matrix=matrix;
        }
        Box(x-33,y+21,66,8,"221731");
        for(int i=-1;i<=1;i+=2){
            for(int j=0;j<4;j++) Box(x+i*(25+j*8)-5,y-17-j*6,10,44-j*7,"892D59");
            Box(x+i*19-5,y-36,10,20,"FBA859");
            Box(x+i*24-4,y-43,8,13,"FFDB77");
        }
        Box(x-21,y-21,42,47,m.flash>0?"FFFFFF":"512E72");
        Box(x-17,y-15,34,18,"1E1630");
        Box(x-13,y-9,9,5,"FF7968"); Box(x+4,y-9,9,5,"FF7968");
        Box(x-6,y+7,12,12,Phase==Pattern.Aim?"FFFFFF":"FFB338");
    }
    void SpawnWarden(){
        mobs.Add(new Mob(7,"warden",140,new Vector2(3,0)));
    }
    void WardenStep(Mob m,float dt,Vector2 player){
        timer-=dt;
        if(timer>.55f && (player-m.Position).magnitude>1.4f)
            m.p=Vector2.MoveTowards(m.p,player,1.9f*dt);
        if(timer>0) return;
        Vector2 direction=(player-m.Position).normalized;
        if(direction==Vector2.zero) direction=Vector2.left;
        int rays=m.hp<=70?12:8;
        for(int i=0;i<rays;i++){
            Vector2 v=Quaternion.Euler(0,0,i*360f/rays)*direction;
            shots.Add(new Shot{p=m.Position,v=v*3.85f});
        }
        timer=2.1f;
    }
    public bool Step(float dt,Vector2 player){
        LastDamage=0;
        foreach(var m in mobs){
            if(m.room!=Room) continue;
            m.flash-=dt;
            m.recoil=Vector2.MoveTowards(m.recoil,Vector2.zero,dt*1.5f);
            if(Room==7){ WardenStep(m,dt,player); continue; }
            if(Room==6){ if(BossStep(m,dt,player)) LastDamage=Rules.bossBasic; continue; }
            Vector2 delta=player-m.Position;
            if(Room==2){
                var v=delta.normalized*1.15f;
                foreach(var other in mobs){
                    if(other==m || other.room!=2) continue;
                    var gap=m.p-other.p;
                    if(gap.magnitude<.8f) v+=gap.normalized*(.8f-gap.magnitude)*3;
                }
                m.p+=v*dt;
                if(delta.magnitude<.61f) LastDamage=Rules.slimeDamage;
            }
            if(Room==3 || (Room==5 && Hatched)){
                timer-=dt;
                if(timer>.55f || target==Vector2.zero) target=delta.sqrMagnitude<.001f?Vector2.left:delta.normalized;
                if(timer<=1e-5f){
                    bool fire=Room==5;
                    for(int i=0;i<(fire?7:3);i++){
                        Vector2 dir=fire?target:(Vector2)(Quaternion.Euler(0,0,(i-1)*17)*target);
                        shots.Add(new Shot{p=m.p,delay=fire?i*.05f:0,v=dir*(fire?7:5),fire=fire});
                    }
                    timer+=fire?2.3f:Rules.archerPeriod;
                }
            }
        }
        for(int i=shots.Count-1;i>=0;i--){
            var b=shots[i];
            if(b.delay>0){ b.delay-=dt; shots[i]=b; continue; }
            b.p+=b.v*dt;
            if((b.p-player).magnitude<(b.fire ? .52f:.39f)){
                int damage=Room==3?Rules.archerDamage:Room==5?(Adult?Rules.adultDamage:Rules.youngDamage):
                    Room==6?Rules.bossSpecial:Rules.wardenDamage;
                LastDamage=Mathf.Max(LastDamage,damage);
                shots.RemoveAt(i);
            }
            else if(Mathf.Abs(b.p.x)>8.8f || Mathf.Abs(b.p.y)>4) shots.RemoveAt(i);
            else shots[i]=b;
        }
        return LastDamage>0;
    }

    static Vector2 ScreenPoint(Vector2 p)=>new Vector2(480+p.x*50,300-p.y*50);
    public void Draw(int fxFrame=0,TimeFeedback fx=null){
        string hint=Room==7?"수정 수호자   /   방사형 탄막":Room==2?$"슬라임   /   {Rules.splitEvery}년마다 분열":
            Room==3?"해골 궁수   /   세 발을 피하세요":
            Room==4?(Cracked?"골렘   /   지금 공격하세요":$"골렘   /   균열까지 {Rules.crackYear-year}년"):
            Adult?"성체 드래곤   /   화염을 피하세요":Hatched?$"어린 용   /   성체까지 {Rules.adultYear-year}년":$"용의 알   /   부화까지 {Rules.hatchYear-year}년";
        if(Room!=6) Label(480,103,Clear?"모두 처치했습니다":mobs.TrueForAll(m=>m.room!=Room)?"적을 처치했습니다":hint,18,"FFD074");
        foreach(var m in mobs){
            if(m.room!=Room) continue;
            fx?.Ghost(m.id,ScreenPoint(m.Position));
            if(Room==6){ DrawBoss(m); continue; }
            var p=ScreenPoint(m.Position);
            float x=p.x,y=p.y;
            if((Room==3 || (Room==5 && Hatched)) && timer<=.55f){
                for(int i=1;i<44;i++){
                    var a=ScreenPoint(m.Position+target*(i*.38f));
                    if(a.x<40 || a.x>918 || a.y<100 || a.y>500) break;
                    Box(a.x,a.y,7,4,"FF8561");
                }
            }
            Box(x-22,y+15,44,7,"133B39");
            string c=m.flash>0?"FFFFFF":Room==2?"85DE63":Room==3?"EEE7D1":Room==4?"889DB1":Hatched?"EE5D49":"FFDA92";
            if(Room==7){
                string gem=m.flash>0?"FFFFFF":timer<.55f?"FFC056":"BC9AFF";
                for(int j=-4;j<=4;j++){
                    float w=28-Mathf.Abs(j)*5;
                    Box(x-w,y+6*j,2*w,6,gem);
                }
                Box(x-14,y-10,28,16,"47345E");
                Box(x-5,y-7,10,10,"BDF9FF");
                for(int i=0;i<8;i++){
                    float angle=i*Mathf.PI/4;
                    Box(x+32*Mathf.Cos(angle)-3,y+32*Mathf.Sin(angle)-3,6,6,gem);
                }
            }else if(Room==2){
                Box(x-20,y-6,40,22,c); Box(x-14,y-14,28,10,c); Box(x-10,y-10,8,4,"DAFFC4");
            }else if(Room==3){
                Box(x-13,y-24,26,27,c); Box(x-8,y,16,16,"66488E");
                Box(x-24,y-10,5,23,"F5A758"); Box(x-19,y,15,4,"F5A758");
            }else if(Room==4){
                Box(x-24,y-26,48,44,c); Box(x-35,y-8,10,25,c); Box(x+25,y-8,10,25,c);
                if(Cracked) for(int j=0;j<6;j++) Box(x-4+(j%2)*5,y-25+7*j,6,8,"FFBD57");
            }else if(!Hatched){
                Box(x-16,y-11,32,26,c); Box(x-11,y-21,22,40,c);
                Box(x-8,y-9,9,9,"D6785A"); Box(x+4,y+4,8,7,"D6785A");
            }else{
                for(int sign=-1;sign<=1;sign+=2){
                    for(int j=0;j<4;j++) Box(x+sign*(18+8*j)-4,y-16-j*5,9,30-j*4,"B1394B");
                    Box(x+sign*13-4,y-32,8,16,"FFD285");
                }
                Box(x-18,y-20,36,38,c); Box(x-11,y+6,22,10,"FFBE65");
            }
            if(Room!=7 && (Room!=5 || Hatched)){
                Box(x-10,y-6,6,7,"152338"); Box(x+4,y-6,6,7,"152338");
            }
            Box(x-22,y-43,44,5,"172536"); Box(x-22,y-43,44f*m.hp/m.max,5,"FF8064");
        }
        foreach(var b in shots){
            if(b.delay>0) continue;
            var p=ScreenPoint(b.p);
            if(Room==7){ Box(p.x-9,p.y-9,18,18,"A97FEE"); Box(p.x-5,p.y-5,10,10,"C7FCFF"); }
            else if(Room==6){ Box(p.x-10,p.y-10,20,20,"B44289"); Box(p.x-6,p.y-6,12,12,"FFEF91"); }
            else {
                float angle=Mathf.Atan2(-b.v.y,b.v.x)*Mathf.Rad2Deg;
                HeroFX.Draw(b.fire?HeroFX.Kind.Flame:HeroFX.Kind.Arrow,p,64,fxFrame,angle);
            }
        }
    }
}
