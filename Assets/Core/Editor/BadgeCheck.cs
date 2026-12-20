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
    }
}
