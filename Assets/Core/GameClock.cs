using UnityEngine;
using UnityEngine.Events;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public sealed partial class GameClock : MonoBehaviour
{
    public UnityEvent<int> YearAdvanced = new UnityEvent<int>();
    public UnityEvent<int,int,int,float> StatsChanged = new UnityEvent<int,int,int,float>();
    public int Years { get; private set; }
    public static HeroBalance Rules => HeroBalance.Current;
    public int Age => Rules.startAge + Years;
    public float MoveSpeed => Rules.initialSpeed * Speed / 100f;
    public int Attack => Rules.Power(Training,Blade,Crystal);
    public int Speed => Rules.SpeedPercent(Years);
    double bank;
    public float Reserve => (float)bank;
    public bool Ended => VictoryAge>0 || Age >= Rules.ageLimit || HP<=0;
    public double Progress { get; private set; }
    public Transform hero;
    public bool showDebug = true;
    public int Training {get; private set;}
    int? health;
    public int HP {get=>health??Rules.maxHP; private set=>health=value;}
    public bool Slowing {get; private set;}
    public float WorldRate => Slowing ? Rules.slowRate : 1f;
    public bool Invincible => immunity > 0;
    public float ArrowX {get; private set;} = 8.5f;
    const float Lane = -2f;
    static readonly Vector2 dummy = new Vector2(1.55f,0);
    Vector2 facing = Vector2.right, rollDir, slashDir;
    double cooldown, roll, recovery, immunity, flash, hurt, slash;
    bool trained;
    Vector3 spawn;
    PracticeArena arena;
    public PracticeArena Arena => arena ?? (arena=new PracticeArena());
    public UnityEvent<string> EnemyDefeated = new UnityEvent<string>();
    public Hourglass Slots {get;} = new Hourglass();
    public void ToggleMenu(){
        Slots.Toggle();
        Slowing=false;
    }
    [System.Serializable]
    public class PlayerState {
        public int years,training,hp,helpStamp,forgeStamp;
        public bool blade,crystal,reward;
        public int schema,gold,potions,depositStamp,kills;
        public string route;
        // Links this snapshot to its run; no permanent achievement state lives in a save slot.
        public string achievementRun;
        public double reserve,progress,cooldown,roll,recovery,immunity;
        public bool trained;
        public Vector3 position;
        public Vector2 facing,rollDir;
        public float arrow;
        public bool Valid => years>=0 && years<Rules.Lifetime && hp>0 && hp<=Rules.maxHP &&
            training>=0 && training<=years && reserve>=0 && reserve<=years*(double)Rules.secondsPerYear+1e-6 && progress>=0 && progress<1;
    }
    public PlayerState CapturePlayer(){
        return new PlayerState{achievementRun=Achievements.RunToken,schema=2,gold=Gold,potions=Potions,kills=Kills,depositStamp=Deposit+1,crystal=Crystal,reward=Reward,helpStamp=HelpYear+1,forgeStamp=ForgeYear+1,blade=Blade,route=Route,years=Years,training=Training,hp=HP,reserve=bank,progress=Progress,
            cooldown=cooldown,roll=roll,recovery=recovery,immunity=immunity,trained=trained,
            position=hero.position,facing=facing,rollDir=rollDir,arrow=ArrowX};
    }
    // Validate both halves before publishing any restored state.
    public bool RestoreRun(PlayerState state,string arenaJson){
        if(!hero || state==null || !state.Valid || string.IsNullOrEmpty(arenaJson)) return false;
        if(!Arena.Restore(arenaJson,state.years)) return false;
        return RestorePlayer(state);
    }
    public bool RestorePlayer(PlayerState state){
        if(state==null || !state.Valid || !hero) return false;
        // Older player-only imports have no encounter history.
        if(Arena.SimulatedYears!=state.years){
            Arena.Reset();
            Arena.AdvanceYear(state.years);
        }
        VictoryAge=0;
        NewRun();
        if(state.schema>=2){
            Gold=state.gold; Potions=state.potions; Kills=state.kills;
            Deposit=state.depositStamp-1; Crystal=state.crystal; Reward=state.reward;
        }
        HelpYear=state.helpStamp-1; ForgeYear=state.forgeStamp-1; Blade=state.blade;
        Route=state.route??""; noticeTime=0; title=false;
        Years=state.years; Training=state.training; HP=state.hp; bank=state.reserve;
        Progress=state.progress; trained=state.trained; Slowing=false;
        hero.position=state.position; facing=state.facing; rollDir=state.rollDir;
        ArrowX=state.arrow; cooldown=state.cooldown; roll=state.roll;
        recovery=state.recovery; immunity=state.immunity;
        slash=flash=hurt=0;
        ResetFeedback();
        if(feedback) feedback.ResetView();
        RestoreAchievementRun(state);
        WorldRestored?.Invoke();
        Publish();
        return true;
    }
    public void SelectRoom(int room){
        if(Slots.Open || room<1 || room>7 || room==Arena.Room || Ended) return;
        Arena.Enter(room);
        hero.position=spawn;
        roll=slash=0;
    }
    const string RecordKey="FastForwardHero.YoungestVictory.v1";
    public int VictoryAge { get; private set; }
    public int BestAge { get; private set; }
    void OnDefeated(string id){
        Collect(id);
        if(id=="demon-king"){
            VictoryAge=Age;
            RecordPath(Route,Age);
            if(BestAge==0 || VictoryAge<BestAge){
                BestAge=VictoryAge;
                if(Application.isPlaying){
                    PlayerPrefs.SetInt(RecordKey, BestAge);
                    PlayerPrefs.Save();
                }
            }
        }
        PlayTone(id=="demon-king"?4:2);
        EnemyDefeated.Invoke(id);
    }
    public bool title {get; private set;}
    static Font korean;
    void Start()=>InitializeCore();
    bool initialized;
    public void InitializeCore() {
        if(initialized) return;
        initialized=true;
        title=Application.isPlaying;
        if(Application.isPlaying){
            if(!GetComponent<CoreRenderer>()) gameObject.AddComponent<CoreRenderer>();
            ReadRecords(); InitAudio(); muted=PlayerPrefs.GetInt(MuteKey,0)==1; speaker.mute=muted;
            korean=Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","맑은 고딕","Arial"},20);
            Application.targetFrameRate=60;
        }
        if(Application.isPlaying) BestAge=PlayerPrefs.GetInt(RecordKey,0);
        if(hero) spawn=hero.position;
        Arena.Defeated+=OnDefeated;
        Arena.Impact+=OnImpact;
        ConnectAchievements();
        Publish();
    }
    public void Restart(){
        VictoryAge=0;
        HelpYear=ForgeYear=-1; Blade=false; Route=""; noticeTime=0; title=false;
        NewRun(); Arena.Reset();
        Years=Training=0;
        HP=Rules.maxHP;
        Progress=cooldown=roll=recovery=immunity=flash=hurt=slash=0;
        bank=0;
        ArrowX=8.5f;
        Slowing=trained=false;
        facing=Vector2.right;
        hero.position=spawn;
        ResetFeedback();
        if(feedback) feedback.ResetView();
        BeginAchievementRun();
        WorldReset?.Invoke();
        Publish();
    }
    public void Tick(double dt, Vector2 move, Vector2 aim, bool strike, bool dodge, bool fast, bool slow){
        if(Journal || Slots.Open || !hero || Ended || dt<=0) return;
        if(!fast) releaseQ=false;
        ObserveTown();
        fxClock+=(float)dt*WorldRate;
        if(move.sqrMagnitude>0){ facing=move.normalized; stepTime+=(float)dt; }else stepTime=0;
        if(dodge && recovery<=1e-7){
            PlayTone(5); rollDir=facing;
            roll=Rules.rollDuration; immunity=Rules.rollImmunity; recovery=Rules.rollCooldown; slash=0;
        }
        // Subdivide long frames so arrows and attack windows cannot skip the player.
        while(dt>1e-10 && !Ended){
            Slowing=slow && Reserve>0;
            winding=fast && !releaseQ && !Slowing;
            fx.Mode(winding,Slowing,hero.position);
            double step=System.Math.Min(dt,1.0/120);
            if(Slowing) step=System.Math.Min(step,bank);
            if(roll>1e-7) step=System.Math.Min(step,roll);
            if(cooldown>1e-7 && strike) step=System.Math.Min(step,cooldown);
            dt-=step;
            float s=(float)step;
            Vector2 pos=hero.position;
            if(roll>1e-7) pos+=rollDir*(Rules.rollSpeed*s);
            else pos+=Vector2.ClampMagnitude(move,1)*(MoveSpeed*s);
            pos.x=Mathf.Clamp(pos.x,-8,8);
            pos.y=Mathf.Clamp(pos.y,-3.5f,3.5f);
            hero.position=pos;
            if(strike && cooldown<=1e-7 && roll<=1e-7){
                cooldown=Rules.attackCooldown; fx.Swing(); slash=.19; PlayTone(0);
                slashDir=aim.sqrMagnitude>.001f ? aim.normalized : facing;
                Vector2 to=dummy-pos;
                if(Arena.Room!=1) Arena.Slash(pos,slashDir,Attack);
                else if(to.magnitude<=2.1f && (to.magnitude<.25f || Vector2.Dot(to.normalized,slashDir)>=.42f)){
                    flash=.22; Impact(dummy,Attack); OnImpact("dummy",dummy,Attack,false,false);
                    if(winding) trained=true;
                }
            }
            if(Ended) break;
            int previousHP=HP;
            if(Arena.Room==1){
            ArrowX-=6*s*WorldRate;
            if(ArrowX < -8.6f) ArrowX=8.5f;
            if(!Invincible && Mathf.Abs(pos.y-Lane)<.43f && Mathf.Abs(pos.x-ArrowX)<.48f){
                HP=Mathf.Max(0,HP-Rules.practiceDamage); hurt=.3; immunity=.75; PlayTone(1); ArrowX=8.5f;
            }
            } else if(Arena.Step(s*WorldRate,pos) && !Invincible){
                HP=Mathf.Max(0,HP-Arena.LastDamage); hurt=.3; immunity=.75; PlayTone(1);
            }
            if(HP<previousHP){
                fx.PlayerHit(pos);
                if(feedback) feedback.Hit(pos,-(previousHP-HP));
                Achievements.Damage();
                if(HP==0) Achievements.Defeat();
            }
            if(Slowing){
                Achievements.Slow();
                bank=System.Math.Max(0,bank-step);
                Publish();
            } else if(winding) Advance(step);
            if(liveFrame && fx.Stop>0) dt=0;
            cooldown-=step; recovery-=step; roll-=step; immunity-=step;
            slash-=step; flash-=step; hurt-=step;
        }
        if(Ended || Reserve<=0) Slowing=false;
        if(Ended || releaseQ) winding=false;
        fx.Mode(winding,Slowing,hero.position);
    }
    void Publish() => StatsChanged.Invoke(Age, Attack, Speed, Reserve);
    public void Advance(double seconds)
    {
        if (Journal || Slots.Open || Ended || !(seconds > 0)) return;
        Progress += seconds * Rules.yearsPerSecond;
        while (Progress >= 1-1e-7 && !Ended)
        {
            Progress=System.Math.Max(0,Progress-1);
            bank+=Rules.secondsPerYear;
            if(trained){
                int before=Attack;
                Training++;
                if(feedback && Attack>before) feedback.PowerUp();
            }
            trained=false;
            Years++; PlayTone(3);
            Arena.AdvanceYear(Years);
            YearAdvanced.Invoke(Years);
            Publish();
            if(Age==70 || Age==75 || Age==79) AgeReached.Invoke(Age);
            if(Age>=Rules.ageLimit){ fx.Expire(); LifetimeEnded.Invoke(); }
            if(stopAt79 && Age==79 && !Ended){
                releaseQ=true; winding=false; Progress=0; break;
            }
        }
        if (Ended) Progress = 0;
    }
    public static Vector2 Direction(float x,float y) => Vector2.ClampMagnitude(new Vector2(x,y),1);
    void Update()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k == null) return;
        bool Held(Key key) => k[key].isPressed;
        var d = Direction((Held(Key.D)?1:0)-(Held(Key.A)?1:0),(Held(Key.W)?1:0)-(Held(Key.S)?1:0));
        bool heal=k.hKey.wasPressedThisFrame, journal=k.tabKey.wasPressedThisFrame, resume=k.cKey.wasPressedThisFrame, mute=k.mKey.wasPressedThisFrame;
        bool menu=k.fKey.wasPressedThisFrame;
        Vector2 arrows=Direction((Held(Key.RightArrow)?1:0)-(Held(Key.LeftArrow)?1:0),(Held(Key.UpArrow)?1:0)-(Held(Key.DownArrow)?1:0));
        int horizontal=(k.rightArrowKey.wasPressedThisFrame?1:0)-(k.leftArrowKey.wasPressedThisFrame?1:0);
        int vertical=(k.downArrowKey.wasPressedThisFrame?1:0)-(k.upArrowKey.wasPressedThisFrame?1:0);
        bool accept=k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame;
        bool back=k.escapeKey.wasPressedThisFrame, strike=Held(Key.J);
        bool dodge=k.spaceKey.wasPressedThisFrame, fast=Held(Key.Q), slow=Held(Key.E), reset=k.rKey.wasPressedThisFrame;
