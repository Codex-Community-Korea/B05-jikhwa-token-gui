using UnityEngine;

public sealed partial class GameClock {
    enum JumpMode { None, Choose, Out, Black, In, CrossOut, CrossBlack, CrossIn }
    JumpMode jump;
    int ahead, targetSeason;
    float darkness;
    // Drawing only: how long the panel has been open, how far the hourglass has turned, and the arrival mark.
    float chooseClock,glassAngle,glassTarget,yearHold,arrived,lastTick;
    int arrivedYears;
    // The hourglass scene. Holding the confirm key runs it faster.
    float SpinTime=>1.5f+Mathf.Min(1.1f,ahead*.045f);
    const float RevealTime=.55f;
    internal bool TimeSelecting => jump!=JumpMode.None;
    public int Season => Mathf.Clamp((int)(Progress*4),0,3);
    internal static readonly string[] seasonNames={"봄","여름","가을","겨울"};
    static readonly string[] seasonColors={"98D980","55C6B1","E89556","9DC7ED"};
    bool TutorialYear => lesson==4 || lesson==6;
    bool CanTrain => InYard && Arena.Room==1 && !Inside;
    int MinYears => TutorialYear || targetSeason*.25<=Progress+1e-8 ? 1 : 0;
    int MaxYears => TutorialYear?1:Rules.ageLimit-Age;
    bool LastYear => Age+ahead>=Rules.ageLimit;
    void OpenJump(){
        if(PauseOpen || Ended || title || Journal || Slots.Open || ReadingDialogue || TimeSelecting)return;
        if(lesson>0 && lesson<8 && !(lesson==4 && Years==0 || lesson==6))return;
        targetSeason=Season;
        ahead=1;
        if(LastYear && Season<3){targetSeason++;ahead=0;}
        jump=JumpMode.Choose;
        darkness=0;
        chooseClock=glassAngle=yearHold=0;glassTarget=720;
        PlayTone(8);
    }
    void PickTime(int delta,int yearStep,bool accept,bool cancel){
        if(jump!=JumpMode.Choose)return;
        if(cancel){jump=JumpMode.None;return;}
        targetSeason=(targetSeason+delta+4)%4;
        int before=ahead;
        ahead=Mathf.Clamp(ahead+yearStep,MinYears,MaxYears);
        if(ahead!=before){glassTarget+=ahead>before?360:-360;PlayTone(13);}
        if(accept){jump=JumpMode.Out;lastTick=0;PlayTone(5);}
    }
    void StepJump(float dt){
        if(jump==JumpMode.CrossOut){
            darkness=Mathf.MoveTowards(darkness,1,dt/.16f);
            if(darkness>=1)jump=JumpMode.CrossBlack;
        }else if(jump==JumpMode.CrossBlack){
            int previous=Arena.Room;
            var move=arrivalInput;
            Travel();
            arrivalInput=move;
            arrivalPoint=hero.position;
            StoryEvents(previous,Training);
            jump=JumpMode.CrossIn;
        }else if(jump==JumpMode.CrossIn){
            darkness=Mathf.MoveTowards(darkness,0,dt/.2f);
            if(darkness==0)jump=JumpMode.None;
        }else if(jump==JumpMode.Out){
            darkness=Mathf.MoveTowards(darkness,1,dt/SpinTime);
            TickYears();
            if(darkness>=1)jump=JumpMode.Black;
        }else if(jump==JumpMode.Black){
            // The preceding frame was fully covered. Resolve all annual events once, in order.
            ClearTrail();
            if(Slowing){Discharge();Slowing=false;}
            noticeTime=lootTime=0;
            string previousAttack=AttackText;
            int previousTraining=Training,previousStyle=Style;
            for(int year=0;year<ahead && !Ended;year++){
                Advance((1-Progress)/Rules.yearsPerSecond);
            }
            if(!Ended){
                Progress=targetSeason*.25;
                Arena.RespawnAfterJump();
                seenLock=null;
                if(Arena.Room!=1)immunity=System.Math.Max(immunity,.75);
                if(lesson==6)TickLesson();
                else if(lesson==0 || lesson==8){
                    if(Training>previousTraining)
                        Announce($"수련 {Training-previousTraining}년 완료",$"공격력  {previousAttack}  →  {AttackText}");
                    TellStyle(previousStyle,Training>previousTraining?$"공격력  {previousAttack}  →  {AttackText}":null);
                    StoryEvents(Arena.Room,previousTraining);
                }
            }else StoryEvents(Arena.Room,previousTraining);
            arrived=Ended?0:2.4f;arrivedYears=ahead;
            jump=JumpMode.In;
            PlayTone(3);
        }else if(jump==JumpMode.In){
            darkness=Mathf.MoveTowards(darkness,0,dt/RevealTime);
            if(darkness==0)jump=JumpMode.None;
        }
    }
    static bool JumpButton(int x,int y,int w,int h,string label,bool selected,string ink,int size=19){
        var e=Event.current;
        bool hover=new Rect(x,y,w,h).Contains(e.mousePosition);
        Trim(x,y,w,h,selected?ink:hover?"45394B":"292538",hover?"FFEDBC":selected?"FFE9B4":"6D5361");
        CenterText(x+w/2,y+h/2-1,label,size,selected?"291D2C":ink);
        if(hover && e.type==EventType.MouseDown && e.button==0){ e.Use();return true; }
        return false;
    }
    // Held arrows step once, wait, then run through the years.
    void StepChoice(float dt,int horizontal,int vertical,bool accept,bool back){
        chooseClock+=dt;
        glassAngle=Mathf.Lerp(glassAngle,glassTarget,1-Mathf.Exp(-dt*7));
        int hold=-HeroInput.HoldY;
        if(hold==0)yearHold=0;
        else{
            yearHold+=dt;
            if(vertical==0 && yearHold>.42f){yearHold-=.075f;vertical=-hold;}
        }
        PickTime(horizontal,-vertical,accept,back);
    }
    // Time that has passed in the scene, in years counted from this spring.
    float SceneYears(float p)=>Mathf.Lerp((float)Progress,ahead+targetSeason*.25f+.001f,Ease(p,.16f,.86f));
    void TickYears(){
        float now=Mathf.Floor(SceneYears(darkness)*(ahead>3?1:4));
        if(now==lastTick || darkness>.86f || Time.unscaledTime-lastChime<.1f)return;
        lastTick=now;lastChime=Time.unscaledTime;PlayTone(13);
    }
    float lastChime;
    void LifeBar(float x,float y,float w,float age,float until,float h=12){
        float start=Rules.startAge,span=Rules.ageLimit-start;
        float At(float a)=>Mathf.Round(w*Mathf.Clamp01((a-start)/span));
        Box(x-3,y-3,w+6,h+6,"0C0B16");Box(x-1,y-1,w+2,h+2,"8A6A55");
        Box(x,y,w,h,"274C5C");Box(x,y,w,3,"3E7F8C");
        float past=At(age),plan=At(until);
        if(plan>past)Box(x+past,y,plan-past,h,Mathf.Sin(Time.unscaledTime*7)>0?"FFD774":"F0A94A");
        if(past>0){Box(x,y,past,h,"7B5148");Box(x,y,past,3,"A8715C");}
        for(int a=20;a<Rules.ageLimit;a+=10)Box(x+At(a),y,1,h,"0C0B16B4");
        Box(x+plan-2,y-6,5,h+12,"2A2030");Box(x+plan-1,y-5,3,h+10,"FFF3D2");
    }
    void DrawTimeChoice(){
        var v=ScreenRect;
        if(jump==JumpMode.CrossOut || jump==JumpMode.CrossBlack || jump==JumpMode.CrossIn){
            if(darkness>0)Box(v.x,v.y,v.width,v.height,"000000"+Mathf.RoundToInt(255*darkness).ToString("X2"));
            return;
        }
        if(jump==JumpMode.Out || jump==JumpMode.Black){DrawSpin(darkness);return;}
        if(jump==JumpMode.In){Veil("FFF3D2",Ease(darkness,0,1));return;}
        float open=Ease(chooseClock,.1f,.36f);
        Veil("100E1C",.8f*Ease(chooseClock,0,.22f));
        var old=GUI.matrix;
        // The panel unrolls around the hourglass, which spins in from the hero.
        if(open<1)GUI.matrix=old*Matrix4x4.TRS(new Vector3(0,158*(1-Mathf.Max(.01f,open)),0),Quaternion.identity,new Vector3(1,Mathf.Max(.01f,open),1));
        if(open>0)DrawChoicePanel();
        GUI.matrix=old;
        float fly=Ease(chooseClock,0,.42f);
        var from=HeroPoint-Scroll;
        float x=Mathf.Lerp(from.x,480,fly),y=Mathf.Lerp(from.y-30,158,fly);
        for(int i=0;i<16;i++){
            float a=i*2.4f+Time.unscaledTime*1.5f,d=(56+i%4*9)*(1.6f-.6f*fly);
            Spark(x+Mathf.Cos(a)*d,y+Mathf.Sin(a)*d*.92f,2+i%3,i%2==0?"8EFEFF":"FFDA71");
        }
        Relic(x,y,Mathf.Lerp(.25f,1.12f,fly),Time.unscaledTime,glassAngle,Mathf.PingPong(glassAngle/180,1));
    }
    void DrawChoicePanel(){
        Trim(150,42,660,516,"211D30","CA9557");
        CenterText(480,72,CanTrain?"수련장  ·  시간 빨리감기":"시간 빨리감기",26,"FFE1A1");
        // Now on the left, the future on the right, and sand flowing between them.
        for(int side=-1;side<=1;side+=2){
            int cx=480+side*192;
            Box(cx-66,96,132,122,side<0?"2E2942":"3A3144");Box(cx-66,206,132,12,side<0?seasonColors[Season]:seasonColors[targetSeason]);
            Box(cx-66,206,132,3,"FFFFFF50");
        }
        float beat=Time.unscaledTime;
        for(int i=0;i<14;i++){
            float t=Mathf.Repeat(beat*.55f+i/14f,1);
            float px=Mathf.Lerp(360,600,t);
            if(Mathf.Abs(px-480)<40)continue;
            Box(Mathf.Round(px),Mathf.Round(158+Mathf.Sin(t*9+i)*8),4,4,i%3==0?"FFF0AA":"FFBB51");
        }
        DrawHero(new Rect(228,92,120,120),AgeLook(Age),Vector2.down,IdlePose(beat));
        var tint=GUI.color;
        if(LastYear)GUI.color=new Color(.35f,.35f,.5f,.75f);
        DrawHero(new Rect(612,92,120,120),AgeLook(Age+ahead),Vector2.down,IdlePose(beat+.9f));
        GUI.color=tint;
        string arrival=LastYear?"수명 종료":seasonNames[targetSeason]+"  ·  "+eraNames[StyleAt(Age+ahead)];
        CenterText(288,238,$"지금  {Age}세",20,"FFF1DC");CenterText(288,262,seasonNames[Season]+"  ·  "+eraNames[Style],15,seasonColors[Season]);
        CenterText(672,238,$"{(ahead==0?"올해":ahead+"년 뒤")}  {Age+ahead}세",20,LastYear?"FF8169":"FFCF73");
        CenterText(672,262,arrival,15,LastYear?"FF8169":seasonColors[targetSeason]);
        CenterText(480,250,"→",26,"FFCE78");
        LifeBar(232,284,496,Age,Age+ahead);
        Label(228,303,Rules.startAge+"세",13,"C7C0D6");
        CenterText(480,311,LastYear?"남은 수명이 없습니다":$"쓰고 나면 남는 시간  {Rules.ageLimit-Age-ahead}년",14,LastYear?"FF8169":"FFE1A1");
        Label(664,303,$"수명 {Rules.ageLimit}세",13,"C7C0D6");
        for(int i=0;i<4;i++)
            if(JumpButton(227+129*i,328,119,44,seasonNames[i],targetSeason==i,seasonColors[i],20))
                PickTime(i-targetSeason,0,false,false);
        int step=0;
        if(!TutorialYear){
            if(JumpButton(279,381,60,44,"▼",false,"FFCE78"))step=-1;
            if(JumpButton(621,381,60,44,"▲",false,"FFCE78"))step=1;
        }
        if(step!=0)PickTime(0,step,false,false);
        CenterText(480,402,ahead==0?"올해":ahead+"년 뒤",25,"FFF1DC");
        string prompt=LastYear?"수명이 끝나면 모험도 끝납니다.":
            CanTrain && ahead>0?$"수련 {ahead}년     공격력  {AttackText}  →  {Tenths(AttackTenths+10*ahead*Rules.attackPerYear)}":
            CanTrain?"올해 안에 계절만 바꾸면 공격력은 그대로입니다.":
            $"공격력 {AttackText} 유지   ·   수련장 안에서만 빨리감기로 공격력이 오릅니다.";
        CenterText(480,437,prompt,16,LastYear?"FF9477":CanTrain && ahead>0?"9EE8CD":"FFE1A1");
        if(!TutorialYear && !LastYear){
            int style=StyleAt(Age+ahead);
            string fate=BondForecast(Age+ahead,out var ink);
            CenterText(480,457,fate!=""?fate:style!=Style?styleNames[style]+"     "+styleNotes[style]:"",15,ink);
        }
        CenterText(480,476,TutorialYear?"A D  계절       J  1년 뒤로       K  취소":"A D  계절       W S  연도 (누르고 있으면 빠르게)       J  확인       K  취소",13,"C7C0D6");
        if(JumpButton(238,491,222,50,"취소",false,"FFF1DC"))PickTime(0,0,false,true);
        if(JumpButton(500,491,222,50,"시간 감기",true,"FFCA68"))PickTime(0,0,true,false);
    }
    // The hero walks through the passing seasons while the hourglass spins and his age counts up.
    void DrawSpin(float p){
        if(Event.current.type!=EventType.Repaint)return;
        var v=ScreenRect;
        float years=SceneYears(p);
        int age=Age+Mathf.FloorToInt(years),season=Mathf.Clamp((int)(Mathf.Repeat(years,1)*4),0,3);
        string ink=seasonColors[season];
        float show=Ease(p,.04f,.16f);
        Veil("0D1026",.95f*Ease(p,0,.13f));
        if(show>0){
            float turns=years*(ahead>12?.5f:1);
            for(int i=0;i<60;i++){
                float a=i*Mathf.PI/30-turns*2*Mathf.PI,r=(i%5==0?150:158)*(.6f+.4f*show);
                int s=i%5==0?8:3;
                Box(480+Mathf.Cos(a)*r-s/2,222+Mathf.Sin(a)*r-s/2,s,s,i%5==0?ink:"6D7BA8");
            }
            for(int i=0;i<44;i++){
                float t=Mathf.Repeat(i*.618f+p*(2.2f+i%5*.4f),1),a=i*2.4f+t*2.6f;
                Spark(480+Mathf.Cos(a)*(70+t*430),222+Mathf.Sin(a)*(60+t*260),1+i%4,i%3==0?"FFF0AA":ink);
            }
            // Ground strip: one screen of scenery passes every season or so.
            float shift=years*(ahead>12?260:620);
            Box(v.x,506,v.width,v.yMax-506,"151A33");Box(v.x,502,v.width,7,ink);Box(v.x,502,v.width,2,"FFFFFF70");
            for(int i=0;i<24;i++){
                float x=v.x-40+Mathf.Repeat(i*113+i%3*29-shift,v.width+80);
                int h=i%4==0?34:9+i%3*4;
                if(i%4==0){Box(x-3,502-h,6,h,"5A4038");Puff(x,502-h-12,30,season==3?"E8F1FF":ink,1);if(season!=3)Puff(x-8,502-h-4,20,ink,1);}
                else{Box(x-4,502-h,2,h,ink);Box(x,499-h,2,h+3,ink);Box(x+4,502-h,2,h,ink);}
            }
            for(int i=0;i<40;i++){
                float x=v.x+Mathf.Repeat(i*83-shift*1.3f+p*240,v.width),y=360+Mathf.Repeat(i*47+p*(season==3?520:300),142);
                Box(Mathf.Round(x),Mathf.Round(y),3+i%3,3+i%2,flecks[season]);
            }
            WorldArt.Center("Shadow",480,502,26);
            DrawHero(new Rect(400,346,160,160),AgeLook(age),Vector2.right,WalkPose(Time.unscaledTime*1.3f));
            LifeBar(232,548,496,age,Age+ahead);
            CenterText(480,40,age+"세",46,"241629");CenterText(480,36,age+"세",46,"FFF1DC");
            CenterText(480,525,seasonNames[season],17,ink);
        }
        float q=Ease(p,.02f,.9f),angle=720+q*360*Mathf.Round(2+Mathf.Min(ahead,16)*.25f);
        Relic(480,Mathf.Lerp(158,222,show),1.12f+.5f*show,Time.unscaledTime,angle,Mathf.PingPong(angle/180,1));
        if(p>.3f && p<.86f)CenterText(480,582,"J  누르고 있으면 빠르게",13,"8F97BE");
        Veil("FFF3D2",Ease(p,.88f,1));
    }
    // Drawn in the field after landing.
    void DrawArrival(float x,float y){
        if(arrived<=0 || Event.current.type!=EventType.Repaint)return;
        float t=1-arrived/2.4f,fade=Mathf.Clamp01(arrived/.5f);
        for(int i=0;i<20;i++){
            float a=i*Mathf.PI/10+t*2,r=20+110*Ease(t,0,.45f);
            if(t<.5f)Spark(x+Mathf.Cos(a)*r,y+Mathf.Sin(a)*r*.7f,4*(1-t*1.6f),i%2==0?"FFF0AA":"8EFEFF");
        }
        float up=Mathf.Round(58+16*Ease(t,0,.3f));
        if(fade<1)return;
        Trim((int)x-66,(int)(y-up)-17,132,34,"211B2B","FFCA68");
        CenterText(x,y-up-1,(arrivedYears>0?$"+{arrivedYears}년   ":"")+Age+"세",17,"FFE1A1");
    }
}
