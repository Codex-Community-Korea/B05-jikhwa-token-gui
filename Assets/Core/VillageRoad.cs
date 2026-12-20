using UnityEngine;
public sealed partial class GameClock {
    // Foot positions use half the displayed map resolution. Only solid objects block movement.
    static readonly bool[,] blocked=new bool[1098,758];
    static bool groundReady;
    // Landmarks below use the 900 x 649 survey of Kingdom, origin at top left.
    static void Barrier(float radius,params int[] points){
        for(int i=2;i<points.Length;i+=2){
            Vector2 a=new Vector2(points[i-2],points[i-1]), b=new Vector2(points[i],points[i+1]);
            Vector2 d=b-a;
            int x0=Mathf.Max(0,Mathf.FloorToInt((Mathf.Min(a.x,b.x)-radius)*1098/900));
            int y0=Mathf.Max(0,Mathf.FloorToInt((Mathf.Min(a.y,b.y)-radius)*758/649));
            int x1=Mathf.Min(1097,Mathf.CeilToInt((Mathf.Max(a.x,b.x)+radius)*1098/900));
            int y1=Mathf.Min(757,Mathf.CeilToInt((Mathf.Max(a.y,b.y)+radius)*758/649));
            for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
                Vector2 v=new Vector2(x*900f/1098,y*649f/758)-a;
                float t=d.sqrMagnitude==0?0:Mathf.Clamp01(Vector2.Dot(v,d)/d.sqrMagnitude);
                if((v-d*t).sqrMagnitude<=radius*radius)blocked[x,y]=true;
            }
        }
    }
    static void Trunks(params int[] points){
        for(int i=0;i<points.Length;i+=2)
            Barrier(5,points[i]-2,points[i+1],points[i]+2,points[i+1]);
    }
    static void BlockHouses(){
        if(groundReady)return;
        // Keep gates and bridges open between the wall segments.
        Barrier(8,25,286,13,231,24,76,108,38,186,19,277,29,335,47);
        Barrier(8,495,44,546,22,628,43,652,89);
        Barrier(8,20,366,15,413,23,507,34,554,128,610,221,596,300,621,406,626);
        Barrier(8,458,626,530,610,603,598,635,532);
        Barrier(10,330,130,500,130);
        Barrier(10,335,50,335,128); Barrier(10,495,49,495,128);
        Barrier(31,362,65,467,65);
        Barrier(12,328,150,393,150); Barrier(12,437,150,501,150);
        foreach(var tower in new[]{new Vector2Int(25,285),new Vector2Int(20,365),
            new Vector2Int(595,291),new Vector2Int(592,366),new Vector2Int(869,276),
            new Vector2Int(871,362),new Vector2Int(636,531),new Vector2Int(652,88)})
            Barrier(11,tower.x,tower.y-12,tower.x,tower.y);
        Barrier(8,405,628,460,628);
        Barrier(9,16,284,16,360);
        // Tree bases, including the two trees that change with age.
        Trunks(505,344,295,360,477,236,627,238,687,290,65,287,87,302,98,298,744,567);
        Barrier(8,607,212,647,225);
        Barrier(10,649,610,663,608);
        Barrier(14,844,460,898,427,899,478,871,479);
        Barrier(14,744,598,764,616,791,645);
        Barrier(12,875,170,898,107);Barrier(10,883,202,898,207);
        Barrier(12,716,26,847,24,895,44);Barrier(10,808,47,829,46);
        Barrier(13,9,14,55,7);Barrier(12,4,22,2,78);
        Barrier(14,1,582,58,640);Barrier(12,208,647,224,644);
        // Plaza planters, flower beds and planted borders.
        foreach(int x in new[]{381,450})foreach(int y in new[]{287,344})
            Barrier(6,x-6,y,x+6,y);
        foreach(var bed in new[]{
            (325,352,355),(461,349,491),(138,353,160),(48,413,65),(85,413,103),
            (129,281,148),(168,281,187),(48,223,66),(244,291,259),(198,123,216),
            (515,260,535),(560,260,576),(580,131,599),(729,123,747),
            (698,282,722),(705,355,723),(692,414,709),(729,414,746),
            (242,429,264),(330,437,348),(375,437,394),(146,539,164),
            (301,590,317),(541,582,559),(792,580,807)})
            Barrier(4,bed.Item1,bed.Item2,bed.Item3,bed.Item2);
        Barrier(7,248,366,268,366);Barrier(6,64,465,84,465);
        Barrier(6,567,455,582,455);Barrier(6,813,457,826,457);
        foreach(var h in WorldArt.Current.houses){
            var tex=WorldArt.Get(h.key);
            int x=Mathf.RoundToInt(h.x*1098f/2840),y=Mathf.RoundToInt(h.y*758f/2048);
            if(h.key=="Fountain"){
                Barrier(15,406,324,424,324);
                continue;
            }
            int w=Mathf.RoundToInt(tex.width*.185f),height=Mathf.RoundToInt(tex.height*.185f);
            for(int i=x-w;i<=x+w;i++)for(int j=y-height;j<=y+height;j++)blocked[i,j]=true;
        }
        groundReady=true;
    }
    public static bool OnRoad(Vector2 p){
        int x=Mathf.RoundToInt(549+25*p.x),y=Mathf.RoundToInt(389-25*p.y);
        return x>=0 && x<1098 && y>=0 && y<758 && !blocked[x,y];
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
        ClearTrail();InYard=!InYard;trained=false;
        hero.position=InYard?Yard:HallDoor+Vector2.down*1.52f;
        facing=Vector2.right;
        StopPractice();roll=slash=flash=noticeTime=0;
        if(feedback)feedback.ResetView();
    }
}
