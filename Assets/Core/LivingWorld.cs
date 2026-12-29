using UnityEngine;

// Small movement around the hero: wind and water on the maps, smoke, sails, people and animals.
public sealed partial class GameClock {
    static Material living;
    static readonly int lifeId=Shader.PropertyToID("_Life"),seasonId=Shader.PropertyToID("_Season"),
        openId=Shader.PropertyToID("_Open"),hearthId=Shader.PropertyToID("_Hearth");
    void DrawLiving(Rect area,Texture tex,Rect uv,bool moving=true,bool indoors=false){
        if(Event.current.type!=EventType.Repaint)return;
        if(moving && !living){
            var shader=Resources.Load<Shader>("LivingField");
            if(shader && shader.isSupported)living=new Material(shader);
        }
        if(!moving || !living){GUI.DrawTextureWithTexCoords(area,tex,uv);return;}
        living.SetFloat(lifeId,Mathf.Repeat(life,3600));
        living.SetFloat(seasonId,Season);
        living.SetFloat(openId,indoors?0:1);
        living.SetFloat(hearthId,indoors?1:0);
        Graphics.DrawTexture(area,tex,uv,0,0,0,0,living);
    }
    bool OnScreen(float x,float y,float margin){
        var v=ScreenRect;var s=Scroll;
        return x>v.x+s.x-margin && x<v.xMax+s.x+margin && y>v.y+s.y-margin && y<v.yMax+s.y+margin;
    }

    // ---- Windmill and chimneys --------------------------------------------------------------
    static Texture2D millTower,millSails;
    static Texture2D MillArt(string name){
        if(name=="MillTower")return millTower?millTower:millTower=Resources.Load<Texture2D>("HeroUI/MillTower");
        return millSails?millSails:millSails=Resources.Load<Texture2D>("HeroUI/MillSails");
    }
    Texture MillImage()=>landscapes.TryGetValue("MillTower",out var snowy)?snowy:MillArt("MillTower");
    void DrawSails(Rect area){
        // Four equal sails repeat every quarter turn, so six drawings cover the circle.
        GUI.DrawTextureWithTexCoords(area,MillArt("MillSails"),new Rect((int)(life*5)%6/6f,0,1/6f,1));
    }
    static Vector2 Chimney(string key)=>key switch {
        "Forge"=>new Vector2(.23f,.02f),"Market"=>new Vector2(.7f,.02f),"Home01"=>new Vector2(.74f,.02f),"Home02"=>new Vector2(.26f,.02f),
        "Home03"=>new Vector2(.78f,.02f),"Home04"=>new Vector2(.72f,.02f),"Home05"=>new Vector2(.8f,.04f),"Home06"=>new Vector2(.75f,.03f),
        "Home07"=>new Vector2(.8f,.22f),"Home09"=>new Vector2(.77f,.03f),"Home10"=>new Vector2(.73f,.01f),"Home11"=>new Vector2(.64f,.19f),
        "Home13"=>new Vector2(.72f,.02f),"Home14"=>new Vector2(.68f,.02f),"Home15"=>new Vector2(.75f,.04f),"Home16"=>new Vector2(.79f,.22f),
        "Home18"=>new Vector2(.25f,.11f),"Home19"=>new Vector2(.72f,.02f),"Home21"=>new Vector2(.67f,.02f),"Home22"=>new Vector2(.77f,.05f),
        "Home23"=>new Vector2(.73f,.04f),_=>Vector2.zero};
    void ChimneySmoke(string key,float left,float top,float w,float h){
        var at=Chimney(key);
        if(at==Vector2.zero || key=="Forge" && ForgeClosed)return;
        float x=left+at.x*w,y=top+at.y*h;
        if(!OnScreen(x,y,90))return;
        // Every other cottage is out in warm months. All of them keep warm in winter.
        int seed=key[key.Length-1]+key[key.Length-2]*3;
        if(key!="Forge" && Season!=3 && seed%2==0)return;
        for(int i=0;i<6;i++){
            float t=Mathf.Repeat(life*.21f+i/6f+seed*.13f,1);
            float size=5+Mathf.Floor(t*5)*2.4f;
            float px=x+t*t*30+Mathf.Sin(t*6+i+seed)*4,py=y-t*62;
            Puff(px,py,size,"F2EAF0",.5f*(1-t)*Mathf.Min(1,t*9));
        }
        if(key=="Forge")for(int i=0;i<4;i++){
            float t=Mathf.Repeat(life*.8f+i*.27f,1);
            Box(Mathf.Round(x+Mathf.Sin(i*9+t*7)*7),Mathf.Round(y-t*34),3,3,t<.5f?"FFD070":"FF8646B0");
        }
    }
    static readonly string[] fades={"14","28","3C","50","64","78","8C","A0","B4","C8","DC","F0"};
    // Fixed steps of opacity keep the shared colour table small.
    static string Faded(string color,float alpha)=>color+fades[Mathf.Clamp((int)(alpha*12),0,11)];
    static void Puff(float x,float y,float size,string color,float alpha){
        if(alpha<=.02f)return;
        string ink=Faded(color,alpha);
        x=Mathf.Round(x);y=Mathf.Round(y);size=Mathf.Round(size);
        float edge=Mathf.Max(2,Mathf.Round(size*.22f));
        Box(x-size/2+edge,y-size/2,size-edge*2,size,ink);
        Box(x-size/2,y-size/2+edge,edge,size-edge*2,ink);Box(x+size/2-edge,y-size/2+edge,edge,size-edge*2,ink);
    }

