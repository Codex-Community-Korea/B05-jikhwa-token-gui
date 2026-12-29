using UnityEngine;

public sealed partial class GameClock
{
    public int HelpYear {get; private set;} = -1;
    public int ForgeYear {get; private set;} = -1;
    public bool Blade {get; private set;}
    public bool SideOpen => HelpYear>=0 && Years-HelpYear>=20;
    public string Route {get; private set;}="";
    int SinceForge => Years-ForgeYear;
    string notice="",noticeHeading="",seenLock;
    float lootTime;
    int lootGold,lootKills;
    float noticeTime;
    static Vector2 smith=>SmithSpot;
    static Vector2 child=>ChildSpot;
    static readonly string[] names={"","해뜰 마을","이끼 숲","성루","무너진 성","용의 둥지","마왕성 알현실","수정 동굴"};
    static readonly int[] previous={0,0,1,4,5,2,0,2};
    static readonly int[] next={0,2,5,6,0,4,0,0};
    void Notify(string text){
        PlayTone(2);noticeHeading="";notice=text;noticeTime=2.8f;
    }
    void Announce(string heading,string detail){
        noticeHeading=heading;notice=detail;noticeTime=2.6f;
    }
    void CheckLockedPassage(){
        if(Inside || InYard || !FindDoor(out var door) || !Locked(door)){
            seenLock=null;return;
        }
        if(door.label==seenLock || noticeTime>0)return;
        seenLock=door.label;
        Announce(door.label+"  ·  잠김",LockHint(door));
    }
    bool Near(Vector2 point)=>Vector2.Distance(hero.position,point)<1.4f;
    public void Interact(){
        if(Ended || Slots.Open || Journal || title)return;
        if(InYard || FindDoor(out _) || (Arena.Room==1 && Near(HallDoor)))return;
        if(KnightAction())return;
        if(Arena.Room!=1)return;
        if(VisitMarket()) return;
        if(Near(child)){
            if(HelpYear>=0) Notify(SideOpen?"옛 수로를 따라 성 안으로 갈 수 있어요.":$"샛길을 찾으려면 {20-Years+HelpYear}년 더 기다려 주세요.");
            else if(Years>=20) Notify("정찰대와의 약속은 어린 시절에 맺을 수 있습니다.");
            else{
                HelpYear=Years;
                Notify("잃어버린 열쇠를 찾아 주셨네요! 마을 정찰대가 되면 샛길을 찾을게요.");
            }
        } else if(Near(smith)){
            if(Blade) Notify($"명검을 장착했습니다. 공격력 +{Rules.bladeBonus}");
            else if(ForgeYear<0){
                ForgeYear=Years;
                Notify("검을 맡겼습니다. 20년 뒤부터 40년이 되기 전에 찾으세요.");
            }else if(SinceForge>=40) Notify("대장간이 비어 있습니다. 맡긴 검은 사라졌습니다.");
            else if(SinceForge<20) Notify($"아직 담금질 중입니다. {20-SinceForge}년 뒤에 오세요.");
            else{ Blade=true; Notify($"명검을 받았습니다! 공격력 +{Rules.bladeBonus}"); Publish(); }
        }else Notify("마을 왼쪽의 대장간이나 꼬마에게 가까이 다가가세요.");
    }
    string EncounterTip(){
        if(Inside)return "위쪽 가구 앞에서 J로 이용하고 아래쪽 문에서 J로 나가세요.";
        if(InYard)return $"수련장에서만 빨리감기로 해마다 공격력 +{Rules.attackPerYear}   ·   T  회피 훈련";
        if(FindDoor(out var d) && Locked(d))return LockHint(d);
        if(Arena.Room==1)return "서쪽은 수련장, 동쪽 길 끝은 이끼 숲입니다.";
        if(Arena.Room==6)return "마왕의 돌진 경로를 피해 탄막이 끝나면 공격하세요.";
        return Arena.EncounterTip();
    }
    void Landscape(){
        int room=Arena.Room;
        if(room==7) Cavern(); else WorldField(room);
        EraField(room);
        DrawPassages();
        if(!drawingMini){DrawBond();DrawFolk();}
    }
}
