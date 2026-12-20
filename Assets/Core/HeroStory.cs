using UnityEngine;
using System.Collections.Generic;

public sealed partial class GameClock {
    static readonly Dictionary<string,string> scriptLines=new Dictionary<string,string>{
        {"intro", "용사　내가 반드시 널 쓰러뜨리겠어!|마왕　하하하! 네가 나를 쓰러뜨리기엔 10년은 이르다!|용사　10년이라고?|이야기　마왕이 사라진 자리에서 작은 모래시계가 반짝였다.|용사　그럼… 10년을 빨리감으면 되는 거 아니야?|이야기　빨리감기 히어로"},
        {"practice", "용사　일단 저 녀석부터 이겨 보자.|빵집 주인　저 허수아비한테도 졌어?|용사　어제는 바람이 저쪽 편이었거든요.|용사　잠깐. 내가 한 살 더 먹으면…… 다들 한 살씩 더 먹는 건가?"},
        {"train", "용사　어라? 손이 먼저 움직이네.|용사　……이 굳은살은 언제 다 박였지?"},
        {"shop", "약사　마왕 잡으러 가는 길이면 외상은 안 돼.|용사　제가 질 것 같아요?|약사　지난번 용사는 이기고도 안 갚았어."},
        {"slime", "용사　분명 한 마리였는데. 너도 그동안 바빴구나."},
        {"archer", "용사　활시위 소리다. 지금 시간을 늦추면……!"},
        {"egg", "용사　귀를 대면 안에서 톡, 톡…… 어? 나도 두드려 볼까?"},
        {"young", "용사　껍데기가 깨졌네. 그럼 방금 내 등을 톡톡 친 게……"},
        {"adult", "용사　저게 날개 한쪽이라고? 난 해가 진 줄 알았는데."},
        {"stone", "골렘　통행. 불허.|용사　그쪽은 흠집도 없는데 내 이가 다 흔들리네.|용사　돌도 세월이 지나면 갈라지겠지. 그전에 다른 길부터 찾아볼까?"},
        {"crack", "골렘　통…… 행…… 불……|용사　말할 때마다 돌가루가 떨어져. 저 금이 간 곳을 노리자."},
        {"lesson", "용사　첫 번째. 검을 쥔 손에 힘을 좀 빼 봐.|아이　그럼 검이 날아가면요?|용사　그래서 내가 옆에 서 있는 거야. 힘을 뺐으면 발부터 한 걸음.|아이　아까는 앞에 계셨잖아요.|용사　응. 나도 방금 배웠어."},
        {"student", "용사　어디 한번 볼까?|수련생　잠깐만요. 옆으로 좀 가실래요?|용사　……아직도 가끔 날아가?|수련생　아뇨. 선생님이 처음 가르쳐 주신 건데 지켜야죠."},
        {"gate", "정찰병　숲에서 마왕성까지 옛 수로를 따라가 봤어요. 성벽 아래에 사람 하나 지날 틈이 있더군요.|용사　설마 혼자 들어갔어?|정찰병　발부터 한 걸음. 그다음엔 재빨리 도망쳤죠."},
        {"stranger", "정찰병　어릴 때 마을에서 뵌 적이 있습니다. 늘 검을 차고 다니셨죠.|용사　그때부터 날 알아봤어?|정찰병　네. 저도 저런 검을 차면 어떤 기분일까, 매일 상상했거든요."},
        {"elder", "용사　내가 가르쳐 준 건 딱 한 수였는데.|은퇴한 정찰병　그걸로 충분했지요. 저도 아이들을 가르쳤거든요.|용사　다들 옆에 세워 놓고?|은퇴한 정찰병　허허. 아주 멀찍이요."},
        {"order", "대장장이　손 좀 펴 보게. 자루에 맞춰 볼 테니.|용사　20년 뒤에는 손도 달라질 텐데요?|대장장이　그래서 마지막 날에 한 번 더 잡아 봐야지. 꼭 오게."},
        {"handle", "대장장이　온 김에 이거나 잡아 보게.|용사　어? 나무 막대잖아요.|대장장이　자루만 벌써 일곱 번째야. 이번 건 어떤가?|용사　……손을 펴도 손에 남아 있는 것 같아요.|대장장이　그래. 이제 여덟 번째 걸 깎을 수 있겠군."},
        {"blade", "용사　딱 맞네요. 어떻게 아셨어요?|대장장이　……엄지 쪽이 조금 뜨는구먼.|용사　아저씨, 설마 또 20년은 아니죠?|대장장이　가죽 한 겹이면 돼, 이 녀석아."},
        {"letter", "편지　용사에게. 자네가 이 글을 읽을 때쯤이면 나는 이곳에 없겠지.|편지　내게 허락된 시간은 그리 길지 않았네. 자네의 시간만큼은 소중히 사용하게.|편지　추신. 자루를 깎다 남은 나무로 의자를 만들었네. 그건 한 번에 잘 나왔어."},
        {"kept", "용사　그때 감아 주신 가죽, 아직 한 번도 안 갈았어요."},
        {"missed", "용사　마지막에 한 번 더 잡아 보기로 했는데."},
        {"chair", "용사　……의자도 딱 맞네요."},
        {"end0", "빵집 주인　용사님! 이제 어디로 가실 겁니까?|용사　일단 집에 가서 늦잠부터 잘래요.|빵집 주인　그다음엔요?|용사　글쎄요. 그건 자고 일어나서 정해도 되잖아요."},
        {"end1", "빵집 주인　오늘은 몇 명이나 먹을 수 있게 구울까?|용사　한 명 더요.|빵집 주인　손님이 오니?|용사　저요. 오늘부턴 저도 여기서 저녁 먹으려고요."},
        {"end2", "용사　여기 빵집이 하나 있었는데…… 길을 잘못 들었나?|빵집 손녀　잘 찾아오셨어요. 할머니가 쓰시던 화덕이 아직 뒤에 있어요.|용사　그 화덕, 왼쪽이 좀 더 뜨겁지?|빵집 손녀　어쩐지! 맨날 그쪽만 타더라니까요."},
        {"end3", "용사　오른쪽이 마을로 가는 지름길이고, 왼쪽은……|용사　저 언덕 너머에 뭐가 있나 늘 궁금했는데.|용사　오늘은 왼쪽이다."},
        {"end4", "용사　마을까지 걸어서 사흘이라……|이야기　용사는 모래시계에서 손을 거두었다. 잠시 바람 소리만 들렸다.|용사　그럼 노을을 세 번이나 보겠네.|이야기　용사는 모래시계를 내려놓고 천천히 마을로 돌아갔다."},
        {"lost", "용사　한 번만 더…… 저 검을 피할 수 있다면……"},
        {"old", "용사　……이렇게 조용한 소리였구나."},
        {"home0", "빵집 주인　저녁 종 치면 돌아와. 네 몫까지 빵을 구워 놨으니까."},
        {"home1", "빵집 주인　또 옛날 집으로 갔지? 우리 이사한 지가 언젠데."},
        {"home2", "빵집 주인　마을 정찰병이 된 그 애 말이야. 첫 월급으로 온 동네에 빵을 돌렸어."},
        {"home3", "노년의 제빵사　저 문턱 좀 봐. 우리가 하도 들락거려서 가운데만 움푹 팼지 뭐야."},
        {"home4", "용사　예전엔 저 집 앞을 지나면 꼭 밀가루가 묻었는데."},
        {"home5", "용사　여기 누우셨구나. 저녁 종이 울리면 아직도 빵 냄새가 나는 것 같아요."},
        {"home6", "용사　골목이 이렇게 좁았나. 여기서 술래잡기도 했는데."},
        {"boss0", "마왕　아직도 어린애군. 내 말을 듣지 않은 모양이지?|용사　굳이 10년이나 기다릴 필요는 없잖아.|마왕　검은 제대로 쥘 줄 아느냐?|용사　네가 한 번 받아 보고 알려 줘."},
        {"boss1", "마왕　잠깐… 정말 정확히 10년 뒤에 왔군.|용사　네가 오라며.|마왕　그게 그런 뜻이 아니었는데…|마왕　설마 오늘이 무슨 날인지 세어 본 거냐?|용사　응. 넌 왜 약속해 놓고 준비도 안 했어?"},
        {"boss2", "마왕　제법 강해졌군. 그동안 얼마나 많은 시간을 사용한 거지?|용사　널 쓰러뜨리기에 충분한 만큼.|마왕　네가 연습한 검술쯤은 다 꿰고 있다.|용사　그럼 첫 수는 막겠네."},
        {"boss3", "마왕　나를 쓰러뜨리기 위해 인생의 절반 이상을 사용한 건가?|용사　그 시간들이 헛되지 않았다는 걸 보여주지.|마왕　돌아가면 누가 널 알아보기나 할까?|용사　내가 알아보면 되지."},
        {"boss4", "마왕　아직도 포기하지 않았군. 네게 남은 시간이 얼마나 된다고 생각하지?|용사　마지막 순간까지 내가 선택할 수 있어.|마왕　내가 이 자리에서 조금만 더 시간을 끌면……|용사　그래서 아까부터 말이 길었군."},
    };
    readonly Queue<string> speech=new Queue<string>();
    internal bool ReadingDialogue => speech.Count>0;
    readonly HashSet<string> heard=new HashSet<string>();
    float automatic,letters;
    int LineLength {
        get {
            var line=speech.Peek();
            return line.Length-line.IndexOf('　')-1;
        }
    }
    void RevealText(float seconds){
        letters=Mathf.Min(LineLength,letters+seconds*32f);
    }
    bool pendingTrade;
    void ClearStory(){lesson=0;waitForRelease=false;lastPortrait=-1;pendingTrade=false;speech.Clear(); heard.Clear(); automatic=0;}
    void Say(string line){if(speech.Count==0)letters=0;speech.Enqueue(line);}
    void SceneText(string id){
        foreach(var line in scriptLines[id].Split('|')) Say(line);
    }
    void OnceText(string id){if(heard.Add(id)) SceneText(id);}
    void BeginStory(){Restart();StartFilmScore();SeekIntro(0);}
    bool Reading(bool enter,bool escape){
        if(speech.Count==0) return false;
        if(escape){pendingTrade=false;speech.Clear();}
        else if(letters<LineLength){
            if(enter)letters=LineLength;
            else RevealText(Time.unscaledDeltaTime);
        }
        else if(enter || (automatic>0 && automatic<=Time.unscaledDeltaTime)){
            letters=0;
            speech.Dequeue();
            if(pendingTrade && speech.Count==0){
                pendingTrade=false;
                if(interior==2)MedicService(0);
                else if(interior==3)BankService(Station());

            }
            if(automatic!=0) automatic=3;
        }
        else if(automatic>0)automatic-=Time.unscaledDeltaTime;
        if(speech.Count==0){automatic=0;lastPortrait=-1;}
        return true;
    }
    static readonly string[] faceNames={
        "대장장이","아이","수련생","정찰병","정찰대장","검술 사범","은퇴한 정찰병","견습 정찰병",
        "부상 기사","기사","용사","노년의 용사","마왕","골렘","은행원","약사",
        "방앗간 주인","사제","숲길 안내인","다리 지기","약초꾼","용 연구가","대장장이의 이웃","수련생의 어머니",
        "농부","성벽지기","숲지기","은행 서기","시계공","여행자","떡집 주인","약초상",
        "빵집 주인","노년의 제빵사","빵집 손녀","어린 제자","국왕"
    };
    const int FaceDots=112;
    static readonly Texture2D[] portraits=new Texture2D[6];
    static readonly string[] sheets={"Cast","Villagers","Bakery","Royal"};
    static void DrawFace(int face,Rect area){
        int page=face<32?face/16:face<36?2:3;
        int cell=face<32?face%16:(face-32)%4;
        int count=page<2?4:2;
        // The king and the two chest states are world sprites on the Royal sheet.
        // Sample once per map dot, keeping the dialogue portrait at full resolution.
        int cache=face>=38?5:face==37?4:page;
        int dots=cache==5?ChestDots:cache==4?KingDots:FaceDots;
        if(!portraits[cache]){
            var atlas=Resources.Load<Texture2D>("HeroUI/"+sheets[page]);
            // Sample cell centres from the original sheet without the importer's smoothing.
            int side=count*dots;
            var source=atlas.GetPixels32();
            var pixels=new Color32[side*side];
            for(int y=0;y<side;y++)for(int x=0;x<side;x++){
                int sx=(2*x+1)*atlas.width/(2*side),sy=(2*y+1)*atlas.height/(2*side);
                var c=source[sy*atlas.width+sx];
                c.a=(byte)(c.a<191?0:255);
                if(page==1 && x%dots>=dots-4){
                    int tile=(count-1-y/dots)*count+x/dots;
                    if(tile==9 || tile==14)c.a=0;
                }
                pixels[y*side+x]=c;
            }
            var texture=new Texture2D(side,side,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
            texture.SetPixels32(pixels);texture.Apply(false,true);
            portraits[cache]=texture;
        }
        float unit=1f/count;
        GUI.DrawTextureWithTexCoords(area,portraits[cache],new Rect(cell%count*unit,1-(cell/count+1)*unit,unit,unit));
    }
    int lastPortrait=-1;
    float portraitStart;
    void DrawStory(){
        if(speech.Count==0)return;
        string line=speech.Peek();
        int split=line.IndexOf('　');
        string who=split<0?"이야기":line.Substring(0,split);
        string words=line.Substring(split+1);
        int face=who=="용사" && Age>=58?11:System.Array.IndexOf(faceNames,who);
        const int left=68;
        Box(32,94,896,355,"0B0A205C");
        if(lastPortrait!=face){
            lastPortrait=face;
            portraitStart=Time.unscaledTime;
        }
        if(face>=0){
            float reveal=Mathf.SmoothStep(0,1,(Time.unscaledTime-portraitStart)/.16f);
            var tint=GUI.color;
            GUI.color=tint*new Color(1,1,1,reveal);
            float side=FaceDots*Mathf.Max(1,Mathf.RoundToInt(190*GUI.matrix.m00/FaceDots))/GUI.matrix.m00;
            DrawFace(face,new Rect(48+Mathf.Round(10*reveal),408-side,side,side));
            GUI.color=tint;
        }
        const int tagX=32;
        Trim(tagX,405,who.Length*23+44,47,"292034","DBA765");
        Label(tagX+19,411,who,21,"FFE2A4");
        bool typing=letters<words.Length;
        Box(601,410,314,34,"100F20E6");
        string action=typing?"전체 보기":pendingTrade && speech.Count==1?"확인":"다음";
        Label(615,414,"Z   "+action+(pendingTrade?"       X   취소":"       X   건너뛰기"),15,"BFE6DD");
        Trim(tagX,446,896,138,"19192C","D69E57");
        var style=new GUIStyle(GUI.skin.label){fontSize=22,wordWrap=true,fontStyle=FontStyle.Bold};
        if(korean)style.font=korean;
        style.normal.textColor=new Color(1,.95f,.86f);
        // Wrap on spaces so the last syllables of a word do not sit alone.
        string wrapped="",row="";
        foreach(var word in words.Split(' ')){
            if(word.Length==0)continue;
            string candidate=row.Length==0?word:row+" "+word;
            if(row.Length>0 && style.CalcSize(new GUIContent(candidate)).x>885-left){
                wrapped+=row+"\n";row=word;
            }else row=candidate;
        }
        string text=wrapped+row;
        GUI.Label(new Rect(left,470,898-left,101),typing?text.Substring(0,Mathf.Min((int)letters,text.Length)):text,style);
        if(!typing){
            int y=552+Mathf.RoundToInt(2*Mathf.Sin(Time.unscaledTime*4));
            for(int i=0;i<4;i++)Box(874+i*2,y+i*2,16-i*4,2,"FFD07B");
        }
    }
    static Vector2 sideGuard=>Doors[10].point+Vector2.right*1.55f;
    bool AtGuard()=>Arena.Room==4 && SideOpen && Near(sideGuard);
    bool AtStall => Arena.Room==1 && !Inside && !InYard && Near(stall);
    bool AtStudent => InYard && StudentHere && Near(studentSpot);
    bool AtTrainingDoor => !Inside && !InYard && Arena.Room==1 && Near(HallDoor);
    bool CanInteract => Inside ? Station()>=0 : InYard ? AtStudent :
        AtTrainingDoor || AtStall || VisitIndex()>=0 || AtKnight || AtHerb || AtGuard() ||
        (Arena.Room==1 && (Entrance()>0 || Near(child)));
    public void ConfirmInteraction(){ StoryTalk(); }
    // Use the interaction radius and the current generation's name.
    string NearbyName(out Vector2 anchor){
        anchor=Vector2.zero;
        if(Inside)return null;
        if(InYard){
            if(!AtStudent)return null;
            anchor=Pixel(studentSpot)+Vector2.up*49;
            return LifeName;
        }
        if(AtGuard()){
            anchor=Pixel(sideGuard)+Vector2.up*55;
            return Decade==5?"견습 정찰병":LifeName;
        }
        if(AtHerb){anchor=Pixel(HerbSpot)+Vector2.up*43;return "치유초";}
        if(Arena.Room!=1)return null;
        if(AtKnight){anchor=Pixel(KnightSpot)+Vector2.up*48;return "부상 기사";}
        if(AtStall){anchor=Pixel(stall)+Vector2.up*100;return Years>=30?"약초상":"떡집 주인";}
        if(Near(child)){anchor=Pixel(child)+Vector2.up*51;return LifeName;}
        if(!ForgeClosed && Near(smith)){
            anchor=Pixel(smith)+new Vector2(27,-61);
            return "대장장이";
        }
        return null;
    }
    void DrawNearbyName(){
        string name=NearbyName(out var p);
        if(name==null)return;
        p-=Scroll;
        if(Mathf.Abs(p.x-(HeroPoint-Scroll).x)<65)
            p.y=Mathf.Min(p.y,(HeroPoint-Scroll).y-49);
        for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)
            if(i!=0 || j!=0)CenterText(p.x+i*2,p.y+j*2,name,17,"1C1522");
        CenterText(p.x,p.y,name,17,"FFF1BD");
    }
    void DrawTalkPrompt(){
        DrawNearbyName();
        if(Inside || InYard || AtStall){
            string action=Inside?IndoorHint():AtStudent?"Z   대화하기":!AtStall?null:
                Years>=30?$"Z   회복약 2병   ·   금화 {Price+2}":"Z   체력 15 회복   ·   금화 2";
            if(action!=null){
                Trim(286,531,388,48,"211E2BF5","D6A05C");
                CenterText(480,554,action,17,"FFE1A1");
            }
            return;
        }
        int door=Entrance();
        bool talk=AtGuard() || AtKnight || AtHerb || (Arena.Room==1 && Near(child));
        if(AtTrainingDoor || door>0){
            string name=AtTrainingDoor?"수련장":buildings[door];
            Trim(342,531,276,48,"211E2BF5","D6A05C");
            CenterText(424,554,name,19,"FFE1A1");
            CenterText(543,554,"Z  입장",15,"FFF1DC");
            return;
        }
        int visit=VisitIndex();
        if(visit>=0){
            Trim(330,531,300,48,"211E2BF5","D6A05C");
            CenterText(480,554,residents[visit]+"    Z  문 두드리기",17,"FFE1A1");
            return;
        }
        if(!talk){
            if(Arena.Room==1 && noticeTime<=0 && !FindDoor(out _)){
                var label=NearbyFacade();
                if(label!=null){
                    Trim(398,535,164,42,"211E2BF5","D6A05C");
                    CenterText(480,555,label,17,"FFE1A1");
                }
            }
            return;
        }
        Trim(392,551,176,39,"171E30","FFD074");
        Label(407,557,AtHerb?"[Z]  채집하기":"[Z]  대화하기",16,"FFE29D");
    }
    void StoryTalk(){
        if(Ended || Slots.Open || Journal || speech.Count>0)return;
        if(AtTrainingDoor){SwitchHall();return;}
        if(InYard){if(AtStudent) LifeTalk();return;}
        if(AtStall){MarketTalk();return;}
        int visit=VisitIndex();
        if(visit>=0){Say(faceNames[16+visit]+"　"+VisitLine(visit));return;}
        if(KnightAction()){
            Say(Ally?"기사　치유초 덕분에 팔을 움직일 수 있군요. 이제 제가 뒤에서 활로 엄호하겠습니다.":Herb?"용사　치유초를 찾았다. 광장 동쪽 기사에게 가져가자.":notice);
            noticeTime=0;return;
        }
        if(AtGuard()){
            LifeTalk(true);if(Years>=60)heard.Add("heirGate");
            return;
        }
        if(Arena.Room!=1)return;
        if(Inside){UseInterior();return;}
        int door=Entrance();
        if(door>0){ChangeInterior(door);return;}
        if(!Near(child))return;
        if(Years>=20 || (Years>=10 && HelpYear>=0)){LifeTalk();return;}
        int help=HelpYear;
        Interact();
        if(Arena.Room!=1)return;
        if(Near(child)){
            if(help<0 && HelpYear>=0){
                Say(Years>=10?"수련생　열쇠를 찾아 주셔서 고마워요! 검술도 한 수 가르쳐 주실래요?":"아이　열쇠를 찾아 주셔서 고마워요! 저도 용사님처럼 되고 싶어요!");
                Say("용사　그래? 그럼 검을 다루는 법부터 알려줄까?");
                if(Years<10)SceneText("lesson");else SceneText("student");
                Say((Years>=10?"수련생":"아이")+"　저, 마을 정찰대에 들어갈래요. 그땐 제가 마왕성으로 가는 샛길을 찾아 드릴게요!");
            }else if(help<0) SceneText("stranger");
            else if(SideOpen) SceneText(Years>=50?"elder":"gate");
            else if(Years-help>=10) SceneText("student");
            else Say("아이　오늘은 숲 지도를 그렸어요. 내일은 개울 건너까지 가 볼 거예요!");
        }
    }
    static readonly string[] endingsText={"젊은 영웅","황금기의 영웅","세월의 영웅","마지막 모험","마지막 한 해"};
    public static int StoryIndex(int age)=>age<30?0:age<50?1:age<70?2:age<79?3:4;
    void ChallengeKing(){
        Say("마왕　드디어 왔구나, 용사여. 그런데…… 네게 남은 시간이 얼마나 되지?");
        if(Route=="약속의 옆문" && Years>=60) Say("용사　그 애가 찾아낸 길을 오늘은 그 제자가 안내해 줬어.");
        SceneText("boss"+(Age<28?0:Age==28?1:Age<50?2:Age<70?3:4));
    }
    void QueueEpilogue(){
        int n=StoryIndex(VictoryAge);
        Say("에필로그　"+endingsText[n]);SceneText("end"+n);
        if(HelpYear>=0 && Years>=60) Say("에필로그　수련장 앞에 나무 검 두 자루가 기대어 있다. 작은 검의 손잡이에는 낯익은 매듭이 묶여 있다.");
        Say("모험 기록　"+Years+"년 경과    남은 수명 "+(Rules.ageLimit-VictoryAge)+"년    공격 "+AttackText+"    속도 "+Speed+"%    처치 "+Kills);
    }
    void StoryEvents(int from,int trainingBefore){
        if(Celebrating)return;
        int room=Arena.Room;
        if(VictoryAge>0){
            if(VictoryAge==28) Say("용사　딱 십 년이라니. 그 녀석, 시간을 참 정확하게도 짚었지.");
            QueueEpilogue();
        }else if(Ended){ClearStory();OpenFront(0);}
        else if(room==1){
            if(from!=1)OnceText("home"+Mathf.Min(6,Years/10));
            if(Training>trainingBefore)OnceText("train");
        }else if(room==2 && Arena.Count(2)>1) OnceText("slime");
        else if(room==3 && !Arena.Waiting && Arena.Count(3)>0) OnceText("archer");
        else if(room==4 && Arena.Count(4)>0) OnceText(Arena.Cracked?"crack":"stone");
        else if(room==5 && Arena.Count(5)>0) OnceText(Arena.Adult?"adult":Arena.Hatched?"young":"egg");
    }
}
