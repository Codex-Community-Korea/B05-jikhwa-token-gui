using UnityEngine;

public sealed partial class GameClock {
    // Castle art uses 30 design dots per world unit. Centre (0,0) is the combat origin.
    const int CW=864, CH=768, CY=288;
    static Texture2D throneHall,highWall;
    void CastleScene(bool indoors){
        if(!throneHall && indoors)throneHall=CastleTiles(true);
        if(!highWall && !indoors)highWall=CastleTiles(false);
        var tex=indoors?throneHall:highWall;
        if(drawingMini){
            var lim=Limits;
            float w=lim.x*100+96,h=lim.y*100+66;
            GUI.DrawTextureWithTexCoords(new Rect(480-w/2,300-h/2,w,h),tex,
                new Rect(.5f-w*.3f/CW,1-(CY+h*.3f)/CH,w*.6f/CW,h*.6f/CH));
            return;
        }
        float density=GUI.matrix.m00/DotSize;
        var area=DotRect(new Rect(480,300+(CH/2-CY)/.6f,0,0),
            Mathf.RoundToInt(CW*density/.6f),Mathf.RoundToInt(CH*density/.6f));
        GUI.DrawTexture(area,tex);
        void Mark(int x,int y,int w,int h,string col){
            Box(area.x+(CW/2+x)*area.width/CW,area.y+(CY+y)*area.height/CH,w*area.width/CW,h*area.height/CH,col);
        }
        void Fire(int x,int y){
            int pulse=(int)(fxClock*8+x+350)%4;
            for(int i=0;i<4;i++){
                int j=(pulse+i)%4;
                Mark(x-6+i*3,y-6-j*2,4,6+j*2,"D84131");
                Mark(x-5+i*3,y-3-j,2,3+j,"FFAB36");
            }
            Mark(x-3,y-4,6,4,"FFEA99");
            Mark(x+pulse-1,y-13-2*pulse,2,2,"FFC464");
        }
        foreach(int side in new[]{-1,1}){
            if(indoors){Fire(side*81,-93);Fire(side*247,38);Fire(side*170,172);}
            else{Fire(side*58,99);Fire(side*58,236);}
        }
        if(!indoors){
            bool open=Arena.Count(3)==0;
            for(int j=-2;j<=2;j++)Mark(212+j*7,-136,3,open?7:38,"221924");
            Mark(196,-132,34,3,open?"FAD075":"996A51");
            if(Years<40)for(int i=0;i<4;i++){
                Mark(-236,-115+i*6,46,6,"26202D");
                for(int k=0;k<3;k++)Mark(-235+k*15,-115+6*i,13,5,i%2==0?"645262":"86717A");
            }
        }
    }
    static Texture2D CastleTiles(bool hall){
        var pixels=new Color32[CW*CH];
        var rng=new System.Random(hall?406:103);
        const int ink=0x16131f,shade=0x2b2539,gold=0xbb7747,lit=0xf4c479;
        Color32 ColorOf(int col)=>new Color32((byte)(col>>16),(byte)(col>>8),(byte)col,255);
        void R(int x,int y,int w,int h,int col){
            int x0=Mathf.Max(0,CW/2+x),x1=Mathf.Min(CW,CW/2+x+w);
            int y0=Mathf.Max(0,CY+y),y1=Mathf.Min(CH,CY+y+h);
            var c=ColorOf(col);
            for(int j=y0;j<y1;j++){
                int row=(CH-1-j)*CW;
                for(int i=x0;i<x1;i++)pixels[row+i]=c;
            }
        }
        void D(int x,int y,int r,int col){
            for(int i=-r;i<=r;i++){int w=r-Mathf.Abs(i);R(x-w,y+i,w*2+1,1,col);}
        }
        void Masonry(int left,int top,int width,int height,int w,int h,int[] colors,int rim){
            R(left,top,width,height,ink);
            for(int y=top,j=0;y<top+height;y+=h,j++)
                for(int x=left-j%2*(w/2);x<left+width;x+=w){
                    int a=Mathf.Max(left,x),b=Mathf.Min(left+width,x+w),n=b-a;
                    int k=Mathf.Min(h,top+height-y);
                    R(a+1,y+1,n-1,k-1,colors[rng.Next(colors.Length)]);
                    R(a+2,y+1,n-3,1,rim);R(a+1,y+k-2,n-1,1,shade);
                    if(n>6){R(a+3,y+3,rng.Next(1,n/3),1,rim);R(a+n-3,y+1,2,1,shade);}
                }
        }
        var blocks=new[]{0x3c3448,0x484054,0x423a4c,0x383345};
        var floor=hall?new[]{0x413747,0x44394c,0x493c50,0x42384c}:new[]{0x70616a,0x685f6b,0x625866,0x746372};
        void Banner(int x,int y,int h){
            R(x-17,y-3,35,6,ink);R(x-17,y-2,35,2,gold);
            for(int j=-12;j<=12;j++){
                int n=h-Mathf.Abs(j);
                R(x+j,y,1,n+2,ink);R(x+j,y+1,1,n-3,j%6==0?0x541028:0x882039);
                R(x+j,y+n-5,1,2,gold);
            }
            for(int i=-8;i<=8;i++){
                int n=Mathf.Abs(i);
                R(x-n,y+18+i,2*n+1,1,gold);
                if(n>2)R(x-n+2,y+18+i,n*2-3,1,0x662139);
            }
            R(x-8,y+9,17,2,lit);R(x-8,y+26,17,2,lit);
        }
        void Pillar(int x,int y,int h){
            R(x-16,y-h,32,h,ink);R(x-12,y-h,24,h-6,0x392e43);
            R(x-10,y-h,4,h-8,0x70617c);R(x+5,y-h,4,h-8,shade);
            for(int j=16;j<h-10;j+=17)R(x-12,y-j,24,2,ink);
            for(int i=0;i<3;i++){
                int a=y-6*i;int w=18-i*2;
                R(x-w,a-6,w*2,7,ink);R(x-w+2,a-5,w*2-4,4,0x574561);
                R(x-w+2,a-5,w*2-4,1,i==2?gold:0x958096);
            }
        }
        void Torch(int x,int y){
            R(x-6,y,12,15,ink);R(x-3,y,6,14,0x976544);R(x-1,y,2,14,lit);
            R(x-9,y,18,6,ink);R(x-7,y+1,14,2,gold);
            R(x-8,y+13,16,5,ink);R(x-6,y+14,12,2,0x73617a);
        }
        void Portal(int x){
            for(int j=0;j<=26;j++){
                int tip=-155+Mathf.Max(0,j-10);
                foreach(int s in new[]{-1,1}){
                    R(x+j*s,tip,1,-100-tip,ink);
                    if(j<=22)R(x+j*s,tip+4,1,-104-tip,0x967573);
                    if(j<=17)R(x+j*s,tip+10,1,-108-tip,0x231928);
                }
            }
            R(x-25,-103,50,4,0xb79b88);D(x,-149,5,gold);D(x,-149,2,lit);
        }
        R(-CW/2,-CY,CW,CH,ink);
        if(hall){
            Masonry(-420,-260,840,166,32,13,blocks,0x514661);
            Masonry(-252,-96,504,480,30,15,floor,0x58495d);
            for(int side=-1;side<=1;side+=2){
                int x=side*255;
                Masonry(side==1?247:-420,-96,173,408,26,15,blocks,0x453952);
                for(int j=-100;j<=232;j+=66)Pillar(x,j,64);
                for(int j=0;j<3;j++){
                    int u=side*(49+76*j);
                    for(int k=-17;k<=17;k++){
                        int y=-205+Mathf.Abs(k);
                        R(u+k,y,1,-115-y,ink);
                        if(Mathf.Abs(k)<14){
                            R(u+k,y+6,1,-127-y,k%7==0?0x372849:0x66418a);
                            R(u+k,y+7,1,13,0xbd7198);
                        }
                    }
                    for(int k=-14;k<=14;k+=7)D(u+k,-152+Mathf.Abs(k),3,0xda8894);
                    R(u-14,-136,28,3,shade);
                    Pillar(u+side*36,-96,155);Banner(u+side*36,-174,55);
                }
            }
            for(int j=0;j<6;j++){
                int y=-102+j*9,w=95+j*6;
                R(-w,y,2*w,10,ink);R(2-w,y+1,2*w-4,5,0x65526a);R(2-w,y+1,2*w-4,2,0xb38a7c);
            }
            for(int y=-115;y<332;y++){
                int w=y< -50?43:56;
                R(-w,y,w*2,1,0x361328);R(3-w,y,2*w-6,1,y< -50 && y%9< -5?0x5f162a:0x85223a);
                for(int side=-1;side<=1;side+=2){
                    int x=side*(w-5);
                    R(x-1,y,2,1,gold);R(x-side*6,y,1,1,0xce8050);
                }
            }
            for(int y=-37;y<=323;y+=19)for(int side=-1;side<=1;side+=2){D(side*48,y,3,lit);D(side*48,y,1,0x742038);}
            for(int r=39;r>0;r-=2){D(0,37,r,r==39?0xc58b57:r==33?0x9e4b42:0x782137);}
            for(int j=-17;j<=17;j++){
                int n=Mathf.Abs(j);R(-n,37+j,n*2+1,1,0xc2744d);
                if(n>3)R(-n+3,37+j,n*2-5,1,0x832840);
            }
            R(-19,18,39,3,gold);R(-19,54,39,3,gold);
            for(int j=-35;j<=35;j++){
                int y=-182+Mathf.Abs(j)%14;
                R(j,y,1,-77-y,ink);R(j,y+5,1,-88-y,0xa46643);
                R(j,y+9,1,-94-y,0x49182d);
            }
            D(0,-155,14,ink);D(0,-155,10,gold);D(0,-155,6,0xfa4341);D(-1,-157,2,lit);
            foreach(int side in new[]{-1,1}){
                R(side*34-7,-106,14,29,ink);R(side*34-5,-105,10,6,gold);
                Torch(side*81,-93);Torch(side*247,38);Torch(side*170,172);
                for(int i=0;i<3;i++)Banner(264*side,-81+66*i,42);
            }
        }else{
            for(int y=-CY;y<CH-CY;y+=8){
                int n=Mathf.Clamp((y+CY)/12,0,25);
                R(-CW/2,y,CW,8,0x483951+n*0x030203);
            }
            for(int layer=0;layer<3;layer++){
                for(int x=-CW/2;x<CW/2;x+=4){
                    int y=Mathf.RoundToInt(-152+layer*13+21*Mathf.Sin(x*.021f+layer)+13*Mathf.Sin(x*.066f)+rng.Next(7));
                    R(x,y,4,520,layer==0?0x805568:layer==1?0x543f59:0x372f45);
                }
            }
            for(int i=0;i<160;i++){
                int x=rng.Next(-420,421),y=rng.Next(-100,420);
                int h=rng.Next(15,57);
                R(x,y,9,h,0x2b263b);
                for(int j=0;j<7;j++)R(x+j-2,y-2*j,13-2*j,3,0x282238);
                R(x+4,y+6,2,5,0xbd8864);
            }
            Masonry(-254,84,508,186,28,13,blocks,0x5c4c60);
            for(int x=-210;x<=210;x+=42)Banner(x,118,59);
            Masonry(-258,-142,516,52,27,10,blocks,0x968590);
            Masonry(-248,-104,496,216,29,14,floor,0x94818a);
            for(int x=-258;x<255;x+=32){
                R(x,-155,23,22,ink);R(x+2,-153,19,19,0x746773);R(x+2,-153,19,3,0xbba494);
            }
            for(int s=-1;s<=1;s+=2){
                Portal(s*213);
                Masonry(s>0?245:-266,-111,21,228,21,14,blocks,0x8e8188);
                for(int i=0;i<8;i++)R(s*254-10,-110+i*30,22,12,0xa39494);
                Masonry(s>0?51:-260,98,209,20,24,8,blocks,0x98818b);
                for(int x=67;x<252;x+=29){
                    R(x*s-9,86,20,23,ink);R(x*s-7,88,16,19,0x645869);R(x*s-7,88,16,4,0xaa9391);
                }
                for(int j=0;j<3;j++)Banner(s*(100+60*j),-137,29);
            }
            for(int j=0;j<22;j++){
                int y=99+9*j;
                R(-51,y,102,9,ink);R(-48,y,96,6,0x82717a);R(-48,y,96,2,0xc8ae99);
                R(-48+rng.Next(9,84),y,1,6,0x443543);
                for(int side=-1;side<=1;side+=2){
                    int x=side*57;
                    R(x-8,y,17,10,ink);R(x-6,y+1,13,9,0x5e5163);R(x-6,y+1,13,2,0x988391);
                }
            }
            Masonry(-254,283,508,175,32,14,floor,0x968691);
            foreach(int s in new[]{-1,1}){Torch(s*58,99);Torch(s*58,236);}
        }
        var art=new Texture2D(CW,CH,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        art.SetPixels32(pixels);art.Apply(false,true);
        return art;
    }
}
