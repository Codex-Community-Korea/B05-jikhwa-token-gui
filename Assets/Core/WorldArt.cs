using UnityEngine;
using System.Collections.Generic;

// Art only. GameClock and PracticeArena remain the owners of time, saves and hit tests.
public sealed class WorldArt : ScriptableObject {
    [System.Serializable] public struct Place {public string key;public int x,y;}
    public Texture2D[] images;
    public Place[] houses;
    static WorldArt active;
    readonly Dictionary<string,Texture2D> index=new Dictionary<string,Texture2D>();
    public static WorldArt Current {
        get {
            if(!active){
                active=Resources.Load<WorldArt>("HeroWorld");
                active.index.Clear();
                foreach(var image in active.images) active.index.Add(image.name,image);
            }
            return active;
        }
    }
    public static Texture2D Get(string key)=>Current.index[key];
    public static void Draw(string key,float x,float y,float w,float h,bool flip=false){
        var tex=Get(key);
        GUI.DrawTextureWithTexCoords(new Rect(Mathf.Round(x),Mathf.Round(y),w,h),tex,flip?new Rect(1,0,-1,1):new Rect(0,0,1,1));
    }
    public static void Field(string key,float x,float y,float w,float h){
        GUI.DrawTextureWithTexCoords(new Rect(32,94,896,416),Get(key),new Rect(x,1-y-h,w,h));
    }
    public static void Center(string key,float x,float y,float height,bool flip=false){
        var tex=Get(key);float width=Mathf.Round(height*tex.width/tex.height);
        Draw(key,x-width/2,y-height/2,width,height,flip);
    }
    // Seconds of visible world time, set by GameClock.
    public static float Clock;
    // The upper body sinks one dot while the feet stay where they are.
    public static void Breathe(Rect area,Texture tex,float dot,bool down,bool flip=false){
        var uv=flip?new Rect(1,0,-1,1):new Rect(0,0,1,1);
        if(!down){GUI.DrawTextureWithTexCoords(area,tex,uv);return;}
        int rows=Mathf.RoundToInt(area.height/dot),upper=Mathf.RoundToInt(rows*.62f);
        float v=1-(float)upper/rows;
        GUI.DrawTextureWithTexCoords(new Rect(area.x,area.y+(upper+1)*dot,area.width,(rows-upper-1)*dot),tex,new Rect(uv.x,0,uv.width,v-1f/rows));
        GUI.DrawTextureWithTexCoords(new Rect(area.x,area.y+dot,area.width,upper*dot),tex,new Rect(uv.x,v,uv.width,1-v));
    }
    static bool Down(float x,float y,float rate=.75f)=>Mathf.Repeat(Clock*rate+x*.013f+y*.021f,1)<.5f;
    public static void CombatSprite(string key,float x,float y,bool flip=false){
        var tex=Get(key);
        int stride=key=="ForestSlime"?1:2;
        var rect=GameClock.DotRect(new Rect(x,y,0,0),tex.width/stride,tex.height/stride);
        // Ruins and statues do not breathe.
        bool alive=!key.StartsWith("RuinsGolem");
        Breathe(rect,tex,rect.height*stride/tex.height*(key=="ForestSlime"?2:1),alive && Down(Mathf.Round(x/40)*40,0,key=="ForestSlime"?1.25f:.7f),flip);
    }
    public static void Monster(string key,Vector2 p,float height,bool flash,float health,bool flip=false){
        Center("Shadow",p.x,p.y+height*.36f,Mathf.Max(9,height*.19f));
        var previous=GUI.color;
        if(flash) GUI.color=new Color(1,.58f,.55f,.88f);
        if(key=="ForestSlime" || key=="SkeletonArcher" || key=="SkeletonArcherAttack" || key.StartsWith("RuinsGolem"))
            CombatSprite(key,p.x,p.y,flip);
        else{
            var tex=Get(key);float w=Mathf.Round(height*tex.width/tex.height);
            Breathe(new Rect(Mathf.Round(p.x-w/2),Mathf.Round(p.y-height/2),w,height),tex,height*2/tex.height,key!="ForestEgg" && Down(0,0),flip);
        }
        GUI.color=previous;
        float top=p.y-height/2-(key=="ForestSlime"?14:10);
        GameClock.Box(p.x-24,top,48,7,"171527");
        GameClock.Box(p.x-23,top+1,46f*health,5,"FF8064");
    }
}
