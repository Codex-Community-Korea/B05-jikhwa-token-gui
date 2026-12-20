using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor.SceneManagement;

public static class AchievementCheck {
    static void Check(bool ok,string msg){
        if(!ok) throw new Exception("Achievement check: "+msg);
        Debug.Log("PASS achievements "+msg);
    }
    public static void Run(){
        string suffix=Guid.NewGuid().ToString("N");
        string testKey="HeroCheck.Achievements."+suffix;
        string temp="AchievementHourglass."+suffix+".";
        try{
            EditorSceneManager.OpenScene("Assets/Main.unity");
            var g=UnityEngine.Object.FindFirstObjectByType<GameClock>();
            g.UseAchievementTestStore(suffix);
            typeof(GameClock).GetMethod("Start",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(g,null);
            var m=g.Achievements;
            var h=new Hourglass(temp);
            var r=Vector2.right;
            var z=Vector2.zero;
            var counts=new Dictionary<string,int>();
            void Count(AchievementView info){
                counts.TryGetValue(info.Id,out int n);
                counts[info.Id]=n+1;
            }
            m.Unlocked+=Count;
            bool Got(string id)=>g.Achievements.Get(id).Unlocked;
            void Tick()=>g.Tick(.01,z,z,false,false,false,false);
            void Npc(float x){ g.hero.position=x==-2?GameClock.ChildSpot:x==-5?GameClock.SmithSpot:x==4?GameClock.BankSpot:GameClock.MedicSpot;g.Interact();Tick(); }
            void Kill(int room,float x){
                g.SelectRoom(room);
                g.Arena.Slash(room==6?PracticeArena.Throne:r*x,r,10000);
            }
            void Win()=>Kill(6,4);
            void Exit(float y=0){g.hero.position=GameClock.Doors[g.Arena.Room==3?12:y<0?10:y>0?8:9].point;g.Tick(.001,Vector2.zero,Vector2.zero,false,false,false,false);}
            Check(m.GetAll().Length==30 && m.UnlockedCount==0 && m.CompletionRate==0,"empty profile");
            Check(Array.FindAll(m.GetAll(),v=>v.Hidden).Length==9 && m.GetByCategory(AchievementCategory.Completion).Length==1,"category and count");
            Check(m.Get("untouched").Name=="???" && m.GetHint("untouched")!=null && m.GetHint("untouched",true)==null,"masked");
            g.Restart();
            string first=m.Get("first_step").FirstUnlockedUtc;
            Check(Got("first_step") && DateTimeOffset.TryParse(first,out _) && counts["first_step"]==1,"timestamp");
            string token=m.RunToken;
            h.Toggle(); Check(h.Store(g,0),"hourglass save"); h.Toggle();
            if(!g.InYard){g.hero.position=GameClock.HallDoor;g.ConfirmInteraction();}g.hero.position=GameClock.Yard;g.TogglePractice();g.hero.position=new Vector2(0,-8);
            g.Tick(1.5,z,z,false,false,false,false);
            if(!g.InYard){g.hero.position=GameClock.HallDoor;g.ConfirmInteraction();}g.hero.position=GameClock.Yard;
            g.Tick(.55,z,r,true,false,true,false);
            g.Tick(.1,z,z,false,false,false,true);
            Check(m.TookDamage && m.Trained && m.UsedSlow && Got("scar") && Got("lesson") && Got("slow"),"hit train slow");
            g.hero.position=GameClock.HallExit;Tick();
            g.Advance(50);
            Check(Got("fallen") && m.FailedRuns==1,"age death");
            g.Restart();
            Check(!m.TookDamage && !m.Trained && !m.UsedSlow && Got("fallen") && counts["first_step"]==1,"new run keeps permanent");
            int before=m.UnlockedCount;
            h.Toggle(); Check(h.Load(g,0) && m.RunToken==token && before==m.UnlockedCount && m.TotalClears==0,"restore no grants");
            Check(m.TookDamage && m.Trained && m.UsedSlow,"rewind cannot erase flags");
            Win();
            Check(m.TotalClears==1 && Got("victory") && Got("youth") && !Got("untouched") && !Got("untrained") && !Got("realtime"),"dirty victory");
            g.UseAchievementTestStore(suffix);
            m=g.Achievements; m.Unlocked+=Count;
            Check(m.TotalClears==1 && Got("victory") && m.Get("first_step").FirstUnlockedUtc==first,"reopen prefs");
            h.Toggle(); Check(h.Load(g,0),"reopen old save"); Win();
            Check(m.TotalClears==1 && counts["victory"]==1 && !Got("untouched"),"same victory deduplicated");
            Check(HeroCheck.LoadBattleFixture(g,23),"demo load"); Win();
            Check(m.TotalClears==1 && m.RunsStarted==2,"demo excluded");
            var legacy=new GameClock.PlayerState{hp=100,years=20,training=15,blade=true,helpStamp=1};
            g.Arena.Reset();g.RestorePlayer(legacy);Tick();Win();
            Check(!Got("blade") && !Got("promise") && !Got("discipline") && m.TotalClears==1,"untagged save ignored");
            g.Restart();g.Advance(30.5);Win();
            Check(Got("elder") && Got("last_year") && Got("untouched") && Got("realtime") && Got("untrained"),"clean victory");
            Check(m.GetHint("untouched",true)==null && m.TotalClears==2,"second clear hint locked");
            g.Restart();g.Advance(5);g.SelectRoom(4);Exit(2);
            foreach(var point in new[]{new Vector2(5,0),new Vector2(-5,-.4f),new Vector2(0,3.25f)})g.Arena.Slash(point,r,10000);
            Exit();Win();
            Check(m.TotalClears==3 && Got("veteran") && !string.IsNullOrEmpty(m.GetHint("untouched",true)),"third clear hint");
            Check(m.YoungestClearAge==18 && m.OldestClearAge==79,"age range");
            g.Restart(); Kill(5,3); Kill(2,3); Kill(3,4);
            Check(Got("egg") && Got("slime") && Got("archer"),"monster ids");
            g.Restart(); Npc(-2); Npc(-5); if(!g.InYard){g.hero.position=GameClock.HallDoor;g.ConfirmInteraction();}g.hero.position=GameClock.Yard;
            g.Tick(15,z,r,true,false,true,false);
            Check(Got("master") && Got("discipline") && Got("promise") && Got("order"),"town and training");
            g.hero.position=GameClock.HallExit;g.Tick(.001,Vector2.zero,Vector2.zero,false,false,false,false);Npc(-5); Kill(7,2); g.SelectRoom(1); Npc(6.35f);
            Check(Got("warden") && Got("blade") && Got("remedy"),"equipment and quest");
            Kill(5,3);Kill(4,2);Exit();Win();
            Check(Got("dragon") && Got("golem") && Got("equipped") && m.GetEndingIds().Length==4 && !Got("five_endings") && !Got("complete"),"four endings");
            g.Restart();Npc(-2);g.Advance(10);g.SelectRoom(4);Exit(-2);Win();
            Check(m.GetEndingIds().Length==5 && Got("five_endings") && Got("complete") && m.UnlockedCount==30 && m.CompletionRate==1,"five endings and 29 plus final");
            foreach(var entry in m.GetAll()) Check(counts[entry.Id]==1 && entry.FirstUnlockedUtc!=null,"one grant "+entry.Id);
            Check(!m.ResetPermanentProgress(false) && m.UnlockedCount==30,"reset requires confirmation");
            var reloaded=AchievementManager.TestStore(suffix);
            Check(reloaded.TotalClears==5 && reloaded.GetEndingIds().Length==5 && reloaded.UnlockedCount==30,"all persisted");
            Check(m.ResetPermanentProgress(true) && PlayerPrefs.HasKey(temp+"0") && AchievementManager.TestStore(suffix).UnlockedCount==0,"explicit isolated reset");
            h.Toggle();h.Load(g,0);Win();Check(m.UnlockedCount==0 && m.TotalClears==0,"old epoch ignored");
            m.EndingResolver=(age,route)=>null;
            g.Restart();string pending=m.RunToken;
            Check(!m.ReportEnding(pending,"wall"),"no premature ending");
            Win();
            Check(m.GetEndingIds().Length==0 && !m.ReportEnding(pending,"unknown") && m.ReportEnding(pending,"wall") && !m.ReportEnding(pending,"gate"),"deferred ending once");
            g.Restart();if(!g.InYard){g.hero.position=GameClock.HallDoor;g.ConfirmInteraction();}g.hero.position=GameClock.Yard;g.TogglePractice();g.hero.position=new Vector2(0,-8);g.Tick(20,z,z,false,false,false,false);
            Check(g.HP==0 && Got("fallen") && m.FailedRuns==1,"health death");
        }finally{
            PlayerPrefs.DeleteKey(testKey);
            PlayerPrefs.DeleteKey(temp+"0");
            PlayerPrefs.Save();
        }
    }
    // Supply the same fresh GUID to two independent batch-mode invocations.
    static string Session(){
        var args=Environment.GetCommandLineArgs();
        int i=Array.IndexOf(args,"-achievementTestId");
        if(i<0 || i+1>=args.Length || !Guid.TryParseExact(args[i+1],"N",out var id))
            throw new ArgumentException("Expected unique -achievementTestId");
        return id.ToString("N");
    }
    public static void WriteSession(){
        var suffix=Session();
        if(PlayerPrefs.HasKey("HeroCheck.Achievements."+suffix)) throw new Exception("Test key already in use");
        EditorSceneManager.OpenScene("Assets/Main.unity");
        var g=UnityEngine.Object.FindFirstObjectByType<GameClock>();
        g.UseAchievementTestStore(suffix);
        typeof(GameClock).GetMethod("Start",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(g,null);g.Restart();g.SelectRoom(6);
        g.Arena.Slash(PracticeArena.Throne,Vector2.right,10000);
        var m=g.Achievements;
        Check(m.TotalClears==1 && m.Get("victory").Unlocked,"session write");
        Debug.Log("STAMP "+m.Get("victory").FirstUnlockedUtc);
    }
    public static void ReadSession(){
        var suffix=Session();
        var m=AchievementManager.TestStore(suffix);
        Check(m.TotalClears==1 && m.Get("victory").Unlocked && m.GetEndingIds().Length==1,"session read");
        Debug.Log("STAMP "+m.Get("victory").FirstUnlockedUtc);
        PlayerPrefs.DeleteKey("HeroCheck.Achievements."+suffix);
        PlayerPrefs.Save();
    }
    public static void All(){
        HeroCheck.Run();
        Run();
    }
}
