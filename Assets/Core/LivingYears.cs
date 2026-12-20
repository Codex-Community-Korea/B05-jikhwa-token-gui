using UnityEngine;
public sealed partial class GameClock {
    static readonly Vector2 stall=new Vector2(10.92f,.56f), studentSpot=new Vector2(-3,-7.5f);
    static readonly string[] roles={"꼬마","수련생","성문지기","경비대장","검술 사범","은퇴한 경비병","젊은 경비병"};
    int Decade=>Mathf.Clamp(Years/10,0,6);
    string LifeName=>roles[Decade];
    bool StudentHere=>Decade==1 || Decade==4;
    void LifeTalk(bool gate=false){
        bool taught=HelpYear>=0;
        if(gate && Decade==5){Say("경비병　대장님은 은퇴하셨어요. 마을 광장에 가시면 뵐 수 있을 거예요.");return;}
        switch(Decade){
            case 1:Say(taught?"수련생　손에 힘을 빼고, 발부터 한 걸음. 가르쳐 주신 대로 매일 천 번씩 해요.":"수련생　검을 한 번만 봐 주실래요? 광장에서 열쇠를 잃어버려서 집에도 못 가요.");break;
            case 2:SceneText(taught?"gate":"stranger");break;
            case 3:Say(taught?"경비대장　이제는 제가 앞장설 차례네요. 옆문으로 오세요. 제 부대가 엄호하겠습니다.":"경비대장　첫 월급으로 빵을 돌리던 날이 어제 같은데, 이젠 부하들 몫까지 사야 하네요.");break;
            case 4:Say("검술 사범　손에 힘을 빼고, 발부터 한 걸음.");Say(taught?"용사　그 말투까지 나랑 똑같잖아.":"아이　선생님, 저도 언젠가 성문을 지킬 수 있을까요?");break;
            case 5:if(taught)SceneText("elder");else Say("노인이 된 경비병　오늘 처음으로 종이 울릴 때까지 푹 잤습니다. 제자가 첫 당번이거든요.");break;
            case 6:
                if(taught){
                    Say("젊은 경비병　혹시…… 스승님께 검술을 가르쳐 주셨다는 그 용사님이세요?");
                    Say("젊은 경비병　스승님께서 말씀하셨어요. 언젠가 당신이 돌아오면 반드시 이 문을 열어 드리라고요.");
                    Say("용사　……손에 힘을 빼고.");
                    Say("젊은 경비병　발부터 한 걸음. 맞죠?");
                }else Say("젊은 경비병　스승님도 어릴 때 광장에서 검을 찬 용사를 보셨대요. 그날부터 나뭇가지를 꺾어 연습하셨다고요.");
                break;
        }
        if(taught && !SideOpen)Say(LifeName+"　옆문을 맡으려면 아직 "+(20+HelpYear-Years)+"년 더 있어야 해요.");
        if(SideOpen && Years>=30)Say("이야기　약속의 옆문으로 입장하면 경비대의 엄호로 마왕전 공격력 +5");
    }
    void DrawStudent(){
        var p=Pixel(studentSpot);
        WorldArt.Center("NpcGuard",p.x,p.y,54);
        if(Decade==4)for(int i=1;i<=2;i++)WorldArt.Center("NpcChild",p.x+65*i,p.y+8,38,true);
        else DrawItem(ItemArt.Sword,(int)p.x+12,(int)p.y-20+(int)(12*Mathf.Sin(fxClock*5)),32);
        Board(p+Vector2.left*68,LifeName);
    }
    void MarketTalk(){
        bool herbs=Years>=30;
        int cost=herbs?Price+2:2;
        if(!herbs && HP>=Rules.maxHP){Say("주민　배가 든든해 보이네. 다치면 따뜻한 떡 먹으러 와.");return;}
        if(Gold<cost){Say("주민　금화 "+cost+"개가 필요해요.");return;}
        Gold-=cost;
        if(herbs){Potions+=2;Say("주민　할머니 떡집 자리에 약초상을 열었어요. 회복약 두 병, 여기요.");}
        else{int n=Mathf.Min(15,Rules.maxHP-HP);HP+=n;Say("주민　쑥떡이야. 따뜻할 때 먹으렴. 체력 +"+n);}
    }
    void DrawStall(){
        var p=Pixel(stall);float x=p.x,y=p.y-40;
        Box(x-41,y-32,82,58,"482B32");Box(x-38,y-28,76,52,"9B5939");
        WorldArt.Center(Years<30?"NpcBlacksmith":"NpcChild",x,y-5,42);
        for(int i=-4;i<=4;i++)Box(x+i*10-5,y-39,10,15,(i&1)==0?"FFDE95":Years<30?"DF5950":"439D80");
        Box(x-43,y+6,86,7,"FFD483");Board(p+Vector2.right*84,Years<30?"광장 떡집":"새잎 약초상");
    }
    void Ivy(float x,float y){
        for(int i=0;i<4+Decade*2;i++){
            float u=x+Mathf.Round(Mathf.Sin(i*.7f)*5);
            Box(u,y+i*4,4,6,"264637");Box(u+(i%2==0?3:-5),y+i*4,7,4,i%3==0?"98BB59":"528445");
        }
    }
    Vector2 ForestFloor(Vector2 a,Vector2 b){
        if(Arena.Room==2 && Years>=30 && Mathf.Abs(b.y-2)<1 && Mathf.Abs(b.x+2)<3.5f){
            if(Mathf.Abs(a.y-2)>=1)b.y=a.y;
            else if(Mathf.Abs(a.x+2)>=3.5f)b.x=a.x;
        }
        return b;
    }
    void EraField(int room){
        if((room==2 || room==5) && Decade>0){
            if(!trees)trees=Resources.Load<Texture2D>("TownYears");
            for(int i=0;i<3+Decade*2;i++){
                var p=Pixel(new Vector2(-5+i%7,2+i/7*2));
                float h=Decade<3?66:105;
                GUI.DrawTextureWithTexCoords(new Rect(p.x-h/2,p.y-h*.74f,h,h),trees,new Rect((TreeStage%2)*.5f+.003f,TreeStage<2?.553f:.02f,.494f,.425f));
            }
        }
        if(room==3){
            var p=Pixel(Doors[Doors.Length-1].point);
            for(int j=0;j<5;j++)for(int i=-4;i<=4;i++){
                if(Years>=40 && Mathf.Abs(i)<=1)continue;
                float x=p.x+24*i+(j%2)*5-12,y=p.y-j*13;
                Box(x,y,24,13,"302D42");Box(x+1,y+1,22,11,(i+j)%2==0?"80798A":"64657A");Box(x+1,y+1,22,2,"AFA4AC");
            }
            if(Years>=40)for(int i=-3;i<=3;i++)Box(p.x+i*12,p.y+5+(i*i)%7,9,6,"93858A");
        }
    }
    void SkyYears(){
        float t=fxClock;
        for(int i=0;i<2;i++){
            float f=Mathf.Repeat(t*.55f+i*.5f,1);
            float x=58+840*f,y=206-68*Mathf.Sin(f*Mathf.PI);
            Box(x-11,y-15,22,30,i==0?"FFDA68":"CEEFFF");Box(x-15,y-11,30,22,i==0?"FFDA68":"CEEFFF");
            if(i==1)Box(x-5,y-15,20,22,"303855");
        }
        for(int i=0;i<5;i++){
            float x=48+Mathf.Repeat(t*(135+i*32)+i*185,790),y=122+i*17;
            Box(x,y,76,9,"E0EFFFB0");Box(x+16,y-9,34,9,"E0EFFFB0");
        }
        for(int i=0;i<34;i++){
            float x=46+Mathf.Repeat(i*133+t*213+18*Mathf.Sin(t*6+i),855),y=113+Mathf.Repeat(i*73+t*(120+i*3),375);
            Box(x,y,8,4,i%2==0?"FFC064":"CF7143");Box(x+5,y-3,5,4,"FFDA86");
        }
    }
}
