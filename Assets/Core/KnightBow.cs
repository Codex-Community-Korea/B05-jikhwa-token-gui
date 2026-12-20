using UnityEngine;
using static GameClock;

public sealed partial class PracticeArena {
    [System.Serializable]
    struct BowState {
        public float cooldown,draw;
        public Vector2 p,dir;
        public string target;
        public bool flying;
    }
    BowState bow;
    internal bool BowReady=>!string.IsNullOrEmpty(bow.target);
    internal Vector2 BowAim=>bow.dir;

    internal void StepBow(float dt,Vector2 from){
        if(Waiting || Room==1 || (Room==4 && GolemImmune)){bow=default;return;}
        if(!BowReady){
            if((bow.cooldown-=dt)>0)return;
            float distance=7.5f*7.5f;
            foreach(var mob in mobs){
                if(mob.room!=Room || (mob.p-from).sqrMagnitude>distance)continue;
                distance=(mob.p-from).sqrMagnitude;bow.target=mob.id;
            }
            if(!BowReady)return;
            bow.draw=.32f;
        }
        int index=mobs.FindIndex(m=>m.room==Room && m.id==bow.target);
        if(index<0){bow=default;return;}
        var aim=mobs[index].p;
        if(!bow.flying){
            bow.dir=(aim-from).normalized;
            if((bow.draw-=dt)>0)return;
            bow.p=from;bow.flying=true;
        }
        bow.dir=(aim-bow.p).normalized;
        bow.p=Vector2.MoveTowards(bow.p,aim,11f*dt);
        if((aim-bow.p).sqrMagnitude>.07f)return;
        bow=new BowState{cooldown=1.1f};
        Damage(index,12,HitKind.Normal);
        ChainSlimes();Recount();
    }
    void DrawCompanionArrow(int frame){
        if(!bow.flying)return;
        var p=ScreenPoint(bow.p);
        var v=new Vector2(bow.dir.x,-bow.dir.y);
        for(int k=1;k<=5;k++)Box(p.x-v.x*k*6-2,p.y-v.y*k*6-2,4,4,"7AF2DB");
        HeroFX.Draw(HeroFX.Kind.Arrow,p,64,frame,Mathf.Atan2(v.y,v.x)*Mathf.Rad2Deg);
    }
}

public sealed partial class GameClock {
    void DrawCompanionBow(Vector2 foot){
        var aim=Arena.BowReady?Arena.BowAim:knightLeft?Vector2.left:Vector2.right;
        var forward=new Vector2(aim.x,-aim.y);
        var tangent=Vector2.Perpendicular(forward);
        float dot=DotSize/GUI.matrix.m00;
        void Stroke(float along,float across,int width,int height,string color){
            var p=foot+Vector2.up*2+(forward*along+tangent*across)*dot;
            var r=DotRect(new Rect(p.x,p.y,0,0),width,height);
            Box(r.x,r.y,r.width,r.height,color);
        }
        int pull=Arena.BowReady?6:0;
        for(int i=-11;i<=11;i++){
            float cord=8-pull+Mathf.Round(pull*Mathf.Abs(i)/11f);
            Stroke(cord,i,1,1,"EEE0BE");
            Stroke(14-Mathf.Floor(i*i/20f),i,4,4,"231727");
        }
        for(int i=-11;i<=11;i++)Stroke(14-Mathf.Floor(i*i/20f),i,2,2,"D79246");
        Stroke(10,0,4,3,"F5B974");
    }
}
