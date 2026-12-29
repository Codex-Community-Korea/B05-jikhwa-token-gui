using UnityEngine;
using static WorldArt;

public sealed partial class GameClock {
    AudioSource filmMusic;
    void StartFilmScore(){
        if(!Application.isPlaying)return;
        if(!filmMusic){
            filmMusic=gameObject.AddComponent<AudioSource>();
            filmMusic.playOnAwake=false;filmMusic.spatialBlend=0;
            filmMusic.clip=FilmScore();
        }
        filmMusic.mute=muted;
    }
    static AudioClip FilmScore(){
        const int rate=22050;
        float[] a=new float[(int)(shotEnds[LastShot-1]*rate)];
        void Note(float start,int pitch,float duration,float volume,bool bell=false){
            float hz=440*Mathf.Pow(2,(pitch-69)/12f);
            int first=(int)(start*rate);
            for(int j=0;j<duration*rate && first+j<a.Length;j++){
                float t=j/(float)rate,u=t/duration,phase=2*Mathf.PI*hz*t;
                float v=Mathf.Sin(phase)+.29f*Mathf.Sin(phase*(bell?2.73f:2.005f))+.13f*Mathf.Sin(phase*3.01f);
                a[first+j]+=volume*Mathf.Min(1,t*(bell?200:24))*(1-u)*(1-u)*v;
            }
        }
        // Morning tune and bell until the omen cuts them off.
        int[] morning={62,69,74,76,78,76,74,69,66,69,74,78};
        for(int i=0;i<27;i++)Note(.1f+i*.305f,morning[i%12],1.05f,.115f);
        Note(.16f,50,3.6f,.16f);Note(4.3f,55,3.6f,.13f);
        Note(.3f,86,2,.11f,true);Note(2.6f,81,1.4f,.1f,true);Note(4.9f,90,1.6f,.07f,true);Note(6.6f,93,1.4f,.06f,true);
        Note(8.75f,86,.35f,.13f,true);
        for(int i=0;i<16;i++)Note(9.4f+i*.18f,45+i%2,.3f,.05f+i*.006f);
        // The Demon King.
        int[] bass={38,34,31,33,38,37,34,33,38,31};
        for(int i=0;i<bass.Length;i++){
            float t=12f+i*1.18f;
            Note(t,bass[i],2,.22f);Note(t,bass[i]+7,1.9f,.12f);Note(t+.59f,bass[i]+12,.45f,.095f);
        }
        Note(12.25f,29,2.5f,.26f);
        for(int i=0;i<9;i++)Note(17.7f+i*.07f,74+i*3,1.4f,.1f,true);
        Note(17.75f,26,2.4f,.26f);Note(20.2f,28,2.4f,.2f);
        // The idea: the morning tune returns, faster and higher.
        for(int i=0;i<18;i++)Note(24.6f+i*(.27f-i*.006f),morning[i%12]+(i>=8?12:0),1.5f,.1f,true);
        Note(24.6f,50,3.4f,.18f);Note(26,57,3,.13f);Note(27.6f,62,1.9f,.17f);Note(27.7f,86,1.8f,.1f,true);
        for(int i=0;i<a.Length;i++)a[i]=Mathf.Clamp(a[i],-.94f,.94f)*.62f;
        var clip=AudioClip.Create("해뜰 마을의 아침",a.Length,1,rate,false);
        clip.SetData(a,0);return clip;
    }
    static float Ease(float t,float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    static void Veil(string color,float alpha){
        if(alpha<=0)return;
        var r=ScreenRect;
        Box(r.x,r.y,r.width,r.height,color+Mathf.RoundToInt(255*Mathf.Clamp01(alpha)).ToString("X2"));
    }
    static void Spark(float x,float y,float s,string color){
        Box(x-s,y-1,s*2,2,color);Box(x-1,y-s,2,s*2,color);
    }
    static Texture2D relicSheet,relicRing;
    static readonly int[] sandHeight={0,0,1,2,3,4,5,6,7,9,10};
    // The heirloom (Tools/make_relic.py). Sand is the share in the lower glass as drawn upright, so it
    // stays with the glass when that turns over.
    static void Relic(float x,float y,float size,float t,float angle,float sand){
        if(size<=.02f)return;
        if(!relicSheet)relicSheet=Resources.Load<Texture2D>("HeroUI/RelicSheet");
        if(!relicRing)relicRing=Resources.Load<Texture2D>("HeroUI/RelicRing");
        var old=GUI.matrix;
        var place=old*Matrix4x4.TRS(new Vector3(x,y),Quaternion.identity,new Vector3(size,size,1));
        GUI.matrix=place*Matrix4x4.Rotate(Quaternion.Euler(0,0,t*20));
        GUI.DrawTexture(new Rect(-52,-52,104,104),relicRing);
        // Nearly upright draws square to the screen so the dots stay crisp.
        float near=Mathf.Round(angle/180)*180;
        if(Mathf.Abs(angle-near)<1)angle=near;
        const float dot=1.4f;
        GUI.matrix=place*Matrix4x4.Rotate(Quaternion.Euler(0,0,angle))*Matrix4x4.Scale(new Vector3(dot,dot,1));
        int frame=Mathf.Clamp(Mathf.RoundToInt(sand*10),0,10);
        GUI.DrawTextureWithTexCoords(new Rect(-27.5f,-29.5f,55,59),relicSheet,new Rect(frame/11f,0,1/11f,1));
        if(sand>.01f && sand<.99f){
            // The stream falls toward whichever glass is lower now.
            int down=Mathf.Cos(angle*Mathf.Deg2Rad)>=0?1:-1,end=15-sandHeight[down>0?frame:10-frame];
            for(int i=3;i<=end;i++)Box(-.5f,down*i-.5f,1,1,(i+(int)(t*24))%4==0?"FFFBD8":"FFBE45");
        }
        // A glint crosses the upper stone now and then.
        float shine=Mathf.Repeat(t*.45f,1)*5;
        if(shine<1)Spark(1.5f,-22.5f,1+4*Mathf.Sin(shine*Mathf.PI),"FFFFFFD0");
        GUI.matrix=old;
    }
    // Piecewise camera: each shot eases from one framing to the next, and cuts jump.
    static float Track(float t,params float[] keys){
        for(int i=2;i<keys.Length;i+=2)if(t<keys[i])return Mathf.Lerp(keys[i-1],keys[i+1],Ease(t,keys[i-2],keys[i]));
        return keys[keys.Length-1];
    }
    void DrawFilm(float t,bool controls){
        if(Event.current.type!=EventType.Repaint)return;
        var old=GUI.matrix;var r=ScreenRect;
        // Beats: 8.8 the bell stops, 12.3 he lands, 17.7 the hourglass answers, 23.2 he leaves, 26.2 it spins.
        float gloom=Ease(t,8.8f,11.6f)*(1-.62f*Ease(t,23f,25f)),fall=Ease(t,11.5f,12.5f),vanish=Ease(t,23.1f,24.3f);
        float impact=Mathf.Max(0,1-Mathf.Abs(t-12.52f)*2.3f)+.8f*Mathf.Max(0,1-Mathf.Abs(t-17.75f)*2.6f);
        float burst=Mathf.Clamp01((t-17.7f)/1.1f);
        const float hx1=505;
        float zoom=t<4.5f?1.04f+.34f*Ease(t,0,4.5f):t<8.8f?3.1f+.12f*(t-4.5f):t<12.3f?Track(t,8.8f,2.5f,11.4f,1.62f,12.3f,1.6f):t<16.6f?1.96f+.05f*(t-12.3f):t<19.8f?2.1f-.06f*(t-16.6f):t<24.4f?1.9f+.04f*(t-19.8f):2.5f+.5f*Ease(t,24.4f,28);
        float cx=t<4.5f?Mathf.Lerp(360,520,Ease(t,0,4.5f)):t<8.8f?hx1:t<12.3f?545:t<16.6f?612:t<19.8f?572:t<24.4f?600:hx1;
        float cy=t<4.5f?Mathf.Lerp(228,278,Ease(t,0,4.5f)):t<8.8f?250:t<12.3f?252:t<16.6f?230:t<19.8f?252:t<24.4f?230:246;
        GUI.matrix=old*Matrix4x4.TRS(new Vector3(480-cx*zoom+impact*8*Mathf.Sin(t*63),292-cy*zoom+impact*7*Mathf.Cos(t*48),0),Quaternion.identity,new Vector3(zoom,zoom,1));
        var scene=GUI.matrix;
        DrawLiving(new Rect(-618,-456,2196,1516),MapImage("Kingdom"),new Rect(0,0,1,1));
        foreach(var h in Current.houses){
            var tex=Get(h.key);
            float px=-618+h.x*2196f/2840,py=-456+h.y*1516f/2048,high=Mathf.Round(tex.height*.74f),wide=Mathf.Round(high*tex.width/tex.height);
            var area=new Rect(Mathf.Round(px-wide/2),Mathf.Round(py-high/2),wide,high);
            GUI.DrawTexture(area,h.key=="Mill"?MillImage():tex);
            if(h.key=="Mill")DrawSails(area);
        }
        // Neighbours stroll in the morning and run when the sky darkens.
        float flee=Ease(t,11.8f,14.2f);
        for(int i=0;i<4;i++){
            float[] at={330,318,610,322,700,300,405,352};
            float dirx=i==0 || i==3?-1:1,x=at[i*2]+(t<8.8f?18*Mathf.Sin(t*.7f+i*2):0)+dirx*flee*420,y=at[i*2+1];
            bool running=flee>0 && flee<1;
            Center("Shadow",x,y+22,13);
            DrawVillager(Around(x,y-6,62),i,running?new Vector2(dirx,0):t>8.8f?Vector2.up:new Vector2(Mathf.Cos(t*.7f+i*2),0),running || t<8.8f?WalkPose(t*(running?1.6f:.7f)):IdlePose(t+i));
        }
        GUI.matrix=old;
        Veil("FFB950",.1f*(1-gloom));Veil("1C0E37",.66f*gloom);
        GUI.matrix=scene;
        if(t>11.4f && vanish<1){
            float y=233-300*(1-fall)-vanish*260+4*Mathf.Sin(t*3),push=34*Ease(t,17.7f,18.2f);
            Center("Shadow",649+push,319,20+fall*14);
            for(int i=0;i<40;i++){
                float k=Mathf.Repeat(t*.65f+i*.79f,1);
                Box(649+push+(36+70*k)*Mathf.Sin(i*33+t),320-180*k,3,4,i%2==0?"FF6174":"DB84FF");
            }
            bool reach=t>=13.2f && t<17.7f;
            var king=Get(reach?"DemonKingAttack":"DemonKing");
            float kw=182f*king.width/king.height;
            Breathe(new Rect(Mathf.Round(649+push-kw/2),Mathf.Round(y-91),kw,182),king,182f*2/king.height,Mathf.Repeat(t*.8f,1)<.5f);
        }
        float walk=Ease(t,.9f,4.3f);
        float hx=Mathf.Lerp(267,hx1,walk),hy=338-63*Ease(walk,.72f,1);
        bool moving=walk>0 && walk<1;
        Vector2 look=moving?Vector2.right:t<8.8f?Vector2.down:t<24.4f?Vector2.right:Vector2.down;
        // The last shot shows what the idea means: ten years pass over his face.
        float spin=Ease(t,26.1f,28.3f);
        int age=Rules.startAge+Mathf.FloorToInt(10*spin+.01f);
        Center("Shadow",hx,hy+34,16);
        DrawHero(Around(hx,hy,74),AgeLook(age),look,moving?WalkPose(t):IdlePose(t));
        // The hourglass: in his hands, trembling, blazing, then turning by itself.
        if(t>4.7f){
            float shown=Ease(t,4.7f,5.5f),lift=t>=24.4f?1:Ease(t,16.7f,17.7f);
            float shiver=t>8.8f && t<17.7f?Mathf.Round(2.2f*Mathf.Sin(t*55)*Ease(t,9f,11f)):0;
            float x=hx+(t<8.8f || t>=24.4f?0:18)+shiver*.5f,y=hy-52-lift*12+2*Mathf.Sin(t*3);
            bool alarm=t>9f && t<17.7f;
            float glow=alarm?.5f+.5f*Mathf.Sin(t*11):.4f;
            for(int i=0;i<12;i++){
                float a=i*2.4f+t*(alarm?3.4f:.8f),d=20+Mathf.Repeat(i*13+t*(alarm?-26:9),20);
                Spark(x+Mathf.Cos(a)*d,y+Mathf.Sin(a)*d,1+i%2+glow,alarm && i%2==0?"FF7A6A":i%2==0?"8EFEFF":"FFDA71");
            }
            // It will not run for him at first. He turns it over and nothing falls.
            float angle=t<8.8f?360*Ease(t,6.2f,7.3f):spin*180*10;
            Relic(x,y,(.42f+.08f*lift)*shown,t,angle,t<26.1f?0:Mathf.PingPong(spin*10,1));
            if(burst>0 && burst<1)for(int i=0;i<48;i++){
                float a=i*Mathf.PI/24,d=16+burst*190;
                Spark(x+Mathf.Cos(a)*d,y+Mathf.Sin(a)*d*.8f,5*(1-burst)+1,i%2==0?"FFFBD0":"8EFEFF");
            }
        }
        GUI.matrix=old;
        for(int i=0;i<26;i++){
            float x=Mathf.Repeat(i*187+t*(29+i%6*12),1150)-95;
            float y=Mathf.Repeat(i*39+t*22+9*Mathf.Sin(t+i),600);
            Box(x,y,3+i%4,3,gloom<.4f?"FFEB9BB5":"EF88AD9F");
        }
        Veil("EBD3FF",Mathf.Max(0,1-Mathf.Abs(t-12.5f)*6)*.45f);
        Veil("FFF3D2",Mathf.Max(0,1-Mathf.Abs(t-17.75f)*4)*.5f);
        Veil("090813",1-Ease(t,0,.62f)+Ease(t,shotEnds[LastShot-1]-.7f,shotEnds[LastShot-1]));
        Box(r.x,r.y,r.width,66-r.y,"090813");Box(r.x,489,r.width,r.yMax-489,"090813");
        if(t<4.1f)CenterText(480,34,"해 뜰   마 을",20,"FFEDB4");
        if(spin>0){CenterText(480,36,age+"세",30,"FFCB72");}
        if(controls)Label(756,22,"J   다음     K   건너뛰기",13,"CBBCD2");
        if(t>.35f && t<shotEnds[LastShot-1]-.35f){
            CenterText(480,514,shot==0?"프롤로그":IntroSpeaker,16,IntroSpeaker=="마왕"?"FF929E":"FFCB72");
            CenterText(480,551,IntroHint,22,"FFF5E0");
        }
    }
}
