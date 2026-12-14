using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class KitchenCuttingSetup
{
    const string ScenePath="Assets/Scenes/HarvestFarm.unity";

    public static void Apply()
    {
        if(!AssetDatabase.IsValidFolder("Assets/Data")) AssetDatabase.CreateFolder("Assets","Data");
        if(!AssetDatabase.IsValidFolder("Assets/Data/Cutting")) AssetDatabase.CreateFolder("Assets/Data","Cutting");
        var ingredients=new[]{
            Ingredient("胡萝卜",0,"胡萝卜",8,.35f,.40f,.47f),
            Ingredient("番茄",8,"番茄",8,.35f,.40f,.47f),
            Ingredient("土豆",9,"土豆",7,.43f,.43f,.48f),
            Ingredient("鱼肉",3,"鱼",6,.56f,.455f,.486f)
        };
        var scene=EditorSceneManager.OpenScene(ScenePath);
        var player=UnityEngine.Object.FindObjectOfType<FarmhouseWalkthrough>();
        var original=GameObject.Find("Chopping board");
        var model=original.transform.parent.Cast<Transform>().FirstOrDefault(t=>t.name.StartsWith("Chopping board •"));
        var bounds=(model?model:original.transform).GetComponentInChildren<Renderer>().bounds;
        var station=new GameObject("Kitchen cutting station");
        station.transform.SetParent(original.transform.parent.parent,true);
        var work=bounds.center;
        work.y=bounds.max.y+.025f;
        station.transform.position=work;
        var board=station.AddComponent<CuttingBoard>();
        var trigger=station.GetComponent<BoxCollider>();
        trigger.isTrigger=true;
        trigger.center=new Vector3(.91f,-.10f,0);
        trigger.size=new Vector3(1.52f,2.32f,1.65f);
        var body=station.GetComponent<Rigidbody>();
        body.isKinematic=true;
        body.useGravity=false;
        var walkSpot=work+new Vector3(.77f,-1.0f,0);
        Physics.SyncTransforms();
        var ground=Physics.RaycastAll(walkSpot+Vector3.up*.40f,Vector3.down,2,~0,QueryTriggerInteraction.Ignore)
            .Where(h=>!(h.collider is CharacterController)).OrderBy(h=>h.distance).FirstOrDefault();
        if(!ground.collider) throw new InvalidOperationException("No floor at cutting stance.");
        walkSpot.y=ground.point.y+.035f;
        var stance=Point(station.transform,"Cutting stance",walkSpot,Quaternion.LookRotation(Vector3.left));
        var view=work+new Vector3(2.05f,1.04f,-.91f);
        var angle=Point(station.transform,"Cutting camera",view,Quaternion.LookRotation(work+Vector3.up*.20f-view));
        var food=Point(station.transform,"Ingredient display",work,Quaternion.identity);
        var serialized=new SerializedObject(board);
        serialized.FindProperty("player").objectReferenceValue=player;
        serialized.FindProperty("standingPoint").objectReferenceValue=stance;
        serialized.FindProperty("cameraPoint").objectReferenceValue=angle;
        serialized.FindProperty("foodPoint").objectReferenceValue=food;
        serialized.FindProperty("knifeModel").objectReferenceValue=Model("菜刀");
        var list=serialized.FindProperty("ingredients");
        list.arraySize=ingredients.Length;
        for(int i=0;i<ingredients.Length;i++) list.GetArrayElementAtIndex(i).objectReferenceValue=ingredients[i];
        serialized.ApplyModifiedPropertiesWithoutUndo();

        var sink=Point(station.transform,"Prep sink",work+new Vector3(-.02f,-.025f,.90f),Quaternion.identity);
        var edge=AssetDatabase.LoadAssetAtPath<Material>("Assets/Scenery/HarvestFarm/Warm limestone.mat");
        var water=AssetDatabase.LoadAssetAtPath<Material>("Assets/Scenery/HarvestFarm/Lake turquoise.mat");
        Block(sink,"Inset water basin",new Vector3(0,-.035f,0),new Vector3(.41f,.034f,.47f),water);
        foreach(int side in new[]{-1,1})
        {
            Block(sink,"Sink rim",new Vector3(side*.219f,0,0),new Vector3(.055f,.08f,.54f),edge);
            Block(sink,"Sink rim",new Vector3(0,0,side*.242f),new Vector3(.48f,.08f,.055f),edge);
        }

        if(ingredients[0].Judge(.50f)!=ChopQuality.Perfect || ingredients[0].Judge(.42f)!=ChopQuality.Good ||
            ingredients[0].Judge(.30f)!=ChopQuality.Normal || ingredients[0].Judge(.10f)!=ChopQuality.Failed ||
            Mathf.Abs(CuttingBoard.Position(4,.35f)-.60f)>.001f)
            throw new InvalidOperationException("Chopping judgement failed.");
        FarmInterface.Output(3,ChopQuality.Failed,out int spent,out int made);
        if(spent!=1 || made!=0) throw new InvalidOperationException("Batch loss test failed.");
        FarmInterface.Output(1,ChopQuality.Failed,out spent,out made);
        if(spent!=1 || made!=1) throw new InvalidOperationException("Damaged ingredient test failed.");
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Scene save failed.");
        Debug.Log($"Cutting station verified. Board {work}, stance {walkSpot}, camera {view}. Marker and settlement passed.");
    }

    static CuttingIngredient Ingredient(string name,int index,string file,float time,float speed,float green,float perfect)
    {
        string path="Assets/Data/Cutting/"+name+".asset";
        var asset=AssetDatabase.LoadAssetAtPath<CuttingIngredient>(path);
        if(!asset)
        {
            asset=ScriptableObject.CreateInstance<CuttingIngredient>();
            AssetDatabase.CreateAsset(asset,path);
        }
        asset.displayName=name;
        asset.inventoryIndex=index;
        asset.model=Model(file);
        asset.seconds=time;
        asset.speed=speed;
        asset.green=new Vector2(green,1-green);
        asset.perfect=new Vector2(perfect,1-perfect);
        EditorUtility.SetDirty(asset);
        return asset;
    }

    static GameObject Model(string name)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/KitchenItems/"+name+".fbx");
        if(!prefab) throw new InvalidOperationException("Missing model: "+name);
        return prefab;
    }

    static Transform Point(Transform parent,string title,Vector3 position,Quaternion rotation)
    {
        var point=new GameObject(title).transform;
        point.SetParent(parent,true);
        point.SetPositionAndRotation(position,rotation);
        return point;
    }

    static void Block(Transform parent,string title,Vector3 position,Vector3 scale,Material material)
    {
        var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name=title;
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition=position;
        obj.transform.localScale=scale;
        obj.GetComponent<Renderer>().sharedMaterial=material;
        UnityEngine.Object.DestroyImmediate(obj.GetComponent<Collider>());
    }
}
