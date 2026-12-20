using UnityEngine;

public sealed partial class GameClock {
    AudioSource speaker;
    AudioClip[] effects;
    AudioSource[] layers;
    AudioClip[] music;
    HeroFeedback feedback;
    int active=-1;
    float lastImpact=-10;
    bool slowSound,menuSound,endSound;

    public float BgmVolume {get;private set;}=.6f;
    public float SfxVolume {get;private set;}=.18f;
    void SetMix(float musicLevel,float effectLevel){
        BgmVolume=Mathf.Clamp01(musicLevel);
        SfxVolume=Mathf.Clamp01(effectLevel);
        if(speaker) speaker.volume=SfxVolume;
    }
    public void SetBgmVolume(float value){
        SetMix(value,SfxVolume);
        PlayerPrefs.SetFloat("FFH.Bgm",BgmVolume);
    }
    public void SetSfxVolume(float value){
        SetMix(BgmVolume,value);
        PlayerPrefs.SetFloat("FFH.Sfx",SfxVolume);
    }
    void InitAudio(){
        if(!FindFirstObjectByType<AudioListener>()) gameObject.AddComponent<AudioListener>();
        speaker=gameObject.AddComponent<AudioSource>();
        speaker.spatialBlend=0;
        SetMix(PlayerPrefs.GetFloat("FFH.Bgm",.6f),PlayerPrefs.GetFloat("FFH.Sfx",.18f));
        effects=new AudioClip[14];
        for(int i=0;i<effects.Length;i++) effects[i]=HeroScore.Effect(i);
        music=new AudioClip[4]; layers=new AudioSource[4];
        for(int i=0;i<layers.Length;i++){
            var source=layers[i]=gameObject.AddComponent<AudioSource>();
            source.playOnAwake=false; source.loop=true; source.volume=0; source.spatialBlend=0;
        }
        feedback=gameObject.AddComponent<HeroFeedback>();
        feedback.Bind(this);
        Arena.Struck+=Impact;
        Arena.Vanished+=feedback.Vanish;
        Achievements.Unlocked+=OnAward;
    }
    void OnAward(AchievementView item){
        PlayTone(10);
        if(feedback) feedback.Award(item);
    }
    void Impact(Vector2 at,int damage){
        if(feedback) feedback.Hit(at,damage);
        if(Time.unscaledTime-lastImpact>.055f){
            PlayTone(damage>0?6:7);
            lastImpact=Time.unscaledTime;
        }
    }
    void LateUpdate(){
        if(layers==null) return;
        bool menu=Journal || Slots.Open;
        bool slow=!menu && !title && Slowing;
        bool end=Ended && !title;
        if(menuSound!=menu) PlayTone(13);
        if(slowSound!=slow && !menu) PlayTone(slow?8:12);
        if(end && !endSound && VictoryAge==0) PlayTone(11);
        menuSound=menu; slowSound=slow; endSound=end;
        int room=Arena.Room;
        int wanted=title?0:end?-1:room==1?0:room==6?3:room==2 || room==7?1:2;
        if(active!=wanted){
            active=wanted;
            if(active>=0){
                if(!music[active]) music[active]=HeroScore.Music(active);
                var channel=layers[active];
                channel.clip=music[active]; channel.mute=muted;
                if(!channel.isPlaying) channel.Play();
            }
        }
        for(int i=0;i<layers.Length;i++){
            var layer=layers[i];
            layer.mute=muted;
            float target=i!=active?0:menu?.045f:slow?.11f:.19f;
            layer.volume=Mathf.MoveTowards(layer.volume,target*BgmVolume/.6f,Time.unscaledDeltaTime*.42f);
            layer.pitch=Mathf.MoveTowards(layer.pitch,slow?.78f:1,Time.unscaledDeltaTime*1.8f);
            if(target==0 && layer.volume==0 && layer.isPlaying) layer.Stop();
        }
    }
    void PlayTone(int id){
        if(!speaker) return;
        speaker.PlayOneShot(effects[id],(.34f/.18f)*(id==3?.38f:id==0?.55f:1));
    }
    internal void CueWarning()=>PlayTone(9);
    void DisposeSound(){
        if(layers==null) return;
        Arena.Struck-=Impact;
        if(feedback) Arena.Vanished-=feedback.Vanish;
        Achievements.Unlocked-=OnAward;
        foreach(var clip in effects) if(clip) Destroy(clip);
        foreach(var clip in music) if(clip) Destroy(clip);
    }
}