    // ---- Townspeople on the roads ------------------------------------------------------------
    static Vector2 OnMap(float px,float py)=>new Vector2(-618+px*2196/1420,-456+py*1516/1024);
    static readonly Vector2[][] strolls={
        new[]{OnMap(120,512),OnMap(330,506),OnMap(500,488),OnMap(585,498)},
        new[]{OnMap(676,566),OnMap(700,640),OnMap(688,730),OnMap(690,880)},
        new[]{OnMap(735,490),OnMap(860,478),OnMap(960,506),OnMap(1090,508)},
        new[]{OnMap(548,430),OnMap(548,330),OnMap(620,284)},
        new[]{OnMap(345,560),OnMap(345,660),OnMap(470,722),OnMap(620,712)}};
    static readonly string[,] greetings={
        {"좋은 아침!","오늘도 수련이야?","따끈한 빵 먹고 가!","날이 참 좋네."},
        {"오랜만이네, 용사님!","많이 듬직해졌어.","마을은 우리가 지킬게.","벌써 그렇게 됐나?"},
        {"용사님, 무릎은 괜찮아요?","옛날이야기 또 해 주세요!","천천히 다녀오세요.","흰머리도 멋지세요."}};
    void DrawFolk(){
        if(Arena.Room!=1 || Event.current.type!=EventType.Repaint)return;
        for(int i=0;i<strolls.Length;i++){
            var road=strolls[i];
            float total=0;
            for(int k=1;k<road.Length;k++)total+=Vector2.Distance(road[k-1],road[k]);
            const float speed=34,rest=5;
            float leg=total/speed,cycle=2*(leg+rest);
            float t=Mathf.Repeat(folkClock[i]+i*17,cycle);
            bool back=t>=leg+rest;
            if(back)t-=leg+rest;
            bool walking=t<leg;
            float along=Mathf.Clamp(t*speed,0,total);
            if(back)along=total-along;
            Vector2 p=road[0],dir=Vector2.down;
            float left=along;
            for(int k=1;k<road.Length;k++){
                float d=Vector2.Distance(road[k-1],road[k]);
                if(left<=d || k==road.Length-1){
                    p=Vector2.Lerp(road[k-1],road[k],left/d);
                    dir=(road[k]-road[k-1])*(back?-1:1);dir.y=-dir.y;break;
                }
                left-=d;
            }
            if(!OnScreen(p.x,p.y,70))continue;
            var toHero=HeroPoint-p;
            bool greet=toHero.sqrMagnitude<78*78;
            folkStopped[i]=greet;
            if(greet){walking=false;dir=new Vector2(toHero.x,-toHero.y);}
            else if(!walking)dir=Vector2.down;
            WorldArt.Center("Shadow",p.x,p.y+20,13);
            DrawVillager(Around(p.x,p.y-6,62),(i+Decade)%4,dir,walking?WalkPose(life*.8f):IdlePose(life+i*.7f));
            if(greet && speech.Count==0 && !TimeSelecting && lesson==0)Bubble(p.x,p.y-52,greetings[Age>=58?2:Age>=33?1:0,(i+Years)%4]);
        }
    }
    readonly float[] folkClock=new float[5];
    readonly bool[] folkStopped=new bool[5];
    static void Bubble(float x,float y,string text){
        var style=TextStyle(14,TextAnchor.MiddleCenter,false,false);
        int w=Mathf.CeilToInt(style.CalcSize(new GUIContent(text)).x)+22;
        x=Mathf.Round(x);y=Mathf.Round(y);
        Box(x-w/2+3,y-14,w-6,28,"2A2030");Box(x-w/2,y-11,w,22,"2A2030");
        Box(x-w/2+4,y-12,w-8,24,"FFF6E2");Box(x-w/2+2,y-10,w-4,20,"FFF6E2");
        Box(x-5,y+12,10,5,"2A2030");Box(x-3,y+11,6,4,"FFF6E2");
        CenterText(x,y-1,text,14,"45303C");
    }

