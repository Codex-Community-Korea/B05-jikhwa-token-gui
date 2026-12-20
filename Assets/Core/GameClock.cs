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
    // The integer event remains compatible with the team HUD. Sword hits carry the tenths.
    static string Tenths(int value)=>$"{value/10}.{value%10}";
    public int AttackTenths=>Attack*10+Kills%10;
    string AttackText=>Tenths(AttackTenths);
    public int Attack => Kills/10+Rules.Power(Training,Blade,Crystal)+EdgeBonus+(Ally?5:0)+(scoutSupport?5:0);
    public int Speed => Rules.SpeedPercent(Years);
    double bank;
    bool evaded;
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
    bool scoutSupport;
    double hitStop,chainTime,shake;
    int chain,swing;
    public int Combo=>chain;
    public double HitStop=>hitStop;
    void ClearCombat(){trailCount=0;ClearTrail();hitStop=chainTime=shake=0;chain=swing=0;}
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
        Slots.Toggle(title || Ended);
        Slowing=false;
    }
    [System.Serializable]
    public class PlayerState {
        public int interior,edge,gel;
        public int years,training,hp,helpStamp,forgeStamp;
        public bool herb,ally; public int knightStamp;
        public bool blade,crystal,reward,collectedGel;
        public int schema,gold,potions,depositStamp,kills;
        public string route;
        // Links this snapshot to its run; no permanent achievement state lives in a save slot.
        public string achievementRun;
        public double reserve,progress,cooldown,roll,recovery,immunity;
        public bool scoutSupport,insideHall,evaded;
        public Vector3 position;
        public Vector2 facing,rollDir;
        public float arrow;
        public bool Valid => years>=0 && years<Rules.Lifetime && hp>0 && hp<=Rules.maxHP &&
            training>=0 && training<=years && reserve>=0 && reserve<=years*(double)Rules.secondsPerYear+1e-6 && progress>=0 && progress<1;
    }
    public PlayerState CapturePlayer(){
        return new PlayerState{achievementRun=Achievements.RunToken,schema=4,evaded=evaded,herb=Herb,ally=Ally,knightStamp=KnightYear+1,gold=Gold,potions=Potions,kills=Kills,depositStamp=Deposit+1,crystal=Crystal,reward=Reward,helpStamp=HelpYear+1,forgeStamp=ForgeYear+1,blade=Blade,route=Route,years=Years,training=Training,hp=HP,reserve=bank,progress=Progress,
            cooldown=cooldown,roll=roll,recovery=recovery,immunity=immunity,scoutSupport=scoutSupport,
            interior=interior,edge=edgeLevel,gel=gelQuest,collectedGel=collectedGel,insideHall=InYard,position=hero.position,facing=facing,rollDir=rollDir,arrow=ArrowX};
    }
    public bool RestorePlayer(PlayerState state){
        if(state==null || !state.Valid || !hero) return false;
        jump=JumpMode.None;darkness=0;OpenFront(0);
        VictoryAge=0;ceremony=Ceremony.None;previewFeast=false;
        NewRun();
        if(state.schema>=2){
            Herb=state.herb; Ally=state.ally && !Herb; KnightYear=state.knightStamp-1; Gold=state.gold; Potions=state.potions; Kills=Mathf.Max(0,state.kills);
            Deposit=state.depositStamp-1; Crystal=state.crystal; Reward=state.reward;
        }
        HelpYear=state.helpStamp-1; ForgeYear=state.forgeStamp-1; Blade=state.blade;
        lootTime=0;seenLock=null;ClearStory();Route=state.route??""; noticeTime=0; title=false;
        Years=state.years; Training=state.training; HP=state.hp; bank=state.reserve;
        Progress=state.progress; scoutSupport=Route=="약속의 옆문" && (state.schema>=4?state.scoutSupport:Years>=30); Slowing=false;
        ClearCombat();arrivalInput=Vector2.zero;InYard=Arena.Room==1 && state.insideHall;
        edgeLevel=Mathf.Clamp(state.edge,0,3);gelQuest=Mathf.Clamp(state.gel,0,2);collectedGel=state.collectedGel || Arena.Count(2)==0;
        interior=Arena.Room==1 && !InYard && state.interior>=1 && state.interior<=4?state.interior:0;
        hero.position=Inside?IndoorFloor(state.position):Arena.Room==1 && !InYard && !OnRoad(state.position)?spawn:CastleFloor(Arena.Room,state.position); facing=state.facing; rollDir=state.rollDir;
        StopPractice(); cooldown=state.cooldown;evaded=state.evaded;
        // Preserve remaining distance when loading a roll from the old 0.30 s speed.
        roll=state.schema<3 ? state.roll*.5 : state.roll;
        if(roll>1e-7)rollPath.Add(hero.position);
        recovery=state.recovery; immunity=state.immunity;
        slash=flash=hurt=0;
        if(feedback) feedback.ResetView();
        RestoreAchievementRun(state);
        Publish();
        return true;
    }
    public void SelectRoom(int room){
        if(Slots.Open || room<1 || room>7 || room==Arena.Room || Ended) return;
        trailCount=0;seenLock=null;ClearCombat();arrivalInput=Vector2.zero;interior=0;InYard=false;StopPractice(); Arena.Enter(room);
        hero.position=room==6?new Vector2(0,-4.5f):room==3?new Vector2(0,-7.1f):(Vector2)spawn;
        if(room==6 || room==3)facing=Vector2.up;
        roll=slash=0;
    }
    const string RecordKey="FastForwardHero.YoungestVictory.v1";
    public int VictoryAge { get; private set; }
    public int BestAge { get; private set; }
    void OnDefeated(string id){
        Collect(id);
        if(id=="demon-king"){
            VictoryAge=Age;BeginCelebration();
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
            korean=Font.CreateDynamicFontFromOSFont(new[]{"Apple SD Gothic Neo","Malgun Gothic","맑은 고딕","Noto Sans CJK KR","Arial"},20);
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
        jump=JumpMode.None;darkness=0;OpenFront(0);
        VictoryAge=0;ceremony=Ceremony.None;previewFeast=false;
        lootTime=0;seenLock=null;HelpYear=ForgeYear=-1; Blade=false; Route=""; noticeTime=0; title=false;
        NewRun(); Arena.Reset();
        Years=Training=0;
        HP=Rules.maxHP;
        Progress=cooldown=roll=recovery=immunity=flash=hurt=slash=0;
        bank=0;
        StopPractice();
        ClearCombat();arrivalInput=Vector2.zero;InYard=false;Slowing=scoutSupport=false;
        facing=Vector2.right;
        hero.position=spawn;
        if(feedback) feedback.ResetView();
        BeginAchievementRun();
        Publish();
    }
    public void Tick(double dt, Vector2 move, Vector2 aim, bool strike, bool dodge, bool fast, bool slow, bool freshAttack=true){
        if(PauseOpen || Journal || Slots.Open || !hero || Ended || dt<=0) return;
        ObserveTown();
        if(!slow || Reserve<=0)Discharge();
        if(Ended)return;
        fxClock+=(float)dt*WorldRate;
        if(move.sqrMagnitude>0){ facing=move.normalized; stepTime+=(float)dt; }else stepTime=0;
        if(dodge && recovery<=1e-7){
            PlayTone(5); rollDir=facing;
            ClearTrail();rollPath.Add(hero.position);
            evaded=false;roll=Rules.rollDuration; immunity=Rules.rollImmunity; recovery=Rules.rollCooldown; slash=0;
        }
        // Sample the press only once. Holding Z across the end of a roll is not a new press.
        if(strike && freshAttack && TrailReady){
            CutTrail();
            strike=false;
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
                pos.x=Mathf.Clamp(pos.x,-7.25f,7.25f);
                pos.y=Mathf.Clamp(pos.y,-9.3f,-4.99f);
            }else if(Arena.Room==1)pos=WalkRoad(hero.position,pos);
            else{
                if(Arena.Room==3 && hero.position.y< -3.15f)pos.x=Mathf.Clamp(pos.x,-1.48f,1.48f);
                pos=ForestFloor(hero.position,CastleFloor(Arena.Room,pos));
            }
            hero.position=pos;FollowKnight(pos);
            if(!title && AutoTravel(move))break;
            bool blockAttack=roll>1e-7 || trailTime>0 || WaveActive;
            RecordRoll(pos,step);
            if(Ended)break;
            chainTime-=step;shake-=step;
            if(chainTime<=0)chain=0;
            if(strike && cooldown<=1e-7 && !blockAttack){
                cooldown=Rules.attackCooldown; slash=.19; PlayTone(0);
                slashDir=aim.sqrMagnitude>.001f ? aim.normalized : facing;
                Vector2 to=dummy-pos;
                swing=0;
                if(Arena.Room!=1){
                    swing=chain%3+1;
                    if(Arena.Strike(pos,slashDir,Attack,swing==3,Slowing,Kills%10)){
                        chain=swing;chainTime=Rules.attackCooldown+.42;
                        HitPause(swing==3 && !Slowing);
                    }else chain=0;
                }
                else if(InYard && to.magnitude<=2.1f && (to.magnitude<.25f || Vector2.Dot(to.normalized,slashDir)>=.42f)){
                    flash=.22; Impact(dummy,Attack);
                }
            }
            if(Ended) break;
            int previousHP=HP;
            if(Arena.Room==1){

            if(ArrowPractice){
            ArrowX-=Rules.arrowSpeed*s*WorldRate;
            if(ArrowX < -8.6f) ArrowX=8.5f;
            if(!Invincible && Mathf.Abs(pos.y-Lane)<.43f && Mathf.Abs(pos.x-ArrowX)<.48f){
                HP=Mathf.Max(0,HP-Rules.practiceDamage); hurt=.3; immunity=.75; PlayTone(1); ArrowX=8.5f;
            }
            }
            } else {
                bool phasing=roll>0 || (Invincible && recovery>Rules.rollCooldown-Rules.rollImmunity);
                if(Ally)Arena.StepBow(s*WorldRate,companion);
                if(Ended)break;
                bool hit=Arena.Step(s*WorldRate,pos,phasing);
                if(hit && !Invincible){
                    HP=Mathf.Max(0,HP-Arena.LastDamage); hurt=.3; immunity=.75; PlayTone(1);
                }else if(roll>0 && !evaded && (Arena.DodgedProjectile || (hit && Arena.Room==6))){
                    evaded=true;
                    double cap=Years*(double)Rules.secondsPerYear;
                    if(bank<cap){
                        bank=System.Math.Min(cap,bank+.5);
                        Publish();PlayTone(7);
                        if(feedback)feedback.PowerUp();
                    }
                }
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
            cooldown-=step; recovery-=step; roll=roll-step>1e-7?roll-step:0; immunity-=step;
            slash-=step; flash-=step; hurt-=step;
        }
        if(Ended || Reserve<=0) Slowing=false;
    }
    void Publish() => StatsChanged.Invoke(Age, Attack, Speed, Reserve);
    public void Advance(double seconds)
    {
        if (PauseOpen || Journal || Slots.Open || Ended || !(seconds > 0)) return;
        Progress += seconds * Rules.yearsPerSecond;
        while (Progress >= 1-1e-7 && !Ended)
        {
            Progress=System.Math.Max(0,Progress-1);
            bank+=Rules.secondsPerYear;
            if(CanTrain){
                int before=Attack;
                Training++;
                if(jump!=JumpMode.Black && feedback && Attack>before) feedback.PowerUp();
            }
            Years++; if(jump!=JumpMode.Black)PlayTone(3);
            bool blocked=Arena.Room==4 && !Arena.Collapsed;
            Arena.AdvanceYear(Years);
            if(blocked && Arena.Collapsed)Announce("정문 개방","이끼에 뒤덮인 골렘이 무너졌습니다.");
            YearAdvanced.Invoke(Years);
            Publish();
        }
        if (Ended) Progress = 0;
    }
    public static Vector2 Direction(float x,float y) => Vector2.ClampMagnitude(new Vector2(x,y),1);
    int lesson;
    bool waitForRelease;
    void RunPractice(double dt,bool strike,bool dodge){
        KeyboardTick(dt,Vector2.zero,lesson==5 && strike,lesson==7 && dodge,false);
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
            Trim(598,24,330,48,"211E2B");
            Label(613,34,$"{Age}세",17,"FFE1A1");
            YearBar(666,41,112);
            Label(797,34,$"공격 {Attack}",17,"89EFEA");
        }
        Trim(32,466,896,118,"191829","C6935A");
        Label(58,481,intro?IntroSpeaker:"수련 교관",18,"FFCC74");
        Label(757,482,"X   건너뛰기",15,"B9BCCF");
        Label(58,520,intro?IntroHint:LessonHint,19,"FFF1DC");
        for(int i=0;i<7;i++)Box(60+i*20,565,15,3,i<lesson?"FFD074":"574153");
    }
    void Update()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k == null) return;
        bool Held(Key key) => k[key].isPressed;
        bool heal=k.hKey.wasPressedThisFrame, journal=k.tabKey.wasPressedThisFrame, resume=k.cKey.wasPressedThisFrame, mute=k.mKey.wasPressedThisFrame;
        bool practice=k.tKey.wasPressedThisFrame;
        bool menu=k.fKey.wasPressedThisFrame;
        Vector2 arrows=Direction((Held(Key.RightArrow)?1:0)-(Held(Key.LeftArrow)?1:0),(Held(Key.UpArrow)?1:0)-(Held(Key.DownArrow)?1:0));
        int horizontal=(k.rightArrowKey.wasPressedThisFrame?1:0)-(k.leftArrowKey.wasPressedThisFrame?1:0);
        int vertical=(k.downArrowKey.wasPressedThisFrame?1:0)-(k.upArrowKey.wasPressedThisFrame?1:0);
        bool accept=k.zKey.wasPressedThisFrame;
        bool back=k.xKey.wasPressedThisFrame, strike=Held(Key.Z);
        bool dodge=k.spaceKey.wasPressedThisFrame, fast=k.qKey.wasPressedThisFrame, slow=Held(Key.E), reset=k.rKey.wasPressedThisFrame;
