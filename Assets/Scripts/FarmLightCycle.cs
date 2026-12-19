using UnityEngine;
public sealed class FarmLightCycle : MonoBehaviour
{
    public Texture2D dayColor,dayDirection,nightColor,nightDirection;
    public enum Preview { Clock, Day, Night }
    [Tooltip("Play 模式下强制切换贴图，方便在相同实时光源下对照")]
    public Preview preview;
    bool night;
    Preview last;
    float daylight=1;
    void OnDisable(){Shader.SetGlobalFloat("_FarmNightWeight",0);}
    void Awake(){Apply(1,true);}
    void Update(){if(last!=preview)Apply(daylight,true);}
    public void Apply(float value,bool force=false)
    {
        daylight=value;
        Shader.SetGlobalFloat("_FarmNightWeight",1-value);
        bool useNight=preview==Preview.Night || (preview==Preview.Clock && value<(night?.55f:.45f));
        if(!force && last==preview && night==useNight)return;
        var maps=LightmapSettings.lightmaps;
        if(!dayColor || !nightColor || !dayDirection || !nightDirection)return;
        int slot=System.Array.FindIndex(maps,m=>m.lightmapColor==dayColor || m.lightmapColor==nightColor);
        if(slot<0)return;
        maps[slot]=new LightmapData { lightmapColor=useNight?nightColor:dayColor,
            lightmapDir=useNight?nightDirection:dayDirection,shadowMask=maps[slot].shadowMask };
        LightmapSettings.lightmaps=maps;
        night=useNight;last=preview;
    }
}