    // ---- Birds that take off when someone comes near ------------------------------------------
    struct Bird {public Vector2 home;public float away;public int side;}
    readonly Bird[] birds=new Bird[14];
    int birdRoom=-1;
    static readonly Vector2[] townPerch={new Vector2(600,300),new Vector2(420,440),new Vector2(560,610),new Vector2(800,560),new Vector2(300,620),new Vector2(880,650),
        new Vector2(1240,420),new Vector2(1170,650),new Vector2(450,610),new Vector2(620,790),new Vector2(260,760),new Vector2(860,330),new Vector2(490,800),new Vector2(760,650)};
    static readonly Vector2[] woodPerch={new Vector2(.42f,.62f),new Vector2(.55f,.42f),new Vector2(.68f,.27f),new Vector2(.3f,.58f),new Vector2(.5f,.7f),new Vector2(.78f,.3f),new Vector2(.36f,.5f)};
    void StepCritters(float dt){
        for(int i=0;i<folkClock.Length;i++)if(!folkStopped[i])folkClock[i]+=dt;else folkStopped[i]=false;
        int room=Inside || InYard?0:Arena.Room;
        if(room!=birdRoom){
            birdRoom=room;
            for(int i=0;i<birds.Length;i++){
                Vector2 p=Vector2.zero;
                if(room==1)p=OnMap(townPerch[i].x,townPerch[i].y);
                else if((room==2 || room==4) && i<woodPerch.Length){
                    var lim=FieldLimit(room);
                    p=new Vector2(480+(woodPerch[i].x-.5f)*(lim.x*100+96),300+(woodPerch[i].y-.5f)*(lim.y*100+66));
                    if(room==4)p.y=300+(.62f+i*.02f-.5f)*(lim.y*100+66);
                }
                birds[i]=new Bird{home=p,away=0,side=i%2*2-1};
            }
        }
        if(room!=1 && room!=2 && room!=4)return;
        for(int i=0;i<birds.Length;i++){
            if(birds[i].home==Vector2.zero)continue;
            if(birds[i].away>0){
                birds[i].away+=dt;
                if(birds[i].away>14 && (HeroPoint-birds[i].home).sqrMagnitude>260*260)birds[i].away=0;
            }else if((HeroPoint-birds[i].home).sqrMagnitude<92*92){
                birds[i].away=.01f;birds[i].side=HeroPoint.x<birds[i].home.x?1:-1;
            }
        }
    }
    void DrawBirds(){
        for(int i=0;i<birds.Length;i++){
            var b=birds[i];
            if(b.home==Vector2.zero || b.away>4)continue;
            float x=b.home.x,y=b.home.y;
            string body=i%3==0?"8FA6D8":i%3==1?"D7A777":"E9E3EC",dark=i%3==0?"5B6CA6":i%3==1?"9A6A4C":"A79CB4";
            int s=b.side;
            if(b.away>0){
                float t=b.away;
                x+=s*(60*t+45*t*t);y-=70*t+34*t*t;
                if(!OnScreen(x,y,30))continue;
                bool up=(int)(t*14)%2==0;
                Box(x-5,y-2,10,5,body);Box(x+s*4-1,y-4,4,4,body);Box(x+s*8-1,y-3,3,2,"F2A541");
                Box(x-3,up?y-9:y+2,6,7,dark);
                continue;
            }
            if(!OnScreen(x,y,30))continue;
            // Hop, look around and peck on independent beats.
            float beat=Mathf.Repeat(life*.9f+i*1.7f,5);
            float hop=beat<.5f?Mathf.Round(5*Mathf.Sin(beat*2*Mathf.PI)):0;
            bool peck=beat>2 && beat<3.2f && (int)(beat*7)%2==0;
            if(hop<0)hop=0;
            Box(x-5,y+7,11,3,"1B203050");
            Box(x-6,y-3-hop,11,8,"2A2030");Box(x-5,y-2-hop,9,6,body);Box(x-s*6-2,y-2-hop,5,3,dark);
            float hx=x+s*4,hy=y-7-hop+(peck?7:0);
            Box(hx-4,hy-1,8,8,"2A2030");Box(hx-3,hy,6,6,body);Box(hx+s*2-1,hy+1,2,2,"2A2030");Box(hx+s*5-1,hy+2,3,2,"F2A541");
            Box(x-2,y+4-hop,2,4,"C98438");Box(x+2,y+4-hop,2,4,"C98438");
        }
    }

