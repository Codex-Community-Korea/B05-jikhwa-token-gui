using UnityEngine;
using System.Reflection;
using System.Collections.Generic;
using UnityEditor.SceneManagement;
public static class StoryCheck {
    public static void Run(){
        foreach(var key in new[]{"DialogueA","DialogueB"}){
            var importer=(UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath("Assets/Core/Resources/"+key+".png");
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
        void Check(bool ok,string id){
            if(!ok) throw new System.Exception("STORY_FAIL "+id+" "+string.Join("/",q));
            Debug.Log("STORY_PASS "+id);
        }
        Check(Resources.Load<Texture2D>("TownYears")!=null,"tree sheet");
        foreach(var key in new[]{"Hero","Walk0","Walk1","Walk2","Walk3","NpcGuard","Forge"})
            Check(WorldArt.Get(key).isReadable,"age palette "+key);
        foreach(int year in new[]{0,9,10,29,30,49,50}){
            g.Restart();var snapshot=g.CapturePlayer();snapshot.years=year;
            Check(g.RestorePlayer(snapshot) && g.TreeStage==(year<10?0:year<30?1:year<50?2:3),"restored town "+year);
        }
        Call("BeginStory");
        Check((int)t.GetField("lesson",flags).GetValue(g)==1 && !g.InYard && g.Arena.Room==1 && q.Count==0,"peaceful village");
        g.Restart();
        Call("BeginStory");
        int Stage()=>(int)t.GetField("lesson",flags).GetValue(g);
        for(int i=0;i<5;i++)Call("TickIntro",true,false,.02f);
        Check(Stage()==4 && g.Years==0,"hourglass");
        Call("TickIntro",false,true,100f);
        Call("TickIntro",false,true,100f);
        Check(g.Years==1,"first year capped");
        Call("TickIntro",true,false,.02f);
        Check(g.InYard && Stage()==5,"yard");
        void Frame(Vector2 aim,bool dodge,bool fast)=>Call("RunPractice",.05,aim,dodge,fast);
        Frame(Vector2.left,false,true);
        Check(Stage()==5,"wrong input");
        Frame(Vector2.right,false,false);
        Check(Stage()==6,"dummy hit");
        for(int i=0;i<500 && Stage()==6;i++)Frame(Vector2.right,false,true);
        Check(Stage()==7 && g.Training==1,"trained");
        Frame(Vector2.zero,true,false);
        for(int i=0;i<22;i++)Frame(Vector2.zero,false,false);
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
        Call("StoryTalk");Check(string.Join("/",q).Contains("첫 근무"),"guard");
        g.Restart();g.hero.position=GameClock.SmithSpot;Call("StoryTalk");
        save=g.CapturePlayer();save.years=20;
        g.RestorePlayer(save);Call("StoryTalk");Check(g.Blade,"blade");
        save=g.CapturePlayer();save.years=40;
        g.RestorePlayer(save);Call("StoryTalk");Check(g.Blade&&string.Join("/",q).Contains("가죽"),"letter");
        save.blade=false;g.RestorePlayer(save);Call("StoryTalk");
        Check(!g.Blade&&string.Join("/",q).Contains("잡아 보기로"),"missed");
        g.Restart();
        Call("StoryTalk");Check(q.Count==0,"outside range");
        foreach(float x in new[]{-5f,-2f,4f,6.35f}){
            g.hero.position=x==-5?GameClock.SmithSpot:x==-2?GameClock.ChildSpot:x==4?GameClock.BankSpot:GameClock.MedicSpot;
            for(int i=0;i<2;i++){
                Call("StoryTalk");Check(q.Count>0,"near "+x+" repeat "+i);
                Call("Reading",false,true);
            }
        }
        Check(g.Gold==12,"cancel transaction");
        Call("StoryTalk");
        Call("Reading",true,false);
        Check(q.Count==1 && g.Gold==12 && g.Potions==1,"revealing offer never buys");
        for(int i=0;i<12 && q.Count>0;i++) Call("Reading",true,false);
        Check(g.Gold==6 && g.Potions==2,"confirm once");
        save=g.CapturePlayer();save.years=20;g.RestorePlayer(save);
        g.SelectRoom(4);g.hero.position=GameClock.Doors[10].point+Vector2.right*1.55f;
        Call("StoryTalk");Check(q.Count>0,"side guard");
        Debug.Log("STORY_OK");
    }
    public static void Build(){Run();ReleaseHero.Build();}
}
