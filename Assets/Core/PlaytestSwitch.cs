using UnityEngine;
using UnityEngine.SceneManagement;
public sealed class PlaytestSwitch : MonoBehaviour{
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void Setup(){
    var root=new GameObject("Playtest switch"); DontDestroyOnLoad(root); root.AddComponent<PlaytestSwitch>();
 }
 const string FullKey="Hero.Fullscreen";
 bool switching;
 System.Collections.IEnumerator Start(){
#if UNITY_WEBGL && !UNITY_EDITOR
    // Browsers allow fullscreen only after a press and own the canvas size.
    yield break;
#else
    if(Application.isEditor || System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-noticeCapture")>=0)yield break;
    yield return null;
    bool force=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-fullPlay")>=0;
    bool check=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkDisplay")>=0;
    if(check){
        Application.runInBackground=true;
        yield return SetDisplay(true,false);
        yield return SetDisplay(false,false);
        Application.Quit();
        yield break;
    }
    bool full=force || PlayerPrefs.GetInt(FullKey,Screen.fullScreen?1:0)==1;
    if(force || full!=Screen.fullScreen)yield return SetDisplay(full,true);
#endif
 }
 System.Collections.IEnumerator SetDisplay(bool full,bool save){
    switching=true;
    if(full)Screen.SetResolution(Display.main.systemWidth,Display.main.systemHeight,FullScreenMode.FullScreenWindow);
    else Screen.SetResolution(1152,720,FullScreenMode.Windowed);
    yield return new WaitForSecondsRealtime(.7f);
    for(int i=0;i<100 && Screen.fullScreen!=full;i++) yield return new WaitForSecondsRealtime(.02f);
    Debug.Log($"DISPLAY requested={full} actual={Screen.fullScreenMode} {Screen.width}x{Screen.height}");
    if(save && Screen.fullScreen==full){
        PlayerPrefs.SetInt(FullKey,full?1:0);
        PlayerPrefs.Save();
    }
    switching=false;
 }
 public void ToggleDisplay(){
#if UNITY_WEBGL && !UNITY_EDITOR
    Screen.fullScreen=!Screen.fullScreen;
    return;
#endif
#pragma warning disable CS0162
    if(!switching && !Application.isEditor) StartCoroutine(SetDisplay(!Screen.fullScreen,true));
#pragma warning restore CS0162
 }
 void Update(){
    if(!Application.isEditor && !switching && (Input.GetKeyDown(KeyCode.F11) || Input.GetKeyDown(KeyCode.P))){
        ToggleDisplay();
        return;
    }
    // The browser release ships without the WorldLab test scene.
    if(!Input.GetKeyDown(KeyCode.F8) || SceneManager.sceneCountInBuildSettings<2)return;
    var clock=FindAnyObjectByType<GameClock>();
    if(clock && !clock.AtTitle)return;
    SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex==0?1:0);
 }
}
public sealed partial class GameClock {public bool AtTitle=>title;}
