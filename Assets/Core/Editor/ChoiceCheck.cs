using UnityEngine;
using UnityEditor.SceneManagement;
public static class ChoiceCheck {
 static void Test(bool ok,string name){if(!ok)throw new System.Exception(name);Debug.Log("PASS "+name);}
 public static void Run(){
  EditorSceneManager.OpenScene("Assets/Main.unity");
  var g=Object.FindFirstObjectByType<GameClock>();
  g.SendMessage("Start");g.Restart();g.SelectRoom(1);
  Test(GameClock.OnRoad(GameClock.KnightSpot) && GameClock.OnRoad(GameClock.Doors[13].point),"town access");
  void Wait(int years)=>g.Advance((double)years/GameClock.Rules.yearsPerSecond);
  void Visit(Vector2 point){g.hero.position=point;g.Interact();}
  Visit(GameClock.KnightSpot);Test(g.KnightYear==0 && g.NextChange().Contains("5년 후"),"first choice");
  Wait(4);g.hero.position=GameClock.Doors[13].point;g.Tick(.01,Vector2.zero,Vector2.zero,false,false,false,false);
  Test(g.Arena.Room==1,"bridge locked");Wait(1);g.Tick(.01,Vector2.zero,Vector2.zero,false,false,false,false);
  Test(g.Arena.Room==5,"bridge open");
  Wait(4);Test(!g.Ally,"waiting");Wait(1);Test(g.Ally && g.Price==4,"recovery and prosperity");
  g.SelectRoom(2);Wait(20);g.hero.position=GameClock.Doors[14].point;g.Tick(.01,Vector2.zero,Vector2.zero,false,false,false,false);
  Test(g.Arena.Room==4,"tree path");Wait(10);Test(g.Price==10 && g.Arena.Adult,"decline and dragon");
  g.Restart();g.SelectRoom(2);Visit(GameClock.HerbSpot);Test(g.Herb,"herb");
  g.SelectRoom(1);Visit(GameClock.KnightSpot);Test(g.Ally && g.Years==0 && !g.Herb,"early rescue");
  var s=JsonUtility.ToJson(g.CapturePlayer());g.Restart();g.RestorePlayer(JsonUtility.FromJson<GameClock.PlayerState>(s));
  Test(g.Ally && g.Attack==GameClock.Rules.initialAttack+5,"save roundtrip");
  foreach(int year in new[]{19,20,30}){
   var arena=new PracticeArena();arena.AdvanceYear(year);arena.Enter(6);
   for(int i=0;i<600 && arena.Phase!=PracticeArena.Pattern.Aim;i++)arena.Step(.01f,Vector2.zero);
   Test(arena.Phase==PracticeArena.Pattern.Aim && arena.Projectiles==(year<20?0:year<30?4:8),"boss "+year);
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

