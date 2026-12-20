using UnityEngine;
public sealed partial class GameClock {
    // Artwork is placed relative to the center of the facade, in village render units.
    string NearbyFacade(){
        var feet=HeroPoint+new Vector2(0,22);
        float best=48*48;
        string name=null;
        foreach(var place in WorldArt.Current.houses){
            if(place.key=="Fountain") continue;
            var tex=WorldArt.Get(place.key);
            float x=-618+place.x*2196f/2840,y=-456+place.y*1516f/2048;
            float dx=Mathf.Max(0,Mathf.Abs(feet.x-x)-tex.width*.37f);
            float dy=Mathf.Max(0,Mathf.Abs(feet.y-y)-tex.height*.37f);
            float dist=dx*dx+dy*dy;
            if(dist>=best)continue;
            best=dist;
            name=place.key switch{
                "Inn"=>"수련장","Home15"=>"용사의 집","Guild"=>"은행","Forge"=>"대장간",
                "Alchemy"=>"약국","Chapel"=>"예배당","Mill"=>"풍차","Market"=>Years<30?"광장 떡집":"새잎 약초상",
                "Garden"=>"정원집",_=>"민가"
            };
        }
        return name;
    }
    static readonly string[][] shopMarks={
        new[]{"ww.........ww","wll.......llw",".wll.....llw.","..wll...llw..","...wll.llw...","....wlllw....",".....wlw.....","..g..lwl..g..","...gll.llg...","...gg...gg...","..b..g.g..b..",".g.........g.","g...........g"},
        new[]{".....ggg.....","...ggyyggg...","..gyyywyyyg..",".gyyywwyyyyg.",".gyywywyyyyg.",".gyyyywyyyyg.",".gyyyywyyyyg.",".gyyyywyyyyg.",".gyywwwwwyyg.","..gyyyyyyyg..","...ggyyggg...",".....ggg....."},
        new[]{".....ggg.....",".....bbb.....","....wwwww....",".....l.l.....",".....w.l.....","....w...l....","...wrrrrrl...","..wwrrrRRRl..","..wwrwrRRRl..","..wrrrRRRRl..","...lRRRRRl...","....lllll...."},
        new[]{"..wwwwww.....","..wllllll....","..wlllllll...","..wwwwwwwww..","....gg.......","....bb.......","....bb.......","....bb.......","....bb.......","....bb.......","....gg......."},
        new[]{"......g......",".....ggg.....","....ggggg....","...gg...gg...","..gg.....gg..",".gg.......gg.","..w.......w..","..w..ggg..w..","..w..g.g..w..","..w..g.g..w..","..wwwg.gwww.."}
    };
    static Texture2D[] signs=new Texture2D[5];
    static Texture2D Mark(int id){
        if(signs[id])return signs[id];
        var rows=shopMarks[id];
        var tex=new Texture2D(13,13,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
        for(int y=0;y<13;y++)for(int x=0;x<13;x++){
            char ch=y<rows.Length?rows[y][x]:'.';
            string tint=ch switch{'w'=>"FFF2CC",'l'=>"ABC1CC",'g'=>"FFC45E",'y'=>"BB6528",'b'=>"BE7742",'r'=>"EF6464",'R'=>"B53348",_=>"00000000"};
            ColorUtility.TryParseHtmlString("#"+tint,out var c);
            tex.SetPixel(x,12-y,c);
        }
        tex.Apply(false,true);return signs[id]=tex;
    }
    static void ShopSign(string key,float px,float py,float scale=1){
        int id=key switch{"Inn"=>0,"Guild"=>1,"Alchemy"=>2,"Forge"=>3,"Home15"=>4,_=>-1};
        if(id<0)return;
        Vector2 offset=id switch{0=>new Vector2(75,27),1=>new Vector2(72,16),2=>new Vector2(-53,34),3=>new Vector2(78,32),_=>new Vector2(46,24)};
        var original=GUI.matrix;
        GUI.matrix=original*Matrix4x4.TRS(new Vector3(Mathf.Round(px+offset.x*scale),Mathf.Round(py+offset.y*scale),0),Quaternion.identity,new Vector3(scale,scale,1));
        int arm=id==2?0:-40;
        Box(arm,-33,40,6,"231621");Box(arm+2,-32,36,2,"B48253");
        foreach(int i in new[]{-13,10}){Box(i,-29,4,13,"221928");Box(i+1,-28,2,10,"DBA354");}
        Trim(-22,-20,44,42,id==0?"243C52":id==2?"4B283F":"402B33","D09856");
        GUI.DrawTexture(new Rect(-13,-12,26,26),Mark(id));
        GUI.matrix=original;
    }
}
