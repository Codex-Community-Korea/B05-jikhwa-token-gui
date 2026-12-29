using UnityEditor;
using UnityEngine;
using UnityEditor.Build.Reporting;
using System.Linq;
using System.IO;
public static class MacPlay{
 public static void Build(){
  var art=AssetDatabase.LoadAssetAtPath<WorldArt>("Assets/Core/Resources/HeroWorld.asset");
  art.images=Directory.GetFiles("Assets/World/Art","*.png").OrderBy(f=>f).Select(f=>AssetDatabase.LoadAssetAtPath<Texture2D>(f)).ToArray();
  EditorUtility.SetDirty(art);AssetDatabase.SaveAssets();
  BadgeCheck.Run();
  AchievementCheck.All();
  StoryCheck.Run();
  ChoiceCheck.Run();
  AgeCheck.Run();
  FeedbackCheck.Run();
  UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Main.unity");
  PlayerSettings.companyName="HeroTeam";PlayerSettings.productName="Fast Forward Hero Mac";
  PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone,"com.heroteam.fastforward.macplay");
  PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
  PlayerSettings.defaultScreenWidth=1152;PlayerSettings.defaultScreenHeight=720;
  PlayerSettings.resizableWindow=true;
  var scenes=new[]{"Assets/Main.unity","Assets/World/Scenes/WorldLab.unity"};
  EditorBuildSettings.scenes=scenes.Select(s=>new EditorBuildSettingsScene(s,true)).ToArray();
  AssetDatabase.SaveAssets();
  var report=BuildPipeline.BuildPlayer(scenes,"Build/HeroMac.app",BuildTarget.StandaloneOSX,BuildOptions.None);
  if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception(report.summary.result.ToString());
  Debug.Log("MAC_PLAY_OK");
 }
}
