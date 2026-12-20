using UnityEngine;

public sealed partial class GameClock {
    public enum ItemArt { Coin, Potion, Sword, MasterBlade, StarCrystal }
    static readonly Texture2D[] itemIcons=new Texture2D[System.Enum.GetValues(typeof(ItemArt)).Length];
    ItemArt CurrentSword => Blade ? ItemArt.MasterBlade : ItemArt.Sword;
    static void DrawItem(ItemArt item,int x,int y,int size,bool available=true){
        if(Event.current.type!=EventType.Repaint) return;
        int i=(int)item;
        if(!itemIcons[i]) itemIcons[i]=Resources.Load<Texture2D>("HeroItems/"+item);
        if(!itemIcons[i]) return;
        var tint=GUI.color;
        if(!available) GUI.color=new Color(.55f,.55f,.55f,.8f);
        GUI.DrawTexture(new Rect(x,y,size,size),itemIcons[i]);
        GUI.color=tint;
    }
    void DrawItemBar(){
        DrawItem(ItemArt.Coin,32,47,24);
        Label(59,48,$"금화 {Gold}",14,"FFE1A1");
        DrawItem(ItemArt.Potion,164,47,24,Potions>0);
        Label(191,48,$"회복약 {Potions}",14,"A5EBDA");
        DrawItem(CurrentSword,304,47,24);
        Label(331,48,Blade?"명검":"일반 검",14,Blade?"FFD074":"E8D6C1");
        if(Crystal){
            DrawItem(ItemArt.StarCrystal,438,47,24);
            Label(465,48,$"별빛 수정 +{Rules.crystalBonus}",14,"D5C1FF");
        }
        Label(643,48,$"처치 {Kills}",14,"9BF0DE");
    }
    void DrawJournalItems(){
        DrawItem(ItemArt.Coin,498,236,30);
        Label(531,240,$"금화 {Gold}   예금 {Balance}",15,"FFE1A1");
        DrawItem(ItemArt.Potion,704,236,30,Potions>0);
        Label(738,240,$"회복약 {Potions}개",15,"A5EBDA");
        DrawItem(CurrentSword,498,274,30);
        Label(531,278,Blade?$"명검 +{Rules.bladeBonus}":"일반 검",15,"FFE1A1");
        DrawItem(ItemArt.StarCrystal,656,274,30,Crystal);
        Label(689,278,Crystal?$"별빛 수정 +{Rules.crystalBonus}":"별빛 수정 미획득",15,Crystal?"D5C1FF":"A99FB4");
    }
}
