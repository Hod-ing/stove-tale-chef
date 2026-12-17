using UnityEngine;

// Own only the runtime copies. Other tables can show the same dish at the same time.
public sealed class CuisineFinish : MonoBehaviour
{
    Material[] surfaces;
    public void Apply()
    {
        var shader=Resources.Load<Shader>("Cuisine");
        if(!shader || !shader.isSupported)return;
        var renderer=GetComponentInChildren<Renderer>();
        surfaces=renderer.materials;
        foreach(var m in surfaces)
        {
            var tint=m.color;m.shader=shader;m.color=tint;
            m.SetFloat("_Glaze",m.name.Contains("Celadon") || m.name.Contains("porcelain") ||
                m.name.Contains("piping") || m.name.Contains("gold")?1:0);
        }
    }
    void OnDestroy(){if(surfaces!=null)foreach(var m in surfaces)if(m)Destroy(m);}
}
