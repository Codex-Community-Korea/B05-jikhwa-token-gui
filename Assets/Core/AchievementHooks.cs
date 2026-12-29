using UnityEngine;

public sealed partial class GameClock {
    AchievementManager achievements;
    public AchievementManager Achievements => achievements ?? (achievements=AchievementManager.Create());
#if UNITY_EDITOR
    public void UseAchievementTestStore(string suffix){
        if(Application.isPlaying) throw new System.InvalidOperationException();
        achievements=AchievementManager.TestStore(suffix);
    }
#endif
    int knownTown,knownTraining;

    int TownMask => (HelpYear>=0?1:0) | (ForgeYear>=0?2:0) | (Blade?4:0) | (Reward?8:0);

    void ConnectAchievements(){
        knownTown=TownMask; knownTraining=Training;
        YearAdvanced.AddListener(OnAchievementYear);
        EnemyDefeated.AddListener(OnAchievementEnemy);
    }
    void OnAchievementYear(int elapsed){
        bool success=Training>knownTraining;
        knownTraining=Training;
        Achievements.Year(Rules.startAge+elapsed,success,Training);
        if(Age>=Rules.ageLimit) Achievements.Defeat();
    }
    void OnAchievementEnemy(string id){
        if(id=="demon-king"){
            if(VictoryAge>0) Achievements.Victory(VictoryAge,Route,Blade && Crystal,Rules.ageLimit);
        }else Achievements.Kill(id);
    }
    void BeginAchievementRun(){
        knownTown=TownMask; knownTraining=Training;
        Achievements.Begin();
    }
    void RestoreAchievementRun(PlayerState state){
        knownTown=TownMask; knownTraining=Training;
        Achievements.Attach(state.achievementRun,Route=="마왕전 체험");
    }
    // Existing NPC code has no UnityEvent. Check rising edges only, never scan restored values as new.
    void ObserveTown(){
        int added=TownMask & ~knownTown;
        knownTown=TownMask;
        if((added&1)!=0) Achievements.ReportNpc("child");
        if((added&2)!=0) Achievements.ReportNpc("forge");
        if((added&4)!=0) Achievements.ReportNpc("blade");
        if((added&8)!=0) Achievements.ReportNpc("reward");
    }
    void OnApplicationPause(bool paused){ if(paused) achievements?.Flush(); }
    void OnApplicationQuit(){ achievements?.Flush(); }
    void OnDestroy(){
        ReleaseFeast();ClearSeason();
        DisposeSound();
        YearAdvanced.RemoveListener(OnAchievementYear);
        EnemyDefeated.RemoveListener(OnAchievementEnemy);
        achievements?.Flush();
    }
}
