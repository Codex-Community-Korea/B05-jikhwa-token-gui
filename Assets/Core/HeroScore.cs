using UnityEngine;

// Small original synthesized score. Clips are built once and reused, including on WebGL.
public static class HeroScore {
    const int Rate=22050;
    static float Hz(int note)=>440f*Mathf.Pow(2f,(note-69)/12f);
    static AudioClip Clip(string name,float[] data){
        var clip=AudioClip.Create(name,data.Length,1,Rate,false);
        clip.SetData(data,0);
        return clip;
    }
    static readonly int[][] Themes={
        new[]{62,69,74,76,77,76,74,69,70,74,77,81,79,77,76,72,65,69,72,77,81,79,77,72,67,72,76,79,76,72,69,64},
        new[]{64,71,76,78,79,76,74,71,60,67,72,74,76,74,71,67,57,64,69,71,72,76,74,69,59,66,71,75,78,75,71,66},
        new[]{57,64,69,70,69,64,60,64,53,60,65,69,72,69,65,60,50,57,62,65,69,65,62,57,52,59,64,68,71,68,64,59},
        new[]{50,57,62,65,62,57,63,62,46,53,58,62,65,62,58,53,48,55,60,63,67,63,60,55,45,52,57,61,64,61,58,52}
    };
    public static AudioClip Music(int track){
        int era=track/4; track%=4;
        int beat=Mathf.RoundToInt(Rate*new[]{.235f,.205f,.175f,.145f}[track]);
        beat+=era*420;
        int[] notes=Themes[track];
        var data=new float[beat*64];
        for(int i=0;i<64;i++){
            int note=notes[i%32];
            if(era==1 && i%4==2)Note(data,i*beat,beat*3,notes[i%32/8*8]+7,.12f);
            if(era==2){if(i%2==1)continue; note-=12; Note(data,i*beat,beat*4,note+12,.095f);}
            if(i>=32 && i%8==3) note+=12;
            Note(data,i*beat,beat*2,note,i%2==0?.23f:.11f);
            if(i%4==0) Note(data,i*beat,beat*4,notes[i%32/8*8]-12,.30f);
            if(track>=2 && i%2==0){
                for(int j=0;j<beat;j++){
                    float t=(float)j/Rate;
                    data[i*beat+j]+=.29f*Mathf.Sin(6.283f*(57*t+2*(1-Mathf.Exp(-44*t))))*Mathf.Exp(-28*t);
                }
            }
        }
        return Clip("Hero score "+track,data);
    }
    static void Note(float[] wave,int start,int len,int note,float volume){
        float delta=6.283185f*Hz(note)/Rate;
        for(int j=0;j<len;j++){
            float phase=j*delta;
            float env=Mathf.Min(1,j/115f)*Mathf.Pow(1-j/(float)len,2);
            wave[(start+j)%wave.Length]+=volume*env*(Mathf.Sin(phase)+.18f*Mathf.Sin(phase*2));
        }
    }
    public static AudioClip Effect(int id){
        float[] duration={.14f,.23f,.17f,.09f,1.2f,.18f,.14f,.24f,.32f,.25f,.6f,.82f,.28f,.1f};
        int[] tone={740,202,540,862,0,330,180,1450,285,120,0,0,280,470};
        var data=new float[(int)(Rate*duration[id])];
        if(id==4 || id==10 || id==11){
            int[] melody=id==4?new[]{62,66,69,74}:id==10?new[]{74,78,81}:new[]{62,57,50};
            int gap=data.Length/(melody.Length+1);
            for(int i=0;i<melody.Length;i++) Note(data,gap*i,gap*2,melody[i],.48f);
        }else{
            var rng=new System.Random(315+id);
            float phase=0,noise=0;
            for(int i=0;i<data.Length;i++){
                float t=(float)i/data.Length;
                bool wind=id==0 || id==5;
                noise=Mathf.Lerp(noise,(float)rng.NextDouble()*2-1,wind?.13f:.6f);
                float hz=tone[id]*(id==2 || id==12?1+t:1-.72f*t);
                phase+=hz*6.283185f/Rate;
                float env=Mathf.Min(1,t*55)*(1-t)*(1-t);
                float voice=wind?noise*1.6f:.58f*Mathf.Sin(phase);
                if(id==1 || id==6 || id==9) voice+=noise*Mathf.Exp(-12*t);
                if(id==7) voice+=.25f*Mathf.Sin(phase*1.63f);
                data[i]=Mathf.Clamp(env*voice,-1,1);
            }
        }
        return Clip("Hero effect "+id,data);
    }
}