    // ---- In front of the hero ----------------------------------------------------------------
    void DrawLifeAbove(){
        if(Event.current.type!=EventType.Repaint)return;
        int room=Arena.Room;
        var v=ScreenRect;var s=Scroll;
        if(Inside || InYard){
            for(int i=0;i<16;i++){
                float t=life*(.05f+i%5*.012f)+i*.37f;
                float x=110+Mathf.Repeat(i*151+Mathf.Sin(t*5+i)*30,740),y=(InYard?385:85)+Mathf.Repeat(i*67-t*60,430);
                Box(Mathf.Round(x),Mathf.Round(y),2,2,Faded("FFE9B0",.25f+.35f*Mathf.Abs(Mathf.Sin(t*7))));
            }
            return;
        }
        if(room==1 || room==2 || room==4)DrawBirds();
        if(room==1){DrawFountain();}
        bool green=room==1 || room==2 || room==4;
        if(green && Season<2)for(int i=0;i<(room==1?22:14);i++){
            // Butterflies keep to their own patch and drift around it.
            var lim=Limits;
            float ox=480+(Hash(i*3+room)-.5f)*(lim.x*100),oy=300+(Hash(i*7+room*5)-.5f)*(lim.y*100);
            float t=life*.55f+i*2.4f;
            float x=ox+Mathf.Sin(t)*56+Mathf.Sin(t*2.7f+i)*18,y=oy+Mathf.Cos(t*.8f)*34+Mathf.Sin(t*6)*5;
            if(!OnScreen(x,y,20))continue;
            bool open=(int)(life*9+i)%2==0;
            string wing=i%4==0?"FFF4F8":i%4==1?"FFC94F":i%4==2?"9FD8FF":"FFA3C4";
            x=Mathf.Round(x);y=Mathf.Round(y);
            int w=open?5:2;
            Box(x-w-1,y-4,w,5,wing);Box(x+2,y-4,w,5,wing);
            if(open){Box(x-4,y+1,3,3,wing);Box(x+2,y+1,3,3,wing);}
            Box(x-1,y-4,2,8,"3A2838");
        }
        if(green && Season==1)for(int i=0;i<18;i++){
            float t=life*.4f+i*1.9f;
            float x=v.x+s.x+Mathf.Repeat(Hash(i+40)*v.width*2-s.x*.9f+Mathf.Sin(t)*40,v.width),y=v.y+s.y+Mathf.Repeat(Hash(i+80)*v.height*2-s.y*.9f+Mathf.Sin(t*1.4f)*26,v.height);
            float glow=Mathf.Max(0,Mathf.Sin(t*2.2f));
            if(glow<.2f)continue;
            Puff(x,y,11,"FFF08A",glow*.22f);Box(Mathf.Round(x)-1,Mathf.Round(y)-1,3,3,Faded("FFFBC4",glow));
        }
        if(room==3 || room==6 || room==5){
            // Warm sparks indoors and at the roost, ash on the ramparts.
            for(int i=0;i<26;i++){
                float t=Mathf.Repeat(life*(.09f+i%6*.02f)+Hash(i),1);
                float x=v.x+s.x+Mathf.Repeat(Hash(i+7)*v.width*2-s.x+Mathf.Sin(t*9+i)*22,v.width),y=v.yMax+s.y-t*v.height*1.05f;
                Box(Mathf.Round(x),Mathf.Round(y),i%3+2,i%3+2,Faded(room==3?"C9B7DA":"FFA552",Mathf.Sin(t*Mathf.PI)*.75f));
            }
        }
    }
    static float Hash(int n){n=(n<<13)^n;return ((n*(n*n*15731+789221)+1376312589)&0x7fffffff)/2147483647f;}
    void DrawFountain(){
        const float x=-618+1311*2196f/2840,y=-456+990*1516f/2048;
        if(!OnScreen(x,y,80))return;
        if(Season==3){
            for(int i=0;i<5;i++)if(Mathf.Repeat(life*.6f+i*.21f,1)<.16f)Spark(x-28+i*14,y-10+i%2*13,4,"F4FFFF");
            return;
        }
        for(int i=0;i<18;i++){
            float t=Mathf.Repeat(life*1.15f+i*.137f,1);
            int side=i%2*2-1;
            float px=x+side*(4+t*(13+i%4*3)),py=y-34-11*Mathf.Sin(Mathf.Min(1,t*2)*Mathf.PI*.5f)+58*t*t;
            Box(Mathf.Round(px),Mathf.Round(py),3,t<.35f?3:5,i%3==0?"FFFFFF":"C4F4FF");
        }
        for(int i=0;i<4;i++){
            float t=Mathf.Repeat(life*.9f+i*.25f,1);
            float w=6+t*18,px=x+(i%2*2-1)*19;
            Box(Mathf.Round(px-w/2),y+15+i%3*2,w,2,Faded("E4FCFF",.8f*(1-t)));
        }
    }
}
