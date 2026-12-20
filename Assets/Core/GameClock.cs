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
    public bool RestorePlayer(PlayerState state){
        if(state==null || !state.Valid || !hero) return false;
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
        if(feedback) feedback.ResetView();
        RestoreAchievementRun(state);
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
    void Start() {
        title=Application.isPlaying;
        if(Application.isPlaying){
            ReadRecords(); InitAudio(); muted=PlayerPrefs.GetInt(MuteKey,0)==1; speaker.mute=muted;
            korean=Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","맑은 고딕","Arial"},20);
            Application.targetFrameRate=60;
        }
        if(Application.isPlaying) BestAge=PlayerPrefs.GetInt(RecordKey,0);
        if(hero) spawn=hero.position;
        Arena.Defeated+=OnDefeated;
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
        if(feedback) feedback.ResetView();
        BeginAchievementRun();
        Publish();
    }
    public void Tick(double dt, Vector2 move, Vector2 aim, bool strike, bool dodge, bool fast, bool slow){
        if(Journal || Slots.Open || !hero || Ended || dt<=0) return;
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
                cooldown=Rules.attackCooldown; slash=.19; PlayTone(0);
                slashDir=aim.sqrMagnitude>.001f ? aim.normalized : facing;
                Vector2 to=dummy-pos;
                if(Arena.Room!=1) Arena.Slash(pos,slashDir,Attack);
                else if(to.magnitude<=2.1f && (to.magnitude<.25f || Vector2.Dot(to.normalized,slashDir)>=.42f)){
                    flash=.22; Impact(dummy,Attack);
                    if(fast && !Slowing) trained=true;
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
                if(feedback) feedback.Hit(pos,-(previousHP-HP));
                Achievements.Damage();
                if(HP==0) Achievements.Defeat();
            }
            if(Slowing){
                Achievements.Slow();
                bank=System.Math.Max(0,bank-step);
                Publish();
            } else if(fast) Advance(step);
            cooldown-=step; recovery-=step; roll-=step; immunity-=step;
            slash-=step; flash-=step; hurt-=step;
        }
        if(Ended || Reserve<=0) Slowing=false;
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
        winding=fast && !(slow && Reserve>0);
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
        KeyboardTick(Mathf.Min(.25f,Time.unscaledDeltaTime),d,arrows,strike,dodge,fast,slow);
        Travel(d.x,d.y);
    }
    public void KeyboardTick(double dt,Vector2 move,Vector2 arrows,bool attack,bool dodge,bool fast,bool slow){
        Tick(dt,move,arrows,attack || arrows.sqrMagnitude>0,dodge,fast,slow);
    }
    internal static void RotateLocal(float degrees,Vector2 center){
        Vector3 pivot=center;
        GUI.matrix=GUI.matrix*Matrix4x4.Translate(pivot)*Matrix4x4.Rotate(Quaternion.Euler(0,0,degrees))*Matrix4x4.Translate(-pivot);
    }
    internal static void Box(float x,float y,float w,float h,string hex)
    {
        ColorUtility.TryParseHtmlString("#"+hex,out var color);
        GUI.color=color;
        GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
        GUI.color=Color.white;
    }
    internal static void Label(float x,float y,string s,int size,string color)
    {
        var style=new GUIStyle(GUI.skin.label){fontSize=size,fontStyle=FontStyle.Bold};
        if(korean) style.font=korean;
        ColorUtility.TryParseHtmlString("#"+color,out var c);
        style.normal.textColor=c;
        GUI.Label(new Rect(x,y,900,55),s,style);
    }
    internal Vector2 HeroPoint => new Vector2(480+hero.position.x*50,300-hero.position.y*50);
    float fxClock;
    int fxFrame => (int)(fxClock*18);
    void OnGUI()
    {
        if (!showDebug || !hero) return;
        var old=GUI.matrix;
        float scale=Mathf.Min(Screen.width/960f,Screen.height/600f);
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-960*scale)/2,(Screen.height-600*scale)/2,0),Quaternion.identity,Vector3.one*scale);
        Box(0,0,960,600,"101D2D");
        Label(32,22,$"빨리감기 히어로   /   {names[Arena.Room]}",20,"FFD074");
        Label(403,22,$"{Age}세      공격 {Attack}      이동 {Speed}%      E  {Reserve:0.0}초",20,"E9F7F5");
        Box(32,72,896,5,"304553");
        Box(32,72,896*(float)Progress,5,"FFBE60");
        Landscape();
        Label(48,104,$"체력 {HP}    훈련 {Training}년   {(Blade?"명검":"")}",17,"FFFFFF");
        Label(48,130,Slowing?$"시간 감속   {Rules.slowRate*100:0.#}%":recovery>0?"구르기 대기":"구르기 준비",16,"72EDFA");
        if(Arena.Room==1){
        Box(32,378,896,44,Slowing?"205179":"593D40");
        for(int i=0;i<22;i++) Box(42+i*40,399,18,2,"95675A");
        float ax=480+ArrowX*50;
        HeroFX.Draw(HeroFX.Kind.Arrow,new Vector2(ax,400),64,fxFrame,180);
        Label(746,345,"<   화살 주의",15,"FFD9CA");
        float tx=480+dummy.x*50;
        Box(tx-5,285,10,45,"75492E"); Box(tx-29,289,58,7,"C08951");
        Box(tx-15,277,30,34,flash>0?"FFFFFF":"E8B258");
        Box(tx-10,288,20,16,"AC4132"); Box(tx-5,292,10,8,"FFE1AF");
        Box(tx-11,256,22,20,"F2C271"); Box(tx-18,256,36,5,"825230");
        Box(tx-10,247,20,10,"BD7D38");
        Label(tx-42,212,flash>0?$"피해 {Attack}":"허수아비",16,"FFE19B");
        } else Arena.Draw(fxFrame);
        float a=480+hero.position.x*50,b=300-hero.position.y*50;
        if(!title && !Ended && !Slots.Open && !Journal){
            if(Slowing) HeroFX.Draw(HeroFX.Kind.Slow,new Vector2(a,b),116,(int)(fxClock*10));
            else if(winding) HeroFX.Draw(HeroFX.Kind.Fast,new Vector2(a,b-52),52,fxFrame);
        }
        if(roll>0 && !title && !Ended){
            Vector2 dir=new Vector2(rollDir.x,-rollDir.y);
            float progress=1-Mathf.Clamp01((float)roll/Rules.rollDuration);
            HeroFX.Draw(HeroFX.Kind.Roll,new Vector2(a,b)-dir*32,112,
                Mathf.Min(7,(int)(progress*8)),Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg);
        }
        if(Invincible) Box(a-24,b+21,48,4,hurt>0?"FF6047":"89FFFF");
        var board=GUI.matrix;
        if(roll<=0){
            Vector2 look=slash>0 ? slashDir : facing;
            RotateLocal(Mathf.Atan2(-look.y,look.x)*Mathf.Rad2Deg,new Vector2(a,b));
            for(int i=0;i<4;i++) Box(a+33+2*i,b-7+2*i,3,14-4*i,"FFDD84");
            GUI.matrix=board;
        }
        if(roll>0) RotateLocal((float)(360*roll/Rules.rollDuration),new Vector2(a,b));
        Box(a-18,b+16,36,6,"193839");
        float stride=Mathf.Sin(stepTime*17)*4;
        Box(a-12,b+5+stride,9,14,"142535"); Box(a+3,b+5-stride,9,14,"142535");
        Box(a-14,b-6,28,17,"E45946"); Box(a-21,b-6,12,8,"FF9351");
        string hair=Age>=58?"F0F1E6":Age>=38?"998888":"462E39";
        Box(a-13,b-25,26,20,"FFDA98"); Box(a-15,b-28,30,9,hair);
        Box(a-13,b-20,6,8,hair); Box(a-2,b-16,4,6,"182A39"); Box(a+8,b-16,4,6,"182A39");
        Box(a+16,b-17,5,22,Blade?"FFD156":"D0F8FF"); Box(a+12,b+2,13,4,"FFC24D");
        GUI.matrix=board;
        if(slash>0){
            float angle=Mathf.Atan2(-slashDir.y,slashDir.x)*Mathf.Rad2Deg;
            HeroFX.Draw(HeroFX.Kind.Slash,new Vector2(a,b),208,Mathf.Clamp((int)((.19-slash)*8/.19),0,7),angle);
            RotateLocal(angle+64-(float)slash*670,new Vector2(a,b));
            Box(a+15,b-3,74,7,"FFFFFF");
            GUI.matrix=board;
        }
        Label(32,518,title && noticeTime>0?notice:title?"Enter 새 게임    /    F 저장 슬롯과 마왕전 체험    /    Esc 종료":Hint(),17,"FFE29D");
        Label(32,558,"WASD 이동   방향키 공격   J 베기   Space 구르기   Q 감기   E 감속   Enter 대화   F 저장   H 회복   Tab 수첩",15,"D9E9ED");
        Label(34,48,$"금화 {Gold}     회복약 {Potions}     처치 {Kills}     {(Crystal?"별빛 수정 +5":"")}",14,"9BF0DE");
        if(BestAge>0 && Arena.Room==1) Label(700,104,$"최연소 {BestAge}세",17,"FFD074");
        if(Age>=Rules.ageLimit-5) Label(48,159,$"{Rules.ageLimit}세에 수명 종료",17,"FFAD84");
        if(VictoryAge>0){
            Box(190,202,580,232,"211A34");
            Box(190,202,580,5,"FFD074");
            Label(282,222,"승리   /   마왕을 쓰러뜨렸다",26,"FFD074");
            Label(282,281,$"{VictoryAge}세 클리어     최연소 {BestAge}세",23,"FFFFFF");
            Label(208,387,PathRecords(),14,"FFD278");
            Label(262,344,$"{Route}     R 재시작    F 불러오기",17,"72EDFA");
        } else if(Ended){
            Box(265,245,430,110,"101D2D");
            Label(310,260,HP<=0?"쓰러졌습니다":$"{Rules.ageLimit}세에 수명이 다했습니다",23,"FF956D");
            Label(310,302,"R 재시작   F 불러오기   C 이어하기",16,"FFFFFF");
        }
        if(title){
            Box(32,94,896,416,"192D39");
            Box(130,112,700,376,"121E31"); Box(130,112,700,6,"FFBC63");
            Label(182,149,"빨리감기 히어로",38,"FFD074");
            Label(184,221,$"{Rules.startAge}세의 용사, {Rules.ageLimit}세가 되기 전에 마왕을 물리치세요.",20,"FFFFFF");
            Label(184,268,"Q를 누르면 시간이 흐르고 이동 속도가 줄어듭니다.",17,"CAE4EA");
            Label(184,300,$"허수아비를 베며 시간을 감으면 매년 공격력이 {Rules.attackPerYear} 오릅니다.",17,"CAE4EA");
            Label(184,332,"마을 왼쪽에서 약속을 맺고 오른쪽 길로 떠나세요.",17,"CAE4EA");
            Box(184,390,591,2,"34516A");
            Label(184,410,"Enter 새 게임      C 자동 저장 이어하기      F 모래시계",17,"FFDB8A");
        }
        if(title) Label(166,452,PathRecords(),14,"A2E2D8");
        if(winding && !title && !Ended && !Slots.Open && !Journal){
            Box(32,511,896,36,"142238");
            Label(42,516,NextChange(),16,"FFD278");
        }
        if(Journal) DrawJournal();
        if(Slots.Open) Slots.Draw(this);
        GUI.matrix=old;
    }
}








