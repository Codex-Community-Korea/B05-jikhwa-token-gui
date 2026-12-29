using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
public static class ReleaseHero {
    public static void Build(){
        BadgeCheck.Run();
        AchievementCheck.All();
        FeedbackCheck.Run();
        GolemCheck.Run();
        StoryCheck.Run();
        ChoiceCheck.Run();
        AgeCheck.Run();
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Main.unity");
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth=1152;
        PlayerSettings.defaultScreenHeight=720;
        PlayerSettings.resizableWindow=true;
        PlayerSettings.productName="Fast Forward Hero";
        PlayerSettings.companyName="HeroTeam";
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Main.unity",true),new EditorBuildSettingsScene("Assets/World/Scenes/WorldLab.unity",true)};
        AssetDatabase.SaveAssets();
        var report=BuildPipeline.BuildPlayer(new[]{"Assets/Main.unity","Assets/World/Scenes/WorldLab.unity"},"../Windows/FastForwardHero.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded) throw new System.Exception("Build failed");
        Debug.Log("WINDOWS_OK");
    }
}
