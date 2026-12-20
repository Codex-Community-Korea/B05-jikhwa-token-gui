using UnityEngine;
using UnityEditor.SceneManagement;
public static class ChoiceCheck {
 static void Test(bool ok,string name){if(!ok)throw new System.Exception(name);Debug.Log("PASS "+name);}
 public static void Run(){
  EditorSceneManager.OpenScene("Assets/Main.unity");
  var g=Object.FindFirstObjectByType<GameClock>();
  typeof(GameClock).GetMethod("Start",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(g,null);g.Restart();g.SelectRoom(1);
  var enter=typeof(GameClock).GetMethod("StoryTalk",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
  var visit=typeof(GameClock).GetMethod("VisitIndex",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
  for(int i=0;i<GameClock.VisitDoors.Length;i++){
   g.hero.position=GameClock.VisitDoors[i];
   Test((int)visit.Invoke(g,null)==i,"resident index "+i);
   bool reachable=false;
   for(int y=-13;y<=13 && !reachable;y++)for(int x=-13;x<=13;x++){
    g.hero.position=GameClock.VisitDoors[i]+new Vector2(x,y)*.1f;
    if(GameClock.OnRoad(g.hero.position) && (int)visit.Invoke(g,null)==i){reachable=true;break;}
   }
   Test(reachable,"accessible resident "+i);
  }
  foreach(var place in new[]{GameClock.HomeDoor,GameClock.HallDoor,GameClock.MedicSpot,GameClock.SmithSpot,GameClock.BankSpot,GameClock.KnightSpot,GameClock.ChildSpot}){
   g.hero.position=place;Test((int)visit.Invoke(g,null)<0,"independent entrance "+place);
  }
  foreach(int y in new[]{29,30}){
   g.Restart();g.Advance(y*.5);g.hero.position=new Vector2(-4.24f,-4.84f);
   int before=g.Potions;enter.Invoke(g,null);
   Test(g.Potions==before+(y==30?2:0),"market change "+y);
  }
  g.Restart();g.SelectRoom(1);
  Test(GameClock.OnRoad(GameClock.KnightSpot) && GameClock.OnRoad(GameClock.Doors[13].point),"town access");
  void Wait(int years)=>g.Advance((double)years/GameClock.Rules.yearsPerSecond);
  void Visit(Vector2 point){g.hero.position=point;g.Interact();}
  Visit(GameClock.KnightSpot);Test(g.KnightYear==0 && g.NextChange().Contains("1년 후"),"first choice");
  Wait(4);g.hero.position=GameClock.Doors[13].point;g.Tick(.01,Vector2.zero,Vector2.zero,false,false,false,false);
  Test(g.Arena.Room==1,"bridge locked");Wait(1);g.Tick(.01,Vector2.zero,Vector2.zero,false,false,false,false);
  Test(g.Arena.Room==5,"bridge open");
  Wait(4);Test(!g.Ally,"waiting");Wait(1);Test(!g.Ally && g.Price==4,"time alone does not recruit");
  g.SelectRoom(2);Wait(20);g.hero.position=GameClock.Doors[14].point;g.Tick(.01,Vector2.zero,Vector2.zero,false,false,false,false);
  Test(g.Arena.Room==4,"tree path");Wait(10);Test(g.Price==10 && g.Arena.Adult,"decline and dragon");
  g.Restart();g.SelectRoom(2);Visit(GameClock.HerbSpot);Wait(10);Test(g.Herb && !g.Ally,"herb remains in inventory until delivered");
  g.SelectRoom(1);Visit(GameClock.KnightSpot);Test(g.Ally && g.Years==10 && !g.Herb,"rescue on delivery");
  var s=JsonUtility.ToJson(g.CapturePlayer());g.Restart();g.RestorePlayer(JsonUtility.FromJson<GameClock.PlayerState>(s));
  Test(g.Ally && g.Attack==GameClock.Rules.initialAttack+5,"save roundtrip");
  foreach(int year in new[]{0,10,40}){
   g.Restart();Wait(year);g.hero.position=GameClock.MedicSpot;
   var talk=typeof(GameClock).GetMethod("StoryTalk",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
   var read=typeof(GameClock).GetMethod("Reading",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
   talk.Invoke(g,null);g.hero.position=new Vector2(-5,.5f);talk.Invoke(g,null);
   read.Invoke(g,new object[]{true,false});read.Invoke(g,new object[]{true,false});
   Test(g.Gold==12-(year==0?6:year==10?4:10) && g.Potions==2,"indoor price "+year);
  }
  g.Restart();Wait(40);
  var saved=g.CapturePlayer();saved.crystal=true;g.RestorePlayer(saved);
  Test(g.Price==4,"crystal protects pharmacy");
  g.Restart();Visit(GameClock.KnightSpot);Wait(10);g.SelectRoom(2);Visit(GameClock.HerbSpot);g.SelectRoom(1);Visit(GameClock.KnightSpot);
  saved=g.CapturePlayer();saved.edge=3;saved.interior=1;saved.position=new Vector2(0,.5f);
  g.RestorePlayer(saved);
  Test(g.Ally && g.Attack==GameClock.Rules.initialAttack+11 && g.CapturePlayer().interior==1,"combined ally upgrade and interior");
  foreach(int year in new[]{19,20,30}){
   var arena=new PracticeArena();arena.AdvanceYear(year);arena.Enter(6);
   for(int i=0;i<600 && arena.Phase!=PracticeArena.Pattern.Aim;i++)arena.Step(.01f,Vector2.zero);
   Test(arena.Phase==PracticeArena.Pattern.Aim && arena.Projectiles==(year<20?1:year<30?5:9),"boss "+year);
  }
  foreach(int year in new[]{30,40}){
   var arena=new PracticeArena();arena.AdvanceYear(year);arena.Enter(5);
   for(int i=0;i<300 && arena.Projectiles==0;i++)arena.Step(.01f,Vector2.zero);
   Test(arena.Projectiles==(year==30?7:9),"dragon "+year);
  }
  g.Restart();Visit(GameClock.SmithSpot);Wait(20);Visit(GameClock.SmithSpot);Test(g.Blade,"smith reward");
  g.Restart();Visit(GameClock.SmithSpot);Wait(40);Visit(GameClock.SmithSpot);Test(!g.Blade,"smith expired");
 }
}
