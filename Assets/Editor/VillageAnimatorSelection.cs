using UnityEditor;
using UnityEngine;

public static class VillageAnimatorSelection
{
    [MenuItem("Tools/Kitchen Story/查看人物 Animator/选中人物的 Animator")]
    static void Selected(){
        var go=Selection.activeGameObject;
        var animator=go?go.GetComponentInParent<Animator>(true):null;
        if(!animator && go)animator=go.GetComponentInChildren<Animator>(true);
        if(animator)Focus(animator);
        else Debug.LogWarning("请先选中人物或其蒙皮网格。");
    }
    [MenuItem("Tools/Kitchen Story/查看人物 Animator/萝卜婶")]
    static void Aunt()=>Find(FarmVillager.Role.Aunt);
    [MenuItem("Tools/Kitchen Story/查看人物 Animator/阿鲤")]
    static void Fisher()=>Find(FarmVillager.Role.Fisher);
    [MenuItem("Tools/Kitchen Story/查看人物 Animator/铜扣")]
    static void Merchant()=>Find(FarmVillager.Role.Merchant);
    [MenuItem("Tools/Kitchen Story/查看人物 Animator/青禾")]
    static void Sage()=>Find(FarmVillager.Role.Sage);
    [MenuItem("Tools/Kitchen Story/查看人物 Animator/小棠")]
    static void Honey()=>Find(FarmVillager.Role.Honey);
    static void Find(FarmVillager.Role id){
        foreach(var npc in Object.FindObjectsOfType<FarmVillager>(true)){
            if(npc.Identity!=id)continue;
            var a=npc.GetComponentInChildren<Animator>(true);
            if(a){Focus(a);return;}
        }
        var prefab=Resources.Load<GameObject>(id+"Guest");
        if(prefab)Focus(prefab.GetComponent<Animator>());
        else Debug.LogWarning("请打开 HarvestFarm 场景检查人物绑定。");
    }
    static void Focus(Animator a){
        if(!a)return;
        Selection.activeGameObject=a.gameObject;
        EditorGUIUtility.PingObject(a.gameObject);
        Debug.Log(a.name+" Animator → "+(a.runtimeAnimatorController?a.runtimeAnimatorController.name:"未绑定"),a);
    }
}
