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
    [System.Serializable] class Bullet {
        public Vector2 p=Vector2.zero,v=Vector2.zero;
        public float delay=0;
    }
    [System.Serializable] class Salvo {
        public Bullet[] pending=null,shots=null;
    }
    static void VerifyBarrages(){
        const float dt=1f/120;
        for(int stage=1;stage<=3;stage++){
            var arena=new PracticeArena();
            arena.Enter(6);
            if(stage>1)arena.Slash(PracticeArena.Throne,Vector2.right,stage==2?400:750);
            var aim=stage==2?PracticeArena.Pattern.Blast:PracticeArena.Pattern.Aim;
            for(int cycle=1;cycle<=2;cycle++){
                for(int i=0;i<1800 && arena.Phase!=aim;i++)arena.Step(dt,Vector2.zero);
                string state=arena.Capture();
                var plan=JsonUtility.FromJson<Salvo>(state).pending;
                string id=stage+"-"+cycle;
                int expected=cycle==1?(stage==1?9:stage==2?12:18):(stage==1?7:stage==2?16:12);
                Check(arena.Phase==aim && plan.Length==expected,"locked warning "+id);
                arena=new PracticeArena();
                Check(arena.Restore(state,0),"save during warning "+id);
                for(int i=0;i<180 && arena.Phase==aim;i++)arena.Step(dt,new Vector2(7,3));
                var fired=JsonUtility.FromJson<Salvo>(arena.Capture());
                bool match=fired.pending.Length==0 && fired.shots.Length>=plan.Length;
                for(int j=0;match && j<plan.Length;j++){
                    var actual=fired.shots[fired.shots.Length-plan.Length+j];
                    var b=plan[j];
                    var origin=actual.p-(b.delay>0?Vector2.zero:b.v*dt);
                    match=(origin-b.p).sqrMagnitude<1e-8f && (b.v-actual.v).sqrMagnitude<1e-8f &&
                        Mathf.Abs(actual.delay-Mathf.Max(0,b.delay-dt))<.0001f;
                }
                Check(match,"warned origins, directions and delays match launch "+id);
            }
        }
    }
    public static void Run(GameClock g){
        VerifyBarrages();
        var lab=new FastForwardHero.World.WorldProgress();
        for(int y=0;y<5;y++){
            lab.AdvanceTo(y);
            Check(System.Linq.Enumerable.Count(lab.LivingSlimeIds())==Mathf.Min(1<<y,8),"WorldLab annual split "+y);
        }
        g.Restart();
        var a=g.Arena;
        var r=Vector2.right; var z=Vector2.zero;
        int HP(string id)=>a.TryGetHealth(id,out var hp,out _)?hp:0;
        Check(g.Age==18 && g.HP==100 && g.Attack==20 && g.MoveSpeed==5,"start");
        Check(HP("slime-0")==40 && HP("golem")==200 && HP("archer")==60 && HP("egg")==20 && HP("demon-king")==1000,"spawn");
        g.hero.position=GameClock.HallDoor;g.ConfirmInteraction();
        g.Tick(.075,z,r,false,true,false,false);
        Check(Mathf.Abs(g.hero.position.x-1.6575f)<.001f,"roll at twice the old speed");
        g.Tick(.075,z,r,false,false,false,false);
        Check(Mathf.Abs(g.hero.position.x-3.315f)<.001f && g.CapturePlayer().roll==0,"same distance in 150 ms");
        g.Tick(g.RollDelay-.151,z,r,false,false,false,false);
        g.Tick(.001,z,r,false,true,false,false);
        Check(Mathf.Abs(g.hero.position.x-3.315f)<.001f,"roll blocked just before its delay");
        g.Tick(.05,z,r,false,true,false,false);
        Check(Mathf.Abs(g.hero.position.x-4.42f)<.001f,"roll available after its delay");
        void RollPastArcher(float lane=0,float x=3.25f){
            g.Restart();g.SelectRoom(3);g.hero.position=new Vector2(x,lane);
            g.KeyboardTick(.15,r,false,true,false);
        }
        RollPastArcher();
        Check(HP("archer")==60,"roll alone deals no damage");
        g.KeyboardTick(.25,z,false,false,false);
        g.KeyboardTick(.045,z,true,false,false);
        Check(HP("archer")==60,"slash starts behind and has not reached archer yet");
        g.KeyboardTick(.06,z,false,false,false);
        Check(HP("archer")==40,"hit when slash arrives after press at 0.25");
        g.KeyboardTick(.2,z,true,false,false);
        Check(HP("archer")==40,"cannot use one trail twice");
        RollPastArcher(0,.5f);
        g.KeyboardTick(.249,z,true,false,false,false);
        Check(HP("archer")==60 && g.CapturePlayer().cooldown<=0,"held Z cannot cause a normal slash in window");
        g.KeyboardTick(.002,z,false,false,false);
        g.KeyboardTick(.01,z,true,false,false);
        Check(HP("archer")==40,"normal front attack available at 0.251");
        RollPastArcher(0,.5f);
        g.KeyboardTick(.22,z,true,false,false);
        Check(HP("archer")==60,"no normal attack beyond landing");
        RollPastArcher();
        g.KeyboardTick(.251,z,false,false,false);
        g.KeyboardTick(.22,z,true,false,false);
        Check(HP("archer")==60,"no late trail");
        RollPastArcher(.94f);
        g.KeyboardTick(.21,z,true,false,false);
        Check(HP("archer")==40,"wider slash hits off center");
        RollPastArcher(1.05f);
        g.KeyboardTick(.21,z,true,false,false);
        Check(HP("archer")==60,"outside slash width");
        RollPastArcher();
        g.KeyboardTick(.22,Vector2.up,false,false,false);
        g.KeyboardTick(.21,z,true,false,false);
        Check(HP("archer")==40,"movement after roll does not move trail");
        RollPastArcher();
        g.SelectRoom(4);g.SelectRoom(3);g.KeyboardTick(.2,z,true,false,false);
        Check(HP("archer")==60,"changing rooms clears trail");
        g.Restart();g.SelectRoom(4);g.hero.position=r;
        g.KeyboardTick(.15,r,false,true,false);g.KeyboardTick(.2,z,true,false,false);
        Check(HP("golem")==200,"immune golem blocks trail");
        g.Restart();g.SelectRoom(3);g.Advance(.5);g.hero.position=r*3.25f;
        g.KeyboardTick(.15,r,false,true,true);g.KeyboardTick(.21,z,true,false,true);
        Check(HP("archer")==60 && a.StoredHits==1,"store one trail hit in slow motion");
        g.KeyboardTick(.1,z,false,false,false);
        Check(HP("archer")==40 && a.StoredHits==0,"release trail hit");
        g.Restart();g.SelectRoom(2);g.Advance(.5);
        g.hero.position=new Vector2(2,.5f);
        g.KeyboardTick(.15,r,false,true,false);g.KeyboardTick(.21,z,true,false,false);
        Check(HP("slime-0")==20 && HP("slime-1")==20,"hit each slime once");
        g.Restart();g.SelectRoom(3);g.hero.position=new Vector2(6.6f,0);
        g.KeyboardTick(.15,Vector2.left,false,true,false);
        g.KeyboardTick(.22,z,true,false,false);
        Check(HP("archer")==40,"leftward slash");
        g.Restart();g.SelectRoom(3);g.hero.position=new Vector2(3.8f,-1.2f);
        g.KeyboardTick(.15,GameClock.Direction(1,1),false,true,false);
        g.KeyboardTick(.22,z,true,false,false);
        Check(HP("archer")==40,"diagonal slash");
        g.Restart();g.SelectRoom(3);g.hero.position=r*3;
        g.KeyboardTick(.25,r,true,true,false);
        Check(g.CapturePlayer().cooldown<=0 && HP("archer")==60,"long frame cannot leak an attack after roll");
        g.Restart();g.SelectRoom(3);g.hero.position=r*3;
        var oldRoll=g.CapturePlayer();oldRoll.schema=2;oldRoll.roll=.2;oldRoll.rollDir=r;
        Check(g.RestorePlayer(oldRoll),"load old roll");
        g.KeyboardTick(.11,z,false,false,false);
        Check(Mathf.Abs(g.hero.position.x-5.21f)<.001f,"legacy roll keeps remaining distance");
        g.Restart(); g.SelectRoom(3); g.hero.position=r*3.5f;
        g.Tick(g.AttackDelay,z,r,true,false,false,false);
        Check(HP("archer")==40,"cooldown");
        g.Tick(.06,z,r,true,false,false,false);
        Check(HP("archer")==20,"second strike");
        g.Restart();g.SelectRoom(2);g.hero.position=r*4;
        g.Tick(.01,z,r,false,false,false,false);
        Check(g.HP==92,"slime damage");
        g.Restart();g.SelectRoom(3);g.hero.position=z;
        g.Tick(1.49,z,r,false,false,false,false);
        Check(a.Projectiles==0,"no early volley");
        g.Tick(.01,z,r,false,false,false,false);
        Check(a.Projectiles==1,"first volley time");
        g.Tick(1,z,r,false,false,false,false);
        Check(g.HP==88,"archer damage");
        g.Restart();g.SelectRoom(4);
        for(int y=0;y<=4;y++){
            a.AdvanceYear(y);
            Check(a.Count(2)==Mathf.Min(8,1<<y),"annual split "+y);
        }
        int blocks=0;
        void Block(Vector2 point,int amount){if(amount==0)blocks++;}
        a.Struck+=Block;
        Check(a.Strike(2*r,r,200,true,true) && HP("golem")==200 && blocks==1 && a.StoredHits==0,"armour contact and no stored damage");
        a.Struck-=Block;
        a.AdvanceYear(19);
        a.Slash(r*2,r,2000);
        Check(HP("golem")==200 && a.GolemImmune && a.Count(2)==8 && a.Stage==PracticeArena.DragonStage.Egg,"year 19");
        a.AdvanceYear(20);
        Check(HP("egg")==20 && a.Stage==PracticeArena.DragonStage.Egg && a.Count(2)==8,"year 20");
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
        g.Restart(); g.SelectRoom(6);g.hero.position=z;
        g.Tick(3.4,z,r,false,false,false,false);
        Check(g.HP==45,"charge and fan");
        g.Restart();
        var legacy=a.Capture().Replace("\"hp\":1000,\"max\":1000","\"hp\":180,\"max\":360");
        Check(legacy.Contains("\"max\":360") && a.Restore(legacy,0) && HP("demon-king")==500,"legacy hp fraction");
        g.Restart();
        if(!g.InYard){g.hero.position=GameClock.HallDoor;g.ConfirmInteraction();}g.hero.position=GameClock.Yard;
        for(int i=0;i<300;i++) g.Tick(1.0/60,z,r,true,false,true,false);
        Check(g.Training==10 && g.Attack==30 && g.Years==10,"training at 60fps");
        g.Restart();g.Advance(2);g.SelectRoom(6);g.hero.position=PracticeArena.Throne-r*1.5f;
        g.Tick(.02,z,r,true,false,false,true);
        Check(g.HitStop>0 && HP("demon-king")==1000 && a.StoredDamage==20,"slow holds first hit");
        g.Tick(1.12,z,r,true,false,false,true);
        Check(g.Combo==3 && a.StoredHits==3 && a.StoredDamage==80 && HP("demon-king")==1000,"spin banks double damage");
        var bow=new PracticeArena();bow.Enter(3);
        for(int i=0;i<225;i++)bow.Step(1f/120,z);
        Check(!bow.Strike(z,-r,20,false,false),"wrong way cannot parry");
        Check(bow.Strike(z,r,20,false,false),"parry approaching arrow");
        var rebound=new PracticeArena();
        Check(rebound.Restore(bow.Capture(),0),"save reflected arrow");
        for(int n=0;n<60;n++)rebound.Step(1f/120,z);
        Check(rebound.TryGetHealth("archer",out var archerHp,out _) && archerHp==40,"reflected damage");
        foreach(int testRoom in new[]{5,6,7}){
            var arena=new PracticeArena();arena.AdvanceYear(30);arena.Enter(testRoom);
            bool seen=false;
            for(int frame=0;frame<1000 && !seen;frame++){
                arena.Step(1f/120,z,true);
                if(!arena.DodgedProjectile)continue;
                var live=JsonUtility.FromJson<Salvo>(arena.Capture()).shots;
                foreach(var shot in live)if(shot.p.magnitude<.53f && shot.delay<=0 && shot.v.sqrMagnitude>1)seen=true;
            }
            Check(seen,"evade retains live projectile in "+testRoom);
        }
        var pack=new PracticeArena();pack.Enter(2);pack.AdvanceYear(1);
        pack.Slash(4*r,r,40);
        Check(pack.Count(2)==1 && pack.TryGetHealth("slime-1",out var injured,out _) && injured==20,"slime splash");
        foreach(int room in new[]{5,7}){
            var wave=new PracticeArena();wave.AdvanceYear(30);wave.Enter(room);
            for(int i=0;i<240 && wave.Projectiles==0;i++)wave.Step(1f/120,z);
            int count=wave.Projectiles;
            Check(wave.Strike(r*2,r,1,true,false) && wave.Projectiles<count,"spin clears "+room);
        }
        var many=new PracticeArena();
        many.AdvanceYear(1);many.Enter(2);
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
        var west=new PracticeArena();west.Enter(3);
        for(int n=0;n<303;n++)west.Step(1f/120,z);
        Check(west.Strike(z,-r,20,false,false),"parry western archer");
        for(int n=0;n<60;n++)west.Step(1f/120,z);
        Check(west.TryGetHealth("archer-west",out var westHp,out _) && westHp==40 &&
              west.TryGetHealth("archer",out var eastHp,out _) && eastHp==60,"return to actual shooter");
        g.Restart();g.Advance(.5);g.SelectRoom(3);g.hero.position=z;
        g.KeyboardTick(.8,z,false,false,true);
        g.KeyboardTick(1.6,z,false,false,false);
        g.KeyboardTick(.15,r,false,true,false);
        var through=JsonUtility.FromJson<Salvo>(a.Capture());
        Check(through.shots.Length==1 && through.shots[0].p.x<g.hero.position.x &&
            Mathf.Abs(through.shots[0].v.x+9.5f)<.001f,"arrow passes through roll at full speed");
        Check(g.HP==100 && Mathf.Abs(g.Reserve-.7f)<.001f && g.CapturePlayer().Valid,"dodge through an arrow restores half a second");
        g.Restart();g.SelectRoom(3);
        g.KeyboardTick(4,z,false,false,false);
        Check(a.Waiting && a.Projectiles==0 && g.HP==100,"stairway has no early volley");
        g.KeyboardTick(.8,r,false,false,false);
        Check(g.hero.position.x<=1.5f && g.hero.position.y< -6,"stair rail");
        g.KeyboardTick(1.35,Vector2.up,false,false,false);
        Check(!a.Waiting && a.Count(3)==3,"reach the battlement on foot");
        g.Restart();g.SelectRoom(6);
        g.KeyboardTick(5,z,false,false,false);
        var gate=a.Capture();Check(a.Restore(gate,0) && a.Waiting && a.Projectiles==0 && g.HP==100,"load quiet hall");
        g.KeyboardTick(.8,Vector2.up,false,false,false);
        Check(!a.Waiting && a.Phase==PracticeArena.Pattern.Watch,"approach the throne on foot");

        g.Restart();g.Advance(.5);g.SelectRoom(3);g.hero.position=r*3.5f;
        g.Tick(.1,z,r,true,false,false,true);
        g.Tick(1.1,z,r,false,false,false,true);
        Check(HP("archer")==40 && a.StoredHits==0,"reserve exhausted");
        g.Restart();g.SelectRoom(3);g.hero.position=r*3.5f;
        g.Tick(1.15,z,r,true,false,false,false);
        Check(a.Count(3)==2 && a.Falling==1,"finisher and fall");
        g.Tick(.6,z,r,false,false,false,false);
        Check(a.Falling==0,"fall expires");
        foreach(int hit in new[]{300,500,699,700,750}){
            var boss=new PracticeArena();boss.Enter(6);
            boss.Slash(PracticeArena.Throne,r,hit);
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
