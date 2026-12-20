#if HERO_WORLD
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using FastForwardHero.World;
using UnityEngine.UI;

public static class WorldPrefabCheck {
    static void Check(bool ok,string name){
        if(!ok) throw new System.Exception(name);
        Debug.Log("WORLD PASS "+name);
    }
    static T Spawn<T>(string file) where T:Component {
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/World/Prefabs/"+file+".prefab");
        return ((GameObject)PrefabUtility.InstantiatePrefab(asset)).GetComponent<T>();
    }
    static string Value(HudView h,string key)=>
        ((Text)new SerializedObject(h).FindProperty(key).objectReferenceValue).text;
    public static void Run(){
        EditorSceneManager.OpenScene("Assets/Main.unity");
        var g=Object.FindFirstObjectByType<GameClock>();
        var v=Spawn<WorldView>("Village");
        var h=Spawn<HudView>("HUD");
        var roof=(SpriteRenderer)new SerializedObject(v).FindProperty("roof").objectReferenceValue;
        var b=g.gameObject.AddComponent<WorldBridge>();
        b.clock=g; b.village=v; b.hud=h;
        b.villageCamera=Object.FindFirstObjectByType<Camera>();
        g.InitializeCore(); g.Restart();
        b.Bind();
        b.AlignView();
        Check(b.Target==g.hero && g.externalVillage && g.externalStats &&
            b.villageCamera.orthographicSize>=6 && Value(h,"ageValue")=="18","bind camera HUD");
        var original=roof.sprite;
        g.Advance(5);
        Check(roof.sprite && original && roof.sprite!=original && v.Progress.ElapsedYears==10 &&
            Value(h,"ageValue")=="28" && Value(h,"attackValue")=="20" &&
            Value(h,"speedValue")=="90%" && Value(h,"slowValue")=="10","roof and HUD");
        g.SelectRoom(2);g.Arena.Slash(new Vector2(3,0),Vector2.right,500);
        Check(v.Progress.LivingSlimeIds().Count()==g.Arena.Count(2) && g.Arena.Count(2)<2,"slime defeat");
        g.SelectRoom(5);g.Arena.Slash(new Vector2(4,0),Vector2.right,500);
        Check(!v.Progress.DragonAlive,"egg defeat");
        var player=g.CapturePlayer(); var arena=g.Arena.Capture();
        int events=0; g.YearAdvanced.AddListener(y=>events++);
        g.Advance(10);
        g.SelectRoom(4);g.Arena.Slash(new Vector2(2,0),Vector2.right,500);
        Check(v.Progress.MainGateOpen,"gate");
        for(int i=0;i<2;i++){
            Check(g.RestoreRun(player,arena) && v.Progress.ElapsedYears==10 &&
                !v.Progress.MainGateOpen && !v.Progress.DragonAlive && events==20 &&
                v.Progress.LivingSlimeIds().SequenceEqual(g.WorldSnapshot().slimes.Select(WorldProgress.SlimeId)),
                "restore "+i);
        }
        g.Restart();
        Check(v.Progress.ElapsedYears==0 && v.Progress.DragonAlive && roof.sprite==original,"reset");
        var z=Vector2.zero;
        g.Tick(5,z,Vector2.right,true,false,true,false);
        g.Tick(3,z,z,false,false,false,true);
        Check(Value(h,"attackValue")=="30" && Value(h,"slowValue")=="7" &&
            Value(h,"ageValue")=="28" && Value(h,"speedValue")=="90%","training and slow");
        g.Restart();
        b.Unbind();
        g.Advance(5);
        Check(!g.externalStats && !g.externalVillage && v.Progress.ElapsedYears==0,"detach");
        Debug.Log("WORLD_OK");
    }
}
#endif
