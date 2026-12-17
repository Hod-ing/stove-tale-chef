using UnityEngine;

public sealed partial class FarmInterface
{
    AudioSource voice;
    float voiceLevel;
    FarmVillager voiceActor;
    readonly float[] voiceFrame=new float[256];
    bool VoicePlaying=>voice && voice.isPlaying && voice.volume>0;

    void InstallVoice()
    {
        voiceLevel=Mathf.Clamp01(PlayerPrefs.GetFloat(Preferences+"Voice",.95f));
        voice=gameObject.AddComponent<AudioSource>();
        voice.playOnAwake=false;
        voice.spatialBlend=0;
        voice.priority=12;
        voice.volume=voiceLevel;
    }

    void StopVoice()
    {
        if(voice){voice.Stop();voice.clip=null;}
        if(voiceActor){voiceActor.Speaking=false;voiceActor.MouthOpen=0;}
        voiceActor=null;
    }

    void PlayVoice(VillageLine cue,FarmVillager actor)
    {
        StopVoice();
        if(!actor || actor.Identity!=cue.Actor || voiceLevel<=0)return;
        voice.clip=cue.Clip;
        voiceActor=actor;
        ReplayVoice();
    }

    void ReplayVoice()
    {
        if(!voice.clip || !voiceActor)return;
        voice.Stop();
        voice.Play();
        voiceActor.Speaking=true;
    }

    void UpdateVoice()
    {
        if(!voiceActor)return;
        if(!VoicePlaying){voiceActor.Speaking=false;voiceActor.MouthOpen=0;return;}
        // Drive the jaw from the recorded syllables, including the pauses.
        voice.GetOutputData(voiceFrame,0);
        float energy=0;
        for(int i=0;i<voiceFrame.Length;i++)energy+=voiceFrame[i]*voiceFrame[i];
        float open=Mathf.Clamp01(Mathf.Sqrt(energy/voiceFrame.Length)*8/voiceLevel);
        voiceActor.MouthOpen=Mathf.MoveTowards(voiceActor.MouthOpen,open,Time.unscaledDeltaTime*13);
    }
}
