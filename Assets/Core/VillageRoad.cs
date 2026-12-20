using UnityEngine;
public sealed partial class GameClock {
    // Kingdom at half display scale. Sample the shadow, 22 screen pixels below the pivot.
    static readonly bool[,] road=new bool[1098,758];
    static void PathStrip(int radius,params int[] points){
        for(int i=2;i<points.Length;i+=2){
            Vector2 a=new Vector2(points[i-2],points[i-1]),b=new Vector2(points[i],points[i+1]);
            Vector2 d=b-a;
            for(int y=(int)Mathf.Min(a.y,b.y)-radius;y<=Mathf.Max(a.y,b.y)+radius;y++)
            for(int x=(int)Mathf.Min(a.x,b.x)-radius;x<=Mathf.Max(a.x,b.x)+radius;x++){
                Vector2 v=new Vector2(x,y)-a;
                if((v-d*Mathf.Clamp01(Vector2.Dot(v,d)/d.sqrMagnitude)).sqrMagnitude<=radius*radius)road[x,y]=true;
            }
        }
    }
    static GameClock(){
        // Plaza, west gate, training hall steps, bank and north road.
        PathStrip(39,470,373,544,373);
        PathStrip(16,31,378,143,404,254,389,330,373,433,382,478,376);
        PathStrip(9,331,376,331,327);
        PathStrip(16,508,366,508,304);
        PathStrip(18,445,367,427,320,421,264,421,206,501,205,587,201,621,193,666,166,806,187);
        PathStrip(11,669,168,669,134);
        PathStrip(11,736,179,742,151);
        // East road, chapel, apothecary, bridges and riverbank.
        PathStrip(13,548,365,562,364);
        PathStrip(16,550,365,600,349,651,350,725,373,745,374);
        PathStrip(10,668,355,668,316);
        PathStrip(12,736,375,822,375);
        PathStrip(16,824,375,918,395,984,388,1064,359);
        PathStrip(12,965,388,957,327);
        PathStrip(13,913,389,881,303,879,251,912,192,1014,184,1016,155);
        PathStrip(11,917,190,924,148);
        PathStrip(12,799,186,901,186);
        PathStrip(12,927,397,930,445,907,500,1001,485,996,459);
        PathStrip(12,909,498,875,564,878,598,994,589,1061,605);
        PathStrip(15,1004,593,1054,665,1047,688,1005,697);
        PathStrip(10,932,591,932,576);
        PathStrip(10,922,500,877,517,817,519);
        PathStrip(12,778,596,884,596);
        // South loop and shop approaches.
        PathStrip(16,507,402,545,475,518,532,539,590,527,681,403,701);
        PathStrip(10,539,595,566,585,645,585,702,593,775,596);
        PathStrip(11,526,651,477,644,471,631);
        PathStrip(13,539,534,645,511,711,481,747,437,747,392);
        PathStrip(10,646,515,636,485);
        PathStrip(12,647,514,667,593);
        PathStrip(12,527,535,400,538,344,537,275,516,266,456,285,394);
        PathStrip(9,353,535,353,503);
        PathStrip(9,443,534,443,504);
        PathStrip(14,411,536,350,630,318,645,212,656,100,629);
        PathStrip(10,311,644,313,614);
        PathStrip(11,214,653,215,635);
        PathStrip(11,97,627,96,603);
        PathStrip(12,129,629,144,529,216,530,273,517);
        PathStrip(12,141,526,87,504,62,474,57,393);
        // Western fork and farms.
        PathStrip(11,166,397,194,337);
        PathStrip(13,275,394,244,278,256,232,277,166,306,149,350,152,394,200,423,208);
        PathStrip(12,243,269,116,276);
        PathStrip(11,255,236,329,230,388,199);
        PathStrip(11,241,235,164,213,127,161,100,153);
        PathStrip(9,197,222,197,173);
        PathStrip(9,103,273,95,275);
    }
    static bool groundReady;
    static void BlockHouses(){
        if(groundReady)return;
        var ground=Resources.Load<TextAsset>("VillageGround").bytes;
        for(int y=0;y<758;y++)for(int x=0;x<1098;x++){
            int bit=y*1098+x;
            road[x,y]|=(ground[bit>>3]&(1<<(bit&7)))!=0;
        }
        // Tree trunks, not their seasonal canopies.
        foreach(int center in new[]{616,360}){
            int baseY=center==616?401:421;
            for(int i=-7;i<=7;i++)for(int j=-5;j<=5;j++)road[center+i,baseY+j]=false;
        }
        for(int y=321;y<=420;y++)for(int x=423;x<=590;x++){
            if(new Vector2((x-506)*.75f,y-373).sqrMagnitude<20*20 ||
              (Mathf.Abs(x-464)<17 || Mathf.Abs(x-549)<17) && (Mathf.Abs(y-335)<10 || Mathf.Abs(y-401)<10))
                road[x,y]=false;
        }
        // Use the same centers and sprite sizes as VillageArt.
        foreach(var h in WorldArt.Current.houses){
            var tex=WorldArt.Get(h.key);
            int x=Mathf.RoundToInt(h.x*1098f/2840),y=Mathf.RoundToInt(h.y*758f/2048);
            int w=Mathf.RoundToInt(tex.width*.185f),height=Mathf.RoundToInt(tex.height*.185f);
            for(int i=x-w;i<=x+w;i++)for(int j=y-height;j<=y+height;j++)road[i,j]=false;
        }
        groundReady=true;
    }
    public static bool OnRoad(Vector2 p){
        int x=Mathf.RoundToInt(549+25*p.x),y=Mathf.RoundToInt(389-25*p.y);
        return x>=0 && x<1098 && y>=0 && y<758 && road[x,y];
    }
    static Vector2 WalkRoad(Vector2 a,Vector2 b){
        if(OnRoad(b))return b;
        Vector2 x=new Vector2(b.x,a.y),y=new Vector2(a.x,b.y);
        if(OnRoad(x) && x!=a)return x;
        if(OnRoad(y))return y;
        return a;
    }
    public static readonly Vector2 HallDoor=new Vector2(-8.72f,2.04f);
    public static readonly Vector2 HallExit=new Vector2(-6.5f,-6);
    void SwitchHall(){
        InYard=!InYard;
        hero.position=InYard?Yard:HallDoor+Vector2.down*1.52f;
        facing=Vector2.right;
        StopPractice();roll=slash=flash=noticeTime=0;
        if(feedback)feedback.ResetView();
    }
}
