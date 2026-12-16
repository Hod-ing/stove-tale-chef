using System;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class FarmInterface
{
    Button Bind(RectTransform root,string objectName,Action action)
    {
        var button=FarmSceneUi.Find<Button>(root,objectName);
        button.onClick.AddListener(()=>
        {
            feedback.PlayOneShot(feedback.clip,soundVolume);
            action();
        });
        return button;
    }

#if UNITY_EDITOR
    public static void CreateEditableLayout()
    {
        var builder=new GameObject("UI editor layout builder").AddComponent<FarmInterface>();
        try
        {
            builder.LoadStyle();
            builder.canvas=CreateCanvas(null);
            builder.canvas.name="游戏 UI Canvas（可编辑）";
            var layout=builder.canvas.gameObject.AddComponent<FarmSceneUi>();
            layout.StyleVersion=2;
            builder.BuildMenuLayout();
            layout.MainMenu=builder.menu;
            builder.BuildHudLayout();
            layout.Hud=builder.hud;
            builder.RefreshHud();
            builder.BuildModuleLayout("模块标题");
            layout.Module=builder.modal;
            layout.Module.name="模块通用外框";
            layout.Hud.gameObject.SetActive(false);
            layout.Module.gameObject.SetActive(false);
            layout.GetComponent<Canvas>().enabled=false;
        }
        finally { DestroyImmediate(builder.gameObject); }
    }
#endif
}
