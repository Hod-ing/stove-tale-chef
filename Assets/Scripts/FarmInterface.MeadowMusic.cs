using System;
using UnityEngine;

public sealed partial class FarmInterface
{
    float look,musicLevel,footTravel;
    Vector3 previousStep;
    AudioSource guitar,shower,bankSound;
    AudioClip step,boards,strike,plop,songbird,cricket;
    float callDelay=4;
    bool inAir;
    void MakeCues()
    {
        var dice=new System.Random(217);
        AudioClip Sound(string title,float duration,Func<float,float> sample)
        {
            var data=new float[(int)(SampleRate*duration)];
            for(int j=0;j<data.Length;j++)
            {
                float t=(float)j/SampleRate;
                data[j]=Mathf.Clamp(sample(t),-.94f,.94f)*Mathf.Clamp01(t*900)*Mathf.Clamp01((duration-t)*55);
            }
            return Wave(title,data);
        }
        float Sin(float cycles)=>Mathf.Sin(2*Mathf.PI*cycles);
        float Noise()=>(float)dice.NextDouble()*2-1;
        boards=Sound("木地板",.21f,t=>(.45f*Sin(119*t)+.22f*Sin(269*t)+.12f*Noise())*Mathf.Exp(-24*t));
        strike=Sound("矿镐",.39f,t=>(.28f*Sin(1371*t)+.19f*Sin(1914*t))*Mathf.Exp(-11*t)+.55f*Noise()*Mathf.Exp(-68*t));
        plop=Sound("水花",.38f,t=>(.24f*Sin((242+1479*t)*t)+.29f*Noise())*Mathf.Exp(-10*t));
        songbird=Sound("晨鸟",.87f,t=>{
            float u=t%.286f;
            return .38f*Sin(1920*u+(4100-5520*t)*u*u)*Mathf.Pow(Mathf.Sin(u/.286f*Mathf.PI),4);
        });
        cricket=Sound("夜虫",.72f,t=>.26f*Sin(3600*t)*Mathf.Pow(Mathf.Sin(t*18*Mathf.PI),4)*Mathf.Sin(t/.72f*Mathf.PI));
    }
    internal void Splash()=>feedback.PlayOneShot(plop,soundVolume*.59f);
    internal float Sensitivity=>.45f+look*4.1f;
    const int SampleRate=22050;

    static AudioClip Wave(string name,float[] data)
    {
        var clip=AudioClip.Create(name,data.Length,1,SampleRate,false);
        clip.SetData(data,0);
        return clip;
    }
    AudioSource Loop(AudioClip clip)
    {
        var source=gameObject.AddComponent<AudioSource>();
        source.clip=clip;source.loop=true;source.playOnAwake=false;source.volume=0;source.Play();
        return source;
    }
    void InstallSoundtrack()
    {
        MakeCues();
        look=PlayerPrefs.GetFloat(Preferences+"Look",.5f);
        musicLevel=PlayerPrefs.GetFloat(Preferences+"Music",.4f);
        // Finger-picked accompaniment and a quiet, syncopated upper voice.
        int[,] chords={{48,55,64,67},{43,55,62,71},{45,52,60,69},{41,53,60,69},
                       {40,52,59,67},{45,57,64,72},{41,53,60,69},{43,55,62,71}};
        int[] line={76,79,81,79,74,0,71,74,72,76,79,0,69,72,76,0,71,76,79,76,81,84,83,79,77,76,72,69,71,74,72,0};
        int beat=SampleRate/3;
        var song=new float[beat*128];
        void Pluck(int start,int note,float gain)
        {
            if(note==0)return;
            double omega=2*Math.PI*440*Math.Pow(2,(note-69)/12.0)/SampleRate;
            double a=2*Math.Cos(omega),prev=0,next=Math.Sin(omega),env=1;
            for(int k=0;k<SampleRate*2;k++)
            {
                double v=next;
                next=a*v-prev;prev=v;
                song[(start*beat+k)%song.Length]+=(float)(gain*env*Math.Min(1,k/193.0)*(v+.22*(1-2*v*v)+.047*(3*v-4*v*v*v)));
                env*=.99986;
            }
        }
        int[] pattern={0,1,2,1,3,2,1,2};
        for(int i=0;i<128;i++)
        {
            int chord=i/8%8;
            Pluck(i,chords[chord,pattern[i%8]],i%8==0?.148f:.078f);
            if(i%2==0 && (i<64 || i%4==0))Pluck(i,line[i/2%32],.09f);
        }
        guitar=Loop(Wave("青篱村的早晨",song));
        var noise=new System.Random(1309);
        float[] rain=new float[SampleRate*4],shore=new float[rain.Length],steps=new float[SampleRate/7];
        float soft=0,low=0;
        for(int j=0;j<rain.Length;j++)
        {
            float n=(float)(noise.NextDouble()-.5);
            soft+=(n-soft)*.39f;low+=(soft-low)*.06f;
            rain[j]=soft;
            shore[j]=low*(.9f+.53f*Mathf.Sin(Mathf.PI*4*j/rain.Length));
            if(j<steps.Length)
            {
                float t=(float)j/steps.Length;
                steps[j]=Mathf.Min(1,70*t)*(1-t)*(1-t)*(.23f*Mathf.Sin(t*63)+soft*.53f);
            }
        }
        shower=Loop(Wave("细雨",rain));bankSound=Loop(Wave("水波",shore));step=Wave("草地脚步",steps);
    }
    void UpdateSound()
    {
        if(!guitar)return;
        float f=Time.unscaledDeltaTime;
        guitar.pitch=Mathf.MoveTowards(guitar.pitch,playing && Dark && !feast?.9f:1,f*.04f);
        float bed=VoicePlaying?.3f:1;
        guitar.volume=Mathf.MoveTowards(guitar.volume,musicLevel*bed*(feast?.88f:playing?.46f:.65f),f);
        var p=player.transform.position;
        shower.volume=Mathf.MoveTowards(shower.volume,playing && Season!=3 && Today==Weather.Rain && !feast?soundVolume*bed*(InsideHome?.043f:.17f):0,f);
        bankSound.volume=Mathf.MoveTowards(bankSound.volume,playing?Mathf.Clamp01(1-Vector3.Distance(p,new Vector3(-13,0,4))/9)*soundVolume*bed*.41f:0,f);
        float travel=PastureVisit.Flat(p-previousStep).magnitude;
        previousStep=p;
        if(playing && player.Jumping){inAir=true;return;}
        if(!CanApproachBoard || travel>.55f){footTravel=0;inAir=false;return;}
        if(!InsideHome && Season!=3 && Today!=Weather.Rain && (callDelay-=f)<0)
        {
            feedback.PlayOneShot(Dark?cricket:songbird,soundVolume*(Dark?.12f:.13f));
            callDelay=(Dark?4:8)+Mathf.Repeat(Time.time*1.73f,4);
        }
        bool timber=InsideHome || (p.x< -11 && p.z>0) || (life.bridge && Mathf.Abs(p.x+3.73f)<.8f && Mathf.Abs(p.z+33.43f)<1.6f);
        if(inAir){feedback.PlayOneShot(timber?boards:step,soundVolume*.29f);inAir=false;footTravel=0;}
        footTravel+=travel;
        if(footTravel>.92f)
        {
            footTravel=0;
            feedback.PlayOneShot(timber?boards:step,soundVolume*(player.Sneaking?.07f:timber?.24f:.16f));
        }
    }
}
