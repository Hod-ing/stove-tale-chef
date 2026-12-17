using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class FarmInterface
{
    readonly Dictionary<string,RenderTexture> modelsUI=new Dictionary<string,RenderTexture>();
    // A product portrait is rendered from the actual mesh on demand, once per session.
    void Model(Transform parent,string key,float x,float y,float size)
    {
        var view=Rect(parent,key,Middle,x,y,size,size).gameObject.AddComponent<RawImage>();
        view.raycastTarget=false;
        if(!modelsUI.TryGetValue(key,out var target))
        {
            bool face=key.StartsWith("Face");
            var studio=new GameObject("陈列台").transform;
            studio.position=new Vector3(124,480,0);
            var lens=new GameObject("静物镜头").AddComponent<Camera>();
            lens.transform.SetParent(studio,false);lens.enabled=false;
            lens.orthographic=true;lens.clearFlags=CameraClearFlags.SolidColor;
            lens.backgroundColor=Color.clear;lens.nearClipPlane=.01f;lens.farClipPlane=9;
            lens.allowHDR=false;
            var source=new GameObject("补光").AddComponent<Light>();
            source.transform.SetParent(studio,false);
            source.color=new Color(1,.92f,.84f);source.range=4;source.intensity=key.StartsWith("Plate")?.64f:1.17f;
            Vector3 center;
            if(face)
            {
                var actor=FarmVillager.Spawn((FarmVillager.Role)int.Parse(key.Substring(4)),studio.position,14,null);
                actor.transform.SetParent(studio,true);
                center=actor.Face-Vector3.up*.106f;
                lens.orthographicSize=.446f;
                lens.transform.rotation=Quaternion.Euler(1,180,0);
            }
            else
            {
                var art=PastureVisit.Prop(key,studio);
                var bounds=art.GetComponentInChildren<Renderer>().bounds;
                center=bounds.center;
                lens.orthographicSize=bounds.extents.magnitude*.91f;
                lens.transform.rotation=Quaternion.Euler(key.StartsWith("Plate")?46:20,158,0);
            }
            lens.transform.position=center-lens.transform.forward*3;
            source.transform.position=center+new Vector3(.55f,.66f,.87f);
            int res=face || key.StartsWith("Plate")?320:160;
            target=new RenderTexture(res,res,16,RenderTextureFormat.ARGB32){antiAliasing=2};
            modelsUI.Add(key,target);
            lens.targetTexture=target;
            bool fog=RenderSettings.fog;
            try{RenderSettings.fog=false;lens.Render();}
            finally{RenderSettings.fog=fog;lens.targetTexture=null;studio.gameObject.SetActive(false);Destroy(studio.gameObject);}
        }
        view.texture=target;
    }
}
