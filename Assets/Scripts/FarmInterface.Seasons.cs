using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Kind=FarmWildlife.Species;

public sealed partial class FarmInterface
{
    internal enum Weather { Sunshine, Rain, Rainbow, Mist, Wind }
    static readonly string[] skies={"晴朗","阵雨","雨后","薄雾","大风"};
    static readonly Weather[] forecast={Weather.Sunshine,Weather.Rain,Weather.Rainbow,Weather.Wind,Weather.Mist,Weather.Sunshine};
    Weather Today=>forecast[((life.day-1)*2+(int)(life.hour/4)+4)%forecast.Length];
    bool Dark=>life.hour<5.6f || life.hour>=19;
    Text clock;
    Image dusk;
    Light sunshine;
    FarmLightCycle bakedCycle;
    readonly Light[] lights=new Light[6];
    ParticleSystem weatherFx,fireflies,stars;
    Transform beeYard,duck,duckNest,petChick;
    readonly Transform[] wildlife=new Transform[16];
    Transform rainbow;
    Mesh mote;
    float autosave;
    string Hour=>$"{seasonNames[Season]}  第{life.day}天  {(int)life.hour:00}:{(int)(life.hour%1*60):00}  "+(Season==3 && Today==Weather.Rain?"落雪":skies[(int)Today]);
    bool InsideHome
    {
        get { var p=player.transform.position;return p.x>.5f && p.x<8.3f && p.z>1 && p.z<6.27f; }
    }

