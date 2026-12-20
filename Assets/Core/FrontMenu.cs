using UnityEngine;

public sealed partial class GameClock {
    int frontPage, cursor;
    Vector2 previousPointer;
    bool pointerSeen;
    static Texture2D heading;
    static readonly string[] menuNames={"새 게임","이어하기","설정","종료"};
    static readonly string[] slotNames={"자동 저장","슬롯 1","슬롯 2","슬롯 3"};
    void OpenFront(int page){
        frontPage=page;cursor=0;noticeTime=0;
        if(page==1) Slots.InspectSaves();
    }
    void FrontInput(int vertical,int horizontal,bool accept,bool cancel){
        int count=frontPage==0?4:frontPage==1?5:3;
        if(cancel){if(frontPage!=0){int old=frontPage;OpenFront(0);cursor=old;}return;}
        if(vertical!=0){cursor=(cursor+vertical+count)%count;noticeTime=0;}
        if(!accept && !(frontPage==2 && horizontal!=0 && cursor<2))return;
        if(frontPage==0){
            if(cursor==0)BeginStory();
            else if(cursor==3)Application.Quit();
            else OpenFront(cursor);
            return;
        }
        if(cursor==count-1){FrontInput(0,0,false,true);return;}
        if(frontPage==1){
            if(Slots.ReadSlot(this,cursor)) OpenFront(0);
            else Notify("불러올 기록이 없습니다");
        }else if(cursor==0){
            FindAnyObjectByType<PlaytestSwitch>()?.ToggleDisplay();
        }else{
            muted=!muted;
            if(speaker)speaker.mute=muted;
            PlayerPrefs.SetInt(MuteKey,muted?1:0);PlayerPrefs.Save();
        }
    }
    static void CenterText(float x,float y,string text,int size,string color){
        var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=size,fontStyle=FontStyle.Bold,wordWrap=false,padding=new RectOffset()};
        if(korean)style.font=korean;
        ColorUtility.TryParseHtmlString("#"+color,out var tint);
        style.normal.textColor=tint;
        GUI.Label(new Rect(x-400,y-size,800,2*size),text,style);
    }
    // A seven-syllable pixel wordmark on a shared baseline.
    static Texture2D Wordmark(){
        const int W=164,H=30;
        var ink=new bool[W,H];
        int ox=4;
        void Bar(int x,int y,int w,int h){
            for(int j=y;j<y+h;j++)for(int i=x;i<x+w;i++)ink[ox+i,3+j]=true;
        }
        void L(int x,int y,int w,int h,int t){
            int mid=(h-t)/2;
            Bar(x,y,w,t);Bar(x+w-t,y,t,mid);Bar(x,y+mid,w,t);
            Bar(x,y+mid,t,h-mid);Bar(x,y+h-t,w,t);
        }
        void A(){Bar(14,0,3,12);Bar(17,4,3,3);}
        void Ring(int x,int y,int w,int h){
            Bar(x+2,y,w-4,3);Bar(x+2,y+h-3,w-4,3);
            Bar(x,y+2,3,h-4);Bar(x+w-3,y+2,3,h-4);
            foreach(int i in new[]{x+1,x+w-2})foreach(int j in new[]{y+1,y+h-2})Bar(i,j,1,1);
        }
        for(int i=0;i<=7;i+=7){
            Bar(i,1,2,10);Bar(i+4,1,2,10);Bar(i,4,6,2);Bar(i,9,6,2);
        }
        A();L(2,13,15,8,2);
        ox+=22;L(0,1,12,18,3);Bar(15,0,3,21);
        ox+=21;Bar(0,1,12,3);Bar(9,1,3,10);A();
        Bar(2,13,15,2);Bar(2,19,15,2);Bar(2,13,3,8);Bar(14,13,3,8);
        ox+=22;Bar(0,1,12,3);Bar(9,1,3,18);Bar(15,0,3,21);
        ox+=27;Bar(3,0,7,2);Bar(0,3,13,3);Ring(0,7,13,13);Bar(15,0,3,21);
        ox+=21;Ring(0,1,12,18);Bar(12,8,5,3);Bar(16,0,3,21);
        ox+=22;L(1,0,16,13,3);Bar(8,13,3,5);Bar(0,17,19,3);
        var tex=new Texture2D(W,H,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        bool At(int x,int y)=>x>=0 && x<W && y>=0 && y<H && ink[x,y];
        var colors=new Color32[W*H];
        for(int y=0;y<H;y++)for(int x=0;x<W;x++){
            Color32 c=default;
            if(At(x,y)){
                c=!At(x,y-1)?new Color32(255,250,212,255):
                  y<13?new Color32(255,226,149,255):new Color32(255,186,82,255);
            }else if(At(x,y-1)||At(x,y-2))c=new Color32(165,69,42,255);
            else{
                for(int i=-1;i<=1;i++)for(int j=-4;j<=1;j++)
                    if(At(x+i,y+j))c=new Color32(47,24,45,255);
            }
            colors[(H-y-1)*W+x]=c;
        }
        tex.SetPixels32(colors);tex.Apply(false,true);return tex;
    }
    void DrawFront(){
        if(!dusk)dusk=Resources.Load<Texture2D>("HeroUI/Dusk");
        GUI.DrawTexture(ScreenRect,dusk,ScaleMode.ScaleAndCrop);
        Box(ScreenRect.x,ScreenRect.y,ScreenRect.width,ScreenRect.height,"21122C21");
        if(!heading)heading=Wordmark();
        bool root=frontPage==0;
        if(root) GUI.DrawTexture(new Rect(70,83,820,150),heading);
        else{
            Box(ScreenRect.x,ScreenRect.y,ScreenRect.width,ScreenRect.height,"130E24AC");
            string titleText=frontPage==1?"이어하기":"설정";
            CenterText(480,117,titleText,43,"2A182B");CenterText(480,113,titleText,43,"FFE0A1");
        }
        int count=root?4:frontPage==1?5:3;
        var evt=Event.current;var mouse=evt.mousePosition;
        bool moved=evt.type==EventType.Repaint && pointerSeen && (mouse-previousPointer).sqrMagnitude>1;
        if(evt.type==EventType.Repaint){previousPointer=mouse;pointerSeen=true;}
        for(int i=0;i<count;i++){
            int y=root?331+i*58:frontPage==1?209+i*65:256+i*72;
            var area=new Rect(root?350:170,y-27,root?260:620,54);
            if(!Slots.Open && area.Contains(mouse)){
                if(moved)cursor=i;
                if(evt.type==EventType.MouseDown && evt.button==0){
                    evt.Use();cursor=i;FrontInput(0,0,true,false);return;
                }
            }
            bool active=i==cursor;
            string label=root?menuNames[i]:i==count-1?"돌아가기":frontPage==1?
                slotNames[i]+"      "+Slots.Describe(i):
                i==0?"화면 모드      "+(Screen.fullScreen?"전체화면":"창 모드"):"게임 소리      "+(muted?"꺼짐":"켜짐");
            int size=root?(active?32:27):frontPage==1?20:23;
            foreach(var d in new[]{Vector2.left,Vector2.right,Vector2.up,Vector2.down})
                CenterText(480+d.x*2,y+2+d.y*2,label,size,"241629");
            CenterText(480,y,label,size,active?"FFCD66":"FFF4DA");
            if(!active)continue;
            var measure=new GUIStyle(GUI.skin.label){fontSize=size,fontStyle=FontStyle.Bold};
            if(korean)measure.font=korean;
            int offset=Mathf.CeilToInt(measure.CalcSize(new GUIContent(label)).x/2)+38;
            for(int side=-1;side<=1;side+=2)for(int j=0;j<5;j++){
                int h=3*(5-j);
                Box(479+side*(offset-j*3),y+3-h,3,2*h,"44233A");
                Box(479+side*(offset-j*3),y-h,3,2*h,"FFCC62");
            }
        }
        if(!root && noticeTime>0)CenterText(480,549,notice,17,"FFD594");
    }
}
