using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// Immutable presentation snapshot. Locked secrets do not expose their text or condition.
public sealed class AchievementView {
    public readonly string Id, Name, Description, Hint, ExtraHint, FirstUnlockedUtc;
    public readonly AchievementCategory Category;
    public readonly AchievementGrade Grade;
    public readonly bool Hidden, Unlocked;
    internal AchievementView(AchievementDefinition d,string date,bool reveal){
        Id=d.id; Category=d.category; Grade=d.grade; Hidden=d.hidden;
        Unlocked=!string.IsNullOrEmpty(date); FirstUnlockedUtc=date;
        Name=Hidden&&!Unlocked?"???":d.name;
        Description=Hidden&&!Unlocked?"숨겨진 업적":d.description;
        Hint=d.hint; ExtraHint=reveal?d.extraHint:null;
    }
}

public sealed class AchievementManager {
    // One printable character per run. The save slot only carries epoch + index.
    // A rewind cannot erase a disqualifier or count an already-cleared run again.
    [Flags] enum Mark { Hit=1, Train=2, Slow=4, Won=8, Lost=16, Ending=32 }
    [Serializable] sealed class Earned { public string id,utc; }
    [Serializable] sealed class Profile {
        public int version=1;
        public string epoch=Guid.NewGuid().ToString("N"), ledger="";
        public int clears, youngest, oldest, failedRuns;
        public List<Earned> earned=new List<Earned>();
        public List<string> endings=new List<string>();
    }
    const string Key="FastForwardHero.Achievements.v1";
    readonly string key;
    readonly AchievementCatalog catalog;
    Profile data;
    int index=-1;
    bool closed=true;
    bool dirty, broken;
    readonly List<string> pending=new List<string>();
    public event Action<AchievementView> Unlocked;
    public event Action Changed;
    public int TotalClears=>data.clears;
    public int FailedRuns=>data.failedRuns;
    public int RunsStarted=>data.ledger.Length;
    public int YoungestClearAge=>data.youngest;
    public int OldestClearAge=>data.oldest;
    public bool ExtraHintsAvailable=>TotalClears>=catalog.extraHintClears;
    public bool StorageError=>broken || dirty;
    public bool Tracking=>index>=0 && !closed && !broken;
    public int UnlockedCount=>catalogCount();
    public float CompletionRate=>(float)UnlockedCount/catalog.entries.Length;
    public string RunToken=>index<0?null:data.epoch+"."+index.ToString(CultureInfo.InvariantCulture);
    public bool TookDamage=>Has(Mark.Hit);
    public bool Trained=>Has(Mark.Train);
    public bool UsedSlow=>Has(Mark.Slow);
    public string[] GetEndingIds()=>data.endings.ToArray();
    public string EndingName(string id)=>Array.Find(catalog.endings,x=>x.id==id)?.name;
    public AchievementView[] GetAll()=>Array.ConvertAll(catalog.entries,View);
    public AchievementView[] GetByCategory(AchievementCategory category)=>
        Array.FindAll(GetAll(),x=>x.Category==category);
    public AchievementView Get(string id){
        var definition=Array.Find(catalog.entries,x=>x.id==id);
        return definition==null?null:View(definition);
    }
    public string GetHint(string id,bool extra=false){
        var v=Get(id);
        return v==null || !v.Hidden?null:extra?v.ExtraHint:v.Hint;
    }
    AchievementView View(AchievementDefinition d)=>new AchievementView(d,data.earned.Find(e=>e.id==d.id)?.utc,ExtraHintsAvailable);
    bool HasId(string id)=>data.earned.Exists(e=>e.id==id);
    int catalogCount(){
        int n=0;
        foreach(var d in catalog.entries) if(HasId(d.id)) n++;
        return n;
    }
    // Production uses the dedicated PlayerPrefs key (also backed by IndexedDB on WebGL).
    // A null key is intentionally in-memory for existing editor regression tests.
    internal AchievementManager(string prefsKey){
        key=prefsKey;
        catalog=Resources.Load<AchievementCatalog>("HeroAchievements");
        if(!catalog) throw new InvalidOperationException("Missing HeroAchievements");
        catalog.ValidateData();
        data=new Profile();
        if(key==null || !PlayerPrefs.HasKey(key)) return;
        try{
            var saved=JsonUtility.FromJson<Profile>(PlayerPrefs.GetString(key));
            if(saved==null || saved.version!=1 || string.IsNullOrEmpty(saved.epoch) ||
               saved.ledger==null || saved.earned==null || saved.endings==null ||
               saved.earned.Exists(x=>x==null || string.IsNullOrEmpty(x.id) || string.IsNullOrEmpty(x.utc)))
                throw new FormatException("Invalid achievement profile");
            data=saved;
        }catch(Exception e){
            broken=true;
            Debug.LogWarning("Achievement data preserved, tracking disabled: "+e.Message);
        }
    }
    internal static AchievementManager Create()=>new AchievementManager(Application.isPlaying?Key:null);
#if UNITY_EDITOR
    public static AchievementManager TestStore(string suffix)=>new AchievementManager("HeroCheck.Achievements."+suffix);
#endif
    bool Has(Mark flag)=>index>=0 && ((data.ledger[index]-64)&(int)flag)!=0;
    void MarkOnce(Mark flag){
        if(index<0 || Has(flag)) return;
        var chars=data.ledger.ToCharArray();
        chars[index]=(char)(chars[index]|(int)flag);
        data.ledger=new string(chars);
        dirty=true;
    }
    void Earn(AchievementRule rule,int value=0,string target=""){
        foreach(var d in catalog.entries){
            if(d.condition!=rule || d.threshold>value || (!string.IsNullOrEmpty(d.target) && d.target!=target) || HasId(d.id)) continue;
            data.earned.Add(new Earned{id=d.id,utc=DateTime.UtcNow.ToString("O",CultureInfo.InvariantCulture)});
            pending.Add(d.id);
            dirty=true;
        }
    }
    static void Notify(Delegate listeners,Action<Delegate> invoke){
        if(listeners==null) return;
        foreach(var fn in listeners.GetInvocationList()){
            try{invoke(fn);}catch(Exception e){Debug.LogException(e);}
        }
    }
    public bool Flush(){
        if(broken) return false;
        if(!dirty) return true;
        if(pending.Count>0 && Array.TrueForAll(catalog.entries,d=>d.condition==AchievementRule.All || HasId(d.id)))
            Earn(AchievementRule.All);
        if(key!=null){
            try{
                PlayerPrefs.SetString(key,JsonUtility.ToJson(data));
                PlayerPrefs.Save();
            }catch(PlayerPrefsException e){
                Debug.LogWarning("Achievement save pending: "+e.Message); return false;
            }
        }
        dirty=false;
        var batch=pending.ToArray();pending.Clear();
        foreach(string id in batch){
            var snapshot=Get(id);
            Notify(Unlocked,f=>((Action<AchievementView>)f)(snapshot));
        }
        Notify(Changed,f=>((Action)f)());
        return true;
    }
    // Never part of Restart, death, load or normal save management.
    public bool ResetPermanentProgress(bool confirmed){
        if(!confirmed) return false;
        data=new Profile(); pending.Clear(); index=-1; closed=true; broken=false; dirty=true;
        return Flush();
    }
    internal void Begin(){
        if(broken) return;
        index=data.ledger.Length;
        data.ledger+="@"; closed=false; dirty=true;
        Earn(AchievementRule.Begin); Flush();
    }
    internal void Attach(string token,bool demo){
        index=-1; closed=true;
        if(broken || demo || string.IsNullOrEmpty(token) || !token.StartsWith(data.epoch+".",StringComparison.Ordinal)) return;
        if(!int.TryParse(token.Substring(data.epoch.Length+1),NumberStyles.None,CultureInfo.InvariantCulture,out int n) ||
           n<0 || n>=data.ledger.Length) return;
        index=n; closed=Has(Mark.Won);
    }
    internal void Year(int age,bool trained,int yearsTrained){
        if(!Tracking) return;
        Earn(AchievementRule.Age,age);
        if(trained){ MarkOnce(Mark.Train); Earn(AchievementRule.Training,yearsTrained); }
        Flush();
    }
    internal void Slow(){
        if(!Tracking || UsedSlow) return;
        MarkOnce(Mark.Slow); Earn(AchievementRule.Slow); Flush();
    }
    internal void Damage(){
        if(!Tracking || TookDamage) return;
        MarkOnce(Mark.Hit); Earn(AchievementRule.Damage); Flush();
    }
    internal void Defeat(){
        if(!Tracking) return;
        closed=true;
        if(Has(Mark.Lost)) return;
        MarkOnce(Mark.Lost); data.failedRuns++;
        Earn(AchievementRule.Defeat); Flush();
    }
    internal void Kill(string id){
        if(!Tracking || string.IsNullOrEmpty(id) || id=="demon-king") return;
        Earn(AchievementRule.Kill,0,id.StartsWith("slime-",StringComparison.Ordinal)?"slime":id); Flush();
    }
    public void ReportNpc(string eventId){
        if(!Tracking) return;
        Earn(AchievementRule.Npc,0,eventId); Flush();
    }
    // Replace the temporary five-way classifier with the team's ending system.
    // Return null to defer until ReportEnding is called with the completed run token.
    public Func<int,string,string> EndingResolver {get; set;}
    internal void Victory(int age,string route,bool equipped,int limit){
        if(!Tracking || Has(Mark.Won)) return;
        closed=true; MarkOnce(Mark.Won); data.clears++;
        data.youngest=data.clears==1?age:Math.Min(age,data.youngest);
        data.oldest=Math.Max(age,data.oldest);
        Earn(AchievementRule.Win);
        if(!TookDamage) Earn(AchievementRule.Untouched);
        if(!Trained) Earn(AchievementRule.Untrained);
        if(!UsedSlow) Earn(AchievementRule.RealTime);
        if(age<=catalog.youngMax) Earn(AchievementRule.Young);
        if(age>=catalog.elderMin) Earn(AchievementRule.Elder);
        if(age==limit-1) Earn(AchievementRule.LastYear);
        if(equipped) Earn(AchievementRule.Equipped);
        Earn(AchievementRule.Veteran,data.clears);
        string ending=null;
        try{ ending=EndingResolver==null?catalog.Resolve(age,route):EndingResolver(age,route); }
        catch(Exception e){ Debug.LogException(e); }
        AddEnding(ending);
        Flush();
    }
    bool AddEnding(string id){
        if(!Has(Mark.Won) || Has(Mark.Ending) || !Array.Exists(catalog.endings,e=>e.id==id)) return false;
        MarkOnce(Mark.Ending);
        if(!data.endings.Contains(id)) data.endings.Add(id);
        if(data.endings.Count==catalog.endings.Length) Earn(AchievementRule.Endings);
        return true;
    }
    public bool ReportEnding(string runToken,string id){
        if(runToken==null || runToken!=RunToken || !AddEnding(id)) return false;
        return Flush();
    }
}

