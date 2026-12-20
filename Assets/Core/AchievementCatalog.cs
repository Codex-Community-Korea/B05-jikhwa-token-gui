using System;
using System.Collections.Generic;
using UnityEngine;

public enum AchievementCategory { Journey, Time, Combat, Village, Challenge, Endings, Completion }
public enum AchievementGrade { Bronze, Silver, Gold, Platinum }
public enum AchievementRule {
    Begin, Age, Training, Slow, Kill, Npc, Damage, Defeat, Win,
    Untouched, Untrained, RealTime, Young, Elder, Veteran, Equipped, LastYear, Endings, All
}

[Serializable]
public sealed class AchievementDefinition {
    public string id, name, description;
    public AchievementRule condition;
    public string target;
    public int threshold;
    public AchievementCategory category;
    public AchievementGrade grade;
    public bool hidden;
    public string hint, extraHint;
}

[Serializable]
public sealed class HeroEnding {
    public string id, name, route;
}

public sealed class AchievementCatalog : ScriptableObject {
    public AchievementDefinition[] entries;
    public HeroEnding[] endings;
    public int youngMax=23, elderMin=60, extraHintClears=3;

    public void ValidateData(){
        var ids=new HashSet<string>();
        var rules=new HashSet<string>();
        int hidden=0,final=0;
        if(entries==null || entries.Length!=30 || endings==null || endings.Length!=5 ||
           youngMax>=elderMin || extraHintClears<1) throw new InvalidOperationException("Achievement catalog counts");
        foreach(var d in entries){
            if(d==null || string.IsNullOrWhiteSpace(d.id) || !ids.Add(d.id) ||
               string.IsNullOrWhiteSpace(d.name) || string.IsNullOrWhiteSpace(d.description) ||
               string.IsNullOrWhiteSpace(d.hint) || string.IsNullOrWhiteSpace(d.extraHint) ||
               !rules.Add(d.condition+"|"+d.target+"|"+d.threshold))
                throw new InvalidOperationException("Invalid achievement "+d?.id);
            if(d.condition==AchievementRule.All){ final++; if(d.hidden) throw new InvalidOperationException("Final cannot be hidden"); }
            else if(d.hidden) hidden++;
        }
        if(hidden!=9 || final!=1) throw new InvalidOperationException("Expected 20 normal, 9 hidden, 1 final");
        foreach(var e in endings)
            if(e==null || string.IsNullOrWhiteSpace(e.name) || string.IsNullOrWhiteSpace(e.id) || !ids.Add(e.id))
                throw new InvalidOperationException("Invalid ending");
    }
    public string Resolve(int age,string route){
        if(age<=youngMax) return endings[0].id;
        if(age>=elderMin) return endings[1].id;
        foreach(var e in endings) if(!string.IsNullOrEmpty(e.route) && e.route==route) return e.id;
        return null;
    }
}
