using UnityEngine;
using System.Collections.Generic;
using static GameClock;

// Overlay only. Uses the same virtual coordinates as the gameplay view.
public sealed class HeroFeedback : MonoBehaviour {
    GameClock game;
    struct Burst {public Vector2 at; public int damage; public float born;}
    readonly List<Burst> hits=new List<Burst>();
    readonly Queue<AchievementView> awards=new Queue<AchievementView>();
    float clock,awardTime,roomTime,red;
    int hp,room;
    PracticeArena.Pattern phase;
    AchievementView message;
    public void Bind(GameClock owner){
        game=owner; hp=game.HP; room=game.Arena.Room;
    }
    public void Award(AchievementView name)=>awards.Enqueue(name);
    public void Hit(Vector2 at,int damage){
        if(hits.Count>=24) hits.RemoveAt(0);
        hits.Add(new Burst{at=new Vector2(480+at.x*50,300-at.y*50),damage=damage,born=clock});
    }
    public void ResetView(){
        hits.Clear(); red=0; roomTime=0; hp=game.HP; room=game.Arena.Room; phase=game.Arena.Phase;
    }
    void LateUpdate(){
        if(!game || game.title || game.Slots.Open || game.Journal) return;
        float dt=Time.unscaledDeltaTime;
        clock+=dt; awardTime-=dt; roomTime-=dt; red-=dt;
        if(awardTime<=0 && awards.Count>0){message=awards.Dequeue();awardTime=2;}
        if(room!=game.Arena.Room){room=game.Arena.Room;hits.Clear();roomTime=.32f;}
        if(hp>game.HP) red=.22f;
        hp=game.HP;
        if(room==6 && phase!=game.Arena.Phase && game.Arena.Phase==PracticeArena.Pattern.Warn)
            game.CueWarning();
        phase=game.Arena.Phase;
        for(int i=hits.Count-1;i>=0;i--) if(clock-hits[i].born>.55f) hits.RemoveAt(i);
    }
    void OnGUI(){
        if(!game || game.title || !game.showDebug || game.Journal || game.Slots.Open || Event.current.type!=EventType.Repaint) return;
        var old=GUI.matrix; int depth=GUI.depth;
        GUI.depth=-12;
        float scale=Mathf.Min(Screen.width/960f,Screen.height/600f);
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-960*scale)/2,(Screen.height-600*scale)/2,0),Quaternion.identity,Vector3.one*scale);
        if(!game.Ended){
            if(red>0 || game.Slowing || roomTime>0){
                string c=red>0?"FF715F":game.Slowing?"63DFEB":"FFE0A4";
                Box(31,92,898,3,c); Box(31,508,898,3,c); Box(31,93,3,416,c); Box(926,93,3,416,c);
            }
            foreach(var h in hits){
                float t=(clock-h.born)/.55f;
                var p=h.at;
                if(t<.4f){
                    for(int i=0;i<8;i++){
                        float angle=i*.7854f+.28f;
                        float d=9+t*(i%2==0?105:68);
                        float size=7-12*t;
                        Box(p.x+Mathf.Cos(angle)*d,p.y+Mathf.Sin(angle)*d,size,size,i%2==0?"FFE07A":"FFFFFF");
                    }
                }
                float y=Mathf.Max(147,p.y-36-30*t);
                string value=h.damage==0?"방어":"-"+h.damage;
                Label(p.x-12,y+2,value,19,"191529");Label(p.x-13,y,value,19,h.damage==0?"8DE9FF":"FFED95");
            }
        }
        if(awardTime>0){
            float x=628+315*Mathf.Clamp01(1-awardTime*6);
            Box(x,451,294,48,"132137");Box(x,451,4,48,"F6CA73");
            DrawBadge(message,x+11,459);
            Label(x+51,461,"업적   "+message.Name,16,"FFDA88");
        }
        GUI.matrix=old; GUI.depth=depth;
    }
}
