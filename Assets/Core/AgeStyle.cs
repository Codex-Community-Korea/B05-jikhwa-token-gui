using UnityEngine;

// The sword changes with the hero's looks at 38 and 58. Each age trades one strength for another.
public sealed partial class GameClock {
    static readonly string[] eraNames={"청년","장년","노년"};
    static readonly string[] styleNames={"날쌘 검","노련한 검","묵직한 검"};
    static readonly string[] styleNotes={
        "공격과 구르기가 빠릅니다.",
        "칼끝이 멀리 닿고, 구른 뒤의 검기가 1.5배 강합니다.",
        "3연타의 마지막 피해가 3배입니다. 공격과 구르기는 느려집니다."};
    static readonly string[] styleColors={"9EE8CD","F3CB9B","FFB08A"};
    public static int StyleAt(int age)=>Mathf.Min(2,AgeLook(age));
    public int Style=>StyleAt(Age);
    public float AttackDelay=>Rules.attackCooldown*(Style==0?.8f:Style==1?1:1.24f);
    public float RollDelay=>Mathf.Max(Rules.rollDuration,Rules.rollCooldown*(Style==0?.85f:Style==1?1:1.2f));
    public float Reach=>Style==0?1:Style==1?1.15f:1.2f;
    public int Finisher=>Style==2?3:2;
    // The wave after a roll, in tenths of a point like the sword itself.
    public int WaveTenths=>Style==1?AttackTenths*3/2:AttackTenths;
    void TellStyle(int before,string training){
        if(Style!=before)
            Announce($"{eraNames[Style]}의 {styleNames[Style]}",styleNotes[Style]+(training==null?"":"\n"+training));
        if(Style!=before)noticeTime=4.5f;
    }
}
