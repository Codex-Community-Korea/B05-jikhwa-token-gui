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
    public static void Monster(string key,Vector2 p,float height,bool flash,float health,bool flip=false){
        Center("Shadow",p.x,p.y+height*.36f,Mathf.Max(9,height*.19f));
        var previous=GUI.color;
        if(flash) GUI.color=new Color(1,.58f,.55f,.88f);
        Center(key,p.x,p.y,height,flip);
        GUI.color=previous;
        float top=Mathf.Max(147,p.y-height/2-10);
        GameClock.Box(p.x-24,top,48,7,"171527");
        GameClock.Box(p.x-23,top+1,46f*health,5,"FF8064");
    }
}
