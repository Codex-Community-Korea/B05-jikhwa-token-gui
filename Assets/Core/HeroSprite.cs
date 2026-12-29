using UnityEngine;

// Animated dot characters from HeroUI/HeroSheet and HeroUI/FolkSheet (see Tools/make_hero.py).
// Every row is one age or villager in one view: side, front, back.
public sealed partial class GameClock {
    const int HeroColumns=13,FolkColumns=11,IdleFrames=4,BlinkFrame=4,WalkStart=5,WalkFrames=6,Windup=11,StrikeFrame=12;
    static Texture2D heroSheet,folkSheet;
    // Runs while a scene is on screen, including conversations. Slowed time slows it too.
    float life;
    void StepLife(){
        if(PauseOpen || Journal || Slots.Open)return;
        float dt=Mathf.Min(.1f,Time.captureFramerate>0?Time.deltaTime:Time.unscaledDeltaTime);
        life+=dt*WorldRate;
        WorldArt.Clock=life;
        if(arrived>0)arrived-=dt;
        StepCritters(dt*WorldRate);
    }
    internal static int AgeLook(int age)=>age>=75?3:age>=58?2:age>=38?1:0;
    static int ViewOf(Vector2 look)=>Mathf.Abs(look.x)>=Mathf.Abs(look.y)*.9f?0:look.y<0?1:2;
    // Two slow breaths, then a short blink.
    static int IdlePose(float clock)=>Mathf.Repeat(clock,3.6f)>3.46f?BlinkFrame:(int)(clock*2.6f)%IdleFrames;
    static int WalkPose(float clock)=>WalkStart+(int)(clock*11)%WalkFrames;
    static void SheetCell(Texture2D sheet,int columns,int row,int column,Rect area,bool flip){
        float w=1f/columns,h=40f/sheet.height;
        GUI.DrawTextureWithTexCoords(area,sheet,new Rect(flip?(column+1)*w:column*w,1-(row+1)*h,flip?-w:w,h));
    }
    static void DrawHero(Rect area,int look,Vector2 dir,int pose){
        if(Event.current.type!=EventType.Repaint)return;
        if(!heroSheet)heroSheet=Resources.Load<Texture2D>("HeroUI/HeroSheet");
        int view=ViewOf(dir);
        SheetCell(heroSheet,HeroColumns,look*3+view,pose,area,view==0 && dir.x<0);
    }
    static void DrawVillager(Rect area,int kind,Vector2 dir,int pose){
        if(Event.current.type!=EventType.Repaint)return;
        if(!folkSheet)folkSheet=Resources.Load<Texture2D>("HeroUI/FolkSheet");
        int view=ViewOf(dir);
        SheetCell(folkSheet,FolkColumns,kind*3+view,pose,area,view==0 && dir.x<0);
    }
    static Rect Around(float x,float y,float size)=>new Rect(Mathf.Round(x-size/2),Mathf.Round(y-size/2),size,size);
    void DrawWorldHero(float x,float y){
        var tint=GUI.color;
        if(hurt>0)GUI.color=new Color(1,.56f,.54f,1);
        Vector2 look=slash>0?slashDir:facing;
        int pose=roll>0?0:slash>0?(slash>.145?Windup:StrikeFrame):stepTime>0?WalkPose(stepTime):IdlePose(life);
        var area=roll<=0 && Arena.Room>=2 && Arena.Room<=6?DotRect(new Rect(x-32,y-36,64,64),40,40):Around(x,y-4,64);
        DrawHero(area,AgeLook(Age),look,pose);
        GUI.color=tint;
    }
    bool InBreath(float phase)=>Mathf.Repeat(life*.68f+phase,1)<.5f;
    // Standing people: the upper body sinks one dot onto still legs.
    void Breathing(string key,float x,float y,float height,float phase,bool flip=false){
        var tex=WorldArt.Get(key);
        float dot=height*2/tex.height,width=Mathf.Round(height*tex.width/tex.height);
        BreathingArt(tex,new Rect(Mathf.Round(x-width/2),Mathf.Round(y-height/2),width,height),dot,phase,flip);
    }
    void BreathingArt(Texture tex,Rect area,float dot,float phase,bool flip=false){
        if(Event.current.type==EventType.Repaint)WorldArt.Breathe(area,tex,dot,InBreath(phase),flip);
    }
}
