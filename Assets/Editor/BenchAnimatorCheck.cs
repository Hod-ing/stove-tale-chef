using System.Linq;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;

public static class BenchAnimatorCheck
{
    const string ClipPath="Assets/Animations/Mixamo/Sitting Idle.fbx";
    const string ControllerPath="Assets/Models/Characters/Chef/PlayerAC.controller";
    const string LogPath="Temp/BenchBinding.txt";
    [MenuItem("Tools/Kitchen Story/Check Bench Animator")]
    public static void Check(){
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        File.WriteAllText(LogPath,"Checking\n");
        var player=Object.FindObjectOfType<PlayerAnim>(true);
        if(!player)return;
        var rig=player.GetComponent<Animator>();
        var path=AssetDatabase.GetAssetPath(rig.runtimeAnimatorController);
        File.AppendAllText(LogPath,path+"\n");
        if(path!=ControllerPath)return;
        var ac=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        File.AppendAllText(LogPath,"before "+string.Join(",",ac.parameters.Select(p=>p.name))+"\n");
        if(!EditorUtility.IsDirty(ac)){
            AssetDatabase.ImportAsset(ClipPath,ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);
        }
        ac=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        var clip=AssetDatabase.LoadAllAssetsAtPath(ClipPath).OfType<AnimationClip>().First(c=>c.humanMotion&&!c.name.StartsWith("__"));
        var sm=ac.layers[0].stateMachine;
        var idle=sm.states.First(s=>s.state.name=="Idle").state;
        bool changed=false;
        if(!ac.parameters.Any(p=>p.name=="Seated")){
            ac.AddParameter("Seated",AnimatorControllerParameterType.Bool);changed=true;
        }
        var sit=sm.states.FirstOrDefault(s=>s.state.name=="Sitting Idle").state;
        if(!sit){sit=sm.AddState("Sitting Idle",new Vector3(45,300,0));changed=true;}
        if(!sit.motion){sit.motion=clip;changed=true;}
        if(!sm.anyStateTransitions.Any(t=>t.destinationState==sit)){
            var t=sm.AddAnyStateTransition(sit);t.canTransitionToSelf=false;t.hasExitTime=false;t.hasFixedDuration=true;t.duration=.34f;
            t.AddCondition(AnimatorConditionMode.If,0,"Seated");changed=true;
        }
        if(!sit.transitions.Any(t=>t.destinationState==idle)){
            var t=sit.AddTransition(idle);t.hasExitTime=false;t.hasFixedDuration=true;t.duration=.28f;
            t.AddCondition(AnimatorConditionMode.IfNot,0,"Seated");changed=true;
        }
        if(changed){EditorUtility.SetDirty(ac);AssetDatabase.SaveAssetIfDirty(ac);}
        File.AppendAllText(LogPath,"after "+string.Join(",",ac.parameters.Select(p=>p.name))+" "+sit.motion.name+" repaired="+changed+"\n");
        var preview=EditorSceneManager.NewPreviewScene();
        try{
            var clone=Object.Instantiate(rig.gameObject);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(clone,preview);
            clone.SetActive(true);
            var a=clone.GetComponent<Animator>();a.enabled=true;a.applyRootMotion=false;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            a.Rebind();a.Update(0);
            foreach(bool seated in new[]{true,false}){
                a.SetBool("Seated",seated);
                for(int i=0;i<40;i++)a.Update(.02f);
                string state=seated?"Sitting Idle":"Idle";
                File.AppendAllText(LogPath,state+"="+a.GetCurrentAnimatorStateInfo(0).IsName(state)+" clip="+a.GetCurrentAnimatorClipInfo(0)[0].clip.name+"\n");
            }
        }finally{EditorSceneManager.ClosePreviewScene(preview);}
        Debug.Log(File.ReadAllText(LogPath),ac);
        AssetDatabase.OpenAsset(ac);
    }
}
