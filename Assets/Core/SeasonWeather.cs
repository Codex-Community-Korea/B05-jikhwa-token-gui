using UnityEngine;
using System.Collections.Generic;

public sealed partial class GameClock {
    int paintedSeason=-1;
    int paintedWidth,paintedHeight;
    static int DotSize=>Mathf.Max(1,Mathf.RoundToInt(1.6f*Mathf.Min(Screen.width/960f,Screen.height/600f)));
    Material palette;
    readonly Dictionary<string,Texture> landscapes=new Dictionary<string,Texture>();
    void ClearSeason(){
        foreach(var texture in landscapes.Values){
            if(texture is RenderTexture rt){rt.Release();Destroy(rt);}
        }
        landscapes.Clear();
        if(palette)Destroy(palette);
        paintedSeason=-1;
    }
    // One point-filtered copy per sheet, shared by the scene, compass and journal.
    void PrepareSeason(){
        if(title || !Application.isPlaying)return;
        if(paintedSeason==Season && paintedWidth==Screen.width && paintedHeight==Screen.height)return;
        paintedWidth=Screen.width;paintedHeight=Screen.height;
        ClearSeason();
        paintedSeason=Season;
        palette=new Material(Resources.Load<Shader>("SeasonPalette"));
        palette.SetFloat("_Season",Season);
        void Paint(string key,Texture2D src,bool dotMap=false,bool house=false){
            if(landscapes.ContainsKey(key))return;
            int w=src.width,h=src.height;
            int room=key switch {"ForestMap"=>2,"RuinsApproach"=>4,"DragonRoost"=>5,_=>0};
            if(room!=0){
                var limits=FieldLimit(room);
                float density=Mathf.Min(Screen.width/960f,Screen.height/600f)/DotSize;
                w=Mathf.RoundToInt((limits.x*100+96)*density);
                h=Mathf.RoundToInt((limits.y*100+66)*density);
            }
            var rt=new RenderTexture(w,h,0,RenderTextureFormat.ARGB32);
            rt.filterMode=FilterMode.Point;
            rt.wrapMode=TextureWrapMode.Clamp;
            // Maps in Core/Art store one texel per dot. Other sheets use two.
            palette.SetFloat("_Grid",dotMap?1:.5f);
            palette.SetFloat("_House",house?1:0);
            palette.SetFloat("_Marks",key=="Kingdom" || room!=0?1:0);
            palette.SetFloat("_WinterArt",key=="ForestMap" && Season==3?1:0);
            palette.SetFloat("_Tree",key=="TownYears"?1:0);
            var previous=RenderTexture.active;
            Graphics.Blit(src,rt,palette);
            RenderTexture.active=previous;
            landscapes.Add(key,rt);
        }
        Paint("Kingdom",WorldArt.Get("Kingdom"),true);
        Paint("RuinsApproach",WorldArt.Get("RuinsApproach"),true);
        Paint("DragonRoost",Resources.Load<Texture2D>("HeroUI/DragonRoost"));
        if(Season==3){
            Paint("ForestMap",Resources.Load<Texture2D>("HeroUI/WinterForest"));
            landscapes.Add("TownYears",Resources.Load<Texture2D>("HeroUI/BareOak"));
            foreach(var p in WorldArt.Current.houses)Paint(p.key,WorldArt.Get(p.key),false,true);
            Paint("GardenTen",WorldArt.Get("GardenTen"),false,true);
            Paint("MillTower",MillArt("MillTower"),true,true);
        }else{
            Paint("ForestMap",WorldArt.Get("ForestMap"),true);
            Paint("TownYears",Resources.Load<Texture2D>("TownYears"));
        }
    }
    Texture MapImage(string key)=>landscapes.TryGetValue(key,out var image)?image:WorldArt.Get(key);
    void SeasonTree(Rect area,Rect uv){
        if(!landscapes.TryGetValue("TownYears",out var tree))return;
        if(Season==3)uv=uv.width<0?new Rect(1,0,-1,1):new Rect(0,0,1,1);
        GUI.DrawTextureWithTexCoords(area,tree,uv);
    }
    static readonly string[] roomLight={"FFEFB609","FFCA760E","E675491B","72B9FA26"};
    static readonly string[] flecks={"FFD9E3D8","FFF593A0","F3993DEF","F5FCFFFF"};
    void Weather(){
        if(Event.current.type!=EventType.Repaint)return;
        Rect rect=ScreenRect;
        int season=Season;
        if(Arena.Room==6)return;
        bool cave=Arena.Room==7;
        if(Inside || InYard || cave){
            Box(rect.x,rect.y,rect.width,rect.height,roomLight[season]);
            if(!cave)return;
        }
        int count=cave?19:season==3?100:season==2?34:16;
        var offset=Scroll*.54f;
        for(int i=0;i<count;i++){
            float t=fxClock*(.7f+(i%7)*.11f);
            float dx=t*(season==1?4:19)+15*Mathf.Sin(t*1.7f+4*i);
            float dy=cave || season==1?-9*t:season==3?53*t:34*t;
            float x=Mathf.Round(rect.x+Mathf.Repeat(177*i+37*i*i+dx-offset.x,rect.width));
            float y=Mathf.Round(rect.y+Mathf.Repeat(89*i+11*i*i+dy-offset.y,rect.height));
            int size=2+i%3;
            if(season==1)Box(x-3,y-3,size+6,size+6,"FFE58420");
            Box(x,y,size,size,flecks[season]);
            if(season==2)Box(x+size-1,y+(Mathf.Sin(t*4)>0?2:-2),size,size,"B54324E6");
        }
    }
}
