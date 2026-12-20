using UnityEngine;
public static class FeedbackCheck {
    static void Check(bool ok,string label){
        if(!ok) throw new System.Exception("Feedback "+label);
        Debug.Log("PASS feedback "+label);
    }
    public static void Run(){
        for(int i=0;i<18;i++){
            var c=i<4?HeroScore.Music(i):HeroScore.Effect(i-4);
            float[] wave=new float[c.samples];
            bool ok=c.GetData(wave,0);
            float peak=0;
            foreach(float v in wave) peak=Mathf.Max(peak,Mathf.Abs(v));
            Check(ok && peak>.02f && peak<=1,c.name);
            Object.DestroyImmediate(c);
        }
        var a=new PracticeArena();
        int value=-1;
        a.Struck+=(p,n)=>value=n;
        a.Enter(4);
        a.Slash(Vector2.zero,Vector2.right,30);
        Check(value==-1,"miss");
        a.Slash(new Vector2(2,0),Vector2.right,30);
        Check(value==0,"shield");
        a.AdvanceYear(GameClock.Rules.crackYear);
        a.Slash(new Vector2(2,0),Vector2.right,30);
        Check(value==Mathf.Min(30,GameClock.Rules.crackedHP),"actual damage");
    }
}
