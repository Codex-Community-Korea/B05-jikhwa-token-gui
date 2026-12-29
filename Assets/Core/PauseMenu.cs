using UnityEngine;

public sealed partial class GameClock {
    enum PausePage { Closed, Menu, Keys, Settings, Leave }
    PausePage pausePage;
    internal bool PauseOpen => pausePage!=PausePage.Closed;
    int pauseRow;
    static readonly string[] pauseNames={"저장 및 불러오기","키 설명","설정","타이틀"};
    static readonly string[] leaveNames={"취소","타이틀로 돌아가기"};
    int PauseCount => pausePage==PausePage.Leave?2:pausePage==PausePage.Settings?3:pauseNames.Length;

    void OpenPause(bool keys=false){
        pausePage=keys?PausePage.Keys:PausePage.Menu;
        pauseRow=keys?1:0;
        pointerSeen=false;
        attackHeld=false;
        Slowing=false;
    }
    void PauseInput(int vertical,int horizontal,bool accept,bool back){
        if(Slots.Open){
            Slots.Navigate(this,horizontal,vertical,accept,back);
            return;
        }
        if(back){
            if(pausePage==PausePage.Menu){pausePage=PausePage.Closed;return;}
            pauseRow=pausePage==PausePage.Keys?1:pausePage==PausePage.Settings?2:3;
            pausePage=PausePage.Menu;
            return;
        }
        if(pausePage==PausePage.Keys)return;
        pauseRow=(pauseRow+vertical+PauseCount)%PauseCount;
        if(pausePage==PausePage.Settings){
            if(pauseRow<2 && (accept || horizontal!=0))ToggleOption(pauseRow,horizontal);
            else if(pauseRow==2 && accept)pausePage=PausePage.Menu;
            return;
        }
        if(!accept)return;
        if(pausePage==PausePage.Leave){
            if(pauseRow==0){pausePage=PausePage.Menu;pauseRow=3;}
            else {ClearStory();title=true;OpenFront(0);}
            return;
        }
        switch(pauseRow){
            case 0: ToggleMenu();break;
            case 1: pausePage=PausePage.Keys;break;
            case 2: pausePage=PausePage.Settings;pauseRow=0;break;
            case 3: pausePage=PausePage.Leave;pauseRow=0;break;
        }
    }
    void DrawPause(){
        if(Slots.Open){Slots.Draw(this);return;}
        if(pausePage==PausePage.Keys){DrawHelp();return;}
        var v=ScreenRect;
        Box(v.x,v.y,v.width,v.height,"0D0B19A8");
        bool leave=pausePage==PausePage.Leave, settings=pausePage==PausePage.Settings;
        int top=leave?152:settings?142:113;
        Trim(276,top,408,600-2*top,"211D2C","CB965E");
        string caption=leave?"타이틀로 돌아갈까요?":settings?"설정":"일시정지";
        CenterText(480,top+43,caption,leave?24:28,"FFE0A1");
        Box(306,top+77,348,2,"775349");
        if(leave)CenterText(480,top+104,"저장하지 않은 진행은 사라집니다.",16,"FFB797");
        var e=Event.current;
        bool moved=e.type==EventType.Repaint && pointerSeen && (e.mousePosition-previousPointer).sqrMagnitude>1;
        if(e.type==EventType.Repaint){previousPointer=e.mousePosition;pointerSeen=true;}
        for(int i=0;i<PauseCount;i++){
            int y=top+(leave?155:116)+i*58;
            var hit=new Rect(302,y-25,356,50);
            if(hit.Contains(e.mousePosition)){
                if(moved)pauseRow=i;
                if(e.type==EventType.MouseDown && e.button==0){
                    e.Use();pauseRow=i;PauseInput(0,0,true,false);return;
                }
            }
            bool selected=pauseRow==i;
            string name=leave?leaveNames[i]:settings?OptionLabel(i):pauseNames[i];
            if(selected){
                Trim(302,y-25,356,50,"4A3340","E3A959");
                for(int j=0;j<5;j++){
                    int half=10-j*2;
                    Box(325+j*2,y-half,2,half*2,"FFCD66");
                }
            }
            CenterText(480,y,name,21,selected?"FFCF74":"FFF1DC");
        }
        Box(306,600-top-52,348,1,"775349");
        CenterText(480,600-top-27,"Z   선택          X   "+(pausePage==PausePage.Menu?"계속하기":"뒤로"),15,"BBD3DC");
    }
}
