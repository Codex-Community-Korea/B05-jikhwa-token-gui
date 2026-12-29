using UnityEngine;
using System.Collections.Generic;
using static GameClock;

public sealed partial class PracticeArena {
    public enum HitKind { Normal, Critical, Echo }
    public HitKind ImpactKind {get;private set;}
    public int StoredDamage {get;private set;}
    public int StoredHits {get;private set;}
    public void Recount(){
        StoredDamage=StoredHits=0;
        foreach(var m in mobs)if(m.room==Room){StoredDamage+=m.stored;StoredHits+=m.marks;}
    }
    class Fall {public Vector2 point; public string art; public float age,height;}
    readonly List<Fall> falls=new List<Fall>();
    public int Falling=>falls.Count;
    void Damage(int index,int amount,HitKind kind){
        var m=mobs[index];
        ImpactKind=kind;
        Struck?.Invoke(m.p,Mathf.Min(m.hp,amount));
        ImpactKind=HitKind.Normal;
        m.flash=.13f;
        m.hp-=amount;
        if(m.hp>0)return;
        mobs.RemoveAt(index);
        if(Room==2)explosions.Enqueue(m.p);
        if(Room==4)BurstAt(m.p,"FFBF5C","산산조각",75);
        if(Room!=6 && Room!=4){
            string art=Room==2?"ForestSlime":Room==3?"SkeletonArcher":Room==7?null:
                !Hatched?"ForestEgg":Adult?"ForestDragon":"ForestHatchling";
            falls.Add(new Fall{point=ScreenPoint(m.p),art=art,height=Room==2?32:Room==5 && Adult?126:56});
        }
        Vanished?.Invoke(m.p);
        Defeated?.Invoke(m.id);
        if(Count(Room)==0){shots.Clear();pending.Clear();}
    }
    public bool Strike(Vector2 pos,Vector2 dir,int power,bool spin,bool store,int tenths=0,float reach=1,int finisher=2){
        if(!Alert(pos))return false;
        bool hit=Counter(pos,dir,power,spin);
        for(int i=mobs.Count-1;i>=0;i--){
            var m=mobs[i];
            if(m.room!=Room)continue;
            var d=m.p-pos;
            if(d.magnitude>(spin?2.45f:2.1f)*reach || (!spin && d.magnitude>=.25f && Vector2.Dot(d.normalized,dir)<.42f))continue;
            var dirToMob=d.sqrMagnitude<.001f?dir:d.normalized;
            hit|=ApplyBlade(i,spin?finisher*power:power,store,spin?HitKind.Critical:HitKind.Normal,dirToMob,spin?.82f:.21f,spin?tenths*finisher:tenths);
        }
        ChainSlimes();
        return hit;
    }
    bool ApplyBlade(int index,int damage,bool store,HitKind kind,Vector2 direction,float force,int tenths=0){
        var m=mobs[index];
        if(Room==4 && GolemImmune){
            m.flash=.13f;
            var contact=m.p-direction.normalized*.65f;
            BurstAt(contact,"96E8FF","",51);
            BurstAt(contact,"FFF6CB","",27);
            Struck?.Invoke(m.p,0);
            return true;
        }
        damageTenths+=tenths;
        damage+=damageTenths/10;
        damageTenths%=10;
        if(store){
            m.stored+=damage;m.marks++;m.flash=.12f;
            StoredDamage+=damage;StoredHits++;
        }else{
            if(Room!=4 && Room!=6 && force>0){
                if(Room==5 || Room==7)force*=.30f;
                m.push=direction*force;
            }
            Damage(index,damage,kind);
        }
        return true;
    }
    public bool ReleaseEcho(Vector2 origin){
        if(StoredHits==0)return false;
        for(int i=mobs.Count-1;i>=0;i--){
            var m=mobs[i];
            if(m.room!=Room || m.stored<=0)continue;
            int total=m.stored;
            m.stored=m.marks=0;
            if(Room!=4 && Room!=6)m.push=(m.p-origin).normalized*.8f;
            Damage(i,total,HitKind.Echo);
        }
        ChainSlimes();Recount();
        return true;
    }
    void DrawFalls(){
        foreach(var f in falls){
            float t=f.age/.38f;
            var old=GUI.matrix;var tint=GUI.color;
            var p=f.point+Vector2.up*(t*14);
            RotateLocal(82*t,p);
            GUI.color=new Color(1,.78f,.68f,1-t*t);
            if(f.art!=null)WorldArt.Center(f.art,p.x,p.y,f.height);
            else for(int i=0;i<6;i++){
                float angle=i*1.047f;
                Box(p.x+Mathf.Cos(angle)*t*43,p.y+Mathf.Sin(angle)*t*43,9,9,"BC9AFF");
            }
            GUI.matrix=old;GUI.color=tint;
        }
    }
    static int StageOf(Mob m)=>m.hp*10<=3*m.max?3:m.hp*10<=7*m.max?2:1;
    int RayCount(Mob m)=>Room==7?(m.hp<=70?12:8):Room==3?3:Room==5?1:StageOf(m)==1?9:StageOf(m)==2?12:18;
    Vector2 Ray(Mob m,int i){
        float angle=Room==3?(i-1)*17:Room==6 && StageOf(m)==1?(i-4)*15:i*360f/RayCount(m);
        return Quaternion.Euler(0,0,angle)*(target==Vector2.zero?Vector2.left:target);
    }
    void Preview(Mob m,Vector2 p){
        if(m.marks>0){
            for(int i=0;i<Mathf.Min(m.marks,6);i++)Box(p.x-16+i*6,p.y+25,4,4,"76FAFF");
        }
        if(Room==3){
            if(Waiting || m.drawTime>.55f)return;
            int spread=Count(3)==1?1:0;
            for(int i=-spread;i<=spread;i++)
                WarnRay(p,Quaternion.Euler(0,0,i*17)*m.aim,39,1100);
            return;
        }
        if(Room==6 || timer>.55f || !(Room==7 || Room==5 && Hatched))return;
        var old=GUI.matrix;
        for(int i=0;i<RayCount(m);i++){
            var ray=Ray(m,i);
            RotateLocal(Mathf.Atan2(-ray.y,ray.x)*Mathf.Rad2Deg,p);
            float w=Room==5?52:39;
            float length=Room==7?1000:2100;
            Box(p.x,p.y-w/2,length,w,"FF53331B");
            Box(p.x,p.y-1,length,2,"FFB56B99");
            for(int j=1;j<7;j++)Box(p.x+j*34,p.y-3,10,6,"FF915ACF");
            GUI.matrix=old;
        }
    }
}
