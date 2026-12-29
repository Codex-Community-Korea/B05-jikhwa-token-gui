using UnityEngine;

public static class GolemCheck {
    static void Check(bool ok,string label){
        if(!ok)throw new System.Exception("Golem "+label);
        Debug.Log("PASS golem "+label);
    }
    // Largest single hit over a period, the way the field loop samples it.
    static int Worst(PracticeArena a,Vector2 player,float seconds,bool rolling=false){
        int worst=0;
        for(float t=0;t<seconds;t+=1f/60){
            a.Step(1f/60,player,rolling);
            worst=Mathf.Max(worst,a.LastDamage);
        }
        return worst;
    }
    static PracticeArena Room(){var a=new PracticeArena();a.Enter(4);return a;}
    public static void Run(){
        var rules=GameClock.Rules;
        var golem=new Vector2(3,0);
        Check(Worst(Room(),golem+Vector2.down*7,8)==0,"south entrance is out of reach");
        foreach(var door in GameClock.Doors)if(door.room==4 && door.label!="정문")
            Check(Worst(Room(),door.point,8)==0,"safe at "+door.label);
        Check(Worst(Room(),golem+Vector2.left*2,2.5f)==0,"slam is announced before it lands");
        Check(Worst(Room(),golem+Vector2.left*2,3)==rules.golemDamage,"slam damage");
        Check(Worst(Room(),golem+Vector2.left*4.5f,3)==rules.golemRock,"rock damage");

        var a=Room();
        Worst(a,golem+Vector2.left*4.5f,1.8f);
        Check(Worst(a,golem+Vector2.left*4.5f+Vector2.up*1.3f,1)==0,"stepping off the mark avoids the rock");
        a=Room();
        Worst(a,golem+Vector2.left*2,2);
        Check(Worst(a,golem+Vector2.left*3,1.2f)==0,"leaving the circle avoids the slam");

        a=Room();bool dodged=false;
        for(int i=0;i<200;i++){a.Step(1f/60,golem+Vector2.left*2,true);dodged|=a.DodgedProjectile;Check2(a.LastDamage==0);}
        Check(dodged,"roll passes through and earns slow time");

        a=Room();Worst(a,golem+Vector2.left*2,2);
        var copy=new PracticeArena();
        Check(copy.Restore(a.Capture(),0),"save during wind-up");
        Check(Worst(copy,golem+Vector2.left*2,1.1f)==rules.golemDamage,"wind-up continues after load");

        a=Room();int landed=0;a.GolemStruck+=slam=>landed++;
        a.AdvanceYear(50);Worst(a,golem+Vector2.left*2,4);
        Check(landed==0 && a.Collapsed,"collapsed golem never attacks");
    }
    static void Check2(bool ok){if(!ok)throw new System.Exception("Golem roll damage");}
}
