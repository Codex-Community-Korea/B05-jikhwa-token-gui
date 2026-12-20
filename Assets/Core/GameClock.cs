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
    public int Attack => Rules.Power(Training,Blade,Crystal)+EdgeBonus+(Ally?5:0)+(Route=="약속의 옆문" && Years>=30?5:0);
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
    const float Lane = -8f;
    static readonly Vector2 dummy = new Vector2(1.55f,-6);
    Vector2 facing = Vector2.right, rollDir, slashDir;
    double cooldown, roll, recovery, immunity, flash, hurt, slash;
    bool trained;
    double hitStop,chainTime,shake;
    int chain,swing;
    public int Combo=>chain;
    public double HitStop=>hitStop;
    void ClearCombat(){hitStop=chainTime=shake=0;chain=swing=0;}
    void HitPause(bool heavy){
        hitStop=heavy?.08:.05;
        if(heavy){shake=.17;PlayTone(6);}
    }
    void Discharge(){
        if(Arena.ReleaseEcho(hero.position))HitPause(true);
    }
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
        public int interior,edge,gel;
        public int years,training,hp,helpStamp,forgeStamp;
        public bool herb,ally; public int knightStamp;
        public bool blade,crystal,reward;
        public int schema,gold,potions,depositStamp,kills;
        public string route;
        // Links this snapshot to its run; no permanent achievement state lives in a save slot.
        public string achievementRun;
        public double reserve,progress,cooldown,roll,recovery,immunity;
        public bool trained,insideHall;
        public Vector3 position;
        public Vector2 facing,rollDir;
        public float arrow;
        public bool Valid => years>=0 && years<Rules.Lifetime && hp>0 && hp<=Rules.maxHP &&
            training>=0 && training<=years && reserve>=0 && reserve<=years*(double)Rules.secondsPerYear+1e-6 && progress>=0 && progress<1;
    }
    public PlayerState CapturePlayer(){
        return new PlayerState{achievementRun=Achievements.RunToken,schema=2,herb=Herb,ally=Ally,knightStamp=KnightYear+1,gold=Gold,potions=Potions,kills=Kills,depositStamp=Deposit+1,crystal=Crystal,reward=Reward,helpStamp=HelpYear+1,forgeStamp=ForgeYear+1,blade=Blade,route=Route,years=Years,training=Training,hp=HP,reserve=bank,progress=Progress,
            cooldown=cooldown,roll=roll,recovery=recovery,immunity=immunity,trained=trained,
            interior=interior,edge=edgeLevel,gel=gelQuest,insideHall=InYard,position=hero.position,facing=facing,rollDir=rollDir,arrow=ArrowX};
    }
    public bool RestorePlayer(PlayerState state){
        if(state==null || !state.Valid || !hero) return false;
        VictoryAge=0;
        NewRun();
        if(state.schema>=2){
            Herb=state.herb; Ally=state.ally; KnightYear=state.knightStamp-1; Gold=state.gold; Potions=state.potions; Kills=state.kills;
            Deposit=state.depositStamp-1; Crystal=state.crystal; Reward=state.reward;
        }
        HelpYear=state.helpStamp-1; ForgeYear=state.forgeStamp-1; Blade=state.blade;
        ClearStory();Route=state.route??""; noticeTime=0; title=false;
        Years=state.years; Training=state.training; HP=state.hp; bank=state.reserve;
        Progress=state.progress; trained=state.trained; Slowing=false;
        ClearCombat();arrivalInput=Vector2.zero;InYard=Arena.Room==1 && state.insideHall;
        edgeLevel=Mathf.Clamp(state.edge,0,3);gelQuest=Mathf.Clamp(state.gel,0,2);
        interior=Arena.Room==1 && !InYard && state.interior>=1 && state.interior<=4?state.interior:0;
        hero.position=Inside?IndoorFloor(state.position):Arena.Room==1 && !InYard && !OnRoad(state.position)?spawn:CastleFloor(Arena.Room,state.position); facing=state.facing; rollDir=state.rollDir;
        StopPractice(); cooldown=state.cooldown; roll=state.roll;
        recovery=state.recovery; immunity=state.immunity;
        slash=flash=hurt=0;
        if(feedback) feedback.ResetView();
        RestoreAchievementRun(state);
        Publish();
        return true;
    }
    public void SelectRoom(int room){
        if(Slots.Open || room<1 || room>7 || room==Arena.Room || Ended) return;
        ClearCombat();arrivalInput=Vector2.zero;interior=0;InYard=false;StopPractice(); Arena.Enter(room);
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
        BlockHouses();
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
        ClearStory();
        VictoryAge=0;
        HelpYear=ForgeYear=-1; Blade=false; Route=""; noticeTime=0; title=false;
        NewRun(); Arena.Reset();
        Years=Training=0;
        HP=Rules.maxHP;
        Progress=cooldown=roll=recovery=immunity=flash=hurt=slash=0;
        bank=0;
        StopPractice();
        ClearCombat();arrivalInput=Vector2.zero;InYard=false;Slowing=trained=false;
        facing=Vector2.right;
        hero.position=spawn;
        if(feedback) feedback.ResetView();
        BeginAchievementRun();
        Publish();
    }
    public void Tick(double dt, Vector2 move, Vector2 aim, bool strike, bool dodge, bool fast, bool slow){
        if(Journal || Slots.Open || !hero || Ended || dt<=0) return;
        ObserveTown();
        if(!slow || Reserve<=0)Discharge();
        if(Ended)return;
        fxClock+=(float)dt*WorldRate;
        if(move.sqrMagnitude>0){ facing=move.normalized; stepTime+=(float)dt; }else stepTime=0;
        if(dodge && recovery<=1e-7){
            PlayTone(5); rollDir=facing;
            roll=Rules.rollDuration; immunity=Rules.rollImmunity; recovery=Rules.rollCooldown; slash=0;
        }
        // Subdivide long frames so arrows and attack windows cannot skip the player.
        while(dt>1e-10 && !Ended){
            if(hitStop>0){
                double pause=System.Math.Min(dt,hitStop);
                hitStop-=pause;dt-=pause;
                continue;
            }
            Slowing=slow && Reserve>0;
            double step=System.Math.Min(dt,1.0/120);
            if(Slowing) step=System.Math.Min(step,bank);
            if(roll>1e-7) step=System.Math.Min(step,roll);
            if(cooldown>1e-7 && strike) step=System.Math.Min(step,cooldown);
            dt-=step;
            float s=(float)step;
            Vector2 pos=hero.position;
            if(roll>1e-7) pos+=rollDir*(Rules.rollSpeed*s);
            else pos+=Vector2.ClampMagnitude(move,1)*(MoveSpeed*s*(Arena.Warping?.52f:1));
            var bounds=Limits;
            pos.x=Mathf.Clamp(pos.x,-bounds.x,bounds.x);
            pos.y=Mathf.Clamp(pos.y,-bounds.y,bounds.y);
            if(Inside)pos=IndoorFloor(pos);
            else if(InYard){
                pos.x=Mathf.Clamp(pos.x,-7.6f,7.6f);
                pos.y=Mathf.Clamp(pos.y,-9.3f,-4.1f);
            }else if(Arena.Room==1)pos=WalkRoad(hero.position,pos);
            else pos=ForestFloor(hero.position,CastleFloor(Arena.Room,pos));
            hero.position=pos;
            if(!title && AutoTravel(move))break;
            chainTime-=step;shake-=step;
            if(chainTime<=0)chain=0;
            if(strike && cooldown<=1e-7 && roll<=1e-7){
                cooldown=Rules.attackCooldown; slash=.19; PlayTone(0);
                slashDir=aim.sqrMagnitude>.001f ? aim.normalized : facing;
                Vector2 to=dummy-pos;
                swing=0;
                if(Arena.Room!=1){
                    swing=chain%3+1;
                    if(Arena.Strike(pos,slashDir,Attack,swing==3,Slowing)){
                        chain=swing;chainTime=Rules.attackCooldown+.42;
                        HitPause(swing==3 && !Slowing);
                    }else chain=0;
                }
                else if(InYard && to.magnitude<=2.1f && (to.magnitude<.25f || Vector2.Dot(to.normalized,slashDir)>=.42f)){
                    flash=.22; Impact(dummy,Attack);
                    if(fast && !Slowing) trained=true;
                }
            }
            if(Ended) break;
            int previousHP=HP;
            if(Arena.Room==1){
            
            if(ArrowPractice){
            ArrowX-=6*s*WorldRate;
            if(ArrowX < -8.6f) ArrowX=8.5f;
            if(!Invincible && Mathf.Abs(pos.y-Lane)<.43f && Mathf.Abs(pos.x-ArrowX)<.48f){
                HP=Mathf.Max(0,HP-Rules.practiceDamage); hurt=.3; immunity=.75; PlayTone(1); ArrowX=8.5f;
            }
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
                if(bank<=1e-8){bank=0;Discharge();}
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
            if(KnightYear>=0 && Years-KnightYear>=10 && !Ally)JoinKnight();
            YearAdvanced.Invoke(Years);
            Publish();
        }
        if (Ended) Progress = 0;
    }
    public static Vector2 Direction(float x,float y) => Vector2.ClampMagnitude(new Vector2(x,y),1);
    int lesson;
    bool waitForRelease;
    void RunPractice(double dt,Vector2 arrows,bool dodge,bool fast){
        bool right=arrows==Vector2.right && lesson!=7;
        winding=lesson==6 && fast && right && (cooldown<=0 || trained);
        KeyboardTick(dt,Vector2.zero,right?Vector2.right:Vector2.zero,false,lesson==7 && dodge,winding,false);
        TickLesson();
        if(lesson==8){
            heard.Add("practice");heard.Add("train");
            waitForRelease=true;
            Checkpoint();
        }
    }
    void DrawLesson(){
        bool intro=lesson<=4;
        Trim(32,24,270,48,"211E2B");
        Label(50,34,intro?"프롤로그    /    해뜰 마을":"수련장    /    "+(lesson-4)+"단계",18,"FFE1A1");
        if(lesson>=4){
            Trim(638,24,290,48,"211E2B");
            Label(654,34,$"{Age}세",17,"FFE1A1");
            Meter(710,41,95,(float)Progress,"BF5B2A","FFCA51");
            Label(824,34,$"공격 {Attack}",17,"89EFEA");
        }
        Trim(32,466,896,118,"191829","C6935A");
        Label(58,481,intro?IntroSpeaker:"수련 교관",18,"FFCC74");
        Label(757,482,"Esc   건너뛰기",15,"B9BCCF");
        Label(58,520,intro?IntroHint:LessonHint,19,"FFF1DC");
        for(int i=0;i<7;i++)Box(60+i*20,565,15,3,i<lesson?"FFD074":"574153");
    }
    void Update()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k == null) return;
        bool Held(Key key) => k[key].isPressed;
        var d = Direction((Held(Key.D)?1:0)-(Held(Key.A)?1:0),(Held(Key.W)?1:0)-(Held(Key.S)?1:0));
        bool heal=k.hKey.wasPressedThisFrame, journal=k.tabKey.wasPressedThisFrame, resume=k.cKey.wasPressedThisFrame, mute=k.mKey.wasPressedThisFrame;
        bool practice=k.tKey.wasPressedThisFrame;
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
        bool practice=Input.GetKeyDown(KeyCode.T);
        bool menu=Input.GetKeyDown(KeyCode.F);
        Vector2 arrows=Direction((Held(KeyCode.RightArrow)?1:0)-(Held(KeyCode.LeftArrow)?1:0),(Held(KeyCode.UpArrow)?1:0)-(Held(KeyCode.DownArrow)?1:0));
        int horizontal=(Input.GetKeyDown(KeyCode.RightArrow)?1:0)-(Input.GetKeyDown(KeyCode.LeftArrow)?1:0);
        int vertical=(Input.GetKeyDown(KeyCode.DownArrow)?1:0)-(Input.GetKeyDown(KeyCode.UpArrow)?1:0);
        bool accept=Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
        bool back=Input.GetKeyDown(KeyCode.Escape), strike=Held(KeyCode.J);
        bool dodge=Input.GetKeyDown(KeyCode.Space), fast=Held(KeyCode.Q), slow=Held(KeyCode.E), reset=Input.GetKeyDown(KeyCode.R);
#endif
        if(!hero) return;
        if(Reading(accept,back))return;
        winding=fast && !(slow && Reserve>0);
        if(mute && speaker){
            muted=!muted; speaker.mute=muted;
            PlayerPrefs.SetInt(MuteKey,muted?1:0); PlayerPrefs.Save();
        }
        if(waitForRelease){
            if(!fast && arrows==Vector2.zero)waitForRelease=false;
            fast=false;arrows=Vector2.zero;winding=false;
        }
        if(lesson>=1 && lesson<=7){
            winding=false;
            if(back){
                if(InYard) SwitchHall();
                lesson=8;trained=false;waitForRelease=true;
            }else if(lesson<=4) TickIntro(accept,fast,Time.unscaledDeltaTime);
            else RunPractice(Mathf.Min(.25f,Time.unscaledDeltaTime),arrows,dodge,fast);
            return;
        }
        if(Journal){
            if(back || journal) Notebook();
            else if(accept){
                mapOpen=!mapOpen;
                if(mapOpen){showFuture=Years>=10;district=0;}
            }else if(mapOpen){
                if(horizontal!=0) showFuture=horizontal>0;
                district=(district+vertical+districts.Length)%districts.Length;
            }else if(horizontal!=0) journalPage=(journalPage+horizontal+6)%6;
            return;
        }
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
            if(accept) BeginStory();
            if(back) Application.Quit();
            return;
        }
        if(Ended){ noticeTime-=Time.unscaledDeltaTime; if(reset) BeginStory(); else if(back) title=true; return; }
        if(back){ ToggleMenu(); return; }
        if(journal){ Notebook(); return; }
        if(practice) TogglePractice();
        if(heal) UsePotion();
        if(accept){StoryTalk();if(speech.Count>0)return;}
        int beforeRoom=Arena.Room,beforeTraining=Training;
        if(InYard && fast && Vector2.Distance(hero.position,dummy)<=2.1f && heard.Add("practice")){SceneText("practice");return;}
        noticeTime-=Time.unscaledDeltaTime;
        KeyboardTick(Mathf.Min(.25f,Time.unscaledDeltaTime),d,arrows,strike,dodge,fast,slow);
        if(lesson==8 && (Arena.Room!=1 || Inside || InYard || Ended || d.sqrMagnitude>0))lesson=0;
        StoryEvents(beforeRoom,beforeTraining);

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
        if(title || VictoryAge>0){
            DrawBookend(!title);
            if(Slots.Open) Slots.Draw(this);
            DrawStory();GUI.matrix=old;if(feedback && speech.Count==0)feedback.DrawOverlay();
            return;
        }
        var view=GUI.matrix;
        BeginField();
        if(Inside) DrawInterior();
        else if(InYard) TrainingGround();
        else {Landscape();if(Arena.Room!=1)Arena.Draw(fxFrame);}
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
        WorldArt.Center("Shadow",a,b+22,14);
        if(roll>0) RotateLocal((float)(360*roll/Rules.rollDuration),new Vector2(a,b));
        DrawKnight(a,b);
        DrawWorldHero(a,b);
        GUI.matrix=board;
        if(slash>0){
            float angle=Mathf.Atan2(-slashDir.y,slashDir.x)*Mathf.Rad2Deg;
            float progress=1-(float)slash/.19f;
            if(swing==3){
                angle+=progress*360;
                for(int i=0;i<48;i++){
                    float rad=(angle-i*7.5f)*Mathf.Deg2Rad;
                    int size=2+(47-i)%24/5;
                    Box(a+Mathf.Cos(rad)*105,b+Mathf.Sin(rad)*105,size,size,Slowing?"68F6FF":"FFCE52");
                }
                HeroFX.Draw(HeroFX.Kind.Slash,new Vector2(a,b),246,Mathf.Min(7,(int)(progress*8)),angle+180);
            }
            HeroFX.Draw(HeroFX.Kind.Slash,new Vector2(a,b),swing==3?246:208,Mathf.Clamp((int)((.19-slash)*8/.19),0,7),angle);
            RotateLocal(angle+(swing==2?-1:1)*(64-(float)slash*670),new Vector2(a,b));
            Box(a+15,b-3,74,7,"FFFFFF");
            GUI.matrix=board;
        }
        if(lesson==0 || lesson==8)DrawTalkPrompt();
        EndField(view);
        MaskOutside();
        if(lesson>=1 && lesson<=7){
            if(lesson<=4)DrawIntro();
            DrawLesson();
            GUI.matrix=old;return;
        }
        DrawStatus();
        Box(40,100,276,58,"211E2BE6");
        Label(48,104,$"{(Inside?buildings[interior]:InYard?"수련장":names[Arena.Room])}    훈련 {Training}년   {(Blade?"명검":"")}",17,"FFFFFF");
        Label(48,130,Slowing?$"시간 감속   {Rules.slowRate*100:0.#}%":recovery>0?"구르기 대기":"구르기 준비",16,"72EDFA");
        if(InYard){
            Box(330,100,211,35,"211E2BE6");
            Label(339,103,ArrowPractice?"T   회피 훈련 종료":"T   회피 훈련 시작",16,ArrowPractice?"FF956D":"FFE1A1");
        }else if(Arena.Room!=1) Arena.DrawHint();
        if(speech.Count>0){DrawStory();GUI.matrix=old;if(feedback && speech.Count==0)feedback.DrawOverlay();return;}
        if(Arena.Room!=1 && !Ended){
            bool pending=Arena.StoredHits>0;
            Box(40,161, pending?298:241,31,"12172DE8");
            Label(48,164,pending?$"시간 베기  {Arena.StoredHits}타  피해 {Arena.StoredDamage}   E 해제":chain==3?"회전 베기   치명타 ×2":chain>0?$"{chain}타   /   3타 회전 베기":"E 감속 중 공격   /   피해 누적",15,pending?"78F5FF":"FFD37B");
        }
        DrawCompass();
        if(!Inside && !InYard && !Ended && !Journal && !Slots.Open){
            Box(32,478,715,30,"142238ED");
            string upcoming=NextChange();
            if(upcoming.Length>40){
                int cut=upcoming.LastIndexOf(" · ",39,System.StringComparison.Ordinal);
                if(cut>0)upcoming=upcoming.Substring(0,cut)+" 외";
            }
            Label(42,481,"Q  시간 감기     "+upcoming,14,"FFD278");
        }
        if(lesson==8 && !winding && !Inside && Entrance()==0 && !AtKnight && !Near(child) && !FindDoor(out _)){
            Label(32,518,"해뜰 마을    /    WASD로 걸어가 주민 곁에서 Enter를 눌러 보세요.",17,"FFE29D");
            Label(32,558,"준비되면 동쪽 다리를 건너 이끼 숲으로 가세요.",16,"D9E9ED");
        }else{
        Label(32,518,Hint(),17,"FFE29D");
        Label(32,558,"WASD 이동   방향키 공격   J 베기   Space 구르기   Q 감기   E 감속   Enter 대화   F 저장   H 회복   Tab 수첩",15,"D9E9ED");
        }
        if(BestAge>0 && Arena.Room==1) Label(700,104,$"최연소 {BestAge}세",17,"FFD074");
        if(Age>=Rules.ageLimit-5) Label(48,Arena.Room==1?159:195,$"{Rules.ageLimit}세에 수명 종료",17,"FFAD84");
        if(Ended) DrawDefeat();
        if(winding && !title && !Ended && !Slots.Open && !Journal){
            SkyYears(); Box(32,511,896,36,"142238");
            Label(42,516,$"경과 {Years}년    남은 수명 {Rules.ageLimit-Age}년    이동 {Speed}%    마을 {Town}    /    {KnightStatus}",16,"FFD278");
        }
        if(Journal) DrawJournal();
        if(Slots.Open) Slots.Draw(this);
        DrawStory();GUI.matrix=old;if(feedback && speech.Count==0)feedback.DrawOverlay();
    }
}








