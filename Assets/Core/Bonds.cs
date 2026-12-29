using UnityEngine;

// Five people pass through the plaza, each only while the hero is a certain age.
// Winding past those years loses the meeting for the rest of the run.
public sealed partial class GameClock {
    sealed class Bond {
        public string name,gift,scene,again;
        public int from,until,look;
    }
    static readonly Bond[] bondList={
        new Bond{name="여행자",from=18,until=23,look=4,gift="바람 장화  ·  이동 속도 +8%",
            scene="여행자　반가워. 난 곧 바다 건너로 떠나.|용사　얼마나 멀리요?|여행자　돌아오면 네가 할아버지가 돼 있을 만큼. 이 장화, 나한텐 작은데 네가 신을래?|용사　……딱 맞아요!",
            again="여행자　장화는 편해? 떠나기 전에 한 번 더 봐서 좋네."},
        new Bond{name="시계공",from=27,until=33,look=5,gift="매끄러운 모래길  ·  공격을 구르기로 피하면 감속 게이지 두 배",
            scene="시계공　그 모래시계, 태엽도 없는데 돌아가는군. 평생 시계만 만졌는데 처음 보네.|용사　저도 왜 도는지는 몰라요.|시계공　나는 곧 큰 도시의 시계탑으로 가네. 그 전에 모래길을 좀 닦아 주지.",
            again="시계공　모래 흐르는 소리가 좋아졌지? 떠나기 전에 고쳐서 다행이야."},
        new Bond{name="용 연구가",from=38,until=43,look=6,gift="용비늘 어깨받이  ·  받는 피해 -10%",
            scene="용 연구가　둥지 근처에서 오래된 비늘을 주웠어요. 어깨에 대 보실래요?|용사　생각보다 묵직하네요.|용 연구가　젊을 땐 무거워서 싫고, 나이 들면 왜 진작 안 썼나 싶대요.|용사　……지금이 딱 좋네요.",
            again="용 연구가　어깨는 어때요? 이제 제법 어울려요."},
        new Bond{name="농부",from=48,until=54,look=2,gift="첫 열매로 담근 회복약 3병",
            scene="농부　삼십 년 전에 뿌린 씨가 올해 처음 열매를 맺었어.|용사　삼십 년이나 기다리셨어요?|농부　기다리긴. 매일 물을 주다 보니 삼십 년이던걸.",
            again="농부　열매는 또 열릴 거야. 급할 거 없어."},
        new Bond{name="어린 제자",from=61,until=67,look=7,gift="힘을 빼는 법  ·  공격력 +5",
            scene="어린 제자　용사님, 그 검 한 번만 휘둘러 봐 주세요!|용사　무릎이 허락하면 말이지. ……자.|어린 제자　어? 방금 힘을 하나도 안 주셨는데요?|용사　……그러게. 이제야 알겠구나.",
            again="어린 제자　저도 매일 연습하고 있어요. 손에 힘을 빼고!"}
    };
    public static readonly Vector2 BondSpot=new Vector2(.9f,-1.6f);
    int bonds;
    public int BondTotal=>bondList.Length;
    public int BondCount {
        get {int n=0;for(int i=0;i<bondList.Length;i++)if(Met(i))n++;return n;}
    }
    public bool Met(int i)=>(bonds&1<<i)!=0;
    public int BondHere {
        get {
            if(Arena.Room!=1 || Inside || InYard || lesson>0 && lesson<8)return -1;
            for(int i=0;i<bondList.Length;i++)if(Age>=bondList[i].from && Age<=bondList[i].until)return i;
            return -1;
        }
    }
    bool AtBond=>BondHere>=0 && Near(BondSpot);
    int Guarded(int damage)=>Met(2)?Mathf.CeilToInt(damage*.9f):damage;
    void MeetBond(){
        int i=BondHere;
        var bond=bondList[i];
        if(Met(i)){Say(bond.again);return;}
        bonds|=1<<i;
        if(i==3)Potions+=3;
        foreach(var line in bond.scene.Split('|'))Say(line);
        Say("이야기　"+bond.gift);
        PlayTone(10);Publish();
        if(feedback)feedback.PowerUp();
    }
    // What winding to an age would cost or offer.
    public string BondForecast(int age,out string ink){
        string lost="";
        for(int i=0;i<bondList.Length;i++)
            if(!Met(i) && Age<=bondList[i].until && age>bondList[i].until)lost+=(lost==""?"":" · ")+bondList[i].name;
        ink="FF9C84";
        if(lost!="")return "이만큼 감으면 놓치는 인연     "+lost;
        for(int i=0;i<bondList.Length;i++){
            var b=bondList[i];
            if(Met(i) || age>b.until)continue;
            ink=age>=b.from?"9EE8CD":"C7C0D6";
            return age>=b.from?$"광장에서 만날 수 있는 인연     {b.name}  {b.from}~{b.until}세":$"다음 인연     {b.name}  {b.from}~{b.until}세";
        }
        return "";
    }
    void DrawBond(){
        int i=BondHere;
        if(i<0 || Event.current.type!=EventType.Repaint)return;
        var p=Pixel(BondSpot);
        WorldArt.Center("Shadow",p.x,p.y+20,13);
        var look=HeroPoint-p;
        var dir=look.sqrMagnitude<130*130?new Vector2(look.x,-look.y):Vector2.down;
        int size=i==bondList.Length-1?52:62;
        DrawVillager(Around(p.x,p.y+25-size/2,size),bondList[i].look,dir,IdlePose(life+.4f));
        if(Met(i) || AtBond)return;
        float y=p.y-60+Mathf.Round(3*Mathf.Sin(life*4));
        Box(p.x-9,y-13,18,26,"2A2030");Box(p.x-7,y-11,14,22,"FFD074");
        Box(p.x-2,y-8,4,10,"5A2E34");Box(p.x-2,y+4,4,4,"5A2E34");
    }
}
