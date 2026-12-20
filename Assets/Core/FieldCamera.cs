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
            var viewport=ScreenRect;
            float dx=Mathf.Max(0,lim.x-(viewport.width-96)/100f);
            float dy=Mathf.Max(0,lim.y-(viewport.height-66)/100f);
            float north=Mathf.Max(0,lim.y-(viewport.height-108)/100f);
            return new Vector2(Mathf.Round(50*Mathf.Clamp(hero.position.x,-dx,dx)),
                Mathf.Round(-50*Mathf.Clamp(hero.position.y,-dy,north)));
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
    internal static Rect ScreenRect {
        get {
            float scale=Mathf.Min(Screen.width/960f,Screen.height/600f);
            float w=Screen.width/scale,h=Screen.height/scale;
            return new Rect(480-w/2,300-h/2,w,h);
        }
    }
    internal static void ScreenRim(int gap,int thickness,string color){
        Rect v=ScreenRect;
        Box(v.x+gap,v.y+gap,v.width-2*gap,thickness,color);
        Box(v.x+gap,v.yMax-gap-thickness,v.width-2*gap,thickness,color);
        Box(v.x+gap,v.y+gap,thickness,v.height-2*gap,color);
        Box(v.xMax-gap-thickness,v.y+gap,thickness,v.height-2*gap,color);
    }
    // Extend the floor past the old fixed room frame. The playable bounds are unchanged.
    void ExtendRoom(){
        var v=ScreenRect;
        if(InYard || Inside){
            float offset=InYard?300:0;
            Box(v.x,v.y+offset,v.width,v.height,"482D31");
            for(int y=100;y>=v.y-40;y-=34){
                Box(v.x,y+offset-32,v.width,30,"614039");
                Box(v.x,y+offset-31,v.width,3,"815244");
            }
            for(int i=0;i<(int)(v.height/20)+1;i++){
                float y=offset+v.y+100+i*20;
                Box(v.x,y,v.width,18,i%2==0?"7B4937":"6F4134");
                Box(v.x,y,v.width,2,"9F6447");
                for(float x=v.x+(i%2)*58;x<v.xMax;x+=116)Box(x,y,3,18,"422936");
            }
        }else if(Arena.Room==7){
            if(!crystalFloor)crystalFloor=CaveTiles();
            GUI.DrawTexture(v,crystalFloor,ScaleMode.ScaleAndCrop);
            Box(v.x,v.y,v.width,v.height,"151027A6");
        }else if(Arena.Room==6){
            var b=new Rect(v.x-6,v.y-6,v.width+12,v.height+12);
            float w=.48f*b.width/896,h=.396f*b.height/416;
            GUI.DrawTextureWithTexCoords(b,WorldArt.Get("RuinsApproach"),new Rect(.5f-w/2,.432f-h/2,w,h));
            Box(b.x,b.y,b.width,b.height,"25102E94");
        }
    }
    void FieldImage(string key,float u=0,float v=0,float w=1,float h=1){
        var lim=Limits;
        float x=(lim.x-8)*50,y=(lim.y-3.5f)*50;
        var rect=new Rect(32-x,94-y,896+2*x,416+2*y);
        var view=ScreenRect;
        if(!drawingMini && (rect.width<view.width+12 || rect.height<view.height+12 || view.y+Scroll.y<rect.y+6)){
            var outer=new Rect(view.x-6+Scroll.x,view.y-6+Scroll.y,view.width+12,view.height+12);
            // Repeat only the outermost terrain when a very wide display exceeds a small map.
            var tex=WorldArt.Get(key);
            GUI.DrawTextureWithTexCoords(outer,tex,new Rect(u+(outer.x-rect.x)*w/rect.width,1-v-(outer.yMax-rect.y)*h/rect.height,w*outer.width/rect.width,h*outer.height/rect.height));
        }
        GUI.DrawTextureWithTexCoords(rect,WorldArt.Get(key),new Rect(u,1-v-h,w,h));
    }
    bool drawingMini;
    void DrawCompass(){
        if(Inside || InYard || Event.current.type!=EventType.Repaint)return;
        Vector2 lim=Limits;
        Vector2 pos=hero.position;
        float width=lim.x*100+96,height=lim.y*100+66;
        float scale=Mathf.Min(150/width,90/height);
        float w=width*scale,h=height*scale,x=ScreenRect.xMax-18-w,y=ScreenRect.yMax-17-h;
        var player=HeroPoint-Scroll;
        if(player.x>x-36 && player.y>y-34)y=ScreenRect.y+104;
        Box(x-4,y-4,w+8,h+8,"0D1020");
        Box(x-2,y-2,w+4,h+4,"C69A62");
        var original=GUI.matrix;
        GUI.matrix=original*Matrix4x4.TRS(new Vector3(x+w/2-480*scale,y+h/2-302*scale,0),Quaternion.identity,new Vector3(scale,scale,1));
        drawingMini=true;
        if(Arena.Room==7)Cavern();else WorldField(Arena.Room);
        drawingMini=false;
        GUI.matrix=original;
        void Pin(float a,float b,string color,int size){
            float px=x+w/2+a*50*scale,py=y+h/2-(b*50+2)*scale;
            Box(px-size/2-1,py-size/2-1,size+2,size+2,"171527");
            Box(px-size/2,py-size/2,size,size,color);
        }
        if(Arena.Room==1){
            Pin(stall.x,stall.y,"93F7C3",5);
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
