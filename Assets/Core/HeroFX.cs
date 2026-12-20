using UnityEngine;

public static class HeroFX {
    public enum Kind { Impact, Slash, Arrow, Flame, Fast, Slow, Roll, Vanish, Heal, PowerUp, Boss }
    static readonly Texture2D[] sheets=new Texture2D[System.Enum.GetValues(typeof(Kind)).Length];
    public static void Draw(Kind kind,Vector2 center,float size,int frame,float angle=0){
        if(Event.current.type!=EventType.Repaint) return;
        int index=(int)kind;
        var sheet=sheets[index];
        if(!sheet){
            sheet=Resources.Load<Texture2D>("HeroFX/"+kind);
            if(!sheet) return;
            sheet.filterMode=FilterMode.Point;
            sheets[index]=sheet;
        }
        var old=GUI.matrix;
        if(angle!=0) GameClock.RotateLocal(angle,center);
        GUI.DrawTextureWithTexCoords(new Rect(center.x-size*.5f,center.y-size*.5f,size,size),
            sheet,new Rect((frame&7)*.125f,0,.125f,1),true);
        GUI.matrix=old;
    }
}
