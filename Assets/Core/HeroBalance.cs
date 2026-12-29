using UnityEngine;

// Single project-wide asset. Load only from Unity's main thread, never from a MonoBehaviour initializer.
[CreateAssetMenu(menuName="Fast Forward Hero/Balance", fileName="FastForwardBalance")]
public sealed class HeroBalance : ScriptableObject
{
    static HeroBalance current;
    public static HeroBalance Current {
        get {
            if(!current) current=Resources.Load<HeroBalance>("FastForwardBalance");
            if(!current) throw new System.InvalidOperationException("Missing Resources/FastForwardBalance.asset");
            return current;
        }
    }

#if UNITY_EDITOR
    // Never write a tuning experiment back to the project asset.
    public static void CheckWithProfile(HeroBalance profile,System.Action run){
        if(Application.isPlaying || !profile) throw new System.InvalidOperationException();
        var previous=Current;
        try{ current=profile; run(); }
        finally{ current=previous; }
    }
#endif
    [Header("Player")]
    [Min(0)] public int startAge=18;
    [Min(1)] public int ageLimit=80, maxHP=100, initialAttack=20;
    [Min(0)] public int attackPerYear=1, speedLossPercent=1;
    [Min(.01f)] public float initialSpeed=5, attackCooldown=.5f, rollCooldown=1.2f, rollDuration=.15f;
    [Header("Time")]
    [Min(.01f)] public float yearsPerSecond=2, secondsPerYear=1;
    [Range(0,1)] public float slowRate=.25f;

    [Header("Slime")]
    [Min(1)] public int slimeHP=40, slimeDamage=8, splitEvery=1, slimeCap=8;
    [Header("Golem")]
    [Min(1)] public int golemHP=200, golemDamage=25, golemRock=15, crackYear=30, crackedHP=1;
    public bool immuneUntilCracked=true;
    // Close range: ground slam (golemDamage). Mid range: thrown rock (golemRock). See GolemCombat.
    [Header("Archer")]
    [Min(1)] public int archerHP=60, archerDamage=12;
    [Min(.01f)] public float projectileSpeedScale=1.15f, arrowSpeed=9.5f, reflectedArrowSpeed=14;
    [Min(.01f)] public float archerPeriod=1.5f;
    [Header("Dragon - years from world start")]
    [Min(1)] public int eggHP=20, hatchYear=30, adultYear=40, youngHP=120, adultHP=240, adultDamage=30;
    [Header("Demon king")]
    [Min(1)] public int bossHP=1000, bossBasic=20, bossSpecial=35;

    [Header("Existing rules outside v1.0")]
    [Min(0)] public int bladeBonus=10, crystalBonus=5, practiceDamage=20, wardenDamage=20;
    // TODO: Confirm the young dragon's damage and whether it needs its own attack pattern.
    [Min(0)] public int youngDamage=20;
    [Min(.01f)] public float rollSpeed=22.1f, rollImmunity=.32f;

    public int Lifetime=>ageLimit-startAge;
    public int SpeedPercent(int years)=>Mathf.Max(0,100-years*speedLossPercent);
    public int Power(int training,bool blade,bool crystal)=>
        initialAttack+training*attackPerYear+(blade?bladeBonus:0)+(crystal?crystalBonus:0);
    void OnValidate(){
        ageLimit=Mathf.Max(ageLimit,startAge+1);
        adultYear=Mathf.Max(adultYear,hatchYear+1);
        rollCooldown=Mathf.Max(rollDuration,rollCooldown);
    }
}
