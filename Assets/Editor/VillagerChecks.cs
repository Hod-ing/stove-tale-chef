using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class VillagerChecks
{
    [MenuItem("Tools/Kitchen Story/Check villagers")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("请先退出 Play 模式。");
        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            foreach (FarmVillager.Role role in Enum.GetValues(typeof(FarmVillager.Role)))
                CheckModel(role, preview);
            CheckWell(preview);
            var importer=AssetImporter.GetAtPath("Assets/Models/Characters/Chef/Walking.fbx") as ModelImporter;
            if (!importer || importer.clipAnimations.Length==0 ||
                Array.Exists(importer.clipAnimations, c => c.lockRootPositionXZ))
                throw new InvalidOperationException("行走动画不可将水平位移烘焙到髋部。");
            var bench = UnityEngine.Object.Instantiate(Resources.Load<GameObject>("OrchardBench"));
            SceneManager.MoveGameObjectToScene(bench, preview);
            var seat = bench.GetComponentInChildren<MeshRenderer>();
            if (!seat || seat.bounds.size.x < 1.5f || Mathf.Abs(seat.bounds.min.y) > .015f ||
                seat.sharedMaterials.Length < 4 || Array.Exists(seat.sharedMaterials, m => !m || !m.shader.isSupported))
                throw new InvalidOperationException("长凳的比例、位置或材质不正确。");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
        }
        Debug.Log("三位村民和两位食客的骨骼、面数、材质、站姿和碰撞检查通过。");
    }

    static void CheckWell(Scene preview)
    {
        var parent = new GameObject("石井检查");
        SceneManager.MoveGameObjectToScene(parent, preview);
        var well=FarmDetail.PlaceWell(Resources.Load<GameObject>("Stonewell"),new Vector3(10.4f,.33f,-3.3f),parent.transform);
        var mesh=well.GetComponentInChildren<MeshFilter>();
        var renderer=mesh.GetComponent<MeshRenderer>();
        var bounds=renderer.bounds;
        if (Mathf.Abs(bounds.min.y) > .05f || bounds.max.y < 3.05f || bounds.size.z > 2.3f)
            throw new InvalidOperationException($"井身方向或落脚错误 {bounds}");
        var materials=renderer.sharedMaterials;
        bool rim=false,roof=false;
        for (int i=0;i<materials.Length;i++)
        {
            var b=mesh.sharedMesh.GetSubMesh(i).bounds;
            var middle=mesh.transform.TransformPoint(b.center);
            if (materials[i].name.StartsWith("Kiln tile") && middle.y > 2.35f) roof=true;
            if (materials[i].name.StartsWith("Fieldstone") && middle.y < .7f &&
                Mathf.Abs(Vector3.Dot(mesh.transform.forward,Vector3.up))>.999f) rim=true;
        }
        if (!rim || !roof) throw new InvalidOperationException("石井的井沿或屋顶朝向有误。");
        Debug.Log($"石井检查通过 · 底部 {bounds.min.y:F3} m · 屋脊 {bounds.max.y:F3} m");
    }

    static void CheckModel(FarmVillager.Role role, Scene preview)
    {
        var ground = new Vector3(4, .325f, -3);
        var actor = FarmVillager.Spawn(role, ground, 135, null);
        void Check(bool ok, string issue)
        {
            if (!ok) throw new InvalidOperationException($"{role} · {issue}");
        }
        Check(actor, "模型加载失败");
        SceneManager.MoveGameObjectToScene(actor.gameObject, preview);
        var skin = actor.GetComponentInChildren<SkinnedMeshRenderer>();
        var fabric = skin.sharedMaterial;
        Check(fabric && fabric.shader.isSupported && fabric.mainTexture && fabric.GetTexture("_BumpMap"),
            "缺少材质或贴图");
        Check(skin.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1) &&
            fabric.HasProperty("_EyeA"), "缺少面部贴图坐标");
        Check(skin.bones.Length >= 30 && skin.sharedMesh.GetIndexCount(0) <= 150000, "骨骼或三角面数异常");
        var rig = actor.GetComponentsInChildren<Transform>();
        Transform Bone(string name) => Array.Find(rig, bone => bone.name == name);
        var direction = Bone("LeftToeBase").position + Bone("RightToeBase").position
            - Bone("LeftFoot").position - Bone("RightFoot").position;
        Check(Vector3.Dot(Vector3.ProjectOnPlane(direction, Vector3.up).normalized, actor.transform.forward) > .99f,
            "模型朝向和交互朝向不同");
        var capsule = actor.GetComponent<CapsuleCollider>();
        Check(capsule && !capsule.isTrigger && actor.Face.y - ground.y > 1.25f, "碰撞体或头部高度异常");
        var mesh = new Mesh();
        try
        {
            skin.BakeMesh(mesh, false);
            var bounds = new Bounds(ground + Vector3.up, Vector3.zero);
            // Unity 2022 includes the rig scale in the baked vertices of these FBX skins.
            foreach (var vertex in mesh.vertices)
                bounds.Encapsulate(skin.transform.position + skin.transform.rotation * vertex);
            Check(Mathf.Abs(bounds.min.y - ground.y) < .005f &&
                Mathf.Abs(bounds.size.y - capsule.height) < .005f, $"脚底或身高异常 {bounds}");
            Check(bounds.size.x < 1.15f && bounds.size.z < 1.15f, "身体过宽或手臂没有放下");
            Debug.Log($"{actor.name} · {mesh.vertexCount} 顶点 · {skin.sharedMesh.GetIndexCount(0) / 3} 三角面 · 身高 {bounds.size.y:F2} m");
        }
        finally { UnityEngine.Object.DestroyImmediate(mesh); }
    }
}
