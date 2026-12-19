using UnityEngine;

[ExecuteAlways, RequireComponent(typeof(Camera)), DisallowMultipleComponent]
public sealed class FarmWarmLight : MonoBehaviour
{
    [Range(0,0.3f)] public float bloom = .085f;
    [Range(0,0.25f)] public float vignette = .085f;
    [Range(-.1f,.1f)] public float warmth = .018f;
    [Range(0,1)] public float kitchenBlend = .65f;
    public Transform player;
    public Bounds kitchen = new Bounds(new Vector3(4.4f,2.3f,3.7f),new Vector3(7.56f,4,4.96f));
    Material effect;
    void OnRenderImage(RenderTexture source, RenderTexture target)
    {
        if (!effect) {
            var shader=Resources.Load<Shader>("FarmWarmLight");
            if(!shader || !shader.isSupported){Graphics.Blit(source,target);return;}
            effect=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
        }
        float local=player ? kitchenBlend*Mathf.SmoothStep(1,0,Mathf.Sqrt(kitchen.SqrDistance(player.position))/1.35f) : 0;
        effect.SetVector("_Grade",new Vector4(bloom,vignette,warmth,local));
        Graphics.Blit(source,target,effect);
    }
    void OnDisable(){
        if(!effect)return;
        if(Application.isPlaying) Destroy(effect); else DestroyImmediate(effect);
    }
}
