using UnityEngine;
public sealed partial class GameClock {
    static readonly Vector2 stall=Doorstep(443,510), studentSpot=new Vector2(-3,-7.5f);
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
        float ground=p.y+27;
        bool master=Decade==4;
        Box(p.x-17,ground-4,34,6,"301C29A0");
        int size=master?62:58;
        int lean=master?0:Mathf.RoundToInt(2*Mathf.Sin(fxClock*5));
        GUI.DrawTexture(new Rect(p.x-26+lean,ground-size,60,size),ActorFrame(master?3:2));
        if(master){
            for(int i=1;i<=2;i++){
                float x=p.x+76*i;
                Box(x-17,ground-4,34,6,"301C29A0");
                int h=i==1?46:42;
                GUI.DrawTexture(new Rect(x-18,ground-h,60,h),ActorFrame(i+3));
            }
        }
        ShopSign((int)p.x,(int)ground+12,Near(studentSpot),LifeName);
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
    // Coordinates use the same foot grid as VillageRoad.
    static Vector2 Doorstep(int x,int y)=>new Vector2((x-549)/25f,(389-y)/25f);
    public static readonly Vector2[] VisitDoors={
        Doorstep(197,174),Doorstep(668,314),Doorstep(957,326),Doorstep(996,460),
        Doorstep(932,581),Doorstep(1005,690),Doorstep(313,616),Doorstep(215,634),
        Doorstep(97,607),Doorstep(924,148),Doorstep(1016,158),Doorstep(742,153),
        Doorstep(669,133),Doorstep(95,270)
    };
    static readonly string[] residents={"방앗간","예배당","숲길 안내소","다리 지기","약초꾼의 집","용 연구가","대장장이의 이웃","수련생의 집","농부의 집","성벽지기","숲지기의 집","은행 서기","시계공","여행자의 집"};
    int VisitIndex(){
        if(Arena.Room!=1 || Inside || InYard)return -1;
        for(int i=0;i<VisitDoors.Length;i++)if(Near(VisitDoors[i]))return i;
        return -1;
    }
    string VisitLine(int i){
        switch(i){
            case 0:return Years<30?"돌절구에 찧은 쑥을 광장 남쪽 떡집에 보냈어요. 두 닢이면 한 접시지요.":"할머니의 절구는 이제 손녀가 약초를 빻는 데 써요.";
            case 1:return Ally?"기사님이 다시 검을 잡으셨군요. 고마워요.":Herb?"치유초를 구했군요! 광장 동쪽 기사에게 가져다주세요.":"광장의 기사는 이끼 숲 서쪽의 치유초로 치료할 수 있어요.";
            case 2:return "여기서 남쪽 길로 내려가 동쪽 끝까지 걸으세요. 이끼 숲으로 이어져요.";
            case 3:return Years<5?$"광장 동쪽 돌다리는 {5-Years}년 뒤에 복구돼요.":"다리를 고쳤어요. 광장 동쪽에서 용의 둥지로 바로 갈 수 있어요.";
            case 4:return Years<30?"동굴에서 별빛 수정을 찾거든 약사에게 보여 주세요.":$"광장 남쪽 새잎 약초상에서는 {Price+2}금에 회복약 두 병을 팔아요.";
            case 5:return "알이 깨지면 용이 자라기 시작해요. 둥지에 들어갈 때는 지나간 세월도 살펴보세요.";
            case 6:return ForgeYear<0?"옆집 대장장이에게 검을 맡겨 보세요.":SinceForge>=40?"화덕이 식은 뒤에도 편지 한 장은 남았대요.":SinceForge>=20?"명검이 완성됐어요. 늦기 전에 찾아가세요.":$"망치 소리가 한창이에요. {20-SinceForge}년이면 검이 완성될 거예요.";
            case 7:return StudentHere?"오늘은 서쪽 수련장에 있어요. 검 연습을 보러 가세요.":$"광장에 가면 만날 수 있어요. 지금은 {LifeName} 시절이죠.";
            case 8:return Years<10?"씨를 뿌렸어요. 십 년 뒤에 정원이 어떻게 변할지 궁금하네요.":"남쪽 정원에 씨를 뿌리던 날이 엊그제 같아요.";
            case 9:return Years<40?"성채 외벽에 금이 가기 시작했어요.":"성채 외벽이 무너져 마왕의 방으로 가는 틈이 생겼어요.";
            case 10:return Years<30?$"이끼 숲의 나무길이 이어지려면 {30-Years}년은 더 걸리겠어요.":"이끼 숲 나무길로 무너진 성에 바로 갈 수 있어요.";
            case 11:return Deposit<0?"은행에 열 닢을 맡기면 십 년마다 다섯 닢씩 이자가 붙어요.":$"오늘 찾을 수 있는 예금은 이자까지 {Balance}닢이에요.";
            case 12:return $"남은 수명은 {Rules.ageLimit-Age}년이에요. 감속할 시간을 모으다 생을 다 쓰지 않게 조심하세요.";
            default:return "감속 중에 검을 여러 번 휘두르고 시간을 풀어 보세요. 베어 둔 상처가 한꺼번에 터져요.";
        }
    }
    void DrawStall(){
        var p=Pixel(stall);
        bool herbs=Years>=30;
        Board(p+new Vector2(99,24),herbs?"새잎 약초상":"광장 떡집",herbs?(int)ItemArt.Potion:-1);
        if(herbs)DrawHerb(p.x-64,p.y-5,1);
        foreach(var door in VisitDoors){
            if(Vector2.Distance(hero.position,door)>4.5f)continue;
            Vector2 v=Pixel(door);
            WorldArt.Center("Shadow",v.x+32,v.y+12,8);
            Box(v.x+29,v.y-3,6,16,"3B2327");Box(v.x+30,v.y-2,3,12,"B97643");
            Box(v.x+22,v.y-12,20,14,"372231");Box(v.x+24,v.y-10,16,10,"FFD68C");
            for(int i=0;i<6;i++){
                Box(v.x+24+i,v.y-10+i,2,2,"8C4736");Box(v.x+38-i,v.y-10+i,2,2,"8C4736");
            }
        }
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
            // Stagger the canopy in depth, leaving the path and enemy silhouettes open.
            int count=Decade<3?Decade+2:5;
            for(int i=0;i<count;i++){
                int k=(i*3)%5;
                var p=Pixel(new Vector2(-4.9f+k*1.46f,2.15f+(k%2)*.46f));
                float h=(Decade<3?65:97)+(k*19%29);
                int stage=TreeStage;
                float u=(stage%2)*.5f;
                WorldArt.Center("Shadow",p.x,p.y,h*.12f);
                GUI.DrawTextureWithTexCoords(new Rect(p.x-h/2,p.y-h,h,h),trees,
                    new Rect(u+(k%2==0?.003f:.497f),stage<2?.553f:.02f,k%2==0?.494f:-.494f,stage<2?.445f:.525f));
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
