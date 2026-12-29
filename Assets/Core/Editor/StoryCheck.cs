using UnityEngine;
using System.Reflection;
using System.Collections.Generic;
using UnityEditor.SceneManagement;
public static class StoryCheck {
    public static void Run(){
        foreach(var key in new[]{"DialogueA","DialogueB"}){
            var importer=(UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath("Assets/Core/Editor/Resources/"+key+".png");
            if(importer.npotScale!=UnityEditor.TextureImporterNPOTScale.None){
                importer.npotScale=UnityEditor.TextureImporterNPOTScale.None;
                importer.textureCompression=UnityEditor.TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            var tex=Resources.Load<Texture2D>(key);
            if(!tex || tex.width*2!=tex.height*3)throw new System.Exception(key);
        }
        EditorSceneManager.OpenScene("Assets/Main.unity");
        var g=Object.FindFirstObjectByType<GameClock>();
        var t=typeof(GameClock);
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        var q=(Queue<string>)t.GetField("speech",flags).GetValue(g);
        void Call(string name,params object[] args)=>t.GetMethod(name,flags).Invoke(g,args);
        string Get(string name)=>(string)t.GetProperty(name,flags).GetValue(g);
        void Check(bool ok,string id){
            if(!ok) throw new System.Exception("STORY_FAIL "+id+" "+string.Join("/",q));
            Debug.Log("STORY_PASS "+id);
        }
        Check(Resources.Load<Texture2D>("TownYears")!=null,"tree sheet");
        foreach(var key in new[]{"Hero","Walk0","Walk1","Walk2","Walk3","NpcGuard","Forge"})
            Check(WorldArt.Get(key).isReadable,"age palette "+key);
        foreach(var (sheet,w,h) in new[]{("HeroSheet",520,480),("FolkSheet",440,960),("MillTower",114,118),("MillSails",684,118)}){
            var tex=Resources.Load<Texture2D>("HeroUI/"+sheet);
            Check(tex && tex.width==w && tex.height==h && tex.filterMode==FilterMode.Point,"animation sheet "+sheet);
        }
        // Smooth filtering keeps the hourglass even while it turns, so its dots are three texels wide.
        foreach(var (art,w,h) in new[]{("RelicSheet",1815,177),("RelicRing",243,243)}){
            var tex=Resources.Load<Texture2D>("HeroUI/"+art);
            Check(tex && tex.width==w && tex.height==h && tex.filterMode==FilterMode.Bilinear && tex.mipmapCount>1,"hourglass "+art);
        }
        Check(Resources.Load<Shader>("LivingField"),"moving map shader");
        Call("Start");
        foreach(int year in new[]{0,9,10,29,30,49,50}){
            g.Restart();var snapshot=g.CapturePlayer();snapshot.years=year;
            Check(g.RestorePlayer(snapshot) && g.TreeStage==(year<10?0:year<30?1:year<50?2:3),"restored town "+year);
        }
        foreach(var dir in new[]{Vector2.left,Vector2.up,Vector2.down,Vector2.right,
                GameClock.Direction(1,1),GameClock.Direction(-1,1),GameClock.Direction(-1,-1),GameClock.Direction(1,-1)}){
            g.Restart();
            Call("PlayField",.03,dir,false,false,false,false);
            Call("PlayField",.03,Vector2.zero,false,false,false,false);
            Check(g.CapturePlayer().facing==dir.normalized && g.CapturePlayer().cooldown<=0,"release "+dir);
            Call("PlayField",.01,Vector2.zero,true,false,false,false);
            Check((Vector2)t.GetField("slashDir",flags).GetValue(g)==dir.normalized && g.CapturePlayer().cooldown>0,"Z "+dir);
        }
        g.Restart();
        g.hero.position=GameClock.HomeDoor;
        Call("PlayField",.01,Vector2.zero,true,false,false,false);
        Check(g.CapturePlayer().interior==4 && g.CapturePlayer().cooldown<=0,"Z interacts before attacking");
        g.Restart();
        Call("OpenJump");Call("PickTime",2,5,false,true);
        Check(g.Years==0 && g.Progress==0,"cancel time choice");
        for(int i=1;i<=4;i++){
            Call("OpenJump");Call("PickTime",1,-1,true,false);
            Call("StepJump",3f);Call("StepJump",.016f);Call("StepJump",1f);
            Check(g.Years==i/4 && g.Season==i%4,"season "+i);
        }
        Call("OpenJump");Call("PickTime",2,8,true,false);
        Call("StepJump",3f);Call("StepJump",.016f);Call("StepJump",1f);
        Check(g.Years==10 && g.Season==2 && g.Reserve==10,"annual events during jump");
        g.Restart();
        Call("BeginStory");
        Check((int)t.GetField("lesson",flags).GetValue(g)==1 && !g.InYard && g.Arena.Room==1 && q.Count==0,"peaceful village");
        g.Restart();
        Call("BeginStory");
        int Stage()=>(int)t.GetField("lesson",flags).GetValue(g);
        Call("TickIntro",false,4.6f);Check(Stage()==1 && Get("IntroSpeaker")=="용사","film shows the hourglass first");
        Call("TickIntro",false,8f);Check(Stage()==2 && Get("IntroSpeaker")=="마왕","film confrontation");
        Call("TickIntro",false,12.2f);Check(Stage()==3,"film idea");
        Call("TickIntro",false,5f);Check(Stage()==4,"film automatic end");
        Call("BeginStory");Call("SeekIntro",7);Check(Stage()==4,"film skip");
        Call("BeginStory");
        for(int i=0;i<7;i++)Call("TickIntro",true,.02f);
        Check(Stage()==4 && g.Years==0,"hourglass");
        void Jump(){
            int before=g.Years;
            Call("OpenJump");
            Call("PickTime",0,10,true,false);
            Call("StepJump",3f);
            Check(g.Years==before,"wait for full cover");
            Call("StepJump",.016f);
            Call("StepJump",1f);
        }
        Jump();
        Check(g.Years==1,"first year capped");
        Call("TickIntro",true,.02f);
        Check(g.InYard && Stage()==5,"yard");
        void Frame(bool strike,bool dodge=false)=>Call("RunPractice",.05,strike,dodge);
        Frame(false);
        Check(Stage()==5,"no attack without Z");
        Frame(true);
        Check(Stage()==6,"dummy hit");
        Jump();
        Check(Stage()==7 && g.Training==1,"trained");
        Call("RunPractice",.25,false,true);
        for(int i=0;i<22;i++)Frame(false);
        Check(Stage()==8 && !g.InYard,"returned to village");
        g.Restart();
        Call("SceneText","intro");
        Check(q.Count==6,"intro");
        Call("RevealText",.1f);
        Check((float)t.GetField("letters",flags).GetValue(g)>0,"progressive text");
        Call("Reading",true,false);Check(q.Count==6,"finish line first");
        Call("Reading",true,false);Check(q.Count==5,"advance after reveal");
        Call("Reading",false,true);
        Check(q.Count==0,"skip");
        foreach(int age in new[]{18,27,28,29,30,49,50,69,70,78,79}){
            g.Restart();
            var s=g.CapturePlayer();s.years=age-18;
            Check(g.RestorePlayer(s),"restore "+age);
            g.SelectRoom(6);
            Call("StoryEvents",3,0);
            Call("PlayField",.15,Vector2.zero,false,false,false,false);
            Check(g.Arena.Waiting && q.Count==0 && g.Arena.Projectiles==0,"silent throne entrance "+age);
            g.hero.position=Vector2.zero;
            Call("PlayField",.01,Vector2.zero,false,false,false,false);
            Check(q.Count>=4 && string.Join("/",q).Contains("네가 오라며")== (age==28),"boss "+age);
            q.Clear();
            t.GetProperty("VictoryAge").SetValue(g,age);
            Call("StoryEvents",6,0);
            string ending=age<=29?"젊은 영웅":age<=49?"황금기의 영웅":age<=69?"세월의 영웅":age<=78?"마지막 모험":"노을을 세 번";
            Check(string.Join("/",q).Contains(ending),"ending "+age);
        }
        g.Restart();
        g.hero.position=GameClock.ChildSpot;Call("StoryTalk");
        var save=g.CapturePlayer();save.years=20;
        Check(g.RestorePlayer(save)&&g.SideOpen,"child save");
        Call("StoryTalk");Check(string.Join("/",q).Contains("옛 수로"),"scout finds the aqueduct");
        void Enter(Vector2 door,int id){
            g.hero.position=door;Call("StoryTalk");
            Check(g.CapturePlayer().interior==id && GameClock.OnRoad(door),"enter "+id);
        }
        void Use(int i){g.hero.position=new Vector2((i-1)*5,.5f);Call("StoryTalk");}
        void Leave(Vector2 door){
            g.hero.position=new Vector2(0,-3);Call("StoryTalk");
            Check(g.CapturePlayer().interior==0 && (Vector2)g.hero.position==door,"return");
        }

        g.Restart();Enter(GameClock.SmithSpot,1);Use(0);
        save=g.CapturePlayer();save.years=20;
        g.RestorePlayer(save);Call("StoryTalk");Check(g.Blade,"blade");
        save=g.CapturePlayer();save.years=40;
        g.RestorePlayer(save);Call("StoryTalk");Check(g.Blade&&string.Join("/",q).Contains("가죽"),"letter");
        save.blade=false;g.RestorePlayer(save);Call("StoryTalk");
        Check(!g.Blade&&string.Join("/",q).Contains("잡아 보기로"),"missed");
        g.Restart();
        g.hero.position=Vector2.zero;Call("StoryTalk");Check(q.Count==0,"outside range");
        Enter(GameClock.SmithSpot,1);
        int power=g.Attack;Use(1);
        Check(g.Attack==power+2 && g.Gold==6,"upgrade");
        save=JsonUtility.FromJson<GameClock.PlayerState>(JsonUtility.ToJson(g.CapturePlayer()));
        g.Restart();Check(g.RestorePlayer(save) && g.Attack==power+2,"saved upgrade");
        Leave(GameClock.SmithSpot);
        g.Restart();Enter(GameClock.BankSpot,3);Use(0);Call("Reading",false,true);
        Check(g.Gold==12 && g.Deposit<0,"cancel bank");
        Use(0);Call("Reading",true,false);Call("Reading",true,false);
        save=g.CapturePlayer();save.years=10;g.RestorePlayer(save);
        Check(g.Balance==15 && g.Gold==2,"interest");
        Use(2);Call("Reading",true,false);Call("Reading",true,false);
        Check(g.Gold==17 && g.Deposit<0,"withdraw");
        Leave(GameClock.BankSpot);
        Enter(GameClock.HomeDoor,4);Use(1);Check(q.Count>0,"diary");Call("Reading",false,true);
        Use(2);Check(q.Count==2,"display");Call("Reading",false,true);
        Use(0);Check(g.Slots.Open,"save menu");g.ToggleMenu();
        Leave(GameClock.HomeDoor);
        g.Restart();Enter(GameClock.MedicSpot,2);Use(2);Call("Reading",false,true);
        save=g.CapturePlayer();g.RestorePlayer(save);Check(g.CapturePlayer().gel==1,"quest");
        Use(0);Call("Reading",false,true);Check(g.Gold==12,"cancel transaction");
        Use(0);
        Call("Reading",true,false);
        Check(q.Count==1 && g.Gold==12 && g.Potions==1,"revealing offer never buys");
        for(int i=0;i<12 && q.Count>0;i++) Call("Reading",true,false);
        Check(g.Gold==6 && g.Potions==2,"confirm once");
        Leave(GameClock.MedicSpot);
        g.hero.position=GameClock.ChildSpot;Call("StoryTalk");
        save=g.CapturePlayer();save.years=20;g.RestorePlayer(save);
        g.SelectRoom(4);g.hero.position=GameClock.Doors[10].point+Vector2.right*1.55f;
        Call("StoryTalk");Check(q.Count>0,"side guard");
        foreach(int year in new[]{10,20,30,40,50,60}){
            g.Restart();g.hero.position=GameClock.ChildSpot;Call("StoryTalk");
            var state=g.CapturePlayer();state.years=year;
            Check(g.RestorePlayer(state),"life restore "+year);
            Call("StoryTalk");
            Check(q.Count>0 && (year!=60 || string.Join("/",q).Contains("스승님께")),"life "+year);
        }
        Check(GameClock.OnRoad(new Vector2(-4.24f,-4.84f)),"stall road");
        g.Restart();var late=g.CapturePlayer();late.years=60;late.position=GameClock.ChildSpot;
        Check(g.RestorePlayer(late),"unmet restore");
        Call("StoryTalk");Check(!g.SideOpen && string.Join("/",q).Contains("나뭇가지"),"unmet heir");
        g.Restart();g.SelectRoom(3);var gap=GameClock.Doors[GameClock.Doors.Length-1];
        g.hero.position=gap.point;Call("Travel");Check(g.Arena.Room==3,"wall intact");
        g.Advance(40.01/GameClock.Rules.yearsPerSecond);g.hero.position=gap.point;Call("Travel");
        Check(g.Arena.Room==6 && g.Route=="무너진 틈","wall passage");
        g.RecordPath(g.Route,g.Age);
        Check(g.PathRecords().Contains("무너진 틈  58세"),"wall passage record");
        foreach(int year in new[]{0,30}){
            g.Restart();var market=g.CapturePlayer();
            market.years=year;market.hp=70;market.position=new Vector2(-4.24f,-4.84f);
            Check(g.RestorePlayer(market),"market restore "+year);
            g.ConfirmInteraction();
            Check(q.Count>0 && (year==0 ? g.Gold==10 && g.HP==85 : g.Gold==6 && g.Potions==3),"market service "+year);
        }
        foreach(int year in new[]{10,40}){
            g.Restart();var visit=g.CapturePlayer();
            visit.years=year;visit.position=GameClock.HallDoor;
            Check(g.RestorePlayer(visit) && !g.InYard,"hall exterior "+year);
            g.ConfirmInteraction();
            Check(g.InYard,"hall confirm "+year);
            g.hero.position=new Vector2(-3,-7.5f);g.ConfirmInteraction();
            Check(q.Count>0 && q.Peek().StartsWith(year==10?"수련생":"검술 사범"),"training visitor "+year);
        }
        void Pause(int v=0,bool z=false,bool x=false)=>Call("PauseInput",v,0,z,x);
        T Member<T>(string name)=>(T)t.GetField(name,flags).GetValue(g);
        string Page()=>Member<object>("pausePage").ToString();
        void Skip(int years){
            Call("OpenJump");Call("PickTime",years==0?1:0,years-1,true,false);
            Call("StepJump",3f);Call("StepJump",.016f);Call("StepJump",1f);
        }
        g.Restart();g.hero.position=Vector2.zero;
        Call("OpenPause",false);
        g.Tick(.6,Vector2.right,Vector2.right,true,false,true,false);g.Advance(2);
        Check(g.Years==0 && g.hero.position==Vector3.zero && Page()=="Menu","pause freezes field and clock");
        Pause(z:true);Check(g.Slots.Open,"X menu slots");
        Pause(x:true);Check(!g.Slots.Open && Page()=="Menu","slots return to pause");
        Pause(1,true);Check(Page()=="Keys","control guide");
        Pause(x:true);Pause(1,true);Check(Page()=="Settings","pause settings");
        Pause(x:true);Pause(1,true);Check(Page()=="Leave" && !g.title,"title confirmation");
        Pause(x:true);Pause(x:true);Check(Page()=="Closed" && !g.title,"back without losing progress");
        Call("OpenPause",false);Pause(-1,true);Pause(1,true);Check(g.title && Page()=="Closed","confirm title");
        g.Restart();int start=g.AttackTenths;
        Skip(4);Check(g.Years==4 && g.AttackTenths==start && g.Training==0,"town jump gives no power");
        g.hero.position=GameClock.HallDoor;g.ConfirmInteraction();g.hero.position=new Vector2(5,-8);
        Skip(0);Check(g.InYard && g.Training==0,"season alone does not grant a year");
        Skip(3);Check(g.Training==3 && g.AttackTenths==start+30*GameClock.Rules.attackPerYear,"whole training floor without attacking");
        g.hero.position=GameClock.HallExit;g.Tick(.01,Vector2.zero,Vector2.zero,false,false,false,false);
        Skip(2);Check(!g.InYard && g.Training==3,"no training after exit");
        g.Restart();g.SelectRoom(2);g.hero.position=GameClock.HerbSpot;
        g.ConfirmInteraction();Call("Reading",false,true);Skip(2);
        Check(!g.Ally && g.Herb && g.Arena.Count(2)==4 && g.Training==0,"herb does not auto-recruit during travel");
        g.Restart();g.SelectRoom(2);g.Arena.Slash(Vector2.right*4,Vector2.right,500);
        Check(g.Kills==1 && g.Gold==18 && g.AttackTenths==start+1 && Member<float>("lootTime")>0,"kill gold and decimal reward");
        Call("OpenJump");Call("PickTime",1,-1,false,true);
        Check(g.Arena.Count(2)==0,"cancel does not respawn");
        Skip(0);Check(g.Arena.Count(2)==1 && g.Years==0 && g.Season==1 && Member<bool>("collectedGel"),"seasonal respawn preserves gel");
        var reward=g.CapturePlayer();g.Restart();g.RestorePlayer(reward);
        Check(g.AttackTenths==start+1 && Member<bool>("collectedGel"),"fraction and quest carry on save");
        g.Restart();g.SelectRoom(3);
        foreach(var point in new[]{new Vector2(5,0),new Vector2(-5,-.4f),new Vector2(0,3.25f)})
            g.Arena.Slash(point,Vector2.right,10000);
        Check(g.Arena.Count(3)==0 && Member<string>("noticeHeading")=="성루 돌파" && Member<int>("lootKills")==3,"gate banner and grouped loot");
        for(int i=0;i<14;i++)Call("PlayField",.2,Vector2.zero,false,false,false,false);
        Check(Member<float>("noticeTime")<=0 && Member<float>("lootTime")<=0,"short notices expire");
        Skip(1);Check(g.Arena.Count(3)==3 && g.Arena.Waiting,"archers restored with safe stairs");
        g.Restart();g.SelectRoom(7);g.Arena.Slash(Vector2.right*3,Vector2.right,500);
        Skip(1);Check(g.Crystal && g.Arena.Count(7)==1,"warden returns without losing crystal");
        g.Arena.Slash(Vector2.right*3,Vector2.right,500);
        Check(g.AttackTenths==start+10*GameClock.Rules.crystalBonus+2,"crystal equipment counted once");
        g.Restart();g.SelectRoom(5);g.Arena.Slash(Vector2.right*4,Vector2.right,500);
        Skip(40);Check(g.Arena.Adult && g.Arena.Count(5)==1,"dragon respawns at destination age");
        g.Restart();g.SelectRoom(4);Skip(50);Check(g.Arena.Collapsed && g.Arena.Count(4)==0,"collapsed gate stays open");
        g.Restart();g.SelectRoom(2);g.hero.position=GameClock.HerbSpot;g.Interact();
        g.SelectRoom(1);g.hero.position=GameClock.KnightSpot;g.Interact();
        g.SelectRoom(2);g.hero.position=Vector2.zero;
        for(int i=0;i<90;i++)g.Tick(.015,Vector2.zero,Vector2.zero,false,false,false,false);
        Check(g.Ally && !g.Herb && g.Arena.TryGetHealth("slime-0",out var remaining,out _) && remaining==28 && g.HP==100,"one friendly arrow hits only enemy");
        var fight=new PracticeArena();fight.Enter(7);
        for(int i=0;i<10;i++)fight.Strike(new Vector2(3,0),Vector2.right,1,false,false,1);
        Check(fight.TryGetHealth("warden",out var rest,out _) && rest==129,"tenths deal one extra point over ten hits");
        g.Restart();g.SelectRoom(6);g.Arena.Slash(PracticeArena.Throne,Vector2.up,5000);
        int beforeGift=g.Gold;
        Check(Member<object>("ceremony").ToString()=="FadeOut" && g.VictoryAge>0,"victory enters fade");
        Call("StepFeast",1.2f,false,false,Vector2.zero);Call("StepFeast",2.6f,false,false,Vector2.zero);
        Check(Member<object>("ceremony").ToString()=="Offer" && g.Gold==beforeGift,"king offers treasure");
        Call("StepFeast",.1f,true,false,Vector2.zero);Call("StepFeast",1f,false,false,Vector2.zero);Call("StepFeast",.6f,false,false,Vector2.zero);
        Check(g.Gold==beforeGift+1000,"treasure granted once");
        Call("StepFeast",.01f,false,true,Vector2.zero);
        Check(Member<object>("ceremony").ToString()=="Farewell" && g.Gold==beforeGift+1000,"open once then explore");
        var guests=(Vector2[])t.GetField("guests",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
        for(int i=0;i<guests.Length;i++){
            t.GetField("guestPosition",flags).SetValue(g,guests[i]+Vector2.right*60);
            Call("StepFeast",.02f,true,false,Vector2.zero);
            Check(q.Count>0 && (i!=5 || string.Join("/",q).Contains("에필로그")),"optional final dialogue "+i);
            Call("StepFeast",.02f,false,true,Vector2.zero);
            Check(q.Count==0 && !g.title,"dialogue returns to hall "+i);
        }
        t.GetField("guestPosition",flags).SetValue(g,new Vector2(480,365));
        for(int i=0;i<10;i++)Call("StepFeast",.1f,false,false,Vector2.down);
        Check(Member<object>("ceremony").ToString()=="White" && !g.title,"south door starts white fade");
        Call("StepFeast",1.1f,false,false,Vector2.zero);Call("StepFeast",.7f,false,false,Vector2.zero);
        Check(g.title && Member<object>("ceremony").ToString()=="None" && g.Gold==beforeGift+1000,"white to title");

        var faces=(string[])t.GetField("faceNames",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
        Check(new HashSet<string>(faces).Count==37 && faces.Length==37,"unique cast and townspeople");
        foreach(string key in new[]{"Cast","Villagers","Bakery","Royal","Feast"}){
            var sheet=Resources.Load<Texture2D>("HeroUI/"+key);
            Check(sheet && sheet.width>=1024 && sheet.filterMode==FilterMode.Point && sheet.mipmapCount==1,"point sampled "+key);
        }
        g.Restart();
        Debug.Log("STORY_OK");
    }
    public static void Build(){Run();ReleaseHero.Build();}
}