#else
        bool Held(KeyCode key) => Input.GetKey(key);
        bool heal=Input.GetKeyDown(KeyCode.H), journal=Input.GetKeyDown(KeyCode.Tab), resume=Input.GetKeyDown(KeyCode.C), mute=Input.GetKeyDown(KeyCode.M);
        bool practice=Input.GetKeyDown(KeyCode.T);
        bool menu=Input.GetKeyDown(KeyCode.F);
        Vector2 arrows=Direction((Held(KeyCode.RightArrow)?1:0)-(Held(KeyCode.LeftArrow)?1:0),(Held(KeyCode.UpArrow)?1:0)-(Held(KeyCode.DownArrow)?1:0));
        int horizontal=(Input.GetKeyDown(KeyCode.RightArrow)?1:0)-(Input.GetKeyDown(KeyCode.LeftArrow)?1:0);
        int vertical=(Input.GetKeyDown(KeyCode.DownArrow)?1:0)-(Input.GetKeyDown(KeyCode.UpArrow)?1:0);
        bool accept=Input.GetKeyDown(KeyCode.Z);
        bool back=Input.GetKeyDown(KeyCode.X), strike=Held(KeyCode.Z);
        bool dodge=Input.GetKeyDown(KeyCode.Space), fast=Input.GetKeyDown(KeyCode.Q), slow=Held(KeyCode.E), reset=Input.GetKeyDown(KeyCode.R);
