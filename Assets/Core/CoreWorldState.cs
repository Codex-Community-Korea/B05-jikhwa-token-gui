using System;
using System.Collections.Generic;
using UnityEngine;

// Read-only projection for WorldProgress.Restore. Never a second save slot.
[Serializable]
public sealed class CoreWorldState {
    public int elapsedYears,nextSlimeId;
    public List<int> slimes=new List<int>();
    public bool dragonDefeated,golemDefeated;
    public static bool Slime(string id,out int n){
        n=0;
        if(id==null || !id.StartsWith("slime-",StringComparison.Ordinal) ||
           !int.TryParse(id.Substring(6),System.Globalization.NumberStyles.None,
             System.Globalization.CultureInfo.InvariantCulture,out int index) ||
           index==int.MaxValue || id!="slime-"+index) return false;
        n=index+1; return true;
    }
    public static string Map(string id){
        if(Slime(id,out int n)) return "forest-slime-"+n;
        if(id=="egg" || id=="dragon") return "forest-dragon";
        if(id=="golem") return "castle-golem";
        return null;
    }
}
public sealed partial class GameClock {
    public event Action WorldReset,WorldRestored;
    public Transform CameraTarget => hero;
    // WorldLab v1 uses 30 years. All combat/UI decisions must read this stage.
    public PracticeArena.DragonStage DragonStage => Arena.Stage;
    public CoreWorldState WorldSnapshot()=>Arena.ProjectWorld(Years);
    public void RefreshStats()=>Publish();
}
