using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Canvas))]
public sealed class FarmSceneUi : MonoBehaviour
{
    public RectTransform MainMenu;
    public RectTransform Hud;
    public RectTransform Module;

    public RectTransform StartRuntime()
    {
        MainMenu.gameObject.SetActive(false);
        Hud.gameObject.SetActive(false);
        Module.gameObject.SetActive(false);
        GetComponent<Canvas>().enabled=true;
        gameObject.SetActive(true);
        return (RectTransform)transform;
    }

    public RectTransform Copy(RectTransform template,Font runtimeFont)
    {
        var instance=Instantiate(template,transform,false);
        instance.name=template.name;
        var fallback=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        foreach(var text in instance.GetComponentsInChildren<Text>(true))
            if(!text.font || text.font==fallback) text.font=runtimeFont;
        instance.gameObject.SetActive(true);
        return instance;
    }

    public static T Find<T>(Transform root,string exactName) where T:Component
    {
        var component=root.GetComponentsInChildren<T>(true).FirstOrDefault(c=>c.name==exactName);
        if(!component) throw new InvalidOperationException("Editable UI is missing "+exactName);
        return component;
    }

    [ContextMenu("Preview / Main Menu")]
    void PreviewMenu() => Preview(MainMenu);
    [ContextMenu("Preview / HUD")]
    void PreviewHud() => Preview(Hud);
    [ContextMenu("Preview / Module Frame")]
    void PreviewModule() => Preview(Module);
    [ContextMenu("Preview / Hide All")]
    void HidePreview() => Preview(null);

    void Preview(RectTransform page)
    {
        if(Application.isPlaying) return;
        GetComponent<Canvas>().enabled=page!=null;
        MainMenu.gameObject.SetActive(page==MainMenu);
        Hud.gameObject.SetActive(page==Hud);
        Module.gameObject.SetActive(page==Module);
    }
}