#endif
        if(!hero) return;
        // Only a fresh Z press in the field can start a series of attacks.
        bool continued=attackHeld && strike;
        attackHeld=false;
#if ENABLE_INPUT_SYSTEM
        bool help=k.f1Key.wasPressedThisFrame;
#else
        bool help=Input.GetKeyDown(KeyCode.F1);
#endif
        if(Celebrating){
            StepFeast(Time.captureFramerate>0?Time.deltaTime:Time.unscaledDeltaTime,accept,back,arrows);
            return;
        }
        if(TimeSelecting){
            if(jump==JumpMode.Choose)PickTime(horizontal,-vertical,accept,back);
            else StepJump(Time.unscaledDeltaTime);
            return;
        }
        if(Defeated){
            if(Slots.Open) Slots.Navigate(this,horizontal,vertical,accept,back);
            else FrontInput(vertical,horizontal,accept,false);
            return;
        }
        if(PauseOpen){
            PauseInput(vertical,horizontal,accept,back || (help && pausePage==PausePage.Keys));
            return;
        }
        if((back || help) && !title && !Ended && !Journal && !Slots.Open && speech.Count==0 && (lesson==0 || lesson==8)){
            OpenPause(!back && help);return;
        }
        if(Reading(accept,back))return;

        if(fast && !title && !Ended && !Slots.Open && !Journal && !waitForRelease){
            OpenJump();
            if(TimeSelecting)return;
        }
        if(mute && speaker){
            muted=!muted; speaker.mute=muted;
            PlayerPrefs.SetInt(MuteKey,muted?1:0); PlayerPrefs.Save();
        }
        if(waitForRelease){
            if(arrows==Vector2.zero && !strike)waitForRelease=false;
            arrows=Vector2.zero;accept=false;continued=false;
        }
        if(lesson>=1 && lesson<=7){
            if(back && PlayingIntro){SeekIntro(5);return;}
            if(back){
                if(InYard) SwitchHall();
                lesson=8;waitForRelease=true;
            }else if(lesson<=4) TickIntro(accept,Time.unscaledDeltaTime);
            else RunPractice(Mathf.Min(.25f,Time.unscaledDeltaTime),accept,dodge);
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
        if(title && !Slots.Open){
            noticeTime-=Time.unscaledDeltaTime;
            if(menu && frontPage==0){ToggleMenu();return;}
            if(resume && frontPage==0){if(!Slots.Continue(this))ToggleMenu();return;}
            FrontInput(vertical,horizontal,accept,back);
            return;
        }
        if(menu){ ToggleMenu(); return; }
        if(Slots.Open){
            Slots.Navigate(this,horizontal,vertical,accept,back);
            return;
        }
        if(resume && VictoryAge>0){
            if(!Slots.Continue(this)) Notify("자동 저장이 없습니다. R로 새 게임을 시작하세요.");
            return;
        }
        if(VictoryAge>0){ noticeTime-=Time.unscaledDeltaTime; if(reset) BeginStory(); else if(back){OpenFront(0);title=true;} return; }
        if(journal){ Notebook(); return; }
        if(practice) TogglePractice();
        if(heal) UsePotion();
        PlayField(Mathf.Min(.25f,Time.captureFramerate>0?Time.deltaTime:Time.unscaledDeltaTime),arrows,accept,continued,dodge,slow);
    }
    void PlayField(double dt,Vector2 arrows,bool accept,bool continued,bool dodge,bool slow){
        if(accept && CanInteract && !(TrailReady && Arena.Room!=1)){ConfirmInteraction();return;}
        attackHeld=accept || continued;
        int beforeRoom=Arena.Room,beforeTraining=Training;
        bool approaching=Arena.Waiting;
        noticeTime-=(float)dt;lootTime-=(float)dt;
        KeyboardTick(dt,arrows,attackHeld,dodge,slow,accept);
        if(lesson==8 && (Arena.Room!=1 || Inside || InYard || Ended || arrows.sqrMagnitude>0))lesson=0;
        if(!TimeSelecting){
            if(approaching && !Arena.Waiting && beforeRoom==6 && Arena.Room==6)ChallengeKing();
            StoryEvents(beforeRoom,beforeTraining);
            CheckLockedPassage();
        }

    }
    bool attackHeld;
    public void KeyboardTick(double dt,Vector2 move,bool attack,bool dodge,bool slow,bool freshAttack=true){
        Tick(dt,move,Vector2.zero,attack,dodge,false,slow,freshAttack);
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
        if(ceremony==Ceremony.Return && !previewFeast){
            DrawFront();WhiteCurtain(1-ceremonyTime/.65f);GUI.matrix=old;return;
        }
        if(Celebrating && ceremony!=Ceremony.FadeOut && ceremony!=Ceremony.Return){DrawFestival();GUI.matrix=old;return;}
        if(title || (VictoryAge>0 && !Celebrating)){
            if(title) DrawFront(); else DrawVictory();
            if(Slots.Open) Slots.Draw(this);
            DrawStory();GUI.matrix=old;if(feedback && speech.Count==0)feedback.DrawOverlay();
            return;
        }
        if(PlayingIntro){DrawFilm(filmTime,true);GUI.matrix=old;return;}
        var view=GUI.matrix;
        BeginField();
        ExtendRoom();
        if(Inside) DrawInterior();
        else if(InYard) TrainingGround();
        else {Landscape();if(Arena.Room!=1)Arena.Draw(fxFrame);}
        float a=480+hero.position.x*50,b=300-hero.position.y*50;
        if(!title && !Ended && !Slots.Open && !Journal){
            if(Slowing) HeroFX.Draw(HeroFX.Kind.Slow,new Vector2(a,b),116,(int)(fxClock*10));
        }
        if(roll>0 && !title && !Ended){
            Vector2 dir=new Vector2(rollDir.x,-rollDir.y);
            float progress=1-Mathf.Clamp01((float)roll/Rules.rollDuration);
            HeroFX.Draw(HeroFX.Kind.Roll,new Vector2(a,b)-dir*32,112,
                Mathf.Min(7,(int)(progress*8)),Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg);
        }
        DrawRollTrail();
        if(Invincible) Box(a-24,b+21,48,4,hurt>0?"FF6047":"89FFFF");
        var board=GUI.matrix;
        if(roll<=0){
            Vector2 look=slash>0 ? slashDir : facing;
            RotateLocal(Mathf.Atan2(-look.y,look.x)*Mathf.Rad2Deg,new Vector2(a,b));
            for(int i=0;i<4;i++) Box(a+33+2*i,b-7+2*i,3,14-4*i,"FFDD84");
            GUI.matrix=board;
        }
        WorldArt.Center("Shadow",a,b+22,14);
        DrawKnight();
        if(roll>0) RotateLocal((float)(360*roll/Rules.rollDuration),new Vector2(a,b));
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

        if(Arena.Room==1 && !Inside && !InYard)TownHouses(true);
        EndField(view);
        Weather();
        if(ceremony==Ceremony.Return){WhiteCurtain(1-ceremonyTime/.65f);GUI.matrix=old;return;}
        if(ceremony==Ceremony.FadeOut){
            var boss=Pixel(PracticeArena.Throne)-Scroll;
            if(!previewFeast)WorldArt.Center("DemonKingFallen",boss.x,boss.y,105);
            FadeCurtain((ceremonyTime-.24f)/.83f);
            GUI.matrix=old;return;
        }
        if(Defeated || TimeSelecting){
            if(Defeated && !Slots.Open)DrawFront();
            if(Slots.Open)Slots.Draw(this);
            if(TimeSelecting)DrawTimeChoice();
            GUI.matrix=old;
            return;
        }

        if(lesson>=1 && lesson<=7){
            if(lesson<=4)DrawIntro();
            DrawLesson();
            GUI.matrix=old;return;
        }
        if(PauseOpen){DrawPause();GUI.matrix=old;return;}
        if(!Slots.Open)DrawStatus();
        if(speech.Count>0){DrawStory();GUI.matrix=old;return;}
        if(!Ended && !Journal && !Slots.Open){
            DrawCompass();
            DrawTalkPrompt();
            DrawFieldNotice();
        }
        if(Journal) DrawJournal();
        if(Slots.Open) Slots.Draw(this);
        DrawStory();GUI.matrix=old;if(feedback && speech.Count==0)feedback.DrawOverlay();
    }
}
