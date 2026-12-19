using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class KitchenCuttingSetup
{
    const string ScenePath="Assets/Scenes/HarvestFarm.unity";

    public static void RefinePrepArea()
    {
        var scene=EditorSceneManager.OpenScene(ScenePath);
        var board=UnityEngine.Object.FindObjectOfType<CuttingBoard>();
        var station=board.transform;
        var old=station.Find("Prep sink");
        if(old) UnityEngine.Object.DestroyImmediate(old.gameObject);
        var original=GameObject.Find("Chopping board");
        foreach(Transform t in original.transform.parent)
        {
            if(!t.name.StartsWith("Chopping board •")) continue;
            foreach(var r in t.GetComponentsInChildren<Renderer>()) r.enabled=false;
        }
        var planks=original.transform.parent.Cast<Transform>().Where(t=>t.name=="Countertop oak plank")
            .Select(t=>t.GetComponent<Renderer>()).ToArray();
        if(planks.Length==0) throw new InvalidOperationException("Prep countertop could not be located.");
        var top=planks[0].bounds;
        foreach(var plank in planks) top.Encapsulate(plank.bounds);
        var work=new Vector3(top.center.x+.04f,top.max.y+.073f,top.center.z+.52f);
        var sinkCenter=new Vector3(top.center.x,top.max.y,top.center.z-.65f);
        station.position=work;
        var wood=Mat("Honey oak");
        var dark=Mat("Dark oak");
        var stone=Mat("Warm limestone");
        var iron=Mat("Iron");
        var brass=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/FarmKitchen/Aged brass.mat");
        var water=Mat("Lake turquoise");
        var details=Point(station,"Detailed prep counter",work,Quaternion.identity);
        const float xHalf=.225f,zHalf=.285f;
        float xmin=sinkCenter.x-xHalf,xmax=sinkCenter.x+xHalf;
        float zmin=sinkCenter.z-zHalf,zmax=sinkCenter.z+zHalf;
        foreach(var plank in planks)
        {
            var b=plank.bounds;
            float a=Mathf.Max(b.min.x,xmin),c=Mathf.Min(b.max.x,xmax);
            float j=Mathf.Max(b.min.z,zmin),k=Mathf.Min(b.max.z,zmax);
            if(a>=c || j>=k) continue;
            plank.enabled=false;
            Segment(b.min.x,b.max.x,b.min.z,j);
            Segment(b.min.x,b.max.x,k,b.max.z);
            Segment(b.min.x,a,j,k);
            Segment(c,b.max.x,j,k);
            void Segment(float x0,float x1,float z0,float z1)
            {
                if(x1-x0<.004f || z1-z0<.004f) return;
                Block(details,"Countertop around sink",new Vector3((x0+x1)*.5f,b.center.y,(z0+z1)*.5f)-work,
                    new Vector3(x1-x0,b.size.y,z1-z0),plank.sharedMaterial);
            }
        }
        var sink=Point(details,"Left • recessed stone sink",sinkCenter,Quaternion.identity);
        Block(sink,"Basin bottom",new Vector3(0,-.133f,0),new Vector3(.43f,.055f,.54f),stone);
        foreach(int side in new[]{-1,1})
        {
            Block(sink,"Stone side wall",new Vector3(side*.211f,-.045f,0),new Vector3(.049f,.185f,.57f),stone);
            Block(sink,"Stone end wall",new Vector3(0,-.045f,side*.267f),new Vector3(.45f,.185f,.047f),stone);
            Block(sink,"Raised rim",new Vector3(side*.224f,.016f,0),new Vector3(.065f,.043f,.60f),stone);
            Block(sink,"Raised rim",new Vector3(0,.016f,side*.282f),new Vector3(.47f,.043f,.057f),stone);
        }
        Disc(sink,"Iron drain",new Vector3(.04f,-.10f,.045f),.044f,.009f,iron);
        Block(sink,"Shallow reflected water",new Vector3(0,-.091f,-.115f),new Vector3(.34f,.008f,.24f),water);
        Disc(sink,"Tap escutcheon",new Vector3(-.255f,.025f,0),.068f,.022f,brass);
        Pipe(sink,"Tap riser",new Vector3(-.255f,.035f,0),new Vector3(-.255f,.23f,0),.025f,brass);
        Pipe(sink,"Tap arm",new Vector3(-.255f,.23f,0),new Vector3(-.105f,.23f,0),.025f,brass);
        Pipe(sink,"Spout",new Vector3(-.105f,.23f,0),new Vector3(-.105f,.17f,0),.025f,brass);
        Pipe(sink,"Tap handle",new Vector3(-.27f,.245f,-.085f),new Vector3(-.27f,.245f,.085f),.018f,wood);

        var cutting=Point(details,"Right • hardwood cutting board",work-Vector3.up*.055f,Quaternion.identity);
        Block(cutting,"Board body",Vector3.zero,new Vector3(.52f,.059f,.66f),dark);
        Block(cutting,"Planed cutting face",new Vector3(0,.029f,0),new Vector3(.513f,.026f,.65f),wood);
        for(int i=0;i<4;i++)
            Block(cutting,"Wood grain seam",new Vector3(-.17f+i*.11f,.043f,0),new Vector3(.006f,.002f,.60f),dark);
        Block(cutting,"Board handle",new Vector3(0,0,.35f),new Vector3(.135f,.048f,.125f),wood);
        Disc(cutting,"Handle hanging eye",new Vector3(0,.026f,.383f),.021f,.003f,dark);
        var knife=(GameObject)PrefabUtility.InstantiatePrefab(Model("菜刀"),scene);
        knife.name="Resting kitchen knife";
        knife.transform.SetParent(cutting,false);
        knife.transform.localRotation=Quaternion.Euler(0,-26,90)*knife.transform.localRotation;
        var knifeBounds=knife.GetComponentInChildren<Renderer>().bounds;
        knife.transform.localScale*=.33f/Mathf.Max(knifeBounds.size.x,knifeBounds.size.y,knifeBounds.size.z);
        knifeBounds=knife.GetComponentInChildren<Renderer>().bounds;
        knife.transform.position+=new Vector3(work.x-.105f-knifeBounds.center.x,work.y-.009f-knifeBounds.min.y,work.z+.13f-knifeBounds.center.z);

        var stance=station.Find("Cutting stance");
        var camera=station.Find("Cutting camera");
        var food=station.Find("Ingredient display");
        stance.position=new Vector3(top.max.x+.61f,.52f,work.z);
        camera.position=work+new Vector3(1.95f,1.10f,-.93f);
        camera.rotation=Quaternion.LookRotation(work+Vector3.up*.19f-camera.position);
        food.position=work;
        var settings=new SerializedObject(board);
        settings.FindProperty("restingKnife").objectReferenceValue=knife;
        settings.ApplyModifiedPropertiesWithoutUndo();
        if(sink.position.z>=cutting.position.z || Mathf.Abs(food.position.y-work.y)>.001f)
            throw new InvalidOperationException("Prep station layout validation failed.");
        if(!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Scene save failed.");
        Debug.Log($"Prep area verified: left sink {sink.position}; right board {work}; stance {stance.position}.");
    }

    static Material Mat(string name) => AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/HarvestFarm/"+name+".mat");

    static Transform Disc(Transform parent,string title,Vector3 pos,float radius,float height,Material mat)
    {
        var obj=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        obj.name=title;
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition=pos;
        obj.transform.localScale=new Vector3(radius*2,height*.5f,radius*2);
        obj.GetComponent<Renderer>().sharedMaterial=mat;
        UnityEngine.Object.DestroyImmediate(obj.GetComponent<Collider>());
        return obj.transform;
    }

    static void Pipe(Transform parent,string title,Vector3 a,Vector3 b,float radius,Material mat)
    {
        var stem=Disc(parent,title,(a+b)*.5f,radius,Vector3.Distance(a,b),mat);
        stem.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
    }

    public static void Apply()
    {
        if(!AssetDatabase.IsValidFolder("Assets/Data")) AssetDatabase.CreateFolder("Assets","Data");
        if(!AssetDatabase.IsValidFolder("Assets/Data/Cutting")) AssetDatabase.CreateFolder("Assets/Data","Cutting");
        var ingredients=new[]{
            Ingredient("胡萝卜",0,"胡萝卜",8,.35f,.40f,.47f),
            Ingredient("番茄",8,"番茄",8,.35f,.40f,.47f),
            Ingredient("土豆",9,"土豆",7,.43f,.43f,.48f),
            Ingredient("鱼肉",3,"鱼",6,.56f,.455f,.486f),
            Ingredient("苹果",1,"苹果",8,.35f,.40f,.47f),
            Ingredient("卷心菜",10,"卷心菜",8,.35f,.40f,.47f),
            Ingredient("林地蘑菇",33,"香菇",8,.35f,.40f,.47f),
            Ingredient("野猪肉",34,"猪肉",8,.35f,.40f,.47f),
            Ingredient("野莓",43,"蓝莓",8,.35f,.40f,.47f),
            Ingredient("香草",44,"WildHerb",8,.35f,.40f,.47f),
            Ingredient("河虾",52,"虾",8,.35f,.40f,.47f),
            Ingredient("河蟹",53,"螃蟹",8,.35f,.40f,.47f)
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
        var edge=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/HarvestFarm/Warm limestone.mat");
        var water=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/HarvestFarm/Lake turquoise.mat");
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
        asset.model=index==44?Resources.Load<GameObject>("Pasture/WildHerb"):Model(file);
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
