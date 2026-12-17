using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Species = FarmWildlife.Species;

public static class FarmWildlifeChecks
{
    static void Require(bool condition,string detail)
    {
        if(!condition) throw new InvalidOperationException(detail);
    }

    // Run in a separate scene. Do not touch the user's current farm, clock or save.
    [MenuItem("Tools/Kitchen Story/Check pasture and wildlife")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("请先退出 Play 模式。");
        const string path="Assets/Scenes/HarvestFarm.unity";
        var source=SceneManager.GetSceneByPath(path);
        bool opened=!source.isLoaded;
        if(opened) source=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
        var scene=EditorSceneManager.NewPreviewScene();
        try
        {
            var roots=source.GetRootGameObjects();
            var original=roots.SelectMany(g=>g.GetComponentsInChildren<Terrain>()).Single();
            var terrain=UnityEngine.Object.Instantiate(original);
            SceneManager.MoveGameObjectToScene(terrain.gameObject,scene);
            var pig=UnityEngine.Object.Instantiate(roots.Single(g=>g.name=="小猪"));
            pig.name="小猪";
            SceneManager.MoveGameObjectToScene(pig,scene);
            var chef=roots.SelectMany(g=>g.GetComponentsInChildren<FarmhouseWalkthrough>()).Single();
            var host=new GameObject("Wildlife validation");
            SceneManager.MoveGameObjectToScene(host,scene);
            var wildlife=host.AddComponent<FarmWildlife>();
            wildlife.Populate(terrain,chef.transform);
            wildlife.Populate(terrain,chef.transform);
            var animals=host.GetComponentsInChildren<PastureAnimal>();
            Require(animals.Length==8 && animals.Count(a=>a.Kind==Species.Hen)==3 &&
                    animals.Count(a=>a.Kind==Species.Sheep)==2 && animals.Select(a=>a.Kind).Distinct().Count()==5,
                    "动物数量或种类异常");
            foreach(var a in animals)
            {
                var skin=a.GetComponentInChildren<SkinnedMeshRenderer>();
                var mat=skin.sharedMaterial;
                Require(mat.shader.isSupported && mat.mainTexture && mat.GetTexture("_BumpMap") &&
                        mat.GetTexture("_Roughness"),a.name+" 贴图或材质丢失");
                Require(skin.sharedMesh.GetIndexCount(0)<=108000 && skin.bones.All(b=>b) &&
                        skin.bones.Any(b=>b.name=="Head"), a.name+" 骨架或面数异常");
            }

            var boar=animals.Single(a=>a.Kind==Species.Boar);
            var walked=new float[animals.Length];
            var fed=new bool[animals.Length];
            var last=animals.Select(a=>a.transform.position).ToArray();
            var props=host.GetComponentsInChildren<BoxCollider>().Where(c=>c.enabled).ToArray();
            var bodies=animals.Select(a=>a.GetComponent<CapsuleCollider>()).ToArray();
            bool retreated=false;
            var visitor=chef.transform.position;
            for(int frame=0;frame<1800;frame++)
            {
                if(frame==900) visitor=boar.transform.position+new Vector3(-2,0,1.2f);
                if(frame==1130) visitor=chef.transform.position;
                float dt=frame<900?1/30f:1/24f;
                wildlife.Advance(dt,visitor);
                if(frame>900 && frame<1130 && boar.Retreating && boar.Speed>.77f) retreated=true;
                for(int i=0;i<animals.Length;i++)
                {
                    var a=animals[i];
                    var p=a.transform.position;
                    float movement=(p-last[i]).magnitude;
                    Require(movement<dt*2.2f && a.HomeDistance<=1.001f,a.name+" 越界或瞬移");
                    Require(Mathf.Abs(p.y-terrain.SampleHeight(p)-terrain.transform.position.y)<.01f,a.name+" 脱离地面");
                    fed[i]|=a.Foraging>.9f;
                    walked[i]+=movement;
                    last[i]=p;
                    for(int j=0;j<i;j++)
                        Require((p-last[j]).magnitude>bodies[i].radius+bodies[j].radius,"动物间距不足");
                    if(frame%5!=0) continue;
                    foreach(var prop in props)
                    {
                        var point=prop.transform.InverseTransformPoint(p)-prop.center;
                        float dx=Mathf.Max(0,Mathf.Abs(point.x)-prop.size.x*.5f);
                        float dz=Mathf.Max(0,Mathf.Abs(point.z)-prop.size.z*.5f);
                        if(dx*dx+dz*dz<=bodies[i].radius*bodies[i].radius)
                            throw new InvalidOperationException($"{a.name} {p} 与 {prop.name} {prop.transform.position} 重叠");
                    }
                }
            }
            for(int i=0;i<animals.Length;i++)
            {
                Debug.Log($"Pasture check {animals[i].name} distance={walked[i]:F2}m, fed={fed[i]}");
                Require(walked[i]>1 && fed[i],animals[i].name+" 没有正常走动与觅食");
            }
            foreach(var a in animals.Where(a=>a.Kind!=Species.Boar))
            {
                var start=a.transform.position;
                var guest=start-a.transform.forward*1.5f;
                a.Attend(true,true);
                a.Feeding=1;
                for(int i=0;i<64;i++) wildlife.Advance(1f/30,guest);
                Require(a.TurnRemaining<1 && !a.Retreating && a.Foraging>.95f &&
                        (a.transform.position-start).sqrMagnitude<.0001f, a.name+" 喂食时走开或未低头");
                a.Attend(false,false);
            }
            var guidePig=animals.First(a=>a.Kind==Species.Pig);
            guidePig.Guide=true;
            for(int i=0;i<65;i++)wildlife.Advance(1f/30,new Vector3(-2,0,-26));
            foreach(bool guiding in new[]{true,false})
            {
                guidePig.Guide=guiding;
                var point=guidePig.transform.position;
                guidePig.Attend(true,true);
                for(int i=0;i<80;i++)wildlife.Advance(1f/30,point+Vector3.right*1.5f);
                Require(guidePig.TurnRemaining<1 && (guidePig.transform.position-point).sqrMagnitude<.0001f,"找松露或回程打断了喂食");
                guidePig.Attend(false,false);
            }
            Require(wildlife.Nest && wildlife.Manger,"缺少鸡窝或草料槽");
            Require(retreated,"未进入追击状态时野猪未避让");
            var target=boar.transform.position + Vector3.forward*4;
            boar.Hunting=true;
            for(int n=0;n<100;n++) wildlife.Advance(1f/30,target);
            var separation=Vector3.ProjectOnPlane(target-boar.transform.position,Vector3.up).magnitude;
            Require(separation>=.89f && separation<1.4f,"追击时距离异常");
            boar.Recoil();
            for(int n=0;n<15;n++) wildlife.Advance(1f/30,target);
            Require(Vector3.ProjectOnPlane(target-boar.transform.position,Vector3.up).magnitude>separation,"冲撞后没有退开");
            boar.Hunting=false;
            for(int n=0;n<170;n++) wildlife.Advance(1f/30,target+Vector3.forward*20);
            Require(boar.HomeDistance<=1 && boar.transform.position.z < -34,"野猪没有回到深林");
            Debug.Log("牧场和林缘检查通过，8 只动物完成 1800 帧模拟。");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
            if(opened) EditorSceneManager.CloseScene(source,true);
        }
    }
}
