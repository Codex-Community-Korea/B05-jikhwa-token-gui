using UnityEngine;


public sealed partial class GameClock
{
    int introLine;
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
        if(!next)return;
        if(lesson==1){introLine=0;PlayTone(1);}
        if(lesson==2 && ++introLine<3)return;
        if(lesson==2)PlayTone(3);
        introReady=!fast;
        lesson++;
    }
    void DrawIntro(){
        if(lesson<2 || lesson>4)return;
        float t=Time.unscaledTime;
        if(lesson==2){
            Box(ScreenRect.x,ScreenRect.y,ScreenRect.width,ScreenRect.height,"23163780");
            Box(548,333,120,8,"200F29");
            WorldArt.Center(introLine==1?"DemonKingAttack":"DemonKing",608,267+5*Mathf.Sin(t*3),152);
            return;
        }
        float x=lesson==3?608:480, y=220+4*Mathf.Sin(3*t);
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
