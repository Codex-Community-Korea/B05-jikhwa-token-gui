using UnityEngine;

public sealed partial class GameClock {
    public int KnightYear {get;private set;}=-1;
    public bool Herb {get;private set;}
    public bool Ally {get;private set;}
    public int Price=>Years<10?6:Years>=40 && !Crystal?10:4;
    string Town=>Price==6?"평온":Price==4?"번영":"쇠퇴";
    public static readonly Vector2 KnightSpot=new Vector2(2,1);
    public static readonly Vector2 HerbSpot=new Vector2(11.2f,5.05f);
    bool AtKnight=>!Inside && !InYard && Arena.Room==1 && !Ally && Near(KnightSpot);
    bool AtHerb=>Arena.Room==2 && !Herb && !Ally && Near(HerbSpot);
    string KnightStatus=>Ally?"기사 동행 · 활 지원":Herb?"광장 동쪽 기사에게 치유초 전달":KnightYear<0?"광장 동쪽 부상 기사":"숲 북동쪽 언덕의 치유초";
    void JoinKnight(){
        Ally=true; Herb=false;trailCount=0;FollowKnight(hero.position);
        Publish(); Notify("기사가 합류했습니다. 공격 +5");
    }
    bool KnightAction(){
        if(AtHerb){Herb=true;Notify("치유초를 얻었습니다. 마을 광장 동쪽 기사에게 전해 주세요.");return true;}
        if(!AtKnight)return false;
        if(Herb)JoinKnight();
        else{
            if(KnightYear<0)KnightYear=Years;
            Notify("부상 기사　이끼 숲 북동쪽 돌계단 위에 치유초가 자랍니다. 한 포기만 가져다주시겠습니까?");
        }
        return true;
    }
    static readonly string[] herbRows={
        "         ###",
        "       ##www##",
        "       #wygyw#",
        "       ##wyw##",
        "  ####   ###   ###",
        "  #hhl#  #s# ##hh#",
        "  #llls# #s##hlle#",
        "   #lse###s#llse#",
        "    ##se#lh#se##",
        " ######s#lh#s#####",
        " #hllle#slhs#lllh#",
        "  #hhlle#lh#elh#",
        "   ##les#ls#se#",
        "     ###sls###",
        "       #####"
    };
    static readonly string[] herbPalette={"172632","FFFAE3","FFD459","DC7942","C7F687","62C271","30885E","185349"};
    static void DrawHerb(float x,float bottom,int scale){
        if(Event.current.type!=EventType.Repaint)return;
        WorldArt.Center("Shadow",x,bottom,scale*5);
        for(int j=0;j<herbRows.Length;j++){
            string row=herbRows[j];
            for(int i=0;i<row.Length;i++){
                int n="#wyghlse".IndexOf(row[i]);
                if(n>=0)Box(x+(i-10)*scale,bottom+(j-herbRows.Length)*scale,scale,scale,herbPalette[n]);
            }
        }
    }
    // Hand-pixelled actors. The two boot poses share a fixed foot anchor.
    static readonly string[] swornKnight={
        "           #####",
        "         ##hhhdd##",
        "        #hdhhhdddd#",
        "       #hdhdddddddd#",
        "       #ddddddddddd#",
        "       #dwwwwwwwwtw#",
        "      #bdttwttttttd#",
        "      #bd#ssfffffff#",
        "       #dsffddfffdd#",
        "       #dssf#ffff#f#",
        "        #dsfffffsff#",
        "        #b#ssffffs#",
        "       #brr##ssss#b#",
        "      #brrRRR####rrr#",
        "     #br#wwtt#yy#RRb#",
        "    #br#wtmaa#gg#ttmw#",
        "    #br#ttmmmatttmmma#",
        "   #br#aaaaaaatwwtm##   ##",
        "   #br#yyyyyyy#ttma#   #w#",
        "  #br#ygvvvvvgy#mma#  #wt#",
        "  #br#yvwwywwvy#aaa# #wtm#",
        " #brb#yvvyyyvvy#ygg##wtm#",
        " #brb#yvvvyvvvy#gggy#tm#",
        " #brb#yvvvvvvvy#tm#gyg#",
        "#brrrb#yvvvvvy#tma#gy#",
        "#bbbrb#gyvvvyg#aaa##gg#",
        " ###bb##gyyyg#ddddd# #",
        "    ## #aaaa# #aaaa#",
        "       #mtma# #mtma#",
        "       #aaad# #aaad#",
        "      #ddddd# #ddddd#",
        "      ####### #######"
    };
    static readonly string[] apprentice={
        "        ####",
        "       #dhhd#",
        "       #hhdd#",
        "       #yyyy#",
        "     ##hhdhdd##",
        "    #dhhhhhdddd#",
        "   #dhdhdddddddd#",
        "   #dddddhdddddd#",
        "  #vvvcccccccccv#",
        " #cc#ddhdffddffd#",
        "#cv#dd#dsfffffff#",
        " ## #dsff#ffff#f#",
        "    #dsff#ffff#f#",
        "     #dssffffsff#",
        "       #ssffffs#        ##",
        "      #cv#####v#       #yg#",
        "     #ccctvvvtcc#     #yg#",
        "    #chccctvtcvvv#   #yg#",
        "    #cvcvvcwcv#ss#  #yg#",
        "    #tww#vvvvv#ff# #yg#",
        "    #ss#ggyyggg## #yg#",
        "    #ff#vvggvvv##ggg#",
        "     ##vvvgvvvcv#gg#",
        "      #cvvd#vvvc###",
        "      #ddd###ddd#",
        "      #aaa# #aaa#",
        "      #ttm# #ttm#",
        "     #dddd# #dddd#",
        "     ###### ######"
    };
    static readonly string[] teacher={
        "        ####",
        "       #ttma#",
        "       #mmaa#",
        "      ##gggg##",
        "     #twwtttmm#",
        "    #wttttmmmmma#",
        "   #ttmmmmmmaaaaa#",
        "   #mammmmaaaaaaa#",
        "   #aaaasfsaaffsa#",
        "   #am#sffmmffmmf#",
        "   #ms#sff#ffff#f#",
        "   #atsffffffffsf#",
        "    #amsffmmmmmff#",
        "     #mmtmmssmmm#",
        "    #gv#mmttttm#v#",
        "   #ygvv#mtwtm#vvg#",
        "   #yvvvv#mwm#vvvgy#",
        "  #ygvhhvv#m#vvhhvy#",
        "  #gvvhhvvv#vvvhhvg#",
        "  #vvvhhhvvwvvhhhvv#",
        "  #gggg#hhvvvhh#ggg#",
        "  #tttt#gggyggg#ttt#",
        "  #ssfs#vvvygvv#sfs#",
        "   ####vvvvggvvv###",
        "     #vvhhvgghhvv#",
        "     #vhhvvggvhhv#",
        "    #ggggggggggggg#",
        "     #aaa##  #aaa#",
        "     #ddd#   #ddd#",
        "    #ddddd#  #ddddd#",
        "    #######  #######"
    };
    static readonly string[] noviceRed={
        "           #####",
        "          #bhrrb#",
        "       #####bbrb#",
        "     ##hhhhhh###",
        "    #hhddddhhh#",
        "   #hdddddddhhd#",
        "   #dddddhdhdhd#",
        "   #dffffsdhhdd#",
        "   #ff#fffsdsdd#",
        "   #ff#fffsfsd#",
        "    #sfffsfsd#",
        "     #sssrrb#",
        "      #wrRrrr#",
        "     #wwwwrRrb#",
        "    #gs#tt#www#",
        "   #yg##tt#sfs#",
        "  #yg#yygggy##",
        " #yg#vvmvvvvm#",
        "#yg#vvvmvvvvvm#",
        " ##gggggggggggg#",
        "    #mm#   #mm#",
        "   #ddd#  #ddd#",
        "   #####  #####"
    };
    static readonly string[] noviceGreen={
        "     #######",
        "   ##ggyyggg##",
        "  #ggygggggggg#",
        "  #ggggggggdgg#",
        " #gyggggggddgd#",
        "  #gsfggffgdgd#",
        "  #ff#ffffsdsd#",
        "  #ff#ffffsff#",
        "   #sffffssg#",
        "    ##ssstt#",
        "     #wccvcc#",
        "     #cwcvcvc#",
        " ##  #cvcvctt#",
        " #yg##gyyygss#",
        "  #ygffggg#ff#",
        "   #yg#aaa###",
        "    #yg#ddd#",
        "    #t#yg#t#",
        "    #t##yg##",
        "   #dd# #ddd#",
        "   #### #####"
    };
    static readonly string[] sentinel={
        "             ##",
        "            #ww#",
        "      ##   #wtma#   ##",
        "     #wt# #wtmvva# #wt#",
        "     #tmv#wtmhvvva#tmv#",
        "    #avvvhvvyyggvvhvvva#",
        "    #avhhvygwwttgyvhhva#",
        "   #tmhvvygwtmmtwgyvvhmt#",
        "  #wtavvgwtaaaaamtwgvvatw#",
        " #wtmaagwta######atwgaamtw#",
        "#wtmvagwt##wwccww##twgavmtw#",
        "#tmvvaaag#wwccccww#gaaavvmt#",
        "#mvvaaagg#wcc##ccw#ggaaavvm#",
        "#avaahvgg#wcc##ccw#ggvhaava#",
        " #v#hhvag#wwccccww#gavhh#v#",
        "  # #vmvag#wwccww#gavmv# #",
        "    #vmtvag######gavtmv#",
        "     #mtwvyggaaggyvwtm#",
        "     #tvvvaayggyaaavvt#",
        "      #vvv#vtwwtv#vvv#",
        "       #v# #vttv# #v#",
        "        #  #vmmv#  #",
        "            #vv#",
        "             ##"
    };
    static readonly Texture2D[] actorFrames=new Texture2D[9];
    internal static Texture2D ActorFrame(int pose){
        if(actorFrames[pose])return actorFrames[pose];
        var rows=pose<2?swornKnight:pose==2?apprentice:pose==3?teacher:pose==4?noviceRed:pose==5?noviceGreen:sentinel;
        var tex=new Texture2D(30,rows.Length,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        string[] colors={"211624","302639","57445A","B8684D","FFD19B","FFF3CE","CFD2DB","838BA3","474864","86263A","C23A40","EE5B41","FFCE61","AD642E","274677","36AB92"};
        if(pose>=6){
            colors[1]="2C1E50";colors[2]="493574";colors[6]="D0AEFF";colors[7]="936FE2";
            colors[8]="6447A0";colors[14]="42316D";colors[15]=pose==7?"FF6336":"48E8F6";
            if(pose==7){colors[5]="FFDF84";colors[7]="EE7C62";}
            if(pose==8)for(int i=1;i<colors.Length;i++)colors[i]="FFFFFF";
        }
        var palette=new Color[colors.Length];
        for(int i=0;i<colors.Length;i++)ColorUtility.TryParseHtmlString("#"+colors[i],out palette[i]);
        var data=new Color32[30*rows.Length];
        for(int y=0;y<rows.Length;y++)for(int x=0;x<rows[y].Length;x++){
            int n="#dhsfwtmabrRygvc".IndexOf(rows[y][x]);
            if(n<0 || (pose<2 && x>=23 && y>=16 && y<=24))continue;
            int dx=pose==1 && y>=28?(x<13?2:-1):0;
            int dy=pose==1 && y>=28 && x<13?1:0;
            data[(rows.Length-y-1+dy)*30+x+dx]=palette[n];
        }
        tex.SetPixels32(data);tex.Apply(false,true);
        return actorFrames[pose]=tex;
    }
    // Follow the actual trail around corners instead of flipping across the hero.
    readonly Vector2[] knightTrail=new Vector2[32];
    int trailHead,trailCount;
    Vector2 companion,lastTrail;
    bool knightLeft;
    void FollowKnight(Vector2 pos){
        if(!Ally || Inside || InYard){trailCount=0;return;}
        if(trailCount==0 || (pos-lastTrail).sqrMagnitude>4){
            trailHead=0;trailCount=1;lastTrail=knightTrail[0]=pos;
            Vector2 offset=pos.x>0?Vector2.left:Vector2.right;
            companion=pos+offset*1.08f;
            if(Arena.Room==1 && !OnRoad(companion))companion=pos-offset*1.08f;
            knightLeft=companion.x>pos.x;
            return;
        }
        if((pos-lastTrail).sqrMagnitude<.0064f)return;
        lastTrail=pos;
        trailHead=(trailHead+1)%knightTrail.Length;
        knightTrail[trailHead]=pos;
        trailCount=Mathf.Min(knightTrail.Length,trailCount+1);
        float length=0;
        for(int i=1;i<trailCount;i++){
            int k=(trailHead-i+knightTrail.Length)%knightTrail.Length;
            length+=Vector2.Distance(knightTrail[k],knightTrail[(k+1)%knightTrail.Length]);
            if(length<1.05f || Vector2.Distance(pos,knightTrail[k])<.92f)continue;
            if(Mathf.Abs(pos.x-knightTrail[k].x)>.1f)knightLeft=pos.x<knightTrail[k].x;
            companion=knightTrail[k];return;
        }
        if((pos-companion).sqrMagnitude<.85f){
            Vector2 side=Mathf.Abs(facing.x)>.5f?Vector2.up:Vector2.right;
            foreach(int dir in new[]{1,-1}){
                Vector2 option=pos+side*dir;
                if(Mathf.Abs(option.x)>Limits.x || Mathf.Abs(option.y)>Limits.y)continue;
                if(Arena.Room==1 && !OnRoad(option))continue;
                companion=option;break;
            }
        }
    }
    void DrawKnight(){
        if(InYard || Inside || lesson>0 && lesson<8)return;
        if(Ally){
            if(trailCount==0)FollowKnight(hero.position);
            var foot=Pixel(companion);
            int pose=stepTime>0?(int)(stepTime*7)%2:0;
            WorldArt.Center("Shadow",foot.x,foot.y+22,13);
            if(Arena.BowReady)knightLeft=Arena.BowAim.x<0;
            GUI.DrawTextureWithTexCoords(DotRect(new Rect(foot.x,foot.y-7-pose,0,0),30,32),
                ActorFrame(pose),knightLeft?new Rect(1,0,-1,1):new Rect(0,0,1,1));
            DrawCompanionBow(foot);
        }else if(Arena.Room==1){
            var p=Pixel(KnightSpot);
            WorldArt.Center("NpcWoundedKnight",p.x,p.y-2,51);
        }else if(Arena.Room==2 && !Herb){
            var p=Pixel(HerbSpot);
            DrawHerb(p.x,p.y+12,2);
            if(Vector2.Distance(hero.position,HerbSpot)>2.7f)return;
            float glow=p.y-41+Mathf.Round(Mathf.Sin(fxClock*3)*3);
            Box(p.x-5,glow,11,3,"FFDE6D");Box(p.x-1,glow-4,3,11,"FFFFCC");

        }
    }
}