    ParticleSystem Particles(string key,Color c,float size,float seconds,float rate,Vector3 area,float gravity)
    {
        var root=new GameObject(key);
        root.transform.SetParent(transform,false);
        var ps=root.AddComponent<ParticleSystem>();
        ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;
        main.startSize=size;main.startLifetime=seconds;main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.startSpeed=0;main.gravityModifier=gravity;main.startColor=c;main.maxParticles=2200;
        var emit=ps.emission;emit.rateOverTime=rate;
        var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=area;
        var render=ps.GetComponent<ParticleSystemRenderer>();
        render.sharedMaterial=new Material(Shader.Find("Sprites/Default"));
        // A thousand raindrops need only eight triangles each.
        if(!mote)
        {
            mote=new Mesh{name="雨滴"};
            mote.vertices=new[]{Vector3.up*.5f,Vector3.down*.5f,Vector3.left*.5f,Vector3.forward*.5f,Vector3.right*.5f,Vector3.back*.5f};
            mote.triangles=new[]{0,2,3,0,3,4,0,4,5,0,5,2,1,3,2,1,4,3,1,5,4,1,2,5};
            mote.colors=Enumerable.Repeat(Color.white,6).ToArray();
        }
        render.renderMode=ParticleSystemRenderMode.Mesh;render.mesh=mote;
        if(gravity>0)
        {
            main.startSize3D=true;main.startSizeY=.229f;main.startSizeZ=size;
            var velocity=ps.velocityOverLifetime;velocity.enabled=true;velocity.y=-8;velocity.x=-1;
        }
        else
        {
            var fade=ps.colorOverLifetime;fade.enabled=true;
            var glow=new Gradient();
            glow.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.26f),new GradientAlphaKey(.9f,.72f),new GradientAlphaKey(0,1)});
            fade.color=glow;
        }
        return ps;
    }

    void InstallSeasons()
    {
        dusk=Full("晚风",Color.clear).GetComponent<Image>();
        dusk.raycastTarget=false;
        dusk.transform.SetAsFirstSibling();
        sunshine=RenderSettings.sun;
        bakedCycle=FindObjectOfType<FarmLightCycle>();
        if(!sunshine)sunshine=FindObjectsOfType<Light>().FirstOrDefault(l=>l.type==LightType.Directional);
        var points=new[]{new Vector3(4.7f,2.77f,3.1f),new Vector3(5.81f,2.7f,.29f),new Vector3(-12,2,1),
            tables[0].position+Vector3.up*1.91f,tables[1].position+Vector3.up*1.91f,tables[2].position+Vector3.up*1.91f};
        for(int i=0;i<lights.Length;i++)
        {
            var l=lights[i]=new GameObject("暮色灯火").AddComponent<Light>();
            l.transform.SetParent(transform);l.transform.position=points[i];
            l.color=new Color(1,.63f,.32f);l.range=i==0?7:4.9f;l.intensity=0;
            if(i>=3)
            {
                var lantern=PastureVisit.Prop("Lamplight",tables[i-3]);
                lantern.localPosition=new Vector3(0,.834f,.344f);
                lantern.localScale=Vector3.one*.5f;
            }
        }
        InstallSeasonDust();
        weatherFx=Particles("雨帘",new Color(.66f,.84f,1,.65f),.018f,1.05f,960,new Vector3(20,.1f,20),.42f);
        stars=Particles("星河",new Color(.99f,.96f,.8f),.074f,12,84,new Vector3(100,12,100),0);
        fireflies=Particles("萤火虫",new Color(1,.94f,.2f),.045f,3.5f,27,new Vector3(16,1.67f,16),0);
        var turbulence=fireflies.noise;turbulence.enabled=true;turbulence.strength=.45f;turbulence.frequency=.34f;
        rainbow=new GameObject("雨后彩虹").transform;rainbow.SetParent(transform,false);
        for(int i=0;i<6;i++)
        {
            var arc=new GameObject("霓虹").AddComponent<LineRenderer>();
            arc.transform.SetParent(rainbow,false);arc.useWorldSpace=false;arc.positionCount=51;
            arc.sharedMaterial=weatherFx.GetComponent<Renderer>().sharedMaterial;
            var tint=Color.HSVToRGB(.132f*i,.55f,1);tint.a=.43f;arc.startColor=arc.endColor=tint;
            arc.widthMultiplier=.48f;
            for(int k=0;k<51;k++)arc.SetPosition(k,new Vector3(Mathf.Cos(k*.06283f),Mathf.Sin(k*.06283f),0)*(24-i*.46f));
        }
        rainbow.position=new Vector3(-11,1,32);
        void Shelter(float x,float z,float size)
        {
            var roof=Outdoor("OrchardShelter",x,z,size);
            for(int i=0;i<4;i++)
            {
                var post=roof.gameObject.AddComponent<BoxCollider>();
                post.center=new Vector3(i%2==0?1.75f:-1.75f,1.2f,i<2?1.16f:-1.16f);
                post.size=new Vector3(.17f,2.4f,.17f);
            }
        }
        Shelter(-16.72f,-5.52f,1);
        Shelter(-6.35f,-11.39f,.81f);
        Shelter(14.05f,-5.97f,.64f);
        beeYard=Outdoor("Apiary",-3.02f,-4.8f,1,175,.77f,.6f,1);
        duck=Outdoor("Duck",-10,4.4f);
        duckNest=Outdoor("NestEgg",-10.67f,3.32f,1.25f);
        petChick=Outdoor("Chick",12.83f,-5.17f,.42f);
        for(int j=0;j<wildlife.Length;j++)
        {
            bool bee=j<5, fish=j>=11;
            wildlife[j]=Outdoor(bee?"Honeybee":fish?"RiverPerch":"Butterfly",0,0,bee?.63f:fish?.54f:1);
        }
        rainbow.gameObject.SetActive(false);
    }

    void SetWeather(bool immediate)
    {
        if(!lifeInitialized)return;
        Shader.SetGlobalFloat("_VillageSeason",Season);
        bool rain=Today==Weather.Rain, mist=Today==Weather.Mist;
        float daylight=Mathf.SmoothStep(0,1,Mathf.Clamp01((Mathf.Cos((life.hour-12.3f)*Mathf.PI/12)+.19f)*3));
        if(bakedCycle)bakedCycle.Apply(daylight);
        float sunset=Mathf.Clamp01(1-Mathf.Min(Mathf.Abs(life.hour-17.65f),Mathf.Abs(life.hour-6.1f))*.59f);
        float blend=immediate?1:Time.deltaTime*1.8f;
        dusk.color=Color.Lerp(dusk.color,new Color(.052f,.116f,.29f,(1-daylight)*.06f+(rain?.094f:0)),blend);
        var sky=Color.Lerp(new Color(.065f,.11f,.205f),rain || mist?new Color(.56f,.65f,.72f):Color.Lerp(new Color(.37f,.67f,.89f),new Color(1,.61f,.42f),sunset),daylight);
        var eye=player.eyes;
        eye.clearFlags=CameraClearFlags.SolidColor;
        eye.backgroundColor=Color.Lerp(eye.backgroundColor,sky,blend);
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;
        RenderSettings.fogColor=Color.Lerp(RenderSettings.fogColor,Color.Lerp(sky,Color.white,daylight*.26f),blend);
        RenderSettings.fogStartDistance=Mathf.Lerp(RenderSettings.fogStartDistance,mist?3:17,blend);
        RenderSettings.fogEndDistance=Mathf.Lerp(RenderSettings.fogEndDistance,mist?34:rain?56:91,blend);
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=Color.Lerp(new Color(.25f,.3f,.44f),new Color(.76f,.76f,.7f),daylight);
        if(sunshine)
        {
            sunshine.intensity=Mathf.Lerp(sunshine.intensity,.19f+daylight*(rain || mist?.17f:.49f),blend);
            sunshine.color=Color.Lerp(new Color(.58f,.72f,1),Color.Lerp(seasonLight[Season],new Color(1,.57f,.32f),sunset),daylight);
            sunshine.transform.rotation=Quaternion.Euler(23+Mathf.Max(0,Mathf.Sin((life.hour-6)*Mathf.PI/12))*32,life.hour*15-217,0);
        }
        for(int j=0;j<lights.Length;j++)lights[j].intensity=(1-daylight)*(j==0?1.85f:j==1?.86f:1.66f);
        var pos=player.transform.position;
        void WeatherEffect(ParticleSystem e,bool on,Vector3 delta)
        {
            e.transform.position=pos+delta;
            if(on && !e.isPlaying)e.Play();
            if(!on && e.isPlaying)e.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        WeatherEffect(snow,Season==3 && rain && !InsideHome,Vector3.up*6);
        WeatherEffect(leaves,Season==2 && !InsideHome && !rain,Vector3.up*5);
        WeatherEffect(weatherFx,Season!=3 && rain && !InsideHome,Vector3.up*8);
        WeatherEffect(stars,Dark && !rain && !mist,Vector3.up*19);
        WeatherEffect(fireflies,Season!=3 && Dark && !rain && !InsideHome,Vector3.up*1.2f);
        rainbow.gameObject.SetActive(Today==Weather.Rainbow && !Dark);
        FarmBreeze.Gust=Today==Weather.Wind?2.35f:1;
    }

    bool lifeInitialized;
    void TickSeasons()
    {
        var dt=Time.deltaTime;
        int old=(int)(life.hour/4);
        life.hour+=dt/40;
        if(life.hour>=24){life.hour-=24;life.day++;}
        if(old!=(int)(life.hour/4))Notice("青篱村  "+Hour);
        if((autosave-=dt)<=0){autosave=28;Persist();}
        if((life.sprinkler || (Today==Weather.Rain && Season!=3)) && garden && garden.Irrigate(false))Persist();
        if(pasture)foreach(var a in pasture.Herd)
        {
            a.QuietVisitor=player.Sneaking;
            a.Shelter=(Today==Weather.Rain || Dark) && (a.Kind==Kind.Cow || a.Kind==Kind.Hen || a.Kind==Kind.Sheep);
        }
        clock.text=Hour;WindClock();
        SetWeather(false);
        float t=Time.time;
        for(int j=0;j<wildlife.Length;j++)
        {
            var f=wildlife[j];bool bee=j<5,fish=j>=11;
            bool active=fish || (Season!=3 && !Dark && Today!=Weather.Rain);
            if(f.gameObject.activeSelf!=active)f.gameObject.SetActive(active);
            if(!active)continue;
            float a=t*(bee?2.1f:fish?.52f:.98f)+j*5.17f;
            float r=bee?.63f:fish?1.2f:.99f;
            Vector3 center=bee?beeYard.position+Vector3.up:fish?new Vector3(-18+j%4*2,.035f,8.2f+j%3):new Vector3(j%2==0?6:-6,1.08f,-2-j%6);
            var direction=new Vector3(Mathf.Cos(a),0,-Mathf.Sin(a));
            float h=fish?.024f*Mathf.Sin(a*2):.19f*Mathf.Sin(a*1.31f);
            f.SetPositionAndRotation(center+new Vector3(Mathf.Sin(a)*r,h,Mathf.Cos(a)*r),Quaternion.LookRotation(direction)*Quaternion.Euler(0,0,fish?0:22*Mathf.Sin(t*10+j)));
        }
        float swim=.51f*t;
        duck.SetPositionAndRotation(new Vector3(-10.44f+.91f*Mathf.Sin(swim),.086f+.018f*Mathf.Sin(4*t),6.44f+.52f*Mathf.Cos(swim)),Quaternion.Euler(0,swim*57.3f+90,0));
        duckNest.gameObject.SetActive(life.duckReady==0);
        petChick.gameObject.SetActive(life.hatch>0);
        if(life.hatch>0)
        {
            life.hatch=Mathf.Min(160,life.hatch+dt);
            petChick.localScale=Vector3.one*(.37f+life.hatch*.0036f);
            petChick.position=FloorPoint(12.71f+.35f*Mathf.Sin(t),-5+.33f*Mathf.Cos(t))+Vector3.up*.024f*Mathf.Abs(Mathf.Sin(6*t));
            petChick.rotation=Quaternion.Euler(0,t*57.3f+90,0);
        }
        if(life.duckReady>0)life.duckReady=Mathf.Max(0,life.duckReady-dt);
        life.honey=Mathf.Max(0,life.honey-dt);
        if(!CanApproachBoard)return;
        if(Near(beeYard))
            Offer(beeYard.position,life.honey>0?$"蜜蜂采蜜中  {Mathf.CeilToInt(life.honey)} 秒":"收蜂蜜",life.honey>0?null:(Action)(()=>CollectFarm(39)));
        if(Level>=2 && Near(duckNest))
            Offer(duckNest.position,life.duckReady==0?"收鸭蛋":life.duckReady<0?"给水鸭喂饲料":$"等待鸭蛋  {life.duckReady:0} 秒",()=>{
                if(life.duckReady==0)CollectFarm(42);
                else if(life.duckReady<0)
                {
                    if(!TryRemoveItem(23,1)){Notice("需要一份牧场饲料");return;}
                    life.duckReady=17;Persist();Notice("水鸭吃饱了");
                }
            });
        if(Level>=2)TrackCompanion();
    }
    void CollectFarm(int id)
    {
        if(!CanGather() || !TryAddItem(id))return;
        if(id==39)life.honey=65;
        if(id==42)life.duckReady=-1;
        if(id==41){BondBonus(3,id);life.foundTruffle=life.day;life.pigWalk=false;}
        Persist();Notice(items[id]+" ×1 已入包");
    }
    void NextDay()
    {
        if(life.open){Notice("请先去餐厅打烊");return;}
        life.day++;life.hour=7;life.pigWalk=false;
        stamina=staminaLimit;
        garden.Irrigate(true);
        if(laying>0)laying=0;
        if(milking>0)milking=0;
        if(life.duckReady>0)life.duckReady=0;
        if(life.hatch>0)life.hatch=160;
        life.honey=sheepRest=pigRest=0;
        SyncPasture();SetWeather(true);Back();Persist();
        Notice($"第 {life.day} 天  新的一天开始了");
    }
}


