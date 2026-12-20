using UnityEngine;
using UnityEngine.Events;

public sealed partial class GameClock
{
    public bool stopAt79;
    public TimeFeedback fx=new TimeFeedback();
    public UnityEvent<int> AgeReached=new UnityEvent<int>();
    public UnityEvent LifetimeEnded=new UnityEvent();
    public UnityEvent<string,Vector2,int> DamageText=new UnityEvent<string,Vector2,int>();
    public UnityEvent<string,Vector2> Immune=new UnityEvent<string,Vector2>();
    bool releaseQ, liveFrame;

    void ResetFeedback(){
        releaseQ=winding=false;
        fx.Clear();
    }
    void OnImpact(string id,Vector2 point,int damage,bool immune,bool dead){
        fx.Hit(id,point,damage,immune,dead);
        if(immune) Immune.Invoke(id,point);
        else DamageText.Invoke(id,point,damage);
    }
    // Tick remains a simulation-time API for deterministic tests and replay.
    public void LiveTick(float available,Vector2 move,Vector2 aim,bool attack,bool dodge,bool fast,bool slow){
        if(fx.Stop>0 || available<=0) return;
        liveFrame=true;
        try { KeyboardTick(available,move,aim,attack,dodge,fast,slow); }
        finally { liveFrame=false; }
    }
}

[System.Serializable]
public sealed class TimeFeedback
{
    public bool screenEffects=true, cameraShake=true, floatingText=false;
    public Color gold=new Color32(255,209,102,255), cyan=new Color32(85,223,255,255);
    public Color spark=new Color32(255,235,168,255);
    [Range(0,1)] public float edgeStrength=.46f;
    [Range(0,.15f)] public float zoom=.05f;
    [Min(.01f)] public float blendSeconds=.18f, waveSeconds=.38f, fadeSeconds=.85f;
    [Min(0)] public float hitStop=.04f, finalStop=.15f, flashSeconds=.08f;
    [Min(.01f)] public float shakeSeconds=.11f, sparkSeconds=.24f, textSeconds=.58f;
    [Range(0,8)] public float shakePixels=2;
    [Range(0,3)] public float particleSize=1;
    public float Stop {get; private set;}
    struct Burst {
        public string id,label;
        public Vector2 at;
        public float age;
        public bool immune,dead;
    }
    readonly Burst[] pool=new Burst[48];
    int next;
    bool fast,slow,expired;
    float time,blend,wave,shake,fade;
    Vector2 origin;
    struct Sample {public string id; public Vector2 p; public float t;}
    readonly Sample[] history=new Sample[256];
    int cursor;
    static Vector2 Pixel(Vector2 p)=>new Vector2(480+50*p.x,300-50*p.y);
    static Vector2 Unit(float a)=>new Vector2(Mathf.Cos(a),Mathf.Sin(a));

