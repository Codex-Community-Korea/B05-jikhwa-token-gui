using UnityEngine;

public sealed partial class GameClock {
    public bool externalVillage, externalStats;
    // HUD top-left panel occupies 157.5 board pixels at 16:10 or narrower.
    public float HeaderInset => externalStats && !title ? 172f : 0f;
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
    internal void RenderCore()
    {
        if (!showDebug || !hero) return;
        var old=GUI.matrix;
        float scale=Mathf.Min(Screen.width/960f,Screen.height/600f);
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-960*scale)/2,(Screen.height-600*scale)/2,0),Quaternion.identity,Vector3.one*scale);
        bool village=externalVillage && Arena.Room==1 && !title;
        if(!village) Box(0,0,960,600,"101D2D");
        else {
            Box(0,0,960,82,"101D2D");
            Box(0,506,960,94,"101D2D");
            Box(32,99,310,Age>=Rules.ageLimit-5?90:60,"101D2D");
        }
        Label(32+HeaderInset,22,$"빨리감기 히어로   /   {names[Arena.Room]}",20,"FFD074");
        if(!externalStats || title) Label(403,22,$"{Age}세      공격 {Attack}      이동 {Speed}%      E  {Reserve:0.0}초",20,"E9F7F5");
        Box(32+HeaderInset,72,896-HeaderInset,5,"304553");
        Box(32+HeaderInset,72,(896-HeaderInset)*(float)Progress,5,"FFBE60");
        if(!village) Landscape();
        Label(48,104,$"체력 {HP}    훈련 {Training}년   {(Blade?"명검":"")}",17,"FFFFFF");
        Label(48,130,Slowing?$"시간 감속   {Rules.slowRate*100:0.#}%":recovery>0?"구르기 대기":"구르기 준비",16,"72EDFA");
        var hud=GUI.matrix;
        if(!village) fx.BeginBoard(hero.position);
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
        } else Arena.Draw(fxFrame,fx);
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
        fx.DrawBoard(hero.position);
        GUI.matrix=hud;
        fx.DrawScreen();
        Label(32,518,title && noticeTime>0?notice:title?"Enter 새 게임    /    F 저장 슬롯과 마왕전 체험    /    Esc 종료":Hint(),17,"FFE29D");
        Label(32,558,"WASD 이동   방향키 공격   J 베기   Space 구르기   Q 감기   E 감속   Enter 대화   F 저장   H 회복   Tab 수첩",15,"D9E9ED");
        var header=GUI.matrix;
        GUI.matrix=header*Matrix4x4.Translate(Vector3.right*HeaderInset);
        DrawItemBar();
        GUI.matrix=header;
        if(BestAge>0 && Arena.Room==1) Label(700,104,$"최연소 {BestAge}세",17,"FFD074");
        if(Age>=Rules.ageLimit-5) Label(48,159,$"{Rules.ageLimit}세에 수명 종료",17,"FFAD84");
        if(VictoryAge>0 && fx.Stop<=0){
            Box(190,202,580,232,"211A34");
            Box(190,202,580,5,"FFD074");
            Label(282,222,"승리   /   마왕을 쓰러뜨렸다",26,"FFD074");
            Label(282,281,$"{VictoryAge}세 클리어     최연소 {BestAge}세",23,"FFFFFF");
            Label(208,387,PathRecords(),14,"FFD278");
            Label(262,344,$"{Route}     R 재시작    F 불러오기",17,"72EDFA");
        } else if(Ended && VictoryAge==0){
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
