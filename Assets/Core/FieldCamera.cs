using UnityEngine;

public sealed partial class GameClock {
    // Units are the same as combat and save positions. Only the viewport moves.
    public static Vector2 FieldLimit(int room){
        switch(room){
            case 1:return new Vector2(21,14.5f);
            case 2:return new Vector2(18,10);
            case 3:return new Vector2(13,6);
            case 4:return new Vector2(16,9);
            case 5:return new Vector2(14,7.5f);
            default:return new Vector2(8,3.5f);
        }
    }
    public Vector2 Limits=>FieldLimit(Arena.Room);
    public Vector2 Scroll {
        get {
            if(Inside)return Vector2.zero;
            if(InYard)return new Vector2(0,300);
            var lim=Limits;
            float dx=Mathf.Max(0,lim.x-8),dy=Mathf.Max(0,lim.y-3.5f);
            return new Vector2(Mathf.Round(50*Mathf.Clamp(hero.position.x,-dx,dx)),
                Mathf.Round(-50*Mathf.Clamp(hero.position.y,-dy,dy)));
        }
    }
    public bool ArrowPractice {get;private set;}
    public void TogglePractice(){
        if(Arena.Room!=1 || title || Journal || Slots.Open || Ended)return;
        if(!InYard){
            Notify("광장 서쪽 수련장 안에서 T를 누르세요.");return;
        }
        ArrowPractice=!ArrowPractice;
        ArrowX=8.5f;
        Notify(ArrowPractice?"회피 훈련 시작   /   허수아비 아래에서 Space로 화살을 피하세요.    T 종료":"회피 훈련 종료");
    }
    void StopPractice(){ArrowPractice=false;ArrowX=8.5f;}
    internal void BeginField(){
        Vector2 shift=Scroll;

        if(shake>0 && !Ended){
            float t=(float)(shake/.17);
            shift+=new Vector2(Mathf.Sin(t*31),Mathf.Cos(t*24))*(4*t);
        }
        GUI.matrix=GUI.matrix*Matrix4x4.Translate(new Vector3(-shift.x,-shift.y,0));
    }
    internal static void EndField(Matrix4x4 original){
        GUI.matrix=original;
    }
    static void MaskOutside(){
        Box(-4096,-4096,9152,4190,"101D2D");Box(-4096,510,9152,4096,"101D2D");
        Box(-4096,94,4128,416,"101D2D");Box(928,94,4096,416,"101D2D");
    }
    void FieldImage(string key,float u=0,float v=0,float w=1,float h=1){
        var lim=Limits;
        float x=(lim.x-8)*50,y=(lim.y-3.5f)*50;
        GUI.DrawTextureWithTexCoords(new Rect(32-x,94-y,896+2*x,416+2*y),WorldArt.Get(key),new Rect(u,1-v-h,w,h));
    }
    void DrawCompass(){
        if(Inside || InYard || Event.current.type!=EventType.Repaint)return;
        Vector2 lim=Limits;
        Vector2 pos=hero.position;
        float width=lim.x*100+96,height=lim.y*100+66;
        float scale=Mathf.Min(150/width,90/height);
        float w=width*scale,h=height*scale,x=920-w,y=590-h;
        Box(x-4,y-4,w+8,h+8,"0D1020");
        Box(x-2,y-2,w+4,h+4,"C69A62");
        var original=GUI.matrix;
        GUI.matrix=original*Matrix4x4.TRS(new Vector3(x+w/2-480*scale,y+h/2-302*scale,0),Quaternion.identity,new Vector3(scale,scale,1));
        if(Arena.Room==7)Cavern();else WorldField(Arena.Room);
        GUI.matrix=original;
        void Pin(float a,float b,string color,int size){
            float px=x+w/2+a*50*scale,py=y+h/2-(b*50+2)*scale;
            Box(px-size/2-1,py-size/2-1,size+2,size+2,"171527");
            Box(px-size/2,py-size/2,size,size,color);
        }
        if(Arena.Room==1){
            Pin(smith.x,smith.y,"FFCA51",4);Pin(child.x,child.y,"FFCA51",4);
            Pin(banker.x,banker.y,"FFCA51",4);Pin(medic.x,medic.y,"FFCA51",4);
            Pin(HomeDoor.x,HomeDoor.y,"71FFE8",6);
            Pin(HallDoor.x,HallDoor.y,"F08D57",6);
        }
        foreach(var d in Doors) if(d.room==Arena.Room)
            Pin(d.point.x,d.point.y,Locked(d)?"E57779":"FFE1A1",6);
        Pin(pos.x,pos.y,"0B0A16",9);Pin(pos.x,pos.y,"71FFE8",6);
    }
}
