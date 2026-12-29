#if !UNITY_WEBGL
using System.Collections;
using UnityEngine;
public class TitleProof : MonoBehaviour{
 [RuntimeInitializeOnLoadMethod]
 static void Setup(){
  if(StoryNow || PlayNow || System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-heroProof")>=0){Application.runInBackground=true; Debug.Log("START_PROOF");new GameObject("Proof").AddComponent<TitleProof>();}
 }
 static bool StoryNow => System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-storyNow")>=0;
 static bool PlayNow => System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-playNow")>=0;
 IEnumerator Start(){
  yield return null;
  if(StoryNow) FindAnyObjectByType<GameClock>().SendMessage("BeginStory");
  else if(PlayNow){
   var g=FindAnyObjectByType<GameClock>();g.Restart();
   if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-eastRoad")>=0)
    g.hero.position=GameClock.Doors[0].point+Vector2.left*4f;
   if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-walkGrass")>=0){
    for(int i=0;i<30;i++){
     g.KeyboardTick(2.1f/(30*g.MoveSpeed),Vector2.right,false,false,false);
     yield return null;
    }
    Debug.Log("GRASS_WALK "+g.hero.position);
   }
  }
  yield return new WaitForSecondsRealtime(1);
  yield return new WaitForEndOfFrame();
  var screen=ScreenCapture.CaptureScreenshotAsTexture();
  System.IO.Directory.CreateDirectory(Application.persistentDataPath);System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.persistentDataPath,StoryNow?"Intro.png":PlayNow?"Gameplay.png":"Title.png"),screen.EncodeToPNG());
  Debug.Log("TITLE_CAPTURE "+Application.persistentDataPath);Destroy(screen); if(StoryNow || PlayNow) Application.runInBackground=false; else Application.Quit();
 }
}
#endif
