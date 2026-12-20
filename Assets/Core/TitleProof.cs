using System.Collections;
using UnityEngine;
public class TitleProof : MonoBehaviour{
 [RuntimeInitializeOnLoadMethod]
 static void Setup(){
  if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-heroProof")>=0){Application.runInBackground=true; Debug.Log("START_PROOF");new GameObject("Proof").AddComponent<TitleProof>();}
 }
 IEnumerator Start(){
  yield return new WaitForSecondsRealtime(1);
  yield return new WaitForEndOfFrame();
  var screen=ScreenCapture.CaptureScreenshotAsTexture();
  System.IO.Directory.CreateDirectory(Application.persistentDataPath);System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.persistentDataPath,"Title.png"),screen.EncodeToPNG());
  Debug.Log("TITLE_CAPTURE "+Application.persistentDataPath);Application.Quit();
 }
}
