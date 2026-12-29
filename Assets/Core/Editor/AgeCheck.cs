using UnityEngine;
using System.Reflection;

// Sword styles by age, the five meetings and the ranks on the result screen.
public static class AgeCheck {
    static void Check(bool ok,string label){
        if(!ok)throw new System.Exception("Age "+label);
        Debug.Log("PASS age "+label);
    }
    public static void Run(){
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Main.unity");
        var g=Object.FindFirstObjectByType<GameClock>();
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
        void Call(string name,params object[] args)=>typeof(GameClock).GetMethod(name,flags).Invoke(g,args);
        Call("Start");
        void At(int age,int bonds=0){
            g.Restart();
            var s=g.CapturePlayer();
            s.years=age-GameClock.Rules.startAge;s.bonds=bonds;
            Check(g.RestorePlayer(s) && g.Age==age,"restore "+age);
        }
        Check(GameClock.StyleAt(37)==0 && GameClock.StyleAt(38)==1 && GameClock.StyleAt(57)==1 && GameClock.StyleAt(58)==2 && GameClock.StyleAt(79)==2,"styles follow the looks");
        At(20);float quick=g.AttackDelay,roll=g.RollDelay,reach=g.Reach;
        Check(g.WaveTenths==g.AttackTenths && g.Finisher==2,"young sword");
        At(40);
        Check(g.AttackDelay>quick && g.RollDelay>roll && g.Reach>reach && g.WaveTenths==g.AttackTenths*3/2,"prime sword");
        float prime=g.AttackDelay;
        At(60);
        Check(g.AttackDelay>prime && g.Finisher==3,"old sword");
        foreach(int finisher in new[]{2,3}){
            var a=new PracticeArena();a.Enter(7);
            a.TryGetHealth("warden",out int full,out _);
            a.Strike(new Vector2(2,0),Vector2.right,10,true,false,0,1,finisher);
            a.TryGetHealth("warden",out int left,out _);
            Check(full-left==10*finisher,"finisher x"+finisher);
        }

        var spot=GameClock.BondSpot;
        Check(GameClock.OnRoad(spot) && Vector2.Distance(spot,GameClock.ChildSpot)>2.8f && Vector2.Distance(spot,GameClock.KnightSpot)>2.8f && spot.magnitude>1.4f,"meeting place is clear");
        foreach(var door in GameClock.VisitDoors)Check(Vector2.Distance(spot,door)>2.8f,"no house beside the meeting place");
        int met=0,last=-1;
        for(int age=GameClock.Rules.startAge;age<GameClock.Rules.ageLimit;age++){
            At(age);
            int who=g.BondHere;
            if(who<0 || who==last)continue;
            last=who;met++;
            int attack=g.Attack,potions=g.Potions;float speed=g.MoveSpeed;
            g.hero.position=spot;
            g.ConfirmInteraction();
            Check(g.Met(who) && g.BondCount==1,"meets "+who+" at "+age);
            Call("ClearStory");
            Check(who!=0 || g.MoveSpeed>speed,"boots");
            Check(who!=3 || g.Potions==potions+3,"potions");
            Check(who!=4 || g.Attack==attack+5,"calm hand");
            int kept=g.Potions;
            g.ConfirmInteraction();
            Check(g.BondCount==1 && g.Potions==kept,"one gift only "+who);
            var saved=g.CapturePlayer();g.Restart();
            Check(g.BondCount==0 && g.RestorePlayer(saved) && g.Met(who),"saved "+who);
        }
        Check(met==g.BondTotal,"everyone can be met");
        At(18);
        Check(g.BondForecast(24,out _).Contains("여행자") && g.BondForecast(24,out _).Contains("놓치는"),"warns before losing a meeting");
        Check(g.BondForecast(34,out _).Contains("시계공"),"warns about people skipped over");
        Check(!g.BondForecast(28,out _).Contains("용"),"later people stay possible");
        At(18,31);
        Check(g.BondForecast(79,out _)=="" && g.BondCount==5,"nothing left to lose");

        Check(GameClock.RankOf(22)==0 && GameClock.RankOf(23)==1 && GameClock.RankOf(28)==1 && GameClock.RankOf(79)==4,"ranks");
        Check(GameClock.NextGoal(45).Contains("29") && GameClock.NextGoal(28).Contains("22") && GameClock.NextGoal(21).Contains("20") && GameClock.NextGoal(18).Length>0,"next goal");
        g.Restart();
    }
}
