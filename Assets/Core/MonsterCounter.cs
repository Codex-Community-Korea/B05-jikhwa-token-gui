using UnityEngine;
using System.Collections.Generic;
using static GameClock;

public sealed partial class PracticeArena {
    readonly Queue<Vector2> explosions=new Queue<Vector2>();
    class Spark { public Vector2 p; public string color,label;public float age,radius; }
    readonly List<Spark> sparks=new List<Spark>();
    void BurstAt(Vector2 p,string color,string label,float radius){
        if(sparks.Count>=24)sparks.RemoveAt(0);
        sparks.Add(new Spark{p=ScreenPoint(p),color=color,label=label,radius=radius});
    }
    // Resolve secondary hits only after the current melee or echo sweep finishes.
    void ChainSlimes(){
        while(explosions.Count>0){
            var p=explosions.Dequeue();
            bool linked=false;
            for(int i=mobs.Count-1;i>=0;i--){
                var m=mobs[i];
                if(m.room!=2 || (m.p-p).sqrMagnitude>4)continue;
                linked=true;
                Damage(i,Mathf.Max(1,Rules.slimeHP/2),HitKind.Normal);
            }
            BurstAt(p,"99FF68",linked?"연쇄 폭발":"",100);
        }
    }
    bool Counter(Vector2 pos,Vector2 dir,int power,bool spin){
        if(Room!=3 && Room!=5 && Room!=7)return false;
        int intercepted=0;
        for(int i=shots.Count-1;i>=0;i--){
            var b=shots[i];
            var delta=b.p-pos;
            if(b.delay>0 || b.reflected!=0 || delta.magnitude>(spin?2.45f:1.7f))continue;
            if(!spin && (Vector2.Dot(dir,delta.normalized)<.55f || Vector2.Dot(delta,b.v)>=0))continue;
            if(Room==3){
                b.reflected=power;
                b.v=-b.v*2;
                shots[i]=b;
            }else shots.RemoveAt(i);
            string col=Room==3?"69FFFF":Room==7?"DD9DFF":"FFAE4C";
            BurstAt(b.p,col,intercepted==0?(Room==3?"화살 반사":Room==7?"수정 파쇄":"화염 절단"):"",spin?58:38);
            intercepted++;
            if(!spin && Room!=3)break;
        }
        return intercepted>0;
    }
    void DrawSparks(){
        foreach(var fx in sparks){
            float t=fx.age/.42f;
            float radius=fx.radius*(1-(1-t)*(1-t));
            int n=fx.radius>=75?36:18;
            for(int j=0;j<n;j++){
                float angle=j*2*Mathf.PI/n;
                float r=radius*(j%3==0?.76f:1);
                var p=fx.p+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*r;
                int size=Mathf.CeilToInt((1-t)*(j%2==0?8:5));
                Box(p.x,p.y,size,size,j%4==0?"FFF6D0":fx.color);
            }
        }
    }
    void DrawCounterNames(){
        foreach(var fx in sparks){
            if(fx.label.Length==0)continue;
            float y=fx.p.y+34-10*fx.age/.42f;
            float x=fx.p.x-47;
            Box(x,y,96,26,"16142AF2");
            Box(x,y,3,26,fx.color);
            Label(x+10,y+1,fx.label,16,fx.color);
        }
    }
}
