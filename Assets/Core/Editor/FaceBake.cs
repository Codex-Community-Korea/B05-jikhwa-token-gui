using System.IO;
using UnityEditor;
using UnityEngine;

// Portraits are drawn at one texel per map dot. Sample the large source sheets once here
// instead of shipping them and resampling on the player's device.
// After editing a sheet in Editor/Resources/HeroUI, run Tools > Bake portraits.
public static class FaceBake {
    static readonly string[] sheets={"Cast","Villagers","Bakery","Royal"};
    // Source sheet and cells per side for each baked file. The last two are world sprites.
    static readonly int[] pages={0,1,2,3,3,3},counts={4,4,2,2,2,2};
    static string PathOf(int i)=>$"Assets/Core/Resources/HeroUI/Faces{i}.png";
    static Color32[] Sample(int index,out int side){
        int page=pages[index],count=counts[index],dots=GameClock.FaceSize(index);
        var atlas=Resources.Load<Texture2D>("HeroUI/"+sheets[page]);
        side=count*dots;
        var source=atlas.GetPixels32();
        var pixels=new Color32[side*side];
        // Sample cell centres so no smoothing reaches the pixel art.
        for(int y=0;y<side;y++)for(int x=0;x<side;x++){
            int sx=(2*x+1)*atlas.width/(2*side),sy=(2*y+1)*atlas.height/(2*side);
            var c=source[sy*atlas.width+sx];
            c.a=(byte)(c.a<191?0:255);
            if(page==1 && x%dots>=dots-4){
                int tile=(count-1-y/dots)*count+x/dots;
                if(tile==9 || tile==14)c.a=0;
            }
            pixels[y*side+x]=c;
        }
        return pixels;
    }
    [MenuItem("Tools/Bake portraits")]
    public static void Bake(){
        for(int i=0;i<pages.Length;i++){
            var pixels=Sample(i,out int side);
            var texture=new Texture2D(side,side,TextureFormat.RGBA32,false);
            texture.SetPixels32(pixels);texture.Apply();
            File.WriteAllBytes(PathOf(i),texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(PathOf(i));
            var importer=(TextureImporter)AssetImporter.GetAtPath(PathOf(i));
            importer.npotScale=TextureImporterNPOTScale.None;
            importer.mipmapEnabled=importer.isReadable=importer.alphaIsTransparency=false;
            importer.filterMode=FilterMode.Point;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        Debug.Log("FACES_OK");
    }
    // Fails when a source sheet was edited without baking again.
    public static void Check(){
        for(int i=0;i<pages.Length;i++){
            var expected=Sample(i,out int side);
            var baked=new Texture2D(2,2);
            baked.LoadImage(File.ReadAllBytes(PathOf(i)));
            var actual=baked.GetPixels32();
            bool same=baked.width==side && actual.Length==expected.Length;
            for(int k=0;same && k<actual.Length;k++)
                same=actual[k].a==expected[k].a && (expected[k].a==0 || actual[k].r==expected[k].r && actual[k].g==expected[k].g && actual[k].b==expected[k].b);
            Object.DestroyImmediate(baked);
            var shipped=Resources.Load<Texture2D>("HeroUI/Faces"+i);
            if(!same || shipped.width!=side || shipped.filterMode!=FilterMode.Point)throw new System.Exception("Portraits need baking: "+i);
        }
        Debug.Log("PASS portraits match their source sheets");
    }
}
