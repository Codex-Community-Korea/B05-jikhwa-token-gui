using UnityEditor.SceneManagement;
using UnityEngine;
public static class HeroCheck {
 static void Check(bool ok,string msg){if(!ok)throw new System.Exception(msg);Debug.Log("PASS "+msg);}
 public static bool LoadBattleFixture(GameClock g,int age){
  int years=age-GameClock.Rules.startAge;
  g.Arena.Reset();g.Arena.AdvanceYear(years);g.Arena.Enter(6);
  return g.RestorePlayer(new GameClock.PlayerState{route="마왕전 체험",years=years,training=years,
      reserve=years*GameClock.Rules.secondsPerYear,hp=GameClock.Rules.maxHP,arrow=8.5f,facing=Vector2.right});
 }
 public static void Run(){
  var active=HeroBalance.Current;
  BalanceCheck.Profile(active);
  var baseline=ScriptableObject.CreateInstance<HeroBalance>();
  baseline.hideFlags=HideFlags.HideAndDontSave;
  try{
   if(JsonUtility.ToJson(active)==JsonUtility.ToJson(baseline)) RunBaseline();
   else HeroBalance.CheckWithProfile(baseline,RunBaseline);
   baseline.initialAttack=31; baseline.bossHP=777; baseline.initialSpeed=4;
   baseline.slimeCap=3; baseline.splitEvery=7; baseline.crackYear=13;
   baseline.hatchYear=11; baseline.adultYear=16;
   HeroBalance.CheckWithProfile(baseline,()=>{
    BalanceCheck.Profile(baseline);
    var arena=new PracticeArena();
    arena.AdvanceYear(13);
    Check(arena.Cracked && arena.Stage==PracticeArena.DragonStage.Young,"independent thresholds");
    arena.AdvanceYear(16);
    Check(arena.Count(2)==3 && arena.Adult,"custom split cap and growth");
   });
  } finally {Object.DestroyImmediate(baseline);}
  Check(HeroBalance.Current==active,"restore project asset");
 }
 static void RunBaseline(){
  EditorSceneManager.OpenScene("Assets/Main.unity");
  var g=Object.FindFirstObjectByType<GameClock>();
  g.SendMessage("Start");
  var z=Vector2.zero; var r=Vector2.right;
  if(!g.InYard){g.hero.position=GameClock.HallDoor;g.ConfirmInteraction();}g.hero.position=GameClock.Yard;g.Tick(5,z,r,true,false,true,false);
  Check(g.Age==28 && g.Attack==30 && g.Speed==90 && g.Reserve==10,"training");
  g.TogglePractice();float x=g.ArrowX;
  g.Tick(.5,r,r,false,false,true,true);
  Check(Mathf.Abs(g.ArrowX-x+GameClock.Rules.arrowSpeed*.125f)<.01 && Mathf.Abs(g.hero.position.x-2.25f)<.01,"slow arrow full movement");
  g.Tick(2.5,z,r,false,false,true,true);
  Check(g.Age==28 && Mathf.Abs(g.Reserve-7)<.001,"E priority");
  g.Restart();
  if(!g.InYard){g.hero.position=GameClock.HallDoor;g.ConfirmInteraction();}g.hero.position=GameClock.Yard;g.Tick(5,z,-r,true,false,true,false);
  Check(g.Attack==30 && g.Years==10,"training is location based even on miss");
  g.Restart();
  if(!g.InYard){g.hero.position=GameClock.HallDoor;g.ConfirmInteraction();}g.hero.position=GameClock.Yard;g.TogglePractice();g.hero.position=new Vector2(0,-8);
  g.Tick(1.5,z,r,false,false,false,false);
  Check(g.HP==80,"hit");
  g.Tick(20,z,r,false,false,false,false);
  Check(g.HP==0 && g.Ended,"death");
  g.Restart();
  if(!g.InYard){g.hero.position=GameClock.HallDoor;g.ConfirmInteraction();}g.hero.position=GameClock.Yard;g.TogglePractice();g.hero.position=new Vector2(0,-8);
  g.Tick(7.8/GameClock.Rules.arrowSpeed,z,r,false,false,false,false);
  g.Tick(.22,r,r,false,true,false,false);
  Check(g.HP==100 && g.Invincible && g.hero.position.x>2,"roll");
  g.Advance(40);
  Check(g.Age==80 && g.Ended,"age");
  g.Restart();
  var a=g.Arena;
  var reachable=new System.Collections.Generic.HashSet<Vector2Int>();
  var queue=new System.Collections.Generic.Queue<Vector2Int>();
  queue.Enqueue(Vector2Int.zero);
  var directions=new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right};
  while(queue.Count>0){
    var point=queue.Dequeue();
    if(!GameClock.OnRoad((Vector2)point/25) || !reachable.Add(point))continue;
    foreach(var direction in directions)queue.Enqueue(point+direction);
  }
  foreach(var target in new[]{GameClock.HomeDoor,GameClock.KnightSpot,GameClock.Doors[13].point,GameClock.HallDoor,GameClock.BankSpot,GameClock.MedicSpot,GameClock.SmithSpot,GameClock.ChildSpot,GameClock.Doors[0].point})
    Check(reachable.Contains(Vector2Int.RoundToInt(target*25)),"walk from plaza to "+target);
  foreach(var grass in new[]{new Vector2Int(42,-36),new Vector2Int(-135,-36),new Vector2Int(60,140)})
    Check(reachable.Contains(grass),"walk from plaza onto grass "+grass);
  foreach(var pt in new[]{new Vector2Int(506,373),new Vector2Int(616,401),new Vector2Int(133,44)})
    Check(!GameClock.OnRoad(new Vector2(pt.x-549,389-pt.y)/25),"solid village landmark "+pt);
  foreach(var pt in new[]{new Vector2Int(549,401),new Vector2Int(465,335),new Vector2Int(414,412),new Vector2Int(302,426)})
   Check(reachable.Contains(new Vector2Int(pt.x-549,389-pt.y)),"former planter or fence "+pt);
  foreach(var h in WorldArt.Current.houses){
    if(h.key=="Fountain")continue;
    int cx=Mathf.RoundToInt(h.x*1098f/2840),y=Mathf.RoundToInt(h.y*758f/2048);
    int half=Mathf.RoundToInt(WorldArt.Get(h.key).height*.185f);
    Check(!GameClock.OnRoad(new Vector2(cx-549,389-y-half*.6f)/25),"wall blocked "+h.key);
    Check(reachable.Contains(new Vector2Int(cx-549,389-y+half/2)),"walk behind "+h.key);
  }
  Check(GameClock.OnRoad(new Vector2(9,2)),"no ground color restriction");
  void WalkStraight(Vector2 start,Vector2 dir,float distance){
    g.hero.position=start;
    g.KeyboardTick(distance/g.MoveSpeed,dir,false,false,false);
    Check(Vector2.Distance(g.hero.position,start+dir*distance)<.01f,"straight walk "+start+" -> "+g.hero.position);
  }
  WalkStraight(Vector2.zero,Vector2.right,2.1f);
  var grassSave=g.CapturePlayer();g.Restart();g.RestorePlayer(grassSave);
  Check(Vector2.Distance(g.hero.position,new Vector2(2.1f,0))<.01f,"restore on grass");
  WalkStraight(new Vector2(2.1f,0),Vector2.left,2.1f);
  WalkStraight(new Vector2(-1,-1.68f),Vector2.right,2.6f);
  WalkStraight(new Vector2(-1,-1.68f),Vector2.left,4.3f);
  g.hero.position=GameClock.HallDoor;g.ConfirmInteraction();
  Check(g.InYard,"Z opens training hall");
  var indoor=g.CapturePlayer();g.Restart();g.RestorePlayer(indoor);
  Check(g.InYard,"restore hall");
  g.TogglePractice();g.hero.position=GameClock.HallExit;g.Tick(.001,Vector2.zero,Vector2.zero,false,false,false,false);
  Check(!g.InYard && !g.ArrowPractice && GameClock.OnRoad(g.hero.position),"leave hall");
  g.Tick(.35,Vector2.up,z,false,true,false,false);
  Check(!g.InYard,"rolling past hall does not enter");
  g.hero.position=GameClock.HallDoor;
  g.Tick(.25,z,z,false,false,false,false);
  Check(!g.InYard,"standing at hall does not enter");
  g.ConfirmInteraction();
  Check(g.InYard,"confirm at training hall");
  g.Restart();g.SelectRoom(4);
  foreach(int gate in new[]{9,10}){
    var point=GameClock.Doors[gate].point;
    g.hero.position=point+Vector2.down*2;
    g.Tick(2,Vector2.up,z,false,true,false,false);
    Check(a.Room==4 && Mathf.Abs(g.hero.position.y-point.y)<.05f,"locked castle threshold "+gate);
  }
  g.Restart();
  WalkStraight(new Vector2(7.5f,.3f),r,4);
  Check(a.Room==1,"east bridge remains in village");
  WalkStraight(new Vector2(18.5f,1.2f),r,2.3f);
  Check(a.Room==1,"stay in town until map edge");
  g.Tick(.12,r,z,false,false,false,false);
  Check(a.Room==2,"east edge automatic travel");
  g.Tick(.1,z,z,false,false,false,false);
  Check(a.Room==2,"no return on arrival");
  g.hero.position=GameClock.Doors[1].point;
  g.Tick(.01,Vector2.left,z,false,false,false,false);
  Check(a.Room==1 && g.hero.position.x>19 && GameClock.OnRoad(g.hero.position),"forest returns on east road");
  g.Restart();g.hero.position=new Vector2(0,1);
  g.Tick(6,z,z,false,false,false,false);
  Check(!g.ArrowPractice && g.HP==100,"village safe by default");
  g.hero.position=new Vector2(6.8f,.56f);g.Tick(.32,r,z,false,false,false,false);
  Check(g.hero.position.x>8 && g.Scroll.x>400,"map scroll beyond old boundary");
  g.hero.position=new Vector2(-5.05f,3);g.Tick(.7,Vector2.up,z,false,false,false,false);
  Check(g.hero.position.y>4 && g.Scroll.y<0,"vertical scroll");
  g.Restart();
  BalanceCheck.Run(g);
  g.Restart();
  string last="";
  g.EnemyDefeated.AddListener(id=>last=id);
  g.SelectRoom(5);
  g.hero.position=r*2.5f;
  g.Tick(.6,z,r,true,false,false,false);
  Check(last=="egg" && a.Count(5)==0,"egg kill");
  g.SelectRoom(4);
  g.hero.position=r*1.5f;
  g.Tick(.5,z,r,true,false,false,false);
  Check(a.Count(4)==1,"shield");
  g.Advance(15);
  Check(a.Count(2)==8 && !a.Hatched && a.Cracked,"offscreen evolution");
  g.Tick(.6,z,r,true,false,false,false); // Include hit-stop from the blocked swing.
  Check(last=="golem" && a.Count(4)==0,"golem break");
  g.Restart();
  g.SelectRoom(2);
  g.hero.position=r*2.5f;
  g.Tick(.6,z,r,true,false,false,false);
  g.Advance(15);
  Check(a.Count(2)==0 && a.Hatched,"no respawn and hatch");
  g.SelectRoom(5);
  g.Tick(1.7,z,r,false,false,false,false);
  Check(a.Projectiles==7,"breath");
  g.Tick(.7,z,r,false,false,false,false);
  Check(g.HP==80,"fire damage");
  g.SelectRoom(3);g.hero.position=z;
  g.Tick(2,z,r,false,false,false,true);
  Check(a.Projectiles==0,"slow archer");
  g.Tick(1.1,z,r,false,false,false,false);
  Check(a.Projectiles==1,"first staggered arrow");
  g.hero.position=r*3.5f;
  g.Tick(1.5,z,r,true,false,false,false);
  Check(last=="archer" && a.Count(3)==2,"archer kill");
  g.SelectRoom(5);
  g.hero.position=r*2.5f;
  g.Tick(3.2,z,r,true,false,false,false);
  Check(last=="dragon" && a.Count(5)==0,"dragon kill");

