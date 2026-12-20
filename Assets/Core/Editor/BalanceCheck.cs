using UnityEngine;

public static class BalanceCheck {
    static void Check(bool ok,string name){
        if(!ok) throw new System.Exception("Balance v1: "+name);
        Debug.Log("PASS balance "+name);
    }
    public static void Profile(HeroBalance b){
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Main.unity");
        var g=Object.FindFirstObjectByType<GameClock>();
        g.SendMessage("Start");
        Check(g.Age==b.startAge && g.HP==b.maxHP && g.Attack==b.initialAttack &&
              Mathf.Approximately(g.MoveSpeed,b.initialSpeed),"active player profile");
        Check(g.Arena.TryGetHealth("demon-king",out var boss,out _) && boss==b.bossHP &&
              g.Arena.TryGetHealth("golem",out var golem,out _) && golem==b.golemHP,"active arena profile");
        g.Advance(1.0/b.yearsPerSecond);
        Check(g.Years==1 && g.Attack==b.initialAttack && Mathf.Approximately(g.Reserve,b.secondsPerYear),"active clock profile");
    }
    public static void Run(GameClock g){
        g.Restart();
        var a=g.Arena;
        var r=Vector2.right; var z=Vector2.zero;
        int HP(string id)=>a.TryGetHealth(id,out var hp,out _)?hp:0;
        Check(g.Age==18 && g.HP==100 && g.Attack==20 && g.MoveSpeed==5,"start");
        Check(HP("slime-0")==40 && HP("golem")==200 && HP("archer")==60 && HP("egg")==20 && HP("demon-king")==1000,"spawn");
        g.hero.position=GameClock.HallDoor;g.Tick(.001,Vector2.zero,Vector2.zero,false,false,false,false);
        g.Tick(.3,z,r,false,true,false,false);
        Check(Mathf.Abs(g.hero.position.x-3.9f)<.001f,"roll duration");
        g.Tick(1.2,z,r,false,true,false,false);
        Check(Mathf.Abs(g.hero.position.x-3.9f)<.001f,"roll blocked");
        g.Tick(.05,z,r,false,true,false,false);
        Check(g.hero.position.x>4.4f,"roll ready");
        g.Restart(); g.SelectRoom(3); g.hero.position=r*3.5f;
        g.Tick(.5,z,r,true,false,false,false);
        Check(HP("archer")==40,"cooldown");
        g.Tick(.01,z,r,true,false,false,false);
        Check(HP("archer")==20,"second strike");
        g.Restart();g.SelectRoom(2);g.hero.position=r*4;
        g.Tick(.01,z,r,false,false,false,false);
        Check(g.HP==92,"slime damage");
        g.Restart();g.SelectRoom(3);
        g.Tick(1.49,z,r,false,false,false,false);
        Check(a.Projectiles==0,"no early volley");
        g.Tick(.01,z,r,false,false,false,false);
        Check(a.Projectiles==3,"volley time");
        g.Tick(1,z,r,false,false,false,false);
        Check(g.HP==88,"archer damage");
        g.Restart();g.SelectRoom(4);
        a.AdvanceYear(19);
        a.Slash(r*2,r,2000);
        Check(HP("golem")==200 && a.GolemImmune && a.Count(2)==2 && a.Stage==PracticeArena.DragonStage.Egg,"year 19");
        a.AdvanceYear(20);
        Check(HP("dragon")==120 && a.Stage==PracticeArena.DragonStage.Young && a.Count(2)==4,"year 20");
        a.AdvanceYear(29); Check(HP("golem")==200 && a.GolemImmune,"year 29");
        a.AdvanceYear(30); Check(HP("golem")==1 && !a.GolemImmune && a.Count(2)==8,"year 30");
        a.AdvanceYear(39); Check(HP("dragon")==120,"year 39");
        a.AdvanceYear(40); Check(a.Adult && HP("dragon")==240 && a.Count(2)==8,"year 40");
        g.Restart();g.Advance(20);g.SelectRoom(5);
        g.Tick(2.4,z,r,false,false,false,false);
        Check(g.HP==70,"adult fire");
        g.Restart();g.Advance(10);g.SelectRoom(5);
        a.Slash(3*r,r,120);g.Advance(10);
        Check(a.Stage==PracticeArena.DragonStage.Absent,"no revival");
        g.Restart(); g.SelectRoom(6);
        g.Tick(3.4,z,r,false,false,false,false);
        Check(g.HP==45,"charge and fan");
        g.Restart();
        var legacy=a.Capture().Replace("\"hp\":1000,\"max\":1000","\"hp\":180,\"max\":360");
        Check(legacy.Contains("\"max\":360") && a.Restore(legacy,0) && HP("demon-king")==500,"legacy hp fraction");
        g.Restart();
        if(!g.InYard){g.hero.position=GameClock.HallDoor;g.Tick(.001,Vector2.zero,Vector2.zero,false,false,false,false);}g.hero.position=GameClock.Yard;
        for(int i=0;i<300;i++) g.Tick(1.0/60,z,r,true,false,true,false);
        Check(g.Training==10 && g.Attack==30 && g.Years==10,"training at 60fps");
    }
}
