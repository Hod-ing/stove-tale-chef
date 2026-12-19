using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using System.IO;

public static class FarmUiWorkspace
{
    [MenuItem("Tools/Kitchen Story/UI/查看全部界面")]
    static void All() => Focus(0);
    [MenuItem("Tools/Kitchen Story/UI/主菜单")]
    static void Menu() => Focus(1);
    [MenuItem("Tools/Kitchen Story/UI/游戏 HUD")]
    static void Hud() => Focus(2);
    [MenuItem("Tools/Kitchen Story/UI/弹窗外框")]
    static void Dialog() => Focus(3);
    static void Focus(int index)
    {
        var ui=Object.FindObjectOfType<FarmSceneUi>(true);
        if(!ui || Application.isPlaying) { Debug.LogWarning("请在 HarvestFarm 编辑模式下查看界面"); return; }
        var target=new Transform[]{ui.transform,ui.MainMenu,ui.Hud,ui.Module}[index];
        Selection.activeTransform=target;
        var view=EditorWindow.GetWindow<SceneView>();
        view.LookAt(target.position,Quaternion.identity,index==0?20f:7f,true);
        view.Focus();
    }

    [MenuItem("Tools/Kitchen Story/UI/导出三张界面 PNG")]
    public static void Export()
    {
        if(Application.isPlaying) return;
        var ui=Object.FindObjectOfType<FarmSceneUi>(true);
        if(!ui)return;
        var cam=EditorUtility.CreateGameObjectWithHideFlags("UI capture",HideFlags.HideAndDontSave,typeof(Camera)).GetComponent<Camera>();
        var rt=RenderTexture.GetTemporary(1440,900,24);
        var before=RenderTexture.active;
        var tex=new Texture2D(1440,900,TextureFormat.RGBA32,false);
        var folder=Path.Combine(Application.dataPath,"../UI-PNG/Pages");
        Directory.CreateDirectory(folder);
        try {
            cam.targetTexture=rt;cam.orthographic=true;cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=new Color(.26f,.36f,.34f,1);cam.farClipPlane=12;
            Canvas.ForceUpdateCanvases();
            foreach(var page in new[]{ui.MainMenu,ui.Hud,ui.Module}){
                cam.orthographicSize=page.rect.height*page.lossyScale.y/2;
                cam.transform.position=page.position-Vector3.forward*10;
                cam.Render();RenderTexture.active=rt;
                tex.ReadPixels(new Rect(0,0,1440,900),0,0);tex.Apply();
                File.WriteAllBytes(Path.Combine(folder,page.name+".png"),tex.EncodeToPNG());
            }
        } finally {
            RenderTexture.active=before;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(cam.gameObject);Object.DestroyImmediate(tex);
        }
    }
}

