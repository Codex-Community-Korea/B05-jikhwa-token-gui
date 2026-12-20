using UnityEngine;
using UnityEngine.SceneManagement;
public sealed class PlaytestSwitch : MonoBehaviour{
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void Setup(){
    var root=new GameObject("Playtest switch"); DontDestroyOnLoad(root); root.AddComponent<PlaytestSwitch>();
 }
 void Update(){
    if(!Input.GetKeyDown(KeyCode.F8))return;
    var clock=FindAnyObjectByType<GameClock>();
    if(clock && !clock.AtTitle)return;
    SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex==0?1:0);
 }
}
public sealed partial class GameClock {public bool AtTitle=>title;}
