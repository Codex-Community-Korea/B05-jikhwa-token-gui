using UnityEngine;

[DisallowMultipleComponent]
public sealed class CoreRenderer : MonoBehaviour {
    GameClock owner;
    void Awake()=>owner=GetComponent<GameClock>();
    void OnGUI(){
        if(owner && owner.isActiveAndEnabled) owner.RenderCore();
    }
}
