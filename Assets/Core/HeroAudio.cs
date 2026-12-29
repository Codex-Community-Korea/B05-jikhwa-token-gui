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

    void InitAudio(){
        if(!FindFirstObjectByType<AudioListener>()) gameObject.AddComponent<AudioListener>();
        speaker=gameObject.AddComponent<AudioSource>();
        speaker.spatialBlend=0;
        speaker.volume=.34f;
        effects=new AudioClip[14];
        for(int i=0;i<effects.Length;i++) effects[i]=HeroScore.Effect(i);
        music=new AudioClip[12]; layers=new AudioSource[12];
        for(int i=0;i<layers.Length;i++){
            var source=layers[i]=gameObject.AddComponent<AudioSource>();
            source.playOnAwake=false; source.loop=true; source.volume=0; source.spatialBlend=0;
        }
        feedback=gameObject.AddComponent<HeroFeedback>();
        feedback.Bind(this);
        Arena.Struck+=Impact;
        Arena.Vanished+=feedback.Vanish;
        Arena.GolemStruck+=GolemImpact;
        Achievements.Unlocked+=OnAward;
    }
    void OnAward(AchievementView item){
        PlayTone(10);
        if(feedback) feedback.Award(item);
    }
    void Impact(Vector2 at,int damage){
        if(damage==0 && Arena.Room==4){HitPause(false);shake=.095;}
        if(feedback) feedback.Hit(at,damage);
        if(Time.unscaledTime-lastImpact>.055f){
            PlayTone(damage>0?6:7);
            lastImpact=Time.unscaledTime;
        }
    }
    void LateUpdate(){
        PrepareSeason();
        if(layers==null) return;
        bool menu=Journal || Slots.Open || PauseOpen;
        bool slow=!menu && !title && Slowing;
        bool end=Ended && !title;
        if(menuSound!=menu) PlayTone(13);
        if(slowSound!=slow && !menu) PlayTone(slow?8:12);
        if(end && !endSound && VictoryAge==0) PlayTone(11);
        menuSound=menu; slowSound=slow; endSound=end;
        int room=Arena.Room;
        if(!PlayingIntro && filmMusic && filmMusic.isPlaying)filmMusic.Stop();
        if(filmMusic)filmMusic.mute=muted;
        int wanted=PlayingIntro?-1:Celebrating && ceremony!=Ceremony.FadeOut?0:title?0:end?-1:room==1?0:room==6 && !Arena.Waiting?3:room==2 || room==7?1:2;
        if(!title && wanted>=0)wanted+=Years>=50?8:Years>=20?4:0;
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
            if(PlayingIntro)layer.volume=0;
            layer.volume=Mathf.MoveTowards(layer.volume,target,Time.unscaledDeltaTime*.42f);
            layer.pitch=Mathf.MoveTowards(layer.pitch,slow?.78f:1,Time.unscaledDeltaTime*1.8f);
            if(target==0 && layer.volume==0 && layer.isPlaying) layer.Stop();
        }
    }
    void PlayTone(int id){
        if(!speaker) return;
        speaker.PlayOneShot(effects[id],id==3?.38f:id==0?.55f:1);
    }
    void GolemImpact(bool slam){
        shake=slam?.17:.1;
        PlayTone(slam?9:6);
    }
    const string VolumeKey="FastForwardHero.Volume";
    const int VolumeSteps=5;
    int volume=VolumeSteps;
    string VolumeText=>muted || volume==0?"꺼짐":new string('■',volume)+new string('□',VolumeSteps-volume);
    void ReadSound(){
        volume=Mathf.Clamp(PlayerPrefs.GetInt(VolumeKey,VolumeSteps),1,VolumeSteps);
        muted=PlayerPrefs.GetInt(MuteKey,0)==1;
        ApplySound();
    }
    void ApplySound(){
        AudioListener.volume=(float)volume/VolumeSteps;
        if(speaker)speaker.mute=muted;
    }
    void SaveSound(){
        ApplySound();
        PlayerPrefs.SetInt(VolumeKey,volume);
        PlayerPrefs.SetInt(MuteKey,muted?1:0);
        PlayerPrefs.Save();
    }
    void ToggleMute(){muted=!muted;SaveSound();}
    // Left and right change the level. Confirm toggles mute. Stepping below one also mutes.
    void StepVolume(int step){
        if(step==0){ToggleMute();return;}
        if(muted){
            if(step<0)return;
            muted=false;volume=1;
        }else if(volume+step<1)muted=true;
        else volume=Mathf.Min(VolumeSteps,volume+step);
        SaveSound();
        PlayTone(13);
    }
    internal void CueWarning()=>PlayTone(9);
    void DisposeSound(){
        if(filmMusic && filmMusic.clip)Destroy(filmMusic.clip);
        if(layers==null) return;
        Arena.Struck-=Impact;
        Arena.GolemStruck-=GolemImpact;
        if(feedback) Arena.Vanished-=feedback.Vanish;
        Achievements.Unlocked-=OnAward;
        foreach(var clip in effects) if(clip) Destroy(clip);
        foreach(var clip in music) if(clip) Destroy(clip);
    }
}