    public void Clear(){
        Stop=blend=shake=wave=fade=0;
        fast=slow=expired=false;
        System.Array.Clear(pool,0,pool.Length);
        System.Array.Clear(history,0,history.Length);
    }
    public void Mode(bool q,bool e,Vector2 p){
        if(fast && !q){ wave=waveSeconds; origin=Pixel(p); }
        if(slow && !e) System.Array.Clear(history,0,history.Length);
        fast=q; slow=e;
    }
    public void Expire(){expired=true;}
    public void Swing(){shake=shakeSeconds;}
    public void PlayerHit(Vector2 p){
        pool[next++%pool.Length]=new Burst{id="player",at=Pixel(p)};
    }
    public void Hit(string id,Vector2 p,int damage,bool immune,bool dead){
        pool[next++%pool.Length]=new Burst{id=id,at=Pixel(p),immune=immune,dead=dead,
            label=immune?"IMMUNE":damage.ToString()};
        if(!immune) Stop=Mathf.Max(Stop,dead && id=="demon-king"?finalStop:hitStop);
    }
    public bool White(string id){
        foreach(var b in pool) if(b.id==id && !b.immune && b.age<flashSeconds) return true;
        return false;
    }
    public float Elapse(float dt){
        float used=Mathf.Min(dt,Stop);
        Stop-=used;
        time+=dt;
        wave=Mathf.Max(0,wave-dt);
        shake=Mathf.Max(0,shake-dt);
        blend=Mathf.MoveTowards(blend,fast?1:0,dt/blendSeconds);
        if(expired) fade=Mathf.Min(1,fade+dt/fadeSeconds);
        for(int i=0;i<pool.Length;i++) if(pool[i].id!=null){
            pool[i].age+=dt;
            if(pool[i].age>=Mathf.Max(textSeconds,Mathf.Max(sparkSeconds,flashSeconds))) pool[i]=default;
        }
        return dt-used;
    }
    public void BeginBoard(Vector2 player){
        Vector2 pivot=Pixel(player);
        Vector2 offset=cameraShake?Unit(time*183)*shakePixels*(shake/shakeSeconds):Vector2.zero;
        float scale=1+(screenEffects?zoom*Mathf.SmoothStep(0,1,blend):0);
        GUI.matrix=GUI.matrix*Matrix4x4.TRS(pivot*(1-scale)+offset,Quaternion.identity,new Vector3(scale,scale,1));
    }
    static void RectFill(float x,float y,float w,float h,Color color,float alpha){
        var old=GUI.color;
        color.a*=alpha;
        GUI.color=color;
        GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
        GUI.color=old;
    }
    static void Dot(Vector2 p,float size,Color color,float alpha){
        RectFill(p.x-size/2,p.y-size/2,size,size,color,alpha);
    }
    public void Trail(Vector2 p,Vector2 tail,float size){
        if(!slow || !screenEffects) return;
        for(int i=1;i<=10;i++) Dot(p+tail*(i*.1f),size*(1.2f-i*.07f),cyan,.68f-i*.06f);
    }
    public void Ghost(string id,Vector2 p){
        if(!slow || !screenEffects || Event.current.type!=EventType.Repaint) return;
        float last=1;
        foreach(var s in history){
            float age=time-s.t;
            if(s.id!=id || age>.36f) continue;
            last=Mathf.Min(age,last);
            Dot(s.p,33,cyan,.16f*(1-age/.36f));
        }
        if(last>.045f) history[cursor++%history.Length]=new Sample{id=id,p=p,t=time};
    }
    public void DrawBoard(Vector2 player){
        if(Event.current.type!=EventType.Repaint) return;
        if(fast && screenEffects) for(int i=0;i<14;i++){
            var u=Unit(time*4+i*2.39996f);
            var p=Pixel(player)+new Vector2(u.x*39,u.y*29+Mathf.Sin(time*5+i)*10);
            Dot(p,8*particleSize,gold,.23f);
            Dot(p,3*particleSize,gold,1);
        }
        if(wave>0 && screenEffects){
            float a=wave/waveSeconds;
            for(int i=0;i<96;i++) Dot(origin+Unit(i*Mathf.PI/48)*(30+116*(1-a*a)),4+4*a,gold,a);
        }
        foreach(var b in pool){
            if(b.id==null) continue;
            float t=b.age/sparkSeconds;
            if(!b.immune && t<1){
                if(b.dead && b.age<flashSeconds) Dot(b.at,38,Color.white,.9f);
                for(int i=0;i<12;i++){
                    Vector2 d=Unit(i*2.4f);
                    var p=b.at+d*((12+i*5)*t*(2-t));
                    Dot(p,6*(1-t)*particleSize,i%2==0?Color.white:spark,1-t);
                    Dot(p-d*5,3*particleSize,spark,1-t);
                }
            }
            if(floatingText && b.label!=null && b.age<textSeconds){
                var p=b.at-Vector2.up*(65+36*b.age/textSeconds);
                GameClock.Label(p.x-15,p.y,b.label,19,b.immune?"87E9FF":"FFF3BF");
            }
        }
    }
    public void DrawScreen(){
        if(!screenEffects || Event.current.type!=EventType.Repaint) return;
        if(slow || blend>0){
            Color c=slow?cyan:gold;
            float strength=edgeStrength*(slow?1:blend);
            if(slow) RectFill(0,0,960,600,c,strength*.12f);
            for(int i=0;i<20;i++){
                float a=strength*Mathf.Pow(1-i*.05f,2);
                RectFill(i*3,0,3,600,c,a); RectFill(957-i*3,0,3,600,c,a);
                RectFill(0,i*3,960,3,c,a); RectFill(0,597-i*3,960,3,c,a);
            }
        }
        if(expired){
            RectFill(0,0,960,600,Color.black,fade*.78f);
            RectFill(480*fade,299,960*(1-fade),2,gold,1-fade);
        }
    }
}
