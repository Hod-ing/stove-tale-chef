using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class PortraitLens : MonoBehaviour
{
    Material lens;
    DepthTextureMode previous;

    void OnEnable()
    {
        var eye = GetComponent<Camera>();
        previous = eye.depthTextureMode;
        eye.depthTextureMode |= DepthTextureMode.Depth;
        if (!lens) lens = new Material(Resources.Load<Shader>("PortraitLens"));
    }

    [ImageEffectOpaque]
    void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (lens.shader.isSupported) Graphics.Blit(source, destination, lens);
        else Graphics.Blit(source, destination);
    }

    void OnDisable() => GetComponent<Camera>().depthTextureMode = previous;
    void OnDestroy() { if (lens) Destroy(lens); }
}
