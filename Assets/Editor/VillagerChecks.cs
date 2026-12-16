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
        Debug.Log("三位村民的骨骼、面数、材质、站姿和碰撞检查通过。");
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
