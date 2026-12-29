using System.Collections.Generic;
using UnityEngine;

public sealed partial class GameClock {
    const double TrailWindow=.25, WaveSeconds=.18, FadeSeconds=.065;
    readonly List<Vector2> rollPath=new List<Vector2>(32);
    readonly HashSet<string> hitOnWave=new HashSet<string>();
    double trailTime,waveAge;
    int wavePower,waveTenths;
    bool WaveActive=>wavePower>0 && waveAge<WaveSeconds;
    bool TrailReady=>trailTime>0 && wavePower==0 && rollPath.Count>1;

    void ClearTrail(){
        rollPath.Clear();
        hitOnWave.Clear();
        trailTime=waveAge=0;
        wavePower=0;
    }
    void RecordRoll(Vector2 pos,double step){
        if(roll>1e-7){
            // Record collision-resolved movement. A blocked roll cannot slash through a wall.
            if(rollPath.Count>0 && (pos-rollPath[rollPath.Count-1]).sqrMagnitude>1e-10f)
                rollPath.Add(pos);
            if(roll-step<=1e-7)trailTime=TrailWindow+1e-7;
            return;
        }
        if(trailTime>0)trailTime-=step;
        if(wavePower==0)return;
        double old=waveAge;
        waveAge+=step;
        if(old<WaveSeconds)Sweep(old,waveAge);
        if(waveAge>=WaveSeconds+FadeSeconds && trailTime<=0)ClearTrail();
    }
    void CutTrail(){
        waveAge=0;
        wavePower=WaveTenths/10;waveTenths=WaveTenths%10;
        cooldown=AttackDelay;slash=0;chain=swing=0;
        PlayTone(0);
    }
    float PathIndex(double seconds)=>Mathf.Clamp01((float)(seconds/WaveSeconds))*(rollPath.Count-1);
    // Both the hit sweep and the leading edge sample the same stored path.
    void Sweep(double from,double to){
        float start=PathIndex(from),end=PathIndex(to);
        for(int i=(int)start;i<end && !Ended;i++){
            var a=Vector2.Lerp(rollPath[i],rollPath[i+1],start-i);
            var b=Vector2.Lerp(rollPath[i],rollPath[i+1],end-i);
            if(Arena.Room!=1){
                Arena.CutSegment(a,b,wavePower,Slowing,hitOnWave,waveTenths);
            }else if(InYard && PracticeArena.TouchesBlade(a,b,dummy) && hitOnWave.Add("dummy")){
                flash=.22;Impact(dummy,wavePower);
            }
        }
    }
    void DrawRollTrail(){
        if(Event.current.type!=EventType.Repaint || Ended || rollPath.Count<2)return;
        if(TrailReady){
            int size=trailTime>.10?4:2;
            var last=Pixel(rollPath[0]);
            foreach(var sample in rollPath){
                var point=Pixel(sample);
                if((point-last).sqrMagnitude<120)continue;
                last=point;
                float x=Mathf.Round(point.x),y=Mathf.Round(point.y)+10;
                Box(x-1,y-1,size+2,size+2,"24203999");
                Box(x,y,size,size,"A9F4F6CD");
            }
        }
        if(wavePower<=0)return;
        float cursor=PathIndex(waveAge);
        int seg=Mathf.Min((int)cursor,rollPath.Count-2);
        Vector2 a=Pixel(rollPath[seg]),b=Pixel(rollPath[seg+1]);
        Vector2 head=Vector2.Lerp(a,b,cursor-seg);
        float fade=1-Mathf.Clamp01((float)((waveAge-WaveSeconds)/FadeSeconds));
        float reach=Mathf.Min(88,Vector2.Distance(Pixel(rollPath[0]),head));
        var matrix=GUI.matrix;
        RotateLocal(Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg,head);
        string rim=Slowing?"2788B2":"C94F27",glow=Slowing?"62EDFF":"FFAE35";
        string core=Slowing?"DEFFFF":"FFF7BD";
        // A transverse blade with a tapered luminous wake and broken speed lines.
        float half=PracticeArena.BladeHalfWidth*50*fade;
        for(int j=-12;j<=12;j++){
            float f=j/12f;
            float y=head.y+Mathf.Round(half*f/2)*2;
            float x=head.x-2*Mathf.Round(f*f*5);
            float tail=Mathf.Round(Mathf.Max(0,reach*(1-f*f))*(j%3==0?.97f:.64f));
            float width=Mathf.Max(2,Mathf.Round((1-f*f)*10*fade));
            if(tail>1){
                Box(x-tail,y-2,tail,4,glow+"4C");
                if(j%3==0)Box(x-tail,y-1,tail,2,glow+"DA");
            }
            Box(x-width-5,y-3,width+8,6,rim);
            Box(x-width-3,y-2,width+5,4,glow);
            if(Mathf.Abs(j)<11)Box(x-width,y-2,width,4,core);
        }
        if(reach>10){
            Box(head.x-reach,head.y-2,reach,4,"FFFFFF");
            for(int i=1;i<=6;i++){
                float x=head.x-Mathf.Round((i*.12f+.15f)*reach);
                float y=head.y+Mathf.Round(half*(i%2==1?1:-1)*(.35f+i*.095f));
                Box(x-8,y-1,12,2,core);Box(x-2,y-3,4,6,core);
            }
        }
        GUI.matrix=matrix;
    }
}

public sealed partial class PracticeArena {
    internal const float BladeHalfWidth=1f;
    internal static bool TouchesBlade(Vector2 start,Vector2 end,Vector2 target){
        var line=end-start;
        float length=line.magnitude;
        if(length<1e-6f)return false;
        var forward=line/length;
        var offset=target-start;
        float along=Vector2.Dot(offset,forward);
        // A thin front and flat ends keep targets past the landing out of reach.
        return along>=-.06f && along<=length+.06f &&
            Mathf.Abs(forward.x*offset.y-forward.y*offset.x)<=BladeHalfWidth;
    }
    internal void CutSegment(Vector2 a,Vector2 b,int power,bool store,HashSet<string> hits,int tenths=0){
        if(!Alert(b))return;
        for(int i=mobs.Count-1;i>=0;i--){
            var m=mobs[i];
            if(m.room!=Room || !TouchesBlade(a,b,m.p) || !hits.Add(m.id))continue;
            if(ApplyBlade(i,power,store,HitKind.Normal,b-a,0,tenths) && !(Room==4 && GolemImmune))
                BurstAt(m.p,store?"71FFFB":"FFD374","",36);
        }
        ChainSlimes();
    }
}
