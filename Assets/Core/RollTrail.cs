using System.Collections.Generic;
using UnityEngine;

public sealed partial class GameClock {
    const double TrailWindow=.5, TrailFlash=.24;
    readonly List<Vector2> rollPath=new List<Vector2>(48);
    double trailTime,trailLight;
    bool TrailReady=>trailTime>0 && rollPath.Count>1;
    void ClearTrail(){
        rollPath.Clear();
        trailTime=trailLight=0;
    }
    void RecordRoll(Vector2 pos,double step){
        if(roll>1e-7){
            // Sample the resolved position, including wall slides. Never extend a stopped roll.
            if(rollPath.Count==0)return;
            if((pos-rollPath[rollPath.Count-1]).sqrMagnitude>1e-10f)rollPath.Add(pos);
            if(roll-step<=1e-7 && rollPath.Count>1)trailTime=TrailWindow+1e-7;
        }else{
            if(trailTime>0)trailTime-=step;
            if(trailLight>0)trailLight-=step;
        }
    }
    void CutTrail(){
        trailTime=0;trailLight=TrailFlash;
        cooldown=Rules.attackCooldown;slash=0;chain=swing=0;
        PlayTone(0);
        if(Arena.Room!=1){
            if(Arena.CutPath(rollPath,Attack,Slowing))HitPause(false);
        }else if(InYard && PracticeArena.OnPath(rollPath,dummy)){
            flash=.22;Impact(dummy,Attack);
            if(!Slowing)trained=true;
        }
    }
    void DrawRollTrail(){
        if(Event.current.type!=EventType.Repaint || Ended || rollPath.Count<2)return;
        bool cut=trailLight>0;
        if(!cut && !TrailReady)return;
        float energy=cut?(float)(trailLight/TrailFlash):(float)(trailTime/TrailWindow);
        string edge=Slowing?"45DDE9":"F39A40";
        var last=Pixel(rollPath[0]);
        for(int i=0;i<rollPath.Count;i++){
            var p=Pixel(rollPath[i]);
            if(!cut && i>0 && (p-last).sqrMagnitude<126)continue;
            last=p;
            float x=Mathf.Round(p.x),y=Mathf.Round(p.y);
            if(!cut){
                int dot=energy>.4f?4:2;
                Box(x-1,y+9,dot+2,dot+2,"24203999");
                Box(x,y+10,dot,dot,"A9F4F6CD");
                continue;
            }
            float t=i/(float)(rollPath.Count-1);
            float strength=Mathf.Sin(t*Mathf.PI)*energy;
            int radius=2+Mathf.RoundToInt(7*strength);
            Box(x-radius-1,y-radius-1,2*radius+2,2*radius+2,"482539A8");
            Box(x-radius,y-radius,2*radius,2*radius,edge);
            Box(x-radius+2,y-radius+2,2*radius-4,2*radius-4,"FFF4BC");
            if(i%6==2){
                float dy=(i%12==2?-1:1)*(10+24*(1-energy));
                Box(x-2,y+dy-6,4,12,"FFF9CE");
                Box(x-5,y+dy-2,10,4,"FFF9CE");
            }
        }
    }
}

public sealed partial class PracticeArena {
    const float TrailRadius=.6f;
    internal static bool OnPath(List<Vector2> points,Vector2 center){
        for(int i=1;i<points.Count;i++){
            Vector2 a=points[i-1],line=points[i]-a;
            if(line.sqrMagnitude<1e-10f)continue;
            float t=Mathf.Clamp01(Vector2.Dot(center-a,line)/line.sqrMagnitude);
            if((a+line*t-center).sqrMagnitude<=TrailRadius*TrailRadius)return true;
        }
        return false;
    }
    internal bool CutPath(List<Vector2> points,int power,bool store){
        bool hit=false;
        for(int i=mobs.Count-1;i>=0;i--){
            var m=mobs[i];
            if(m.room!=Room || !OnPath(points,m.p))continue;
            if(!ApplyBlade(i,power,store,HitKind.Normal,points[points.Count-1]-points[0],0))continue;
            hit=true;
            BurstAt(m.p,store?"71FFFB":"FFD374","",36);
        }
        ChainSlimes();
        return hit;
    }
}
