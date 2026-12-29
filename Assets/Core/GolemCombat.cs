using UnityEngine;
using static GameClock;

// The golem never leaves the main gate. It slams the ground when the player is close and
// throws a rock at mid range. Walking around it stays safe, and both attacks can be rolled through.
public sealed partial class PracticeArena {
    enum GolemMove { Idle, Slam, Rock }
    const float SlamRadius=2.6f, SlamReach=2.9f, RockRadius=1.15f, RockReach=5.6f;
    const float SlamWindup=1.05f, RockWindup=.95f, GolemRest=1.7f;
    public event System.Action<bool> GolemStruck;
    // Mob.rush and Mob.blast are already part of a save, so a wind-up survives save and load.
    static GolemMove MoveOf(Mob m)=>(GolemMove)Mathf.Clamp(m.rush,0,2);
    void GolemStep(Mob m,float dt,Vector2 player,bool rolling){
        timer-=dt;
        var move=MoveOf(m);
        if(move==GolemMove.Idle){
            if(timer>0)return;
            float distance=(player-m.p).magnitude;
            if(distance>RockReach){timer=.2f;return;}
            bool slam=distance<=SlamReach;
            m.rush=(int)(slam?GolemMove.Slam:GolemMove.Rock);
            m.blast=slam?m.p:player;
            timer=slam?SlamWindup:RockWindup;
            return;
        }
        if(timer>0)return;
        bool ground=move==GolemMove.Slam;
        m.rush=(int)GolemMove.Idle;
        timer=GolemRest;
        BurstAt(m.blast,ground?"FFB061":"D9B48A","",ground?SlamRadius*50:RockRadius*62);
        GolemStruck?.Invoke(ground);
        if((player-m.blast).magnitude>(ground?SlamRadius:RockRadius))return;
        if(rolling)DodgedProjectile=true;
        else LastDamage=ground?Rules.golemDamage:Rules.golemRock;
    }
    void DrawGolemAttack(Mob m){
        var move=MoveOf(m);
        if(move==GolemMove.Idle)return;
        bool slam=move==GolemMove.Slam;
        float left=Mathf.Clamp01(timer/(slam?SlamWindup:RockWindup));
        float radius=slam?SlamRadius:RockRadius;
        // Fill the area so the edge stays readable against the stone stairs.
        var centre=ScreenPoint(m.blast);
        float reach=radius*50;
        for(float y=-reach;y<reach;y+=6){
            float half=Mathf.Sqrt(Mathf.Max(0,reach*reach-(y+3)*(y+3)));
            Box(centre.x-half,centre.y+y,half*2,6,left<.25f?"FF394C66":"FF394C38");
        }
        Danger(m.blast,radius,1-left);
        if(slam)return;
        // The rock leaves the golem's shoulder, arcs up and lands on the marked circle.
        var from=ScreenPoint(m.p)+Vector2.down*54;
        var at=Vector2.Lerp(ScreenPoint(m.blast),from,left)+Vector2.down*(150*4*left*(1-left)*.5f);
        Box(at.x-12,at.y-10,24,20,"241F2C");Box(at.x-10,at.y-12,20,24,"241F2C");
        Box(at.x-9,at.y-9,18,18,"8C8576");Box(at.x-9,at.y-9,18,5,"C2B99F");Box(at.x+3,at.y+1,5,6,"625D5B");
    }
}
