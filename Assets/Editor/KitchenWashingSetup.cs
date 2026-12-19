using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class KitchenWashingSetup
{
    public static void Apply()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/HarvestFarm.unity");
        var board=UnityEngine.Object.FindObjectOfType<CuttingBoard>();
        var prep=board.transform.Find("Detailed prep counter");
        var sink=prep.Cast<Transform>().Single(t=>t.name.Contains("recessed stone sink"));
        var chef=UnityEngine.Object.FindObjectOfType<FarmhouseWalkthrough>();
        var station=new GameObject("Kitchen washing station");
        station.transform.SetParent(prep.parent.parent,true);
        station.transform.position=sink.position;
        var wash=station.AddComponent<WashingStation>();
        var trigger=station.GetComponent<BoxCollider>();
        trigger.isTrigger=true;
        trigger.center=new Vector3(1,-.10f,0);
        trigger.size=new Vector3(1.45f,2.1f,.80f);
        var body=station.GetComponent<Rigidbody>();
        body.isKinematic=true;
        body.useGravity=false;
        var p=new Vector3(sink.position.x+.71f,.52f,sink.position.z);
        var stance=Point(station.transform,"Washing stance",p,Quaternion.LookRotation(Vector3.left));
        var target=sink.position+Vector3.up*.1f;
        var camera=target+new Vector3(1.86f,1.0f,-.77f);
        var view=Point(station.transform,"Washing camera",camera,Quaternion.LookRotation(target-camera));
        var basin=Point(station.transform,"Food and water contact",target,Quaternion.identity);
        var settings=new SerializedObject(wash);
        settings.FindProperty("player").objectReferenceValue=chef;
        settings.FindProperty("stance").objectReferenceValue=stance;
        settings.FindProperty("cameraPoint").objectReferenceValue=view;
        settings.FindProperty("basin").objectReferenceValue=basin;
        var shared=new SerializedObject(board).FindProperty("ingredients");
        var ingredients=settings.FindProperty("ingredients");
        ingredients.arraySize=shared.arraySize;
        for(int i=0;i<shared.arraySize;i++)
            ingredients.GetArrayElementAtIndex(i).objectReferenceValue=shared.GetArrayElementAtIndex(i).objectReferenceValue;
        settings.ApplyModifiedPropertiesWithoutUndo();
        var cutTrigger=board.GetComponent<BoxCollider>();
        cutTrigger.size=new Vector3(cutTrigger.size.x,cutTrigger.size.y,1.0f);
        Physics.SyncTransforms();
        var floor=Physics.RaycastAll(p+Vector3.up*.2f,Vector3.down,.5f,~0,QueryTriggerInteraction.Ignore)
            .FirstOrDefault(hit=>!(hit.collider is CharacterController));
        if(!floor.collider || ingredients.arraySize!=4) throw new InvalidOperationException("Washing station setup invalid.");
        stance.position=new Vector3(p.x,floor.point.y+.035f,p.z);
        if(!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the washing station.");
        Debug.Log($"Washing station verified: trigger at {sink.position}, floor at {floor.point.y:F2}, four shared ingredient profiles.");
    }

    static Transform Point(Transform root,string name,Vector3 position,Quaternion rotation)
    {
        var point=new GameObject(name).transform;
        point.SetParent(root,true);
        point.SetPositionAndRotation(position,rotation);
        return point;
    }
}
