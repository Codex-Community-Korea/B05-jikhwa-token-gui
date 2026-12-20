using UnityEngine;

public static class BalanceCheck {
    static void Check(bool ok,string name){
        if(!ok) throw new System.Exception("Balance v1: "+name);
        Debug.Log("PASS balance "+name);
    }
    public static void Profile(HeroBalance b){
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Main.unity");
        var g=Object.FindFirstObjectByType<GameClock>();
        typeof(GameClock).GetMethod("Start",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(g,null);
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
        g.Tick(.06,z,r,true,false,false,false);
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
        Check(HP("egg")==20 && a.Stage==PracticeArena.DragonStage.Egg && a.Count(2)==4,"year 20");
        var old=new PracticeArena();
        string prior=a.Capture().Replace("\"hatched\":false","\"hatched\":true").Replace("\"egg\"","\"dragon\"");
        Check(old.Restore(prior,20) && old.Stage==PracticeArena.DragonStage.Young,"keep legacy hatch");
        old.Enter(5);old.Slash(3*r,r,20);old.AdvanceYear(30);
        Check(old.TryGetHealth("dragon",out var savedHP,out _) && savedHP==100,"legacy dragon no second hatch");
        a.AdvanceYear(29); Check(HP("golem")==200 && a.GolemImmune,"year 29");
        a.AdvanceYear(30); Check(a.Stage==PracticeArena.DragonStage.Young,"hatch year 30");Check(HP("golem")==1 && !a.GolemImmune && a.Count(2)==8,"year 30");
        a.AdvanceYear(39); Check(HP("dragon")==120,"year 39");
        a.AdvanceYear(40); Check(a.Adult && HP("dragon")==240 && a.Count(2)==8,"year 40");
        int kills=g.Kills,coins=g.Gold;
        a.AdvanceYear(50);
        Check(a.Collapsed && a.Count(4)==0 && kills==g.Kills && coins==g.Gold,"collapse without kill reward");
        var loaded=new PracticeArena();
        Check(loaded.Restore(a.Capture(),50) && loaded.Collapsed && loaded.Count(4)==0,"collapse saved");
        g.Restart();g.Advance(20);g.SelectRoom(5);
        g.Tick(2.4,z,r,false,false,false,false);
        Check(g.HP==70,"adult fire");
        g.Restart();g.Advance(15);g.SelectRoom(5);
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
        g.Restart();g.Advance(2);g.SelectRoom(6);g.hero.position=r*3.5f;
        g.Tick(.02,z,r,true,false,false,true);
        Check(g.HitStop>0 && HP("demon-king")==1000 && a.StoredDamage==20,"slow holds first hit");
        g.Tick(1.12,z,r,true,false,false,true);
        Check(g.Combo==3 && a.StoredHits==3 && a.StoredDamage==80 && HP("demon-king")==1000,"spin banks double damage");
        var bow=new PracticeArena();bow.Enter(3);
        for(int i=0;i<263;i++)bow.Step(1f/120,z);
        Check(!bow.Strike(z,-r,20,false,false),"wrong way cannot parry");
        Check(bow.Strike(z,r,20,false,false),"parry approaching arrow");
        var rebound=new PracticeArena();
        Check(rebound.Restore(bow.Capture(),0),"save reflected arrow");
        for(int n=0;n<60;n++)rebound.Step(1f/120,z);
        Check(rebound.TryGetHealth("archer",out var archerHp,out _) && archerHp==40,"reflected damage");
        var pack=new PracticeArena();pack.Enter(2);pack.AdvanceYear(10);
        pack.Slash(4*r,r,40);
        Check(pack.Count(2)==1 && pack.TryGetHealth("slime-1",out var injured,out _) && injured==20,"slime splash");
        foreach(int room in new[]{5,7}){
            var wave=new PracticeArena();wave.AdvanceYear(30);wave.Enter(room);
            for(int i=0;i<240 && wave.Projectiles==0;i++)wave.Step(1f/120,z);
            int count=wave.Projectiles;
            Check(wave.Strike(r*2,r,1,true,false) && wave.Projectiles<count,"spin clears "+room);
        }
        var many=new PracticeArena();
        many.AdvanceYear(10);many.Enter(2);
        many.Strike(r*3,r,40,true,true);
        Check(many.StoredHits==2 && many.Count(2)==2,"two targets marked");
        many.ReleaseEcho(z);
        Check(many.Count(2)==0 && many.StoredDamage==0 && many.Falling==2,"simultaneous echo kills");
        var memory=new PracticeArena();
        Check(memory.Restore(a.Capture(),4) && memory.StoredDamage==80,"echo saved");
        g.Tick(.01,z,r,false,false,false,false);
        Check(a.StoredHits==0 && HP("demon-king")==920 && g.HitStop>.06,"release aggregate once");
        g.Tick(.12,z,r,false,false,false,false);
        Check(HP("demon-king")==920,"release not repeated");
        g.Restart();g.Advance(.5);g.SelectRoom(3);g.hero.position=r*3.5f;
        g.Tick(.1,z,r,true,false,false,true);
        g.Tick(1.1,z,r,false,false,false,true);
        Check(HP("archer")==40 && a.StoredHits==0,"reserve exhausted");
        g.Restart();g.SelectRoom(3);g.hero.position=r*3.5f;
        g.Tick(1.15,z,r,true,false,false,false);
        Check(a.Count(3)==0 && a.Falling==1,"finisher and fall");
        g.Tick(.6,z,r,false,false,false,false);
        Check(a.Falling==0,"fall expires");
        foreach(int hit in new[]{300,500,699,700,750}){
            var boss=new PracticeArena();boss.Enter(6);
            boss.Slash(r*4,r,hit);
            for(int n=0;n<840 && boss.Projectiles==0;n++){
                boss.Step(1f/120,z);
                if(n==100){
                    var copy=new PracticeArena();
                    Check(copy.Restore(boss.Capture(),0) && copy.Phase==boss.Phase,"phase restore");
                    boss=copy;
                }
            }
            Check(boss.Projectiles==(hit<700?12:18),"boss barrage "+hit);
        }
        g.Restart();
    }
}

