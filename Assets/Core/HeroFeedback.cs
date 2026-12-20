using UnityEngine;
using System.Collections.Generic;
using static GameClock;

// Overlay only. Uses the same virtual coordinates as the gameplay view.
public sealed class HeroFeedback : MonoBehaviour {
    GameClock game;
    struct Burst {public PracticeArena.HitKind kind;public Vector2 at; public int damage; public float born;}
    readonly List<Burst> hits=new List<Burst>();
    readonly Queue<AchievementView> awards=new Queue<AchievementView>();
    float clock,awardTime,roomTime,red;
    float healEnd,powerEnd,bossEnd;
    readonly List<Burst> vanishing=new List<Burst>();
    public void Heal()=>healEnd=clock+.72f;
    public void PowerUp()=>powerEnd=clock+.8f;
    public void Vanish(Vector2 pos){
        vanishing.Add(new Burst{at=new Vector2(480+pos.x*50,300-pos.y*50),born=clock});
    }
    void EnterRoom(){
        room=game.Arena.Room;
        bossEnd=room==6 && !game.Arena.Waiting && game.Arena.Phase==PracticeArena.Pattern.Watch ? clock+.6f : 0;
        vanishing.Clear();
        healEnd=powerEnd=0;
    }
    void Animate(HeroFX.Kind kind,Vector2 at,float size,float end,float duration){
        if(end>clock) HeroFX.Draw(kind,at,size,Mathf.Clamp((int)(8*(1-(end-clock)/duration)),0,7));
    }
    int hp,room;
    PracticeArena.Pattern phase;
    AchievementView message;
    public void Bind(GameClock owner){
        game=owner; hp=game.HP; room=game.Arena.Room;
    }
    public void Award(AchievementView name)=>awards.Enqueue(name);
    public void Hit(Vector2 at,int damage){
        if(room!=game.Arena.Room)ResetView();
        if(hits.Count>=24) hits.RemoveAt(0);
        hits.Add(new Burst{at=new Vector2(480+at.x*50,300-at.y*50),kind=damage>0?game.Arena.ImpactKind:PracticeArena.HitKind.Normal,damage=damage,born=clock});
    }
    public void ResetView(){
        EnterRoom(); hits.Clear(); red=0; roomTime=0; hp=game.HP; room=game.Arena.Room; phase=game.Arena.Phase;
    }
    void LateUpdate(){
        if(!game || game.title || game.Celebrating || game.PlayingIntro || game.Defeated || game.TimeSelecting || game.Slots.Open || game.PauseOpen || game.Journal) return;
        float dt=Time.captureFramerate>0?Time.deltaTime:Time.unscaledDeltaTime;
        clock+=dt; awardTime-=dt; roomTime-=dt; red-=dt;
        if(awardTime<=0 && awards.Count>0){message=awards.Dequeue();awardTime=2;}
        if(room!=game.Arena.Room){EnterRoom();hits.Clear();roomTime=.32f;}
        if(hp>game.HP) red=.22f;
        hp=game.HP;
        if(room==6 && phase!=game.Arena.Phase && game.Arena.Phase==PracticeArena.Pattern.Warn)
            game.CueWarning();
        phase=game.Arena.Phase;
        for(int i=vanishing.Count-1;i>=0;i--)
            if(clock-vanishing[i].born>=.42f) vanishing.RemoveAt(i);
        for(int i=hits.Count-1;i>=0;i--) if(clock-hits[i].born>.55f) hits.RemoveAt(i);
    }
    public void DrawOverlay(){
        if(!game || game.title || game.Celebrating || game.PlayingIntro || game.Defeated || game.TimeSelecting || game.ReadingDialogue || !game.showDebug || game.Journal || game.PauseOpen || game.Slots.Open || Event.current.type!=EventType.Repaint) return;
        var old=GUI.matrix; int depth=GUI.depth;
        GUI.depth=-12;
        float scale=Mathf.Min(Screen.width/960f,Screen.height/600f);
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-960*scale)/2,(Screen.height-600*scale)/2,0),Quaternion.identity,Vector3.one*scale);
        var view=GUI.matrix;
        game.BeginField();
        foreach(var v in vanishing) Animate(HeroFX.Kind.Vanish,v.at,96,v.born+.42f,.42f);
        if(!game.Ended){
            if(bossEnd>clock && game.Arena.Phase==PracticeArena.Pattern.Watch)
                Animate(HeroFX.Kind.Boss,game.Arena.BossPoint+Vector2.down*92,84,bossEnd,.6f);
            Animate(HeroFX.Kind.Heal,game.HeroPoint,96,healEnd,.72f);
            Animate(HeroFX.Kind.PowerUp,game.HeroPoint+Vector2.down*26,104,powerEnd,.8f);
            EndField(view);
            if(red>0 || game.Slowing || roomTime>0){
                string c=red>0?"FF715F":game.Slowing?"63DFEB":"FFE0A4";
                ScreenRim(0,3,c);
            }
            game.BeginField();
            foreach(var h in hits){
                float t=(clock-h.born)/.55f;
                var p=h.at;
                if(t<.44f) HeroFX.Draw(HeroFX.Kind.Impact,p,80,Mathf.Min(7,(int)(t*8/.44f)));
                bool special=h.kind!=PracticeArena.HitKind.Normal;
                float lift=h.damage<0?51:room==4?99:room==6?82:room==5 && game.Arena.Adult?102:room==2?55:63;
                float y=p.y-lift-32*(1-(1-t)*(1-t));
                float hud=(game.HeroPoint-game.Scroll).y<110?18:96;
                y=Mathf.Max(hud+game.Scroll.y,y);
                if(h.kind!=PracticeArena.HitKind.Normal){
                    bool echo=h.kind==PracticeArena.HitKind.Echo;
                    string col=echo?"72F5FF":"FFBA47";
                    if(t<.6f)for(int i=0;i<12;i++){
                        float theta=i*Mathf.PI/6;
                        float dist=22+85*t;
                        Box(p.x+dist*Mathf.Cos(theta),p.y+dist*Mathf.Sin(theta),i%2==0?8:4,6,col);
                    }
                }
                string value=h.damage==0?"방어":h.damage.ToString();
                string color=h.damage==0?"8DE9FF":h.damage<0?"FF8064":
                    h.kind==PracticeArena.HitKind.Echo?"72F5FF":special?"FFBA47":"FFED95";
                int size=(special?27:22)+(t<.19f?4:0);
                float x=Mathf.Clamp(p.x,game.Scroll.x+23,game.Scroll.x+937);
                foreach(var offset in new[]{Vector2.left,Vector2.right,Vector2.up,Vector2.down})
                    CenterText(x+offset.x*2,y+offset.y*2,value,size,"170F21");
                CenterText(x,y,value,size,color);
            }
        }
        EndField(view);
        if(awardTime>0){
            float x=628+315*Mathf.Clamp01(1-awardTime*6);
            var player=game.HeroPoint-game.Scroll;
            float y=game.VictoryAge>0?26:player.y<110?328:player.x>580 && player.y>396?226:435;
            Box(x,y,294,48,"211E2B");Box(x,y,4,48,"F6CA73");
            DrawBadge(message,x+11,y+8);
            Label(x+51,y+10,"업적   "+message.Name,16,"FFDA88");
        }
        GUI.matrix=old; GUI.depth=depth;
    }
}
