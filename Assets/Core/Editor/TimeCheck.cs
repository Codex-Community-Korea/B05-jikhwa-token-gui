using UnityEngine;
using UnityEditor.SceneManagement;
public static class TimeCheck {
    static void Assert(bool ok,string name){
        if(!ok) throw new System.Exception(name);
        Debug.Log("FX PASS "+name);
    }
    public static void Run(){
        EditorSceneManager.OpenScene("Assets/Main.unity");
        var g=Object.FindFirstObjectByType<GameClock>();
        g.InitializeCore();
        g.Restart();
        int ages=0,ended=0,hits=0,immune=0;
        g.AgeReached.AddListener(a=>ages++);
        g.LifetimeEnded.AddListener(()=>ended++);
        g.DamageText.AddListener((id,p,n)=>hits++);
        g.Immune.AddListener((id,p)=>immune++);
        g.stopAt79=true;
        var z=Vector2.zero;
        var r=Vector2.right;
        g.Tick(32,z,z,false,false,true,false);
        g.Tick(1,z,z,false,false,true,false);
        Assert(g.Age==79 && ages==3 && ended==0,"hold at 79");
        var save=g.CapturePlayer();
        g.Tick(.01,z,z,false,false,false,false);
        g.Tick(.6,z,z,false,false,true,false);
        Assert(g.Age==80 && ended==1,"release and expire");
        Assert(g.RestorePlayer(save) && ages==3 && ended==1,"silent restore");
        g.Restart();
        g.Advance(2);
        float scale=Time.timeScale;
        g.LiveTick(.016f,z,r,true,false,false,true);
        float bank=g.Reserve;
        Assert(hits==1 && g.fx.Stop==.04f && g.fx.White("dummy"),"dummy and flash");
        g.LiveTick(g.fx.Elapse(.02f),r,r,false,false,false,true);
        Assert(g.Reserve==bank && g.Slowing && Time.timeScale==scale,"stop during E");
        g.LiveTick(g.fx.Elapse(.03f),r,r,false,false,false,true);
        Assert(Mathf.Abs(bank-g.Reserve-.01f)<.0001f && g.fx.White("dummy") && g.WorldRate==GameClock.Rules.slowRate,"resume residual time");
        g.fx.Elapse(.031f);
        Assert(!g.fx.White("dummy"),"flash timeout");
        g.Restart(); g.SelectRoom(4);
        g.Arena.Slash(2*r,r,2000);
        Assert(immune==1 && hits==1 && g.fx.Stop==0,"immune");
        g.SelectRoom(3);
        Vector2 point=z;
        g.DamageText.AddListener((id,p,n)=>point=p);
        g.Arena.Slash(4*r,r,1);
        Vector2 first=point;
        g.Arena.Slash(4*r,r,1);
        Assert(Mathf.Abs(point.x-first.x-.3f)<.0001f,"knockback collision");
        g.SelectRoom(6);
        g.Arena.Slash(4*r,r,2000);
        Assert(g.fx.Stop==.15f && g.Ended,"final blow");
        g.Restart();
        Assert(g.fx.Stop==0,"restart clears stop");
        
    }
}
