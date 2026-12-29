using UnityEngine;
using System.Collections.Generic;
using static GameClock;

// Independent encounter sandbox. Only the active room runs combat.
public sealed partial class PracticeArena
{
    public int Room {get; private set;} = 1;
    public bool Collapsed {get;private set;}
    string GolemArt=>"RuinsGolemMoss"+(Mathf.Min(year/10,5)*10).ToString("00");
    void Collapse(){
        if(year>=50 && mobs.RemoveAll(m=>m.room==4)>0)Collapsed=true;
    }
    public bool Cracked {get; private set;}
    public bool Hatched {get; private set;}
    public event System.Action<string> Defeated;
    public event System.Action<Vector2> Vanished;
    public Vector2 BossPoint {
        get {
            foreach(var m in mobs) if(m.room==6) return ScreenPoint(m.p);
            return Vector2.zero;
        }
    }
    [System.Serializable]
    class Mob {
        public int room,hp,max;
        public float drawTime;
        public Vector2 aim;
        public string id;
        public Vector2 p;
        public Vector2 blast;
        public float flash;
        public int stored,marks,kingStage,rush,volley;

        [System.NonSerialized] public Vector2 push;
        public Mob(int room,string id,int health,Vector2 pos){
            this.room=room; this.id=id; hp=max=health; p=pos;
        }
    }
    [System.Serializable]
    struct Shot { public Vector2 p,v; public bool fire,blade; public float delay; public int reflected; public string shooter; }
    readonly List<Mob> mobs=new List<Mob>();
    readonly List<Shot> shots=new List<Shot>();
    int serial,year,damageTenths;
    float timer;
    Vector2 target;
    readonly List<Shot> pending=new List<Shot>();
    public static readonly Vector2 Throne=new Vector2(0,2.55f);
    public bool Waiting {get;private set;}
    public int Projectiles => shots.Count;
    public int Count(int room) => mobs.FindAll(m=>m.room==room).Count;
    public bool Clear => mobs.Count==0;
    [System.Serializable]
    class Snapshot {
        public int room,serial,year,version,damageTenths;
        public bool cracked,hatched,collapsed,waiting;
        public BowState bow;
        public Pattern phase;
        public float timer;
        public Vector2 target,destination;
        public List<Mob> mobs;
        public List<Shot> shots,pending;
    }
    public string Capture(){
        return JsonUtility.ToJson(new Snapshot{
            bow=bow,damageTenths=damageTenths,collapsed=Collapsed,version=4,waiting=Waiting,room=Room,serial=serial,year=year,cracked=Cracked,hatched=Hatched,
            phase=Phase,timer=timer,target=target,destination=destination,mobs=mobs,shots=shots,pending=pending
        });
    }
    public bool Restore(string data,int expectedYear){
        Snapshot s;
        try { s=JsonUtility.FromJson<Snapshot>(data); }
        catch(System.ArgumentException){ return false; }
        if(s==null || s.year!=expectedYear || s.room<1 || s.room>7 ||
            s.mobs==null || s.shots==null || !s.mobs.Exists(m=>m!=null && m.id=="demon-king") ||
            s.mobs.Exists(m=>m==null || m.max<=0 || m.hp<=0 || m.hp>m.max)) return false;
        sparks.Clear();explosions.Clear();falls.Clear();Room=s.room;bow=s.bow;damageTenths=Mathf.Clamp(s.damageTenths,0,9); serial=s.serial; year=s.year;
        Cracked=s.cracked; Hatched=s.hatched; Phase=s.phase;
        timer=s.timer; target=s.target; destination=s.destination;
        mobs.Clear(); mobs.AddRange(s.mobs);
        if(s.version<2 && Count(7)==0) SpawnWarden();
        shots.Clear(); shots.AddRange(s.shots);
        pending.Clear();
        if(s.version>=3 && s.pending!=null)pending.AddRange(s.pending);
        else if(Room==6 && (Phase==Pattern.Aim || Phase==Pattern.Blast))
            PlanBarrage(mobs.Find(m=>m.room==6));
        Waiting=s.waiting && (Room==6 || Room==3);
        if(s.version<4){
            // Keep cleared walls cleared. A saved fight with an archer keeps its original survivor.
            var archer=mobs.Find(m=>m.room==3);
            if(archer!=null){
                archer.drawTime=Room==3?timer:Rules.archerPeriod;archer.aim=target;
                AddFlanks();
            }
            if(Room!=6)mobs.Find(m=>m.room==6).p=Throne;
        }
        Collapsed=s.collapsed;Collapse();
        ApplySavedBalance();Recount();
        return true;
    }
    public PracticeArena(){ Reset(); }
    public void Reset(){
        damageTenths=serial=year=0;
        Collapsed=Hatched=Cracked=false;
        mobs.Clear();
        mobs.Add(new Mob(2,"slime-0",Rules.slimeHP,new Vector2(4,0)));
        mobs.Add(new Mob(3,"archer",Rules.archerHP,new Vector2(5,0)));
        AddFlanks();
        mobs.Add(new Mob(4,"golem",Rules.golemHP,new Vector2(3,0)));
        mobs.Add(new Mob(5,"egg",Rules.eggHP,new Vector2(4,0)));
        mobs.Add(new Mob(6,"demon-king",BossHealth,Throne));
        SpawnWarden(); Enter(1);
    }
    // Only a confirmed time choice restores defeated foes. Keep living enemies and boss phase.
    internal void RespawnAfterJump(){
        bow=default;
        var fresh=new PracticeArena();
        fresh.AdvanceYear(year);
        bool restoredHere=false;
        foreach(var m in fresh.mobs){
            if(m.room==6)continue;
            if(m.room==2){
                if(Count(2)>=fresh.Count(2))continue;
                m.id="slime-"+(++serial);
            }else if(mobs.Exists(existing=>existing.room==m.room && (m.room!=3 || existing.id==m.id)))continue;
            mobs.Add(m);
            if(m.room==5)Hatched=fresh.Hatched;
            if(m.room==Room)restoredHere=true;
        }
        if(restoredHere)Enter(Room);
        else if(Room!=6){shots.Clear();pending.Clear();falls.Clear();sparks.Clear();}
    }
    void AddFlanks(){
        mobs.Add(new Mob(3,"archer-west",Rules.archerHP,new Vector2(-5,-.4f)){drawTime=Rules.archerPeriod+.65f});
        mobs.Add(new Mob(3,"archer-north",Rules.archerHP,new Vector2(0,3.25f)){drawTime=Rules.archerPeriod+1.30f});
    }
    public void Enter(int room){
        bow=default;
        Waiting=room==6 || room==3 && Count(3)>0;
        if(room==3)foreach(var a in mobs)if(a.room==3){
            a.drawTime=Rules.archerPeriod+(a.id=="archer"?0:a.id=="archer-west"?.65f:1.30f);
            a.aim=Vector2.zero;
        }
        if(room==6) Begin(Pattern.Watch,.65f);
        sparks.Clear();explosions.Clear();falls.Clear();Room=room;Recount();shots.Clear();pending.Clear(); if(room!=6) timer=room==3?Rules.archerPeriod:1.6f; target=Vector2.zero;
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
            if(year==50)Collapse();
            if((year==Rules.hatchYear && !Hatched) || year==Rules.adultYear){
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
            Vector2 p=m.p;
            var offset=new Vector2(-.9f,serial%2==0?1:-1);
            var limit=FieldLimit(2);
            // Look around the parent first, then expand the search for crowded packs.
            for(int k=0;k<32;k++){
                Vector2 step=Quaternion.Euler(0,0,k*45)*offset;
                p=m.p+step*(1+k/8);
                if(Mathf.Abs(p.x)>limit.x || Mathf.Abs(p.y)>limit.y)continue;
                if(!mobs.Exists(other=>other.room==2 && (other.p-p).sqrMagnitude<1.5f))break;
            }
            p.x=Mathf.Clamp(p.x,-limit.x,limit.x);p.y=Mathf.Clamp(p.y,-limit.y,limit.y);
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
        Hatched=(Hatched || year>=Rules.hatchYear) && mobs.Exists(m=>m.room==5);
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
    public void Slash(Vector2 pos,Vector2 dir,int power)=>Strike(pos,dir,power,false,false);
    public enum Pattern { Watch, Warn, Charge, Aim, Recover, Blink, Blast, Warp }
    public Pattern Phase {get; private set;}
    Vector2 destination;
    int BossHealth=>Rules.bossHP;
    void Begin(Pattern phase,float duration){
        Phase=phase;
        timer=duration;
    }
    public bool Warping=>Room==6 && Phase==Pattern.Warp;
    void LockRush(Mob m,Vector2 player,float duration){
        Vector2 end=player+(player-m.p).normalized*1.55f;
        destination=new Vector2(Mathf.Clamp(end.x,-7.7f,7.7f),Mathf.Clamp(end.y,-3.25f,3.25f));
        Begin(Pattern.Warn,duration);
    }
    // The warning and the projectile share the same world-space origin and velocity,
    // including through pause, slow motion and save/load.
    void PlanBarrage(Mob m){
        pending.Clear();
        int stage=StageOf(m);
        bool alternate=(++m.volley%2)==0;
        Vector2 axis=target==Vector2.zero?Vector2.left:target;
        if(stage==1 && alternate){
            var side=new Vector2(-axis.y,axis.x);
            var limit=FieldLimit(6);
            for(int i=-4;i<=4;i++){
                if(Mathf.Abs(i)==2)continue;
                Vector2 start=m.p+side*(i*.92f);
                if(Mathf.Abs(start.x)>limit.x || Mathf.Abs(start.y)>limit.y)continue;
                pending.Add(new Shot{p=start,v=axis*6.2f*Rules.projectileSpeedScale,blade=true});
            }
            return;
        }
        if(stage==2){
            int count=alternate?8:12;
            for(int ring=0;ring<(alternate?2:1);ring++)
                for(int i=0;i<count;i++){
                    Vector2 v=Quaternion.Euler(0,0,(i+ring*.5f)*360f/count)*Vector2.right;
                    pending.Add(new Shot{p=m.blast,v=v*3.5f*Rules.projectileSpeedScale,delay=.28f+ring*.48f});
                }
            return;
        }
        if(stage==3 && alternate){
            for(int pulse=0;pulse<3;pulse++)
                for(int i=0;i<4;i++){
                    Vector2 v=Quaternion.Euler(0,0,i*90+pulse*30)*axis;
                    pending.Add(new Shot{p=m.p,v=v*6*Rules.projectileSpeedScale,delay=pulse*.24f});
                }
            return;
        }
        for(int i=0;i<RayCount(m);i++)pending.Add(new Shot{p=m.p,v=Ray(m,i)*5.4f*Rules.projectileSpeedScale});
    }
    void LaunchBarrage(){
        shots.AddRange(pending);
        pending.Clear();
    }
    bool BossStep(Mob m,float dt,Vector2 player){
        int stage=StageOf(m);
        if(m.kingStage!=0 && m.kingStage!=stage){shots.Clear();pending.Clear();m.volley=0;Begin(Pattern.Watch,.45f);}
        m.kingStage=stage;
        timer-=dt;
        Vector2 delta=player-m.p;
        Vector2 dir=delta.sqrMagnitude<.001f?Vector2.left:delta.normalized;
        switch(Phase){
            case Pattern.Blink:
                if(timer<=0){
                    m.p=destination;m.push=Vector2.zero;m.blast=player;
                    Begin(Pattern.Blast,1.25f);PlanBarrage(m);
                }
                break;
            case Pattern.Blast:
                if(timer<=0){
                    if(delta.magnitude<=2.2f || (player-m.blast).magnitude<=1.4f)LastDamage=Rules.bossSpecial;
                    LaunchBarrage();
                    Begin(Pattern.Recover,1.65f);
                }
                break;
            case Pattern.Warp:
                if(timer<=0){m.rush=2;LockRush(m,player,.66f);}
                break;
            case Pattern.Watch:
                if(timer<=0){
                    if(stage==2){
                        destination=new Vector2(player.x>0?player.x-2.8f:player.x+2.8f,Mathf.Clamp(player.y,-2.8f,2.8f));
                        Begin(Pattern.Blink,.55f);break;
                    }
                    if(stage==3){Begin(Pattern.Warp,1.1f);break;}
                    var end=player+dir*1.55f;
                    destination=new Vector2(Mathf.Clamp(end.x,-7.7f,7.7f),Mathf.Clamp(end.y,-3.25f,3.25f));
                    Begin(Pattern.Warn,StageOf(m)==3?.68f:.95f);
                }
                break;
            case Pattern.Warn:
                if(timer<=0) Begin(Pattern.Charge,0);
                break;
            case Pattern.Charge:
                m.p=Vector2.MoveTowards(m.p,destination,14*dt);
                if(m.p==destination){
                    if(stage==3 && m.rush>0){m.rush--;LockRush(m,player,.54f);return delta.magnitude<.73f;}
                    target=(player-m.p).sqrMagnitude>.001f?(player-m.p).normalized:dir;
                    if(stage==1 && m.volley%2==0)shots.Add(new Shot{p=m.p,v=target*7.8f*Rules.projectileSpeedScale,delay=.42f,blade=true});
                    if(year>=20){
                        int rays=year>=30?8:4;
                        for(int i=0;i<rays;i++){
                            Vector2 v=Quaternion.Euler(0,0,i*360f/rays)*Vector2.right;
                            shots.Add(new Shot{p=player,v=v*3.8f*Rules.projectileSpeedScale,delay=.7f});
                        }
                    }
                    Begin(Pattern.Aim,.85f);PlanBarrage(m);
                }
                return (m.p-player).magnitude<.73f;
            case Pattern.Aim:
                if(timer<=0){
                    LaunchBarrage();
                    Begin(Pattern.Recover,StageOf(m)==3?1.05f:1.65f);
                }
                break;
            case Pattern.Recover:
                if(timer<=0) Begin(Pattern.Watch,.65f);
                break;
        }
        return false;
    }
    void Danger(Vector2 center,float radius,float fraction){
        var c=ScreenPoint(center);
        for(int i=0;i<56;i++){
            float a=i*Mathf.PI/28;
            var v=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius*50;
            Box(c.x+v.x-3,c.y+v.y-3,6,6,"FF845A");
            Box(c.x+v.x*fraction-2,c.y+v.y*fraction-2,4,4,"FFE18C");
        }
    }
    internal void DrawBossStatus(){
        var m=mobs.Find(candidate=>candidate.room==6);
        if(m==null)return;
        string status=Warping?"시간 왜곡":Phase==Pattern.Blink?"순간이동":Phase==Pattern.Blast?(m.volley%2==0?"이중 고리":"바닥 폭발"):
            Phase==Pattern.Warn && StageOf(m)==3?"연속 돌진 ×"+(m.rush+1):Phase==Pattern.Warn?"회피 준비":Phase==Pattern.Charge?"돌진":
            Phase==Pattern.Aim && year>=20 && timer>.15f?(year>=30?"팔방 폭발":"십자 폭발"):
            Phase==Pattern.Aim?(m.volley%2==0?(StageOf(m)==1?"평행 검기":"회전 십자"):$"탄막 {pending.Count}발"):Phase==Pattern.Recover?(shots.Exists(s=>s.delay>0)?"연속 발사":"반격 기회"):"경계";
        Label(212,13,$"마왕 {StageOf(m)}단계    {m.hp}/{BossHealth}",15,"FFF1BC");
        Label(212,34,status,14,status=="반격 기회"?"72FFE0":"FFA68A");
        Box(214,59,214,8,"52334D");
        Box(214,59,214f*m.hp/BossHealth,8,"ED587A");
        Box(278,59,2,8,"FFEABE");Box(363,59,2,8,"FFEABE");
    }
    void DrawBoss(Mob m){
        if(Waiting){
            var rest=ScreenPoint(Throne);
            WorldArt.CombatSprite("DemonKing",rest.x,rest.y-11);
            return;
        }
        if(Phase==Pattern.Blink)Danger(destination,.75f,1-timer/.55f);
        if(Phase==Pattern.Blast){Danger(m.p,2.2f,1-timer/1.25f);Danger(m.blast,1.4f,1-timer/1.25f);}
        if(Warping){Box(GameClock.ScreenRect.x,GameClock.ScreenRect.y,GameClock.ScreenRect.width,GameClock.ScreenRect.height,"6743B64A");Danger(m.p,2.8f,timer/1.1f);}
        var p=ScreenPoint(m.p);
        float x=p.x,y=p.y;
        if(Phase==Pattern.Warn || Phase==Pattern.Charge){
            var line=ScreenPoint(destination)-p;
            var matrix=GUI.matrix;
            RotateLocal(Mathf.Atan2(line.y,line.x)*Mathf.Rad2Deg,p);
            var red=Ink("FF394C");
            red.a=.32f;
            GUI.color=red;
            GUI.DrawTexture(new Rect(x,y-36,line.magnitude,72),Texture2D.whiteTexture);
            GUI.color=Color.white;
            for(int i=-1;i<=1;i+=2) Box(x,y+35*i,line.magnitude,3,"FF865B");
            for(float d=12;d<line.magnitude;d+=24) Box(x+d,y-2,10,4,"FFF0AF");
            GUI.matrix=matrix;
        }
        var tint=GUI.color;
        if(m.flash>0)GUI.color=new Color(1,.55f,.55f,1);
        bool attacking=Phase==Pattern.Warn || Phase==Pattern.Charge || Phase==Pattern.Aim;
        WorldArt.CombatSprite(attacking?"DemonKingAttack":"DemonKing",x,y-11);
        GUI.color=tint;
    }
    void SpawnWarden(){
        mobs.Add(new Mob(7,"warden",140,new Vector2(3,0)));
    }
    void WardenStep(Mob m,float dt,Vector2 player){
        timer-=dt;
        if(timer>.55f && (player-m.p).magnitude>1.4f)
            m.p=Vector2.MoveTowards(m.p,player,1.9f*dt);
        if(timer>.55f || target==Vector2.zero)target=player==m.p?Vector2.left:(player-m.p).normalized;
        if(timer>0) return;
        Vector2 direction=target;
        int rays=m.hp<=70?12:8;
        for(int i=0;i<rays;i++){
            Vector2 v=Quaternion.Euler(0,0,i*360f/rays)*direction;
            shots.Add(new Shot{p=m.p,v=v*3.85f*Rules.projectileSpeedScale});
        }
        timer=2.1f;
    }
    bool Alert(Vector2 player){
        if(Waiting && (Room==6 ? (player-Throne).sqrMagnitude<=3.6f*3.6f : player.y>=-1.65f))Waiting=false;
        return !Waiting;
    }
    void ArcherStep(Mob m,Vector2 delta,float dt){
        m.drawTime-=dt;
        if(m.drawTime>.55f || m.aim==Vector2.zero)m.aim=delta.sqrMagnitude<.001f?Vector2.left:delta.normalized;
        if(m.drawTime>1e-5f)return;
        bool solo=Count(3)==1;
        int spread=solo?1:0;
        for(int i=-spread;i<=spread;i++){
            Vector2 dir=Quaternion.Euler(0,0,i*17)*m.aim;
            shots.Add(new Shot{p=m.p,v=dir*Rules.arrowSpeed,shooter=m.id});
        }
        m.drawTime+=solo?Rules.archerPeriod:Rules.archerPeriod+.6f;
    }
    public bool DodgedProjectile {get;private set;}
    public bool Step(float dt,Vector2 player,bool rolling=false){
        DodgedProjectile=false;
        for(int j=falls.Count-1;j>=0;j--){
            falls[j].age+=dt;
            if(falls[j].age>=.38f)falls.RemoveAt(j);
        }
        for(int i=sparks.Count-1;i>=0;i--){
            sparks[i].age+=dt;
            if(sparks[i].age>.42f)sparks.RemoveAt(i);
        }
        LastDamage=0;
        if(!Alert(player))return false;
        foreach(var m in mobs){
            if(m.room!=Room) continue;
            m.flash-=dt;
            if(m.push.sqrMagnitude>.000001f){
                Vector2 shift=m.push*Mathf.Min(1,dt*15);
                m.push-=shift;
                Vector2 lim=FieldLimit(Room);
                m.p=new Vector2(Mathf.Clamp(m.p.x+shift.x,-lim.x,lim.x),Mathf.Clamp(m.p.y+shift.y,Room==3?-3:-lim.y,Room==3?3.6f:lim.y));
            }
            if(Room==7){ WardenStep(m,dt,player); continue; }
            if(Room==6){ if(BossStep(m,dt,player)) LastDamage=Rules.bossBasic; continue; }
            Vector2 delta=player-m.p;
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
            if(Room==4){GolemStep(m,dt,player,rolling);continue;}
            if(Room==3){ArcherStep(m,delta,dt);continue;}
            if(Room==5 && Hatched){
                timer-=dt;
                if(timer>.55f || target==Vector2.zero) target=delta.sqrMagnitude<.001f?Vector2.left:delta.normalized;
                if(timer<=1e-5f){
                    if(Adult){
                        for(int side=-1;side<=1;side+=2){
                            Vector2 wing=Quaternion.Euler(0,0,side*24)*target;
                            shots.Add(new Shot{p=m.p,v=wing*7*Rules.projectileSpeedScale,fire=true});
                        }
                    }
                    for(int i=0;i<7;i++)
                        shots.Add(new Shot{p=m.p,delay=i*.05f,v=target*7*Rules.projectileSpeedScale,fire=true});
                    timer+=2.3f;
                }
            }
        }
        for(int i=shots.Count-1;i>=0;i--){
            var b=shots[i];
            if(b.delay>0){ b.delay-=dt; shots[i]=b; continue; }
            if(b.reflected>0){
                int archer=mobs.FindIndex(m=>m.id==(string.IsNullOrEmpty(b.shooter)?"archer":b.shooter));
                if(archer<0){shots.RemoveAt(i);continue;}
                var foe=mobs[archer];
                b.v=(foe.p-b.p).normalized*Rules.reflectedArrowSpeed;
                b.p=Vector2.MoveTowards(b.p,foe.p,Rules.reflectedArrowSpeed*dt);
                if(Vector2.Distance(b.p,foe.p)<.32f){
                    shots.RemoveAt(i);
                    BurstAt(foe.p,"68EEFF","반격",46);
                    Damage(archer,b.reflected,HitKind.Normal);
                    Recount();
                    if(shots.Count==0)break;
                }else shots[i]=b;
                continue;
            }
            b.p+=b.v*dt;
            if((b.p-player).magnitude<(b.fire ? .52f:.39f)){
                if(rolling){
                    // An evade passes through a projectile. Only an actual hit or a blade consumes it.
                    DodgedProjectile=true;
                    shots[i]=b;
                    continue;
                }
                int damage=Room==3?Rules.archerDamage:Room==5?(Adult?Rules.adultDamage:Rules.youngDamage):
                    Room==6?Rules.bossSpecial:Rules.wardenDamage;
                LastDamage=Mathf.Max(LastDamage,damage);
                shots.RemoveAt(i);
            }
            else if(Mathf.Abs(b.p.x)>FieldLimit(Room).x+.8f || Mathf.Abs(b.p.y)>FieldLimit(Room).y+.5f) shots.RemoveAt(i);
            else shots[i]=b;
        }
        return LastDamage>0;
    }

    static Vector2 ScreenPoint(Vector2 p)=>new Vector2(480+p.x*50,300-p.y*50);
    internal string EncounterTip(){
        string hint=Room==7?"수정 수호자   /   회전 베기로 탄막 제거":Room==2?$"슬라임   /   {Rules.splitEvery}년마다 분열 · 처치 시 연쇄 폭발":
            Room==3?(Waiting?"계단을 따라 성루로 올라가세요":Count(3)==1?"마지막 궁수   /   세 갈래 화살 주의":$"성루의 궁수 {Count(3)}명   /   화살을 향해 J로 반사"):
            Room==4?(Cracked?"골렘   /   붉은 원을 피해 지금 공격하세요":$"골렘   /   붉은 원은 구르기로 회피 · 균열까지 {Rules.crackYear-year}년"):
            Adult?"성체 드래곤   /   세 갈래 화염 · 회전 베기로 제거":Hatched?$"어린 용   /   화염 절단 가능 · 성체까지 {Rules.adultYear-year}년":$"용의 알   /   부화까지 {Rules.hatchYear-year}년";
        return Room==4 && Collapsed?"골렘 붕괴   ·   정문 개방":Count(Room)==0?"이곳의 적을 모두 처치했습니다.":hint;
    }
    public void Draw(int fxFrame=0){
        DrawFalls();
        DrawSparks();
        if(Room==4 && Count(4)==0)
            WorldArt.Center(Collapsed?"RuinsGolemMoss50":"RuinsGolemDestroyed",630,287,104);
        if(Room==6){
            foreach(var b in pending)WarnShot(b,timer+b.delay);
            foreach(var b in shots)if(b.delay>0)WarnShot(b,b.delay);
        }
        foreach(var m in mobs){
            if(m.room!=Room) continue;
            var p=ScreenPoint(m.p);
            if(Room==4)DrawGolemAttack(m);
            Preview(m,p);
            if(Room==5 && Adult && timer<=.55f){
                for(int side=-1;side<=1;side+=2)
                    WarnRay(p,Quaternion.Euler(0,0,side*24)*target,52,1300);
            }
            if(Room==6){ DrawBoss(m); continue; }
            float x=p.x,y=p.y;
            if(Room!=7){
                var art=Room switch {
                    2=>"ForestSlime",
                    3=>!Waiting && m.drawTime<=.55f?"SkeletonArcherAttack":"SkeletonArcher",
                    4=>GolemArt,
                    _=>!Hatched?"ForestEgg":Adult?"ForestDragon":"ForestHatchling"
                };
                float height=Room==2?43:Room==3?64:Room==4?104:!Hatched?40:Adult?126:56;
                p.y-=Mathf.Max(0,(height-64)*.32f);
                WorldArt.Monster(art,p,height,m.flash>0,(float)m.hp/m.max,Room==3 && (m.aim==Vector2.zero?m.p.x>=0:m.aim.x<=0));
                continue;
            }
            WorldArt.Center("Shadow",x,y+28,16);
            int frame=m.flash>0?8:timer<.55f?7:6;
            GUI.DrawTexture(new Rect(x-42,y-36,90,72),ActorFrame(frame));
            for(int i=0;i<6;i++){
                float angle=i*Mathf.PI/3+fxFrame*.035f;
                float u=x+46*Mathf.Cos(angle),v=y+31*Mathf.Sin(angle);
                Box(u-4,v-2,8,4,"211834");Box(u-2,v-5,4,10,"211834");
                Box(u-2,v-3,4,6,frame==7?"FFAA46":"BA8BFF");Box(u-1,v-2,2,3,"FFFFFF");
            }
            Box(x-22,y-43,44,5,"172536"); Box(x-22,y-43,44f*m.hp/m.max,5,"FF8064");
        }
        foreach(var b in shots){
            if(b.delay>0)continue;
            var p=ScreenPoint(b.p);
            if(b.blade){
                var saved=GUI.matrix;
                RotateLocal(Mathf.Atan2(-b.v.y,b.v.x)*Mathf.Rad2Deg,p);
                for(int i=-3;i<=3;i++) Box(p.x-i*i,p.y+i*4,7,5,"FFE691");
                GUI.matrix=saved;
            }
            if(Room!=6){
                Vector2 tail=new Vector2(-b.v.x,b.v.y).normalized;
                for(int k=1;k<=5;k++){
                    float size=10-k*1.5f;
                    Vector2 q=p+tail*(k*7);
                    Box(q.x-size/2,q.y-size/2,size,size,b.reflected>0?"66F9FF":Room==7?"CF96FFD0":b.fire?"FF963BCF":"FFC567AC");
                }
            }
            if(Room==7){
                for(int j=-3;j<=3;j++){
                    int w=10-Mathf.Abs(j)*3;
                    Box(p.x-w-2,p.y+j*3-2,w*2+4,5,"342041");
                    Box(p.x-w,p.y+j*3-1,w,3,"ECC2FF");Box(p.x,p.y+j*3-1,w,3,"9F5DEF");
                }
                Box(p.x-2,p.y-4,4,7,"FFFFFF");
            }
            else if(Room==6){ Box(p.x-10,p.y-10,20,20,"B44289"); Box(p.x-6,p.y-6,12,12,"FFEF91"); }
            else {
                float angle=Mathf.Atan2(-b.v.y,b.v.x)*Mathf.Rad2Deg;
                HeroFX.Draw(b.fire?HeroFX.Kind.Flame:HeroFX.Kind.Arrow,p,64,fxFrame,angle);
            }
        }
        DrawCompanionArrow(fxFrame);
        DrawCounterNames();
    }
    static void WarnShot(Shot shot,float remaining){
        if(remaining>1.05f)return;
        var origin=ScreenPoint(shot.p);
        var matrix=GUI.matrix;
        RotateLocal(Mathf.Atan2(-shot.v.y,shot.v.x)*Mathf.Rad2Deg,origin);
        bool soon=remaining<=.24f;
        const float length=2200;
        // Collision radius .39 world units, 50 logical pixels per unit.
        Box(origin.x,origin.y-19.5f,length,39,soon?"FF4C382D":"FF583518");
        Box(origin.x,origin.y-1,length,2,soon?"FFF0AFEB":shot.blade?"F19CFFAE":"FF995CAA");
        float travel=24*(1-Mathf.Clamp01(remaining));
        for(int j=0;j<23;j++){
            float x=origin.x+24+travel+62*j;
            Box(x,origin.y-2,soon?13:8,4,soon?"FFDC81":"FF8657BC");
        }
        GUI.matrix=matrix;
        Box(origin.x-4,origin.y-4,8,8,soon?"FFF3BD":"FF884E");
    }
    static void WarnRay(Vector2 origin,Vector2 direction,float width,float length){
        var matrix=GUI.matrix;
        RotateLocal(Mathf.Atan2(-direction.y,direction.x)*Mathf.Rad2Deg,origin);
        Box(origin.x,origin.y-width/2,length,width,"FF533336");
        Box(origin.x,origin.y-2,length,4,"FFB969");
        GUI.matrix=matrix;
    }
}