#else
        bool Held(KeyCode key) => Input.GetKey(key);
        var d = Direction((Held(KeyCode.D)?1:0)-(Held(KeyCode.A)?1:0),(Held(KeyCode.W)?1:0)-(Held(KeyCode.S)?1:0));
        bool heal=Input.GetKeyDown(KeyCode.H), journal=Input.GetKeyDown(KeyCode.Tab), resume=Input.GetKeyDown(KeyCode.C), mute=Input.GetKeyDown(KeyCode.M);
        bool menu=Input.GetKeyDown(KeyCode.F);
        Vector2 arrows=Direction((Held(KeyCode.RightArrow)?1:0)-(Held(KeyCode.LeftArrow)?1:0),(Held(KeyCode.UpArrow)?1:0)-(Held(KeyCode.DownArrow)?1:0));
        int horizontal=(Input.GetKeyDown(KeyCode.RightArrow)?1:0)-(Input.GetKeyDown(KeyCode.LeftArrow)?1:0);
        int vertical=(Input.GetKeyDown(KeyCode.DownArrow)?1:0)-(Input.GetKeyDown(KeyCode.UpArrow)?1:0);
        bool accept=Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
        bool back=Input.GetKeyDown(KeyCode.Escape), strike=Held(KeyCode.J);
        bool dodge=Input.GetKeyDown(KeyCode.Space), fast=Held(KeyCode.Q), slow=Held(KeyCode.E), reset=Input.GetKeyDown(KeyCode.R);
