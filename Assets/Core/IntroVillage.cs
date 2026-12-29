using UnityEngine;


public sealed partial class GameClock
{
    // Village, heirloom, omen, demand, refusal, taunt, idea. The hourglass comes first, so the
    // Demon King has a reason to appear and ten years is an answer the player can already see.
    static readonly float[] shotEnds={4.5f,8.8f,12.3f,16.6f,19.8f,24.4f,29.5f};
    const int LastShot=7;
    static int IntroStage(int index)=>index<3?1:index<6?2:index<LastShot?3:4;
    int shot;
    float filmTime;
    internal bool PlayingIntro=>lesson>=1 && lesson<=3;
    void SeekIntro(int index){
        shot=index;
        lesson=IntroStage(index);
        filmTime=index==0?0:shotEnds[index-1];
        if(filmMusic){
            if(index==LastShot)filmMusic.Stop();
            else if(filmMusic.clip){filmMusic.time=filmTime;if(!filmMusic.isPlaying)filmMusic.Play();}
        }
    }

    static readonly string[] filmSpeakers={"해뜰 마을","용사","해뜰 마을","마왕","용사","마왕","용사"};
    static readonly string[] filmLines={
        "해뜰 마을의 아침. 빵 굽는 냄새가 골목을 채운다.",
        "할아버지가 물려주신 모래시계… 뒤집어도 모래가 안 떨어지네.",
        "그때, 종소리가 뚝 끊기고 모래시계가 떨리기 시작했다.",
        "찾았다! 시간을 감는 모래시계. 그걸 내놓아라!",
        "이건 못 줘! 마을에도 손대지 마!",
        "모래시계가 주인을 골랐군. 하지만 나를 쓰러뜨리기엔 10년은 이르다!",
        "10년이라고? 그럼… 10년을 빨리 감으면 되잖아!"};
    string IntroSpeaker => PlayingIntro ? filmSpeakers[Mathf.Min(shot,LastShot-1)] : "용사";

    string IntroHint {
        get {
            if(lesson==4)
                return Years>0 ? $"{Age}살이 됐는데 공격력은 {Attack} 그대로네. 수련장으로 가 보자!   [J]" :
                    "Q로 모래시계를 돌려 1년을 넘겨 보세요. 나이는 늘지만 공격력은 그대로입니다.";
            return filmLines[Mathf.Min(shot,LastShot-1)];
        }
    }
    void TickIntro(bool next,float dt){
        fxClock+=dt;
        if(lesson==4){
            if(Years==0 || !next)return;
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
            while(index<LastShot && elapsed>=shotEnds[index])index++;
            shot=index;lesson=IntroStage(index);
            if(index==LastShot)SeekIntro(LastShot);
        }

    }
    void DrawIntro(){
        // The hourglass floats above him until it is used, then settles upright again.
        var p=HeroPoint-Scroll;
        float t=Time.unscaledTime;
        for(int i=0;i<10;i++)Spark(p.x+Mathf.Cos(i*.63f+t)*44,p.y-86+Mathf.Sin(i*.63f+t)*40,2+i%3,i%2==0?"8EFEFF":"FFDA71");
        Relic(p.x,p.y-86+Mathf.Round(4*Mathf.Sin(3*t)),.62f,t,Years>0?180:0,Years>0?0:.02f);
    }
}
