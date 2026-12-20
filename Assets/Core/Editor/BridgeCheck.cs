using UnityEngine;
using UnityEditor.SceneManagement;
public static class BridgeCheck {
    static void Check(bool ok,string name){
        if(!ok) throw new System.Exception(name);
        Debug.Log("BRIDGE PASS "+name);
    }
    public static void Run(){
        EditorSceneManager.OpenScene("Assets/Main.unity");
        var g=Object.FindFirstObjectByType<GameClock>();
        g.InitializeCore(); g.Restart();
        Check(CoreWorldState.Map("slime-0")=="forest-slime-1" &&
            CoreWorldState.Map("slime-7")=="forest-slime-8" &&
            CoreWorldState.Map("egg")==CoreWorldState.Map("dragon") &&
            CoreWorldState.Map("golem")=="castle-golem" &&
            CoreWorldState.Map("slime--1")==null && CoreWorldState.Map("warden")==null,"IDs");
        int years=0,restores=0,resets=0;
        g.YearAdvanced.AddListener(y=>years++);
        g.WorldRestored+=()=>restores++;
        g.WorldReset+=()=>resets++;
        g.Advance(5);
        var p=g.CapturePlayer(); var a=g.Arena.Capture();
        Check(g.Age==28 && g.Attack==20 && g.Speed==90 && g.Reserve==10 &&
            g.WorldSnapshot().slimes.Count==2 && g.CameraTarget==g.hero,"10 years");
        g.Advance(5);
        Check(g.DragonStage==PracticeArena.DragonStage.Young,"core hatch at 20");
        Check(!g.RestoreRun(p,g.Arena.Capture()) && g.Years==20 && restores==0,"reject mixed years");
        g.Advance(5);
        Check(g.WorldSnapshot().slimes.Count==8,"30 years");
        for(int i=0;i<2;i++) Check(g.RestoreRun(p,a) &&
            g.WorldSnapshot().slimes.Count==2 && years==30 && restores==i+1,"restore without replay");
        g.Restart();
        Check(resets==1 && g.WorldSnapshot().elapsedYears==0,"reset");
        Check(g.RestorePlayer(p) && g.WorldSnapshot().slimes.Count==2,"legacy player only");
    }
}
