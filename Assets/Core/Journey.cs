using UnityEngine;

public sealed partial class GameClock
{
    public int HelpYear {get; private set;} = -1;
    public int ForgeYear {get; private set;} = -1;
    public bool Blade {get; private set;}
    public bool SideOpen => HelpYear>=0 && Years-HelpYear>=20;
    public string Route {get; private set;}="";
    int SinceForge => Years-ForgeYear;
    string notice="";
    float noticeTime;
    static Vector2 smith=>SmithSpot;
    static Vector2 child=>ChildSpot;
    static readonly string[] names={"","해뜰 마을","이끼 숲","성채 외벽","무너진 성","용의 둥지","마왕의 방","수정 동굴"};
    static readonly int[] previous={0,0,1,4,5,2,0,2};
    static readonly int[] next={0,2,5,6,0,4,0,0};
    void Notify(string text){
        PlayTone(2); notice=text; noticeTime=3.4f;
    }
    bool Near(Vector2 point)=>Vector2.Distance(hero.position,point)<1.4f;
    public void Interact(){
        if(Ended || Slots.Open || Journal || title)return;
        if(InYard || FindDoor(out _) || (Arena.Room==1 && Near(HallDoor)))return;
        if(KnightAction())return;
        if(Arena.Room!=1)return;
        if(VisitMarket()) return;
        if(Near(child)){
            if(HelpYear>=0) Notify(SideOpen?"약속대로 성의 옆문을 열어 뒀어요.":$"제가 문을 열려면 {20-Years+HelpYear}년 더 기다려 주세요.");
            else if(Years>=20) Notify("성문지기와는 어릴 때부터 알던 사이만 약속을 맺을 수 있어요.");
            else{
                HelpYear=Years;
                Notify("잃어버린 열쇠를 찾아 주셨네요! 20년 뒤 제가 옆문을 열어 드릴게요.");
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
    string Hint(){
        if(Inside)return IndoorHint();
        if(Arena.Room==1 && !InYard && Near(stall))return Years>=30?"Enter   새 약초상 · 회복약 2병 "+(Price+2)+"금":"Enter   떡집 · 2금에 체력 15 회복";
        if(InYard && StudentHere && Near(studentSpot))return "Enter   "+LifeName+"와 대화";
        if(!InYard && Entrance()>0)return "Enter   "+buildings[Entrance()]+" 들어가기";
        if(InYard && Near(HallExit))return "왼쪽 문으로 나가면 마을로 이동합니다.";
        if(InYard)return ArrowPractice?"T   훈련 종료    /    허수아비 아래에서 Space로 화살 회피    /    왼쪽 출구":"J + Q   허수아비 수련     /     T   회피 훈련     /     왼쪽 출구로 이동";
        if(Arena.Room==1 && Near(HallDoor))return "문에 다가가면 수련장으로 이동합니다.";
        if(FindDoor(out var door))return Locked(door)?door.label+" 잠김    "+LockHint(door):door.label+"   가까이 가면 자동 이동";
        if(noticeTime>0) return notice;
        if(AtKnight)return Ally?"기사 동행 중":"Enter   기사 돕기    /    숲 서쪽 약초 또는 10년의 회복";
        if(AtHerb)return "Enter   치유초 채집";
        switch(Arena.Room){
            case 1:
                if(Near(banker)) return Deposit<0?"Enter   금화 10개 예금    /    10년마다 이자 5개":$"Enter   예금 찾기    /    현재 {Balance}개";
                if(Near(medic)) return Crystal&&!Reward?"Enter   수정 동굴 보상 받기":"Enter   회복약 구입   금화 "+Price+"개    /    의뢰   수정 수호자 처치";
                if(Near(smith)) return ForgeYear>=0 && SinceForge>=40?"Enter   대장장이의 편지":Blade?$"명검 장착 중   +{Rules.bladeBonus}":ForgeYear<0?"Enter   검 맡기기    /    20년 후 수령":SinceForge>=40?"문을 닫은 대장간":SinceForge>=20?$"Enter   명검 받기    /    {40-SinceForge}년 뒤 소멸":$"명검 완성까지 {20-SinceForge}년";
                if(Near(child)) return HelpYear<0 && Years<20?"Enter   꼬마의 열쇠 찾아주기":"Enter   대화하기";
                return "북쪽 은행   남서쪽 대장간   서쪽 수련장   남동쪽 약국   남쪽 용사의 집   동쪽 다리";
            case 7: return Crystal?"별빛 수정 획득! 마을 약사에게 보상을 받으세요.":"수호자가 빛나면 고리 모양 탄막을 피하세요. 왼쪽은 이끼 숲입니다.";
            case 2: return $"슬라임은 {Rules.splitEvery}년마다 분열합니다. 동쪽 동굴은 수정 동굴, 북동쪽 아치는 용의 둥지입니다.";
            case 5: return $"알은 {Rules.startAge+Rules.hatchYear}세에 부화하고 {Rules.startAge+Rules.adultYear}세에 성체가 됩니다. 북동쪽 아치에서 성으로 이동하세요.";
            case 4: return Arena.Collapsed?"골렘이 세월을 견디지 못하고 무너졌습니다. 정문으로 들어가세요.":"왼쪽 계단은 외벽, 중앙 성문은 정문, 오른쪽 작은 문은 약속의 옆문입니다.";
            case 3: return "궁수를 쓰러뜨리거나 화살을 피해 오른쪽 성문으로 가세요.";
            default: return "붉은 돌진 경로를 피하고 탄막이 끝나면 공격하세요. E를 누르면 적이 느려집니다.";
        }
    }
    void Landscape(){
        int room=Arena.Room;
        if(room==7) Cavern(); else WorldField(room);
        EraField(room);
        Signs();
    }
}
