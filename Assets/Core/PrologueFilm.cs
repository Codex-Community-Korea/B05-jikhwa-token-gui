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
        float[] a=new float[21*rate];
        void Note(float start,int pitch,float duration,float volume,bool bell=false){
            float hz=440*Mathf.Pow(2,(pitch-69)/12f);
            int first=(int)(start*rate);
            for(int j=0;j<duration*rate && first+j<a.Length;j++){
                float t=j/(float)rate,u=t/duration,phase=2*Mathf.PI*hz*t;
                float v=Mathf.Sin(phase)+.29f*Mathf.Sin(phase*(bell?2.73f:2.005f))+.13f*Mathf.Sin(phase*3.01f);
                a[first+j]+=volume*Mathf.Min(1,t*(bell?200:24))*(1-u)*(1-u)*v;
            }
        }
        int[] morning={62,69,74,76,78,76,74,69,66,69,74,78};
        for(int i=0;i<morning.Length;i++)Note(.1f+i*.265f,morning[i],1.05f,.12f);
        Note(.16f,50,3.3f,.17f);Note(.3f,86,2,.11f,true);Note(2.2f,81,1.2f,.1f,true);
        int[] bass={38,34,31,33,38,37,34,33};
        for(int i=0;i<bass.Length;i++){
            float t=3.75f+i*1.1f;
            Note(t,bass[i],2,.22f);Note(t,bass[i]+7,1.9f,.12f);
            Note(t+.55f,bass[i]+12,.45f,.095f);
        }
        Note(4.85f,29,2.5f,.26f);Note(8.05f,26,2.4f,.26f);
        for(int i=0;i<7;i++)Note(12.6f+i*.44f,62+new[]{0,4,7,12,11,7,14}[i],1.1f,.14f);
        for(int i=0;i<14;i++)Note(15.95f+i*.24f,new[]{74,81,86,90,93,90,86}[i%7],1.85f,.092f,true);
        Note(17.5f,50,3.45f,.18f);Note(18,57,2.95f,.12f);Note(19,74,2,.16f);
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
    static void Relic(float x,float y,float size,float t){
        var old=GUI.matrix;
        GUI.matrix=old*Matrix4x4.TRS(new Vector3(x,y),Quaternion.Euler(0,0,6*Mathf.Sin(t*2)),new Vector3(size,size,1));
        for(int i=0;i<36;i++){
            float u=i*Mathf.PI/18+t*.4f;
            float r=i%3==0?51:48;
            Box(Mathf.Round(Mathf.Cos(u)*r)-1,Mathf.Round(Mathf.Sin(u)*r)-1,3,3,"FFDF85");
        }
        for(int i=-15;i<=15;i++){
            float w=3+Mathf.Floor(Mathf.Abs(i)*.8f);
            Box(-w-2,i*2,2*w+4,2,"231B34");Box(-w,i*2,2*w,2,"7CE6DE");Box(-w+2,i*2,2*w-4,2,"274660");
            if(i<0 && i>-10 || i>10)Box(-w+3,i*2,2*w-6,2,i==-9 || i==11?"FFFBB4":"F9AD37");
        }
        Box(-1,0,2,23,"FFDF66");
        foreach(int side in new[]{-1,1}){
            Box(-21,side*32-4,42,9,"251827");Box(-19,side*32-2,38,6,"A75530");Box(-19,side*32-3,38,3,"FFDF81");
            Box(side*18-1,-29,3,58,"E99A42");
        }
        GUI.matrix=old;
    }
    void DrawFilm(float t,bool controls){
        if(Event.current.type!=EventType.Repaint)return;
        var old=GUI.matrix;var r=ScreenRect;
        float fall=Ease(t,3.55f,4.92f), vanish=Ease(t,15.4f,16.6f);
        float impact=Mathf.Max(0,1-Mathf.Abs(t-4.94f)*2.3f);
        float zoom=t<4.5f?1.04f+.34f*Ease(t,0,4.5f):t<8?1.58f+.12f*(t-4.5f):t<12.5f?1.96f+.046f*(t-8):t<16?3.92f-.18f*(t-12.5f):1.65f+.3f*Ease(t,16,21);
        float cx=t<4.5f?Mathf.Lerp(360,540,Ease(t,0,4.5f)):t<8?569:t<12.5f?602:t<16?491:555;
        float cy=t<4.5f?Mathf.Lerp(228,278,Ease(t,0,4.5f)):t<8?254:t<12.5f?228:t<16?275:278;
        GUI.matrix=old*Matrix4x4.TRS(new Vector3(480-cx*zoom+impact*8*Mathf.Sin(t*63),292-cy*zoom+impact*7*Mathf.Cos(t*48),0),Quaternion.identity,new Vector3(zoom,zoom,1));
        var scene=GUI.matrix;
        Draw("Kingdom",-618,-456,2196,1516);
        foreach(var h in Current.houses){
            var tex=Get(h.key);Center(h.key,-618+h.x*2196f/2840,-456+h.y*1516f/2048,Mathf.Round(tex.height*.74f));
        }
        float flee=Ease(t,3.2f,5);
        Center("NpcChild",213-flee*230,248+2*Mathf.Sin(t*12),48,true);
        Center("NpcBlacksmith",755+flee*200,283,58);
        GUI.matrix=old;
        Veil("FFB950",.11f*(1-fall));Veil("1C0E37",(.2f*Ease(t,3,4)+.51f*fall)*(1-.48f*vanish));
        GUI.matrix=scene;
        if(t>3.1f && (t<12.5f || t>=16f && t<16.6f)){
            float y=233-300*(1-fall)-vanish*250+4*Mathf.Sin(t*3);
            Center("Shadow",649,319,20+fall*14);
            for(int i=0;i<40;i++){
                float k=Mathf.Repeat(t*.65f+i*.79f,1);
                float x=649+(36+70*k)*Mathf.Sin(i*33+t);
                Box(x,320-180*k,3,4,i%2==0?"FF6174":"DB84FF");
            }
            Center(t>=8 && t<11.6f?"DemonKingAttack":"DemonKing",649,y,182);
        }
        float walk=Ease(t,1.1f,5.45f);
        float hx=Mathf.Lerp(267,505,walk)+34*Ease(t,16.8f,18.8f);
        bool moving=walk>0 && walk<1 || t>16.8f && t<18.8f;
        float hy=338-63*Ease(walk,.72f,1);
        Center("Shadow",hx,hy+34,16);
        Center(moving?steps[(int)(t*9)%4]:"Hero",hx,hy+(moving?Mathf.Sin(t*17)*2:0),74);
        GUI.matrix=old;
        if(t>15.8f){
            float u=Ease(t,15.8f,17),v=Ease(t,17.5f,19.5f);
            Veil("091328",v*.86f);
            float x=Mathf.Lerp(650,480,v),y=Mathf.Lerp(122+u*150,269,v)+Mathf.Sin(t*3)*5;
            for(int i=0;i<26;i++){
                float a=i*2.4f+t*.62f,dist=60+Mathf.Repeat(i*61-t*39,191);
                Spark(x+Mathf.Cos(a)*dist,y+Mathf.Sin(a)*dist,2+i%5,i%2==0?"8EFEFF":"FFDA71");
            }
            Relic(x,y,u*(.86f+v*1.38f),t);
        }
        for(int i=0;i<26 && t<15.8f;i++){
            float x=Mathf.Repeat(i*187+t*(29+i%6*12),1150)-95;
            float y=Mathf.Repeat(i*39+t*22+9*Mathf.Sin(t+i),600);
            Box(x,y,3+i%4,3,t<3.7f?"FFEB9BB5":"EF88AD9F");
        }
        Veil("EBD3FF",Mathf.Max(0,1-Mathf.Abs(t-4.93f)*7)*.56f);
        Veil("090813",1-Ease(t,0,.62f)+Ease(t,20.32f,21));
        Box(r.x,r.y,r.width,66-r.y,"090813");Box(r.x,489,r.width,r.yMax-489,"090813");
        if(t<4.1f){
            CenterText(480,34,"해 뜰   마 을",20,"FFEDB4");
        }
        if(controls)Label(756,22,"Enter   다음     Esc   건너뛰기",13,"CBBCD2");
        if(t>.35f && t<20.65f){
            CenterText(480,514,shot==0?"프롤로그":IntroSpeaker,16,shot==2?"FF929E":"FFCB72");
            CenterText(480,551,IntroHint.Replace("   [Enter]",""),22,"FFF5E0");
        }
    }
}
