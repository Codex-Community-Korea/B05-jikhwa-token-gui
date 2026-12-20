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
        bossEnd=room==6 && game.Arena.Phase==PracticeArena.Pattern.Watch ? clock+.6f : 0;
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
        if(hits.Count>=24) hits.RemoveAt(0);
        hits.Add(new Burst{at=new Vector2(480+at.x*50,300-at.y*50),kind=damage>0?game.Arena.ImpactKind:PracticeArena.HitKind.Normal,damage=damage,born=clock});
    }
    public void ResetView(){
        EnterRoom(); hits.Clear(); red=0; roomTime=0; hp=game.HP; room=game.Arena.Room; phase=game.Arena.Phase;
    }
    void LateUpdate(){
        if(!game || game.title || game.PlayingIntro || game.Defeated || game.TimeSelecting || game.Slots.Open || game.Journal) return;
        float dt=Time.unscaledDeltaTime;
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
    void OnGUI(){
        if(!game || game.title || game.PlayingIntro || game.Defeated || game.TimeSelecting || game.ReadingDialogue || !game.showDebug || game.Journal || game.Slots.Open || Event.current.type!=EventType.Repaint) return;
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
                float y=Mathf.Max(155+game.Scroll.y,p.y-65-30*t);
                if(h.kind!=PracticeArena.HitKind.Normal)y=Mathf.Max(155+game.Scroll.y,y-30);
                if(h.kind!=PracticeArena.HitKind.Normal){
                    bool echo=h.kind==PracticeArena.HitKind.Echo;
                    string col=echo?"72F5FF":"FFBA47";
                    if(t<.6f)for(int i=0;i<12;i++){
                        float theta=i*Mathf.PI/6;
                        float dist=22+85*t;
                        Box(p.x+dist*Mathf.Cos(theta),p.y+dist*Mathf.Sin(theta),i%2==0?8:4,6,col);
                    }
                    string mark=(echo?"시간 베기  ":"치명타  ")+h.damage;
                    Label(p.x-48,y+2,mark,21,"151322");Label(p.x-49,y,mark,21,col);
                    continue;
                }
                string value=h.damage==0?"방어":"-"+Mathf.Abs(h.damage);
                Label(p.x-12,y+2,value,19,"191529");Label(p.x-13,y,value,19,h.damage==0?"8DE9FF":h.damage<0?"FF8064":"FFED95");
            }
        }
        EndField(view);
        if(awardTime>0){
            float x=628+315*Mathf.Clamp01(1-awardTime*6);
            float y=game.VictoryAge>0 ? 26 : 451;
            Box(x,y,294,48,"211E2B");Box(x,y,4,48,"F6CA73");
            DrawBadge(message,x+11,y+8);
            Label(x+51,y+10,"업적   "+message.Name,16,"FFDA88");
        }
        GUI.matrix=old; GUI.depth=depth;
    }
}
