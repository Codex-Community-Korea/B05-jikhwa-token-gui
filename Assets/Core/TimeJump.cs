using UnityEngine;

public sealed partial class GameClock {
    enum JumpMode { None, Choose, Out, Black, In, CrossOut, CrossBlack, CrossIn }
    JumpMode jump;
    int ahead, targetSeason;
    float darkness;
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
    }
    void PickTime(int delta,int yearStep,bool accept,bool cancel){
        if(jump!=JumpMode.Choose)return;
        if(cancel){jump=JumpMode.None;return;}
        targetSeason=(targetSeason+delta+4)%4;
        ahead=Mathf.Clamp(ahead+yearStep,MinYears,MaxYears);
        if(accept){jump=JumpMode.Out;PlayTone(5);}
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
            darkness=Mathf.MoveTowards(darkness,1,dt/.33f);
            if(darkness>=1)jump=JumpMode.Black;
        }else if(jump==JumpMode.Black){
            // The preceding frame was fully black. Resolve all annual events once, in order.
            ClearTrail();
            if(Slowing){Discharge();Slowing=false;}
            noticeTime=lootTime=0;
            string previousAttack=AttackText;
            int previousTraining=Training;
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
                    StoryEvents(Arena.Room,previousTraining);
                }
            }else StoryEvents(Arena.Room,previousTraining);
            jump=JumpMode.In;
            PlayTone(3);
        }else if(jump==JumpMode.In){
            darkness=Mathf.MoveTowards(darkness,0,dt/.42f);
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
    void DrawTimeChoice(){
        var v=ScreenRect;
        if(jump!=JumpMode.Choose){
            if(darkness>0)Box(v.x,v.y,v.width,v.height,"000000"+Mathf.RoundToInt(255*darkness).ToString("X2"));
            return;
        }
        Box(v.x,v.y,v.width,v.height,"100E1CCD");
        Trim(184,79,592,442,"211D30","CA9557");
        CenterText(480,124,CanTrain?"수련장  ·  시간 빨리감기":"시간 빨리감기",30,"FFE1A1");
        Box(223,157,514,2,"574455");
        for(int i=0;i<4;i++)
            if(JumpButton(227+129*i,181,119,58,seasonNames[i],targetSeason==i,seasonColors[i],22))
                PickTime(i-targetSeason,0,false,false);
        int step=0;
        if(!TutorialYear){
            if(JumpButton(279,259,60,48,"▼",false,"FFCE78"))step=-1;
            if(JumpButton(621,259,60,48,"▲",false,"FFCE78"))step=1;
        }
        if(step!=0)PickTime(0,step,false,false);
        CenterText(480,281,ahead==0?"올해":ahead+"년 뒤",26,"FFF1DC");
        string arrival=LastYear?"수명 종료":seasonNames[targetSeason];
        CenterText(480,343,$"{Age}세 {seasonNames[Season]}    →    {Age+ahead}세 {arrival}",22,LastYear?"FF8169":"FFF0CD");
        string prompt=LastYear?"수명이 끝나면 모험도 끝납니다.":
            CanTrain && ahead>0?$"수련 {ahead}년     공격력  {AttackText}  →  {Tenths(AttackTenths+10*ahead*Rules.attackPerYear)}":
            CanTrain?"올해 안에 계절만 바꾸면 공격력은 그대로입니다.":
            $"공격력 {AttackText} 유지   ·   수련장 안에서만 빨리감기로 공격력이 오릅니다.";
        CenterText(480,378,prompt,17,LastYear?"FF9477":CanTrain && ahead>0?"9EE8CD":"FFE1A1");
        CenterText(480,406,TutorialYear?"← →  계절       Z  1년 뒤로       X  취소":"← →  계절       ↑ ↓  연도       Z  확인       X  취소",14,"C7C0D6");
        if(JumpButton(238,430,222,54,"취소",false,"FFF1DC"))PickTime(0,0,false,true);
        if(JumpButton(500,430,222,54,"확인",true,"FFCA68"))PickTime(0,0,true,false);
    }
}
