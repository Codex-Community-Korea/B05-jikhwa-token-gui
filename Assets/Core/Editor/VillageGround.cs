using UnityEngine;
using UnityEditor;
using System.IO;

// Bake the ground once so players don't need a readable copy of the large map.
public static class VillageGround {
    [MenuItem("Tools/Bake village ground")]
    public static void Bake(){
        var map=new Texture2D(2,2);
        map.LoadImage(File.ReadAllBytes("Assets/World/Art/Kingdom.png"));
        var pixels=map.GetPixels32();
        var bits=new byte[(1098*758+7)/8];
        for(int y=2;y<756;y++)for(int x=2;x<1096;x++){
            int cx=(2*x+1)*map.width/2196,cy=map.height-1-(2*y+1)*map.height/1516;
            int ground=0;
            for(int j=-4;j<=4;j+=2)for(int i=-4;i<=4;i+=2){
                var p=pixels[(cy+j)*map.width+cx+i];
                bool grass=p.g>=130 && p.g>p.r && p.r>p.b+15 && p.g>p.b+45;
                bool path=p.r>=197 && p.r>p.g && p.g>=160 && p.g>p.b+14;
                if(grass || path)ground++;
            }
            int bit=y*1098+x;
            if(ground>=17)bits[bit>>3]|=(byte)(1<<(bit&7));
        }
        Object.DestroyImmediate(map);
        const string file="Assets/Core/Resources/VillageGround.bytes";
        File.WriteAllBytes(file,bits);
        AssetDatabase.ImportAsset(file);
    }
}
