using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Canvas))]
public sealed class FarmSceneUi : MonoBehaviour
{
    public int StyleVersion;
    public RectTransform MainMenu;
    public RectTransform Hud;
    public RectTransform Module;

    public RectTransform StartRuntime()
    {
        MainMenu.gameObject.SetActive(false);
        Hud.gameObject.SetActive(false);
        Module.gameObject.SetActive(false);
        var canvas=GetComponent<Canvas>();
        canvas.enabled=true;
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
        transform.localScale=Vector3.one;
        gameObject.SetActive(true);
        return (RectTransform)transform;
    }

    public RectTransform Copy(RectTransform template,Font runtimeFont)
    {
        var instance=Instantiate(template,transform,false);
        instance.name=template.name;
        instance.anchorMin=Vector2.zero;
        instance.anchorMax=Vector2.one;
        instance.offsetMin=instance.offsetMax=Vector2.zero;
        var fallback=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        foreach(var text in instance.GetComponentsInChildren<Text>(true))
            {
                if(!text.font || text.font==fallback) text.font=runtimeFont;
                text.text=text.text.Replace("\u00b7"," ").Replace("\u2022"," ");
            }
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

    [ContextMenu("Preview / Show All Beside Farm")]
    public void ShowBesideFarm()
    {
        if(Application.isPlaying) return;
        var canvas=GetComponent<Canvas>();
        canvas.renderMode=RenderMode.WorldSpace;
        canvas.enabled=true;
        var root=(RectTransform)transform;
        root.SetPositionAndRotation(new Vector3(0,180,-180),Quaternion.identity);
        root.localScale=Vector3.one*.008f;
        root.sizeDelta=new Vector2(4600,900);
        PlacePreview(Module,-1580);
        PlacePreview(MainMenu,0);
        PlacePreview(Hud,1580);
    }

    static void PlacePreview(RectTransform page,float x)
    {
        page.anchorMin=page.anchorMax=new Vector2(.5f,.5f);
        page.sizeDelta=new Vector2(1440,900);
        page.anchoredPosition=new Vector2(x,0);
        page.gameObject.SetActive(true);
    }

    void Preview(RectTransform page)
    {
        if(Application.isPlaying) return;
        GetComponent<Canvas>().enabled=page!=null;
        MainMenu.gameObject.SetActive(page==MainMenu);
        Hud.gameObject.SetActive(page==Hud);
        Module.gameObject.SetActive(page==Module);
    }
}


