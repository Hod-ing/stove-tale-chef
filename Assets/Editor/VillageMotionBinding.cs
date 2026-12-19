using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class VillageMotionBinding
{
    [InitializeOnLoadMethod]
    static void RefreshOpenScene(){
        EditorApplication.delayCall+=()=>{
            const string key="KitchenStory.VillageMotion.SeatBinding1";
            if(SessionState.GetBool(key,false))return;
            if(!SceneManager.GetSceneByPath("Assets/Scenes/HarvestFarm.unity").isLoaded)return;
            SessionState.SetBool(key,true);
            Bind();
        };
    }
    [MenuItem("Tools/Kitchen Story/Bind Village Motion")]
    public static void Bind(){
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var scene=SceneManager.GetSceneByPath("Assets/Scenes/HarvestFarm.unity");
        if(!scene.isLoaded)return;
        var ctrl=Resources.Load<RuntimeAnimatorController>("VillageMotion");
        if(!ctrl)return;
        foreach(var root in scene.GetRootGameObjects())
        foreach(var npc in root.GetComponentsInChildren<FarmVillager>(true)){
            var source=Resources.Load<GameObject>("Villagers/"+npc.Identity);
            if(!source || !source.TryGetComponent<Animator>(out var rig) || !rig.avatar)continue;
            var body=npc.transform.Find(npc.Identity+"(Clone)");
            if(!body)continue;
            var a=body.GetComponent<Animator>();
            if(a && a.runtimeAnimatorController && a.runtimeAnimatorController!=ctrl)continue;
            if(a && a.runtimeAnimatorController==ctrl && a.avatar==rig.avatar && a.enabled)continue;
            if(!a)a=Undo.AddComponent<Animator>(body.gameObject);
            Undo.RecordObject(a,"Bind Village Motion");
            a.avatar=rig.avatar;a.runtimeAnimatorController=ctrl;a.applyRootMotion=false;
            a.cullingMode=AnimatorCullingMode.AlwaysAnimate;a.enabled=true;
            EditorUtility.SetDirty(a);EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("VillageMotion bound: "+npc.Identity,a);
        }
    }
}
