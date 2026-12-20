using UnityEngine;
using UnityEditor;
public static class BadgeCheck {
    public static void Run(){
        var all=Resources.Load<AchievementCatalog>("HeroAchievements").entries;
        int count=0;
        foreach(var a in all){
            var path="Assets/Core/Resources/AchievementBadges/"+a.id+".png";
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);
            if(imp.mipmapEnabled || imp.filterMode!=FilterMode.Point || imp.textureCompression!=TextureImporterCompression.Uncompressed){
                imp.mipmapEnabled=false; imp.filterMode=FilterMode.Point;
                imp.textureCompression=TextureImporterCompression.Uncompressed;
                imp.alphaIsTransparency=true;
                imp.SaveAndReimport();
            }
            var tex=Resources.Load<Texture2D>("AchievementBadges/"+a.id);
            if(!tex || tex.width!=32 || tex.height!=32) throw new System.Exception(a.id);
            count++;
        }
        if(count!=30) throw new System.Exception("Expected 30 badges");
        Debug.Log("BADGES_OK 30");
        foreach(string id in new[]{"HudFrame","StatsBar","Hero","Dawn","Dusk"}){
            var imp=(TextureImporter)AssetImporter.GetAtPath("Assets/Core/Resources/HeroUI/"+id+".png");
            if(imp.mipmapEnabled || imp.filterMode!=FilterMode.Point || imp.textureCompression!=TextureImporterCompression.Uncompressed || imp.npotScale!=TextureImporterNPOTScale.None){
                imp.npotScale=TextureImporterNPOTScale.None;
                imp.mipmapEnabled=false; imp.filterMode=FilterMode.Point;
                imp.textureCompression=TextureImporterCompression.Uncompressed;
                imp.SaveAndReimport();
            }
            var tex=Resources.Load<Texture2D>("HeroUI/"+id);
            if(!tex || tex.width!=(id=="HudFrame"?392:id=="StatsBar"?888:id=="Hero"?40:320) || tex.height!=(id=="HudFrame"?132:id=="StatsBar"?108:id=="Hero"?40:200))
                throw new System.Exception("HUD art: "+id);
        }
        Debug.Log("HUD_OK");
        var world=WorldArt.Current;
        if(world.images.Length!=98 || world.houses.Length!=33) throw new System.Exception("World art counts");
        foreach(var image in world.images){
            if(!image || image.filterMode!=FilterMode.Point || WorldArt.Get(image.name)!=image)
                throw new System.Exception("World texture: "+image);
        }
        foreach(var age in new[]{38,58,75})
        foreach(var frame in new[]{"Hero","Walk0","Walk1","Walk2","Walk3"}){
            var tex=WorldArt.Get(frame+"Age"+age);
            if(!tex.isReadable || tex.GetPixels32().Length!=tex.width*tex.height)
                throw new System.Exception("AgeSprite read failed "+tex.name);
            Debug.Log("PASS age pixels "+tex.name);
        }
        foreach(var site in world.houses) WorldArt.Get(site.key);
        Debug.Log("WORLD_ART_OK 98 / 33");
        int itemCount=0;
        foreach(GameClock.ItemArt kind in System.Enum.GetValues(typeof(GameClock.ItemArt))){
            var path="Assets/Core/Resources/HeroItems/"+kind+".png";
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);
            if(imp.mipmapEnabled || imp.filterMode!=FilterMode.Point || imp.textureCompression!=TextureImporterCompression.Uncompressed || !imp.alphaIsTransparency){
                imp.mipmapEnabled=false; imp.filterMode=FilterMode.Point;
                imp.textureCompression=TextureImporterCompression.Uncompressed;
                imp.alphaIsTransparency=true; imp.SaveAndReimport();
            }
            var icon=Resources.Load<Texture2D>("HeroItems/"+kind);
            if(!icon || icon.width!=32 || icon.height!=32 || icon.filterMode!=FilterMode.Point)
                throw new System.Exception(kind.ToString());
            itemCount++;
        }
        Debug.Log("ITEMS_OK "+itemCount);
        foreach(HeroFX.Kind kind in System.Enum.GetValues(typeof(HeroFX.Kind))){
            var path="Assets/Core/Resources/HeroFX/"+kind+".png";
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);
            if(imp.mipmapEnabled || imp.filterMode!=FilterMode.Point || imp.textureCompression!=TextureImporterCompression.Uncompressed){
                imp.mipmapEnabled=false; imp.filterMode=FilterMode.Point;
                imp.textureCompression=TextureImporterCompression.Uncompressed;
                imp.alphaIsTransparency=true; imp.SaveAndReimport();
            }
            var sheet=Resources.Load<Texture2D>("HeroFX/"+kind);
            if(!sheet || sheet.width!=512 || sheet.height!=64) throw new System.Exception(kind.ToString());
        }
        Debug.Log("FX_OK "+System.Enum.GetValues(typeof(HeroFX.Kind)).Length);
    }
}
