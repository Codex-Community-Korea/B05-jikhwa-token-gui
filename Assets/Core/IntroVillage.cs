using UnityEngine;


public sealed partial class GameClock
{
    static readonly float[] shotEnds={4.5f,8f,12.5f,16f,21f};
    int shot,introLine;
    float filmTime;
    bool PlayingIntro=>lesson>=1 && lesson<=3;
    void SeekIntro(int index){
        shot=index;
        lesson=index==0?1:index<4?2:index==4?3:4;
        introLine=Mathf.Clamp(index-1,0,2);
        filmTime=index==0?0:shotEnds[index-1];
        if(index==5)introReady=false;
        if(filmMusic){
            if(index==5)filmMusic.Stop();
            else if(filmMusic.clip){filmMusic.time=filmTime;if(!filmMusic.isPlaying)filmMusic.Play();}
        }
    }
    bool introReady;
    string IntroSpeaker => lesson==1 ? "해뜰 마을" :
        lesson==2 ? (introLine==1 ? "마왕" : "용사") :
        lesson==3 ? "모래시계 획득" : "용사";

    string IntroHint {
        get {
            if(lesson==4)
                return Years>0 ? $"벌써 {Age}살이야! 수련장에 가 보자.   [Enter]" :
                    $"Q를 길게 눌러 1년 감기   {Mathf.FloorToInt((float)Progress*100)}%";
            string line=lesson==1 ? "빵 굽는 냄새가 골목을 채운다. 그때 종소리가 뚝 끊겼다." :
                lesson==3 ? "마왕이 떠난 자리에 작은 모래시계가 남았다. 손에 쥐니 따뜻하다." :
                introLine==0 ? "마왕! 이 마을은 내가 지키겠어!" :
                introLine==1 ? "하하하! 네가 나를 쓰러뜨리기엔 10년은 이르다!" :
                "10년이라고? 그럼… 시간을 빨리 감으면 되잖아!";
            return line+"   [Enter]";
        }
    }
    void TickIntro(bool next,bool fast,float dt){
        fxClock+=dt;
        if(lesson==4){
            if(Years==0){
                if(!fast)introReady=true;
                if(fast && introReady)
                    Advance(System.Math.Min(dt,(1.0-Progress)/Rules.yearsPerSecond));
                return;
            }
            if(!next)return;
            if(!InYard)SwitchHall();
            hero.position=dummy-Vector2.right*1.45f;
            lesson=5;
            return;
        }
        filmTime+=dt;
        if(next)SeekIntro(shot+1);
        else if(filmTime>=shotEnds[shot]){
            float elapsed=filmTime;
            int index=shot+1;
            while(index<5 && elapsed>=shotEnds[index])index++;
            shot=index;lesson=index==0?1:index<4?2:index==4?3:4;
            introLine=Mathf.Clamp(index-1,0,2);
            if(index==5)SeekIntro(5);
        }
        if(lesson==4)introReady=!fast;
    }
    void DrawIntro(){
        float x=480,y=220+4*Mathf.Sin(3*Time.unscaledTime);
        Box(x-24,y-28,48,56,"25162BCC");
        Box(x-18,y-24,36,48,"86E6EB");
        Box(x-15,y-22,30,44,"213552");
        float part=lesson==3?0:Years>0?1:(float)Progress;
        for(int i=0;i<6;i++){
            float width=4+i*4;
            Box(x-width/2,y-4-i*3,width,3,i<6*(1-part)?"FFCD65":"43657E");
            Box(x-width/2,y+1+i*3,width,3,i>=6*(1-part)?"FFCD65":"43657E");
        }
        if(part>0 && part<1)Box(x-1,y-2,2,20,"FFE38C");
        Box(x-22,y-25,44,6,"FBC267");
        Box(x-22,y+19,44,6,"FBC267");
    }
}