  g.Restart();
  g.SelectRoom(6);g.hero.position=z;
  g.Tick(.8,z,r,false,false,false,false);
  Check(a.Phase==PracticeArena.Pattern.Warn,"warning");
  g.Tick(1.3,z,r,false,false,false,false);
  Check(g.HP==80 && a.Phase==PracticeArena.Pattern.Aim,"charge");
  g.Tick(.75,z,r,false,false,false,false);
  Check(a.Projectiles==9 && a.Phase==PracticeArena.Pattern.Recover,"fan");
  g.Tick(2.4,z,r,false,false,false,false);
  Check(a.Phase==PracticeArena.Pattern.Warn,"repeat");
  g.Restart();
  g.SelectRoom(6);g.hero.position=z;
  g.Tick(1,z,r,false,false,false,false);
  g.Tick(1,r,r,false,false,false,false);
  Check(g.HP==100,"sidestep");
  foreach(int years in new[]{42,5,42}){
    g.Restart();
    if(!g.InYard){g.hero.position=GameClock.HallDoor;g.ConfirmInteraction();}g.hero.position=GameClock.Yard;g.Tick(years*.5,z,r,true,false,true,false);
    g.SelectRoom(6);g.hero.position=z;
    g.Tick(1.8,z,r,false,false,false,true);
    Check(a.Phase==PracticeArena.Pattern.Watch,"slow pattern");
    g.hero.position=PracticeArena.Throne-r*1.5f;
    // Exercise the clock's first strike, then isolate defeat and record logic from boss AI.
    g.Tick(.1,z,r,true,false,false,true);
    g.Tick(.01,z,r,false,false,false,false);
    int hits=Mathf.CeilToInt(1000f/g.Attack);
    for(int n=1;n<hits-1;n++) a.Slash(g.hero.position,r,g.Attack);
    Check(!g.Ended && a.Count(6)==1,"boss survives penultimate hit "+years);
    a.Slash(g.hero.position,r,g.Attack);
    Check(g.Ended && g.VictoryAge==18+years && last=="demon-king" && a.Projectiles==0,"victory "+years);
    g.Advance(10);
    Check(g.Age==g.VictoryAge,"freeze");
  }
  g.Restart();
  Check(g.BestAge==23 && !g.Ended && a.Count(6)==1,"record and reset");
  string prefix="HourglassTest."+System.Guid.NewGuid()+".";
  try{
   var h=new Hourglass(prefix);
   h.Toggle();
   Check(!h.Load(g,0) && !h.Load(g,1) && !h.Load(g,2) && h.Open,"no automatic demo entries");
   h.Toggle();
   Check(LoadBattleFixture(g,23) && g.Age==23 && g.Attack==25 && g.Reserve==5 && g.Speed==95 && a.Room==6 && g.HP==100,"young demo");
   Check(LoadBattleFixture(g,60) && g.Age==60 && g.Speed==58 && g.Attack==62 && g.Reserve==42 && a.Count(2)==8 && a.Cracked && a.Hatched,"older demo");
   g.Tick(3,z,r,false,false,false,false);
   g.Tick(.04,z,r,false,false,false,true);
   var saved=a.Capture();
   float reserve=g.Reserve;
   int hp=g.HP;
   g.ToggleMenu();
   g.Tick(2,r,r,true,false,true,false);
   Check(!g.Slowing && saved==a.Capture() && g.Age==60 && hp==g.HP && a.Projectiles>0,"menu pause");
   g.ToggleMenu();
   h.Toggle();
   Check(h.Store(g,0) && h.Store(g,1) && !h.Store(g,1) && h.Store(g,1),"save and confirmation");
   g.Restart();
   h=new Hourglass(prefix);
   int yearsSent=0,updates=0;
   g.YearAdvanced.AddListener(y=>yearsSent++);
   g.StatsChanged.AddListener((age,atk,speed,seconds)=>updates++);
   h.Toggle();
   Check(h.Load(g,0) && saved==a.Capture() && g.Reserve==reserve && g.HP==hp && !g.Slowing,"persisted battle");
   Check(yearsSent==0 && updates==1,"no year replay");
   h.InspectSaves();
   Check(h.Describe(3)=="비어 있음" && !h.ReadSlot(g,3),"title hides practice placeholders");
   g.Restart();
   Check(h.ReadSlot(g,1) && a.Capture()==saved,"title loads manual save");
   Check(LoadBattleFixture(g,23) && g.Age==23,"isolated battle fixture");
   g.Restart();
   g.SelectRoom(5); g.hero.position=r*2.5f;
   g.Tick(.6,z,r,true,false,false,false);
   g.Advance(14.75);
   g.SelectRoom(4); g.hero.position=r*1.5f;
   h.Toggle();
   Check(h.Store(g,2) && !h.Store(g,2) && h.Store(g,2),"pre-crack save"); h.Toggle();
   g.Advance(.25); g.Tick(.5,z,r,true,false,false,false);
   Check(a.Count(4)==0 && !a.Hatched,"golem destroyed");
   for(int i=0;i<2;i++){
    h.Toggle();
    Check(h.Load(g,2),"load pre-crack");
    Debug.Log($"STATE {a.Count(4)} {a.Cracked} {a.Count(5)} {g.Years} {g.Progress} {a.Count(2)} {g.hero.position.x}");
    Check(a.Count(4)==1 && !a.Cracked && a.Count(5)==0 && g.Years==29 && g.Progress==.5 && a.Count(2)==8 && g.hero.position.x==1.5f,"restore before split");
    g.Advance(.25);
    Check(a.Cracked && a.Count(2)==8 && !a.Hatched,"split cap after restore");
   }
   g.Advance(60); h.Toggle();
   Check(g.Ended && !h.Store(g,0) && h.Load(g,0) && !g.Ended,"death load");
   g.Restart();
   if(!g.InYard){g.hero.position=GameClock.HallDoor;g.ConfirmInteraction();}g.hero.position=GameClock.Yard;g.Tick(5,z,r,true,false,true,false);
   Check(g.Attack==30 && g.Age==28,"training over time");
   g.Restart();
   if(!g.InYard){g.hero.position=GameClock.HallDoor;g.ConfirmInteraction();}g.hero.position=GameClock.Yard;g.KeyboardTick(.1,z,true,false,false);g.Advance(.5);
   Check(g.Attack==21,"Z forward attack");
   g.Restart();
   if(!g.InYard){g.hero.position=GameClock.HallDoor;g.ConfirmInteraction();}g.hero.position=GameClock.Yard;g.KeyboardTick(.06,-r,false,false,false);
   g.KeyboardTick(.04,z,true,false,false);
   Check(g.Attack==20 && g.hero.position.x<0 && g.CapturePlayer().facing==-r,"released left still attacks left");
   g.Restart();
   if(!g.InYard){g.hero.position=GameClock.HallDoor;g.ConfirmInteraction();}g.hero.position=GameClock.Yard;g.KeyboardTick(.01,GameClock.Direction(1,1),false,false,false);g.KeyboardTick(.01,z,true,false,false);g.Advance(.5);
   Check(g.Attack==21,"diagonal attack");
   g.Restart();
   h.Toggle();
   void Nav(int x=0,int y=0,bool enter=false,bool esc=false)=>h.Navigate(g,x,y,enter,esc);
   Nav(-1); Nav(enter:true); Nav(enter:true);
   Nav(1); Nav(enter:true);
   Check(!h.Open && g.Age==60,"default cancel overwrite");
   g.Restart();
   h.Toggle(); Nav(-1); Nav(enter:true); Nav(-1); Nav(enter:true);
   g.Advance(2); Nav(1); Nav(enter:true);
   Check(!h.Open && g.Age==18,"keyboard overwrite and load");
   h.Toggle(); Nav(y:-1); Nav(-1); Nav(enter:true);
   Check(h.Open && g.Age==18,"empty automatic row cannot start a demo");
   Nav(y:-1); Nav(enter:true);
   Check(!h.Open && g.Years==29,"automatic row wraps to last save");
   h.Toggle(true);Nav(y:1);Nav(enter:true);
   Check(!h.Open && g.Age==18,"title sees overwrite from pause");
   h.Toggle(true);Nav(y:1);Nav(y:1);Nav(enter:true);
   Check(!h.Open && g.Age==60,"title and pause share second save");
   h.Toggle(); Nav(-1); Nav(enter:true); Nav(esc:true);
   Check(h.Open,"escape confirmation");
   Nav(esc:true); Check(!h.Open,"escape menu");
   g.Restart();
   void Npc(float x){g.hero.position=x==-2?GameClock.ChildSpot:x==-5?GameClock.SmithSpot:x==4?GameClock.BankSpot:GameClock.MedicSpot;g.Interact();}
   void Edge(int direction,float y=0){int i=g.Arena.Room switch {1=>0,2=>direction<0?1:3,7=>4,5=>direction<0?5:6,4=>y<0?10:y>0?8:9,3=>12,_=>0};
    g.hero.position=GameClock.Doors[i].point;g.Tick(.001,Vector2.zero,Vector2.zero,false,false,false,false);}
   Npc(-2); Npc(-5); g.Advance(9.5); Npc(-5);
   Check(!g.SideOpen && !g.Blade,"year 19");
   g.Advance(.5); Npc(-5); Npc(-5);
   Check(g.SideOpen && g.Blade && g.Attack==30,"year 20 blade once");
   h.Toggle(); h.Store(g,0); h.Store(g,0); h.Toggle();
   g.Restart(); h.Toggle(); h.Load(g,0);
   Check(g.HelpYear==0 && g.ForgeYear==0 && g.Blade && g.SideOpen,"town restore");
   Edge(1); Edge(1); Edge(1); Edge(1,-2);
   Check(a.Room==6 && g.Route=="약속의 옆문","side route");
   g.Restart(); Npc(-5); g.Advance(19.5); Npc(-5);
   Check(g.Blade,"year 39");
   g.Restart(); Npc(-5); g.Advance(20); Npc(-5);
   Check(!g.Blade && !g.SideOpen,"year 40");
   Edge(1);Edge(1);Edge(1);Edge(1,-2);Edge(1);
   Check(a.Room==4,"closed gates");
   g.hero.position=r*1.5f; g.KeyboardTick(.1,z,true,false,false); Edge(1);
   Check(a.Room==6 && g.Route=="골렘의 정문","main route");
   g.Restart(); Edge(1);Edge(-1); Check(a.Room==1,"round trip");
   g.Advance(2.5);Edge(1);Edge(1);Edge(1);Edge(1,2);Edge(1);
   Check(a.Room==3 && a.Count(3)==3,"wall gate guarded");
   foreach(var p in new[]{new Vector2(5,0),new Vector2(-5,-.4f),new Vector2(0,3.25f)})a.Slash(p,r,100);
   Edge(1);
   Check(a.Room==6 && g.Age==23 && g.Route=="궁수의 외벽","wall route");
   g.Restart();
   Npc(4); Check(g.Gold==2 && g.Balance==10,"deposit");
   g.Advance(4.5); Check(g.Balance==10,"no early interest");
   g.Advance(.5); Check(g.Balance==15,"year ten interest");
   Check(h.Checkpoint(g),"checkpoint");
   h.InspectSaves();
   Check(h.ReadSlot(g,0) && g.Gold==2 && g.Balance==15,"title loads automatic save");
   Npc(4); Check(g.Gold==17 && g.Balance==0,"withdraw");
   Npc(6.35f);Check(g.Price==4 && g.Gold==13 && g.Potions==2,"buy at year 10");
   g.UsePotion();Check(g.Potions==2,"full health guard");
   if(!g.InYard){g.hero.position=GameClock.HallDoor;g.ConfirmInteraction();}g.hero.position=GameClock.Yard;g.TogglePractice();g.hero.position=new Vector2(0,-8); g.Tick(1.55,z,z,false,false,false,false);
   g.UsePotion();Check(g.Potions==1 && g.HP==100,"heal");
   g.Restart(); Check(h.Continue(g) && g.Gold==2 && g.Balance==15,"checkpoint restore");
   g.Notebook(); g.Advance(3); g.KeyboardTick(.5,r,true,false,false);
   Check(g.Journal && g.Years==10 && (Vector2)g.hero.position==GameClock.BankSpot,"journal pause");
   g.Notebook();
   Edge(1); g.hero.position=GameClock.Doors[2].point;g.Tick(.001,Vector2.zero,Vector2.zero,false,false,false,false);
   Check(a.Room==7 && a.Count(7)==1,"cave entry");
   g.Tick(1.65,z,z,false,false,false,false);
   Check(a.Projectiles==8,"radial burst");
   g.Restart();g.SelectRoom(7);
   string oldSnapshot=a.Capture().Replace("\"version\":4","\"version\":0");
   Check(a.Restore(oldSnapshot,0) && a.Count(7)==1,"warden no duplicate");
   string legacy=a.Capture().Replace("\"version\":4","\"version\":0");
   legacy=System.Text.RegularExpressions.Regex.Replace(legacy,@",\{""room"":7,(?:[^{}]|\{[^{}]*\})*\}","");
   Check(!legacy.Contains("warden") && a.Restore(legacy,0) && a.Count(7)==1,"legacy cave migration");
   // Isolate the reward from knockback between hits.
   for(int hit=0;hit<7;hit++) a.Strike(r*1.55f,r,g.Attack,false,false);
   Check(g.Crystal && g.Kills==1 && g.Attack==25 && g.Gold==28 && a.Count(7)==0,"crystal reward");
   Edge(-1); Check(a.Room==2,"cave return");
   Edge(-1); Npc(6.35f); Check(g.Reward && g.Potions==3 && g.Gold==40,"quest reward");
   Check(h.Checkpoint(g),"quest checkpoint");
   g.Restart();h.Continue(g);Npc(6.35f);
   Check(g.Gold==34 && g.Potions==4 && a.Count(7)==0 && g.Crystal,"reward once");
   LoadBattleFixture(g,23); Check(!h.Checkpoint(g),"demo protects checkpoint");
   var oldPlayer=new GameClock.PlayerState{years=10,hp=80};
   g.RestorePlayer(oldPlayer);Check(g.Gold==12 && g.Potions==1 && !g.Reward,"legacy inventory");
   g.Restart();
   Check(g.NextChange().Contains("1년 후"),"first change");
   Npc(-2);Npc(-5);g.Advance(9.5);
   Check(g.NextChange().Contains("1년 후") && g.NextChange().Contains("명검 완성") && g.NextChange().Contains("옆문"),"simultaneous deadlines");
   g.Advance(21);
   Check(g.NextChange().Contains("수명 종료"),"age deadline");
   g.RecordPath("궁수의 외벽",25);g.RecordPath("궁수의 외벽",41);
   g.RecordPath("마왕전 체험",18);g.Restart();
   Check(g.PathRecords().Contains("25세") && !g.PathRecords().Contains("41세") && !g.PathRecords().Contains("18세"),"path record");
  }finally{
   PlayerPrefs.DeleteKey(prefix+"auto");
   for(int i=0;i<3;i++) PlayerPrefs.DeleteKey(prefix+i);
   PlayerPrefs.Save();
  }
 }
}
