#if HERO_WORLD
using UnityEngine;
using FastForwardHero.World;

// Enable HERO_WORLD only after importing WorldLab and uGUI.
public sealed class WorldBridge : MonoBehaviour {
    public GameClock clock;
    public WorldView village;
    public HudView hud;
    public Camera villageCamera;
    bool oldVillage,oldStats,bound;
    float oldSize;
    Vector3 oldCameraPosition;
    public Transform Target => clock.CameraTarget;
    // Core uses a fixed 960 x 600 board at 50 px/unit. Keep sprites aligned.
    void LateUpdate()=>AlignView();
    Canvas overlay;
    bool oldCanvas;
    public void AlignView(){
        if(bound && overlay) overlay.enabled=oldCanvas && !clock.title && !clock.Ended &&
            !clock.Journal && !clock.Slots.Open;
        if(!bound || !villageCamera) return;
        villageCamera.orthographicSize=Mathf.Max(6f,9.6f/villageCamera.aspect);
        villageCamera.transform.position=new Vector3(0,0,oldCameraPosition.z);
    }
    void OnEnable()=>Bind();
    public void Bind(){
        if(bound) return;
        if(!clock || !village || !hud){enabled=false;return;}
        bound=true;
        overlay=hud.GetComponentInChildren<Canvas>(true);
        if(overlay) oldCanvas=overlay.enabled;
        if(villageCamera){
            oldSize=villageCamera.orthographicSize;
            oldCameraPosition=villageCamera.transform.position;
        }
        oldVillage=clock.externalVillage;
        oldStats=clock.externalStats;
        clock.externalVillage=clock.externalStats=true;
        clock.YearAdvanced.AddListener(Year);
        clock.StatsChanged.AddListener(hud.Render);
        clock.EnemyDefeated.AddListener(Defeat);
        clock.WorldRestored+=Restore;
        clock.WorldReset+=ResetWorld;
        Restore();
        clock.RefreshStats();
    }
    void OnDisable()=>Unbind();
    public void Unbind(){
        if(!bound) return;
        bound=false;
        if(overlay) overlay.enabled=oldCanvas;
        if(villageCamera){
            villageCamera.orthographicSize=oldSize;
            villageCamera.transform.position=oldCameraPosition;
        }
        if(!clock) return;
        clock.YearAdvanced.RemoveListener(Year);
        if(hud) clock.StatsChanged.RemoveListener(hud.Render);
        clock.EnemyDefeated.RemoveListener(Defeat);
        clock.WorldRestored-=Restore;
        clock.WorldReset-=ResetWorld;
        clock.externalVillage=oldVillage;
        clock.externalStats=oldStats;
    }
    // Project authoritative survivors rather than run a second spawn simulation.
    void Year(int years)=>Restore();
    void ResetWorld()=>village.AdvanceYear(0);
    void Defeat(string id){
        string mapped=CoreWorldState.Map(id);
        if(mapped!=null && !village.RecordDefeat(mapped)) Restore();
    }
    void Restore(){
        var data=JsonUtility.ToJson(clock.WorldSnapshot());
        village.Restore(JsonUtility.FromJson<WorldProgress>(data));
    }
}
#endif
