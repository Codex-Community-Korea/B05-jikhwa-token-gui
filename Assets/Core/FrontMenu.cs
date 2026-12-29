using UnityEngine;

public sealed partial class GameClock {
    int frontPage, cursor;
    Vector2 previousPointer;
    bool pointerSeen;
    static Texture2D heading;
#if UNITY_WEBGL && !UNITY_EDITOR
    // A page cannot close itself, so the browser build has no quit entry.
    static readonly string[] menuNames={"새 게임","이어하기","설정"};
#else
    static readonly string[] menuNames={"새 게임","이어하기","설정","종료"};
#endif
    static readonly string[] defeatNames={"바로 다시 도전","다른 기록 불러오기","타이틀로"};
    static readonly string[] resultNames={"더 젊게 다시 도전","결과 공유하기","타이틀로"};
    const int ResultPage=3;
    internal bool Defeated => !title && Ended && VictoryAge==0;
    int FrontCount => Defeated?defeatNames.Length:frontPage==0?menuNames.Length:frontPage==ResultPage?resultNames.Length:3;
    void OpenFront(int page){
        pausePage=PausePage.Closed;frontPage=page;cursor=0;noticeTime=0;
    }
    void FrontInput(int vertical,int horizontal,bool accept,bool cancel){
        if(cancel){if(frontPage==ResultPage)OpenFront(0);else if(frontPage!=0){OpenFront(0);cursor=2;}return;}
        if(frontPage==ResultPage && !Defeated && vertical==0)vertical=horizontal;
        if(vertical!=0){cursor=(cursor+vertical+FrontCount)%FrontCount;noticeTime=0;}
        if(!accept && !(frontPage==2 && horizontal!=0 && cursor<2))return;
        if(Defeated){
            // Every area change writes the automatic save, so one press returns to the fight.
            if(cursor==0){if(!Slots.Continue(this))ToggleMenu();}
            else if(cursor==1)ToggleMenu();
            else{ClearStory();title=true;OpenFront(0);}
            return;
        }
        if(frontPage==0){
            if(cursor==0)BeginStory();
            else if(cursor==1)ToggleMenu();
            else if(cursor==3)Application.Quit();
            else OpenFront(2);
            return;
        }
        if(frontPage==ResultPage){
            if(cursor==0)BeginStory();else if(cursor==1)ShareResult();else OpenFront(0);
            return;
        }
        if(cursor==2){OpenFront(0);cursor=2;return;}
        ToggleOption(cursor,horizontal);
    }
    string OptionLabel(int i)=>i==2?"돌아가기":i==0?
        "화면 모드      "+(Screen.fullScreen?"전체화면":"창 모드"):"게임 소리      "+VolumeText;
    void ToggleOption(int i,int step=0){
        if(i==0){
            FindAnyObjectByType<PlaytestSwitch>()?.ToggleDisplay();
        }else{
            StepVolume(step);
        }
    }
    internal static void CenterText(float x,float y,string text,int size,string color){
        if(Event.current.type!=EventType.Repaint)return;
        var style=TextStyle(size,TextAnchor.MiddleCenter,false,false);
        style.normal.textColor=Ink(color);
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
        if(!Defeated && frontPage==ResultPage){DrawVictory();return;}
        bool root=frontPage==0;
        var v=ScreenRect;
        if(Defeated){
            Box(v.x,v.y,v.width,v.height,"110C1BAC");
            Trim(217,123,526,354,"211C2CF5","CC9863");
            CenterText(480,222,"쓰러졌습니다",52,"793935");
            CenterText(480,218,"쓰러졌습니다",52,"FFAB83");
            Box(272,274,416,2,"69414A");
        }else{
            if(!dusk)dusk=Resources.Load<Texture2D>("HeroUI/Dusk");
            GUI.DrawTexture(v,dusk,ScaleMode.ScaleAndCrop);
            Box(v.x,v.y,v.width,v.height,"21122C21");
            if(Slots.Open)return;
            if(!heading)heading=Wordmark();
        }
        if(!Defeated && root) GUI.DrawTexture(new Rect(70,83,820,150),heading);
        else if(!Defeated){
            Box(ScreenRect.x,ScreenRect.y,ScreenRect.width,ScreenRect.height,"130E24AC");
            string titleText="설정";
            CenterText(480,117,titleText,43,"2A182B");CenterText(480,113,titleText,43,"FFE0A1");
        }
        int count=FrontCount;
        var evt=Event.current;var mouse=evt.mousePosition;
        bool moved=evt.type==EventType.Repaint && pointerSeen && (mouse-previousPointer).sqrMagnitude>1;
        if(evt.type==EventType.Repaint){previousPointer=mouse;pointerSeen=true;}
        for(int i=0;i<count;i++){
            int y=Defeated?319+i*54:root?331+i*58:256+i*72;
            var area=new Rect(root?350:170,y-27,root?260:620,54);
            if(!Slots.Open && area.Contains(mouse)){
                if(moved)cursor=i;
                if(evt.type==EventType.MouseDown && evt.button==0){
                    evt.Use();cursor=i;FrontInput(0,0,true,false);return;
                }
            }
            bool active=i==cursor;
            string label=Defeated?defeatNames[i]:root?menuNames[i]:OptionLabel(i);
            int size=root?(active?32:27):frontPage==1?20:23;
            foreach(var d in new[]{Vector2.left,Vector2.right,Vector2.up,Vector2.down})
                CenterText(480+d.x*2,y+2+d.y*2,label,size,"241629");
            CenterText(480,y,label,size,active?"FFCD66":"FFF4DA");
            if(!active)continue;
            var measure=TextStyle(size);
            int offset=Mathf.CeilToInt(measure.CalcSize(new GUIContent(label)).x/2)+38;
            for(int side=-1;side<=1;side+=2)for(int j=0;j<5;j++){
                int h=3*(5-j);
                Box(479+side*(offset-j*3),y+3-h,3,2*h,"44233A");
                Box(479+side*(offset-j*3),y-h,3,2*h,"FFCC62");
            }
        }
        if(root && !Defeated){
            if(BestAge>0){
                string goal=$"최연소 기록 {BestAge}세     다음 도전  {NextGoal(BestAge)}";
                Trim(240,254,480,38,"211C2CE0","A8744F");CenterText(480,272,goal,17,"FFE9B4");
            }
            CenterText(480,551,"W S  선택          J  확인",15,"F4DDBE");
            Label((int)ScreenRect.x+14,(int)ScreenRect.yMax-29,"v"+Application.version+"   직화토큰구이",13,"D9BFA6");
        }
        if(!root && noticeTime>0)CenterText(480,549,notice,17,"FFD594");
    }
}
