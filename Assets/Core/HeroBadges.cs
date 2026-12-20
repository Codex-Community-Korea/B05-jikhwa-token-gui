using UnityEngine;
using System.Collections.Generic;
public sealed partial class GameClock {
    int journalPage;
    static readonly Dictionary<string,Texture2D> badges=new Dictionary<string,Texture2D>();
    internal static void DrawBadge(AchievementView item,float x,float y){
        if(item.Hidden && !item.Unlocked){
            Box(x,y,32,32,"352436"); Label(x+9,y+1,"?",20,"FFE1A1"); return;
        }
        if(!badges.TryGetValue(item.Id,out var icon) || !icon){
            icon=Resources.Load<Texture2D>("AchievementBadges/"+item.Id);
            if(!icon) return;
            icon.filterMode=FilterMode.Point;
            badges[item.Id]=icon;
        }
        var old=GUI.color;
        if(!item.Unlocked) GUI.color=new Color(.6f,.6f,.6f,1);
        GUI.DrawTexture(new Rect(x,y,32,32),icon);
        GUI.color=old;
    }
    void DrawBadgePage(){
        var items=Achievements.GetAll();
        int earned=0;
        foreach(var a in items) if(a.Unlocked) earned++;
        Box(52,66,856,470,"211E2B");Box(52,66,856,4,"BA8758");
        Label(84,83,$"업적 도감    {earned} / {items.Length}",22,"FFE1A1");
        Label(700,88,"Tab 또는 Esc   닫기",16,"E8D6C1");
        for(int i=0;i<6;i++){
            int index=(journalPage-1)*6+i;
            if(index>=items.Length) break;
            var a=items[index];int y=130+i*57;
            Box(80,y,800,54,i%2==0?"30293B":"282435");
            DrawBadge(a,94,y+11);
            Label(141,y+12,a.Name,17,a.Unlocked?"FFE1A1":"C1B1A8");
            Label(345,y+14,a.Description,14,"E8D6C1");
            Label(796,y+14,a.Unlocked?"획득":"미획득",14,a.Unlocked?"96DFB3":"AD9BA8");
        }
        Label(90,487,"좌우 방향키   페이지 이동",16,"E8D6C1");
        Label(758,487,$"{journalPage} / 5",17,"FFE1A1");
    }
}
