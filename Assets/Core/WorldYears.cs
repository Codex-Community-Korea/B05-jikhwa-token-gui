using UnityEngine;
using System.Collections.Generic;

public sealed partial class GameClock {
    // Derive visuals from saved time, never from the number of frames spent in town.
    public int TreeStage=>Years>=50?3:Years>=30?2:Years>=10?1:0;
    static readonly Dictionary<(string,int),Texture2D> ageArt=new Dictionary<(string,int),Texture2D>();
    static Texture2D trees;
    static void AgeSprite(string key,int stage,float x,float y,float h,bool flip=false){
        if(stage==0){WorldArt.Center(key,x,y,h,flip);return;}
        if(!ageArt.TryGetValue((key,stage),out var sprite) || !sprite){
            var src=WorldArt.Get(key);
            var pixels=src.GetPixels32();
            for(int i=0;i<pixels.Length;i++){
                Color32 c=pixels[i];
                if(c.a==0)continue;
                int row=src.height-1-i/src.width;
                int col=i%src.width;
                if(key=="Forge"){
                    // Cool the hearth and weather the roof after the smith leaves.
                    float value=(c.r*3+c.g*5+c.b*2)/10f;
                    if(col<src.width*.39f && row>src.height*.59f)value*=.25f;
                    pixels[i]=new Color32((byte)(value*.79f),(byte)(value*.78f),(byte)(value*.85f),c.a);
                    continue;
                }
                if(row>src.height*(key=="NpcGuard"?.29f:.40f))continue;
                int rgb=(c.r<<16)|(c.g<<8)|c.b;
                int grey=rgb switch {
                    0xB46A44=>245,0x985035=>209,0x75402F=>162,0x49232A=>103,
                    0x795039=>216,0x553228=>147,_=>0};
                if(grey==0)continue;
                float amount=stage==2?1f:row>src.height*.27f?.75f:.28f;
                pixels[i]=Color32.Lerp(c,new Color32((byte)(grey-9),(byte)(grey-5),(byte)grey,c.a),amount);
            }
            sprite=new Texture2D(src.width,src.height,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
            sprite.SetPixels32(pixels);sprite.Apply(false,true);
            ageArt[(key,stage)]=sprite;
        }
        float w=Mathf.Round(h*sprite.width/sprite.height);
        GUI.DrawTextureWithTexCoords(new Rect(Mathf.Round(x-w/2),Mathf.Round(y-h/2),w,h),
            sprite,flip?new Rect(1,0,-1,1):new Rect(0,0,1,1));
    }
    void TownTrees(){
        if(!trees)trees=Resources.Load<Texture2D>("TownYears");
        int stage=TreeStage;
        float size=stage==0?74:stage==1?100:stage==2?124:138;
        void Tree(float x,float y,bool flip){
            float u=(stage%2)*.5f;
            WorldArt.Center("Shadow",x,y-3,size*.13f);
            float v=stage<2?.553f:.02f;
            GUI.DrawTextureWithTexCoords(new Rect(x-size/2,y-size,size,size),
                trees,new Rect(u+(flip?.497f:.003f),v,flip?-.494f:.494f,stage<2?.445f:.525f));
            if(stage<2)return;
            for(int i=0;i<5;i++){
                float t=Mathf.Repeat(fxClock*.23f+i*.2f,1);
                float dx=Mathf.Sin(i*41+t*5)*size*.39f;
                Box(x+Mathf.Round(dx),y-size+Mathf.Round(t*size),5,3,i%2==0?"FFCC50":"D75E29");
            }
        }
        Tree(613,346,false);Tree(102,385,true);
    }
}