#endif
        if(!hero) return;
        float available=fx.Elapse(Time.unscaledDeltaTime);
        if(!fast) releaseQ=false;
        if(title || Journal || Slots.Open) { winding=false; fx.Clear(); }
        if(mute && speaker){
            muted=!muted; speaker.mute=muted;
            PlayerPrefs.SetInt(MuteKey,muted?1:0); PlayerPrefs.Save();
        }
        if(Journal){ if(back || journal) Notebook(); else if(horizontal!=0) journalPage=(journalPage+horizontal+6)%6; return; }
        if(menu){ ToggleMenu(); return; }
        if(Slots.Open){
            if(reset && !title){ Slots.Toggle(); title=true; return; }
            Slots.Navigate(this,horizontal,vertical,accept,back);
            return;
        }
        if(resume && (title || Ended)){
            if(!Slots.Continue(this)) Notify("자동 저장이 없습니다. Enter로 새 게임을 시작하세요.");
            return;
        }
        if(title){
            noticeTime-=Time.unscaledDeltaTime;
            if(accept) Restart();
            if(back) Application.Quit();
            return;
        }
        if(Ended){ noticeTime-=Time.unscaledDeltaTime; if(reset) Restart(); else if(back) title=true; return; }
        if(back){ ToggleMenu(); return; }
        if(journal){ Notebook(); return; }
        if(heal) UsePotion();
        if(accept) Interact();
        noticeTime-=Time.unscaledDeltaTime;
        if(available<=0) return;
        LiveTick(Mathf.Min(.25f,available),d,arrows,strike,dodge,fast,slow);
        if(fx.Stop<=0) Travel(d.x,d.y);
    }
    public void KeyboardTick(double dt,Vector2 move,Vector2 arrows,bool attack,bool dodge,bool fast,bool slow){
        Tick(dt,move,arrows,attack || arrows.sqrMagnitude>0,dodge,fast,slow);
    }
}
