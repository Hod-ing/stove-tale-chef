using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class HarvestFarmInterior
{
    const string Farm = "Assets/Scenes/HarvestFarm.unity";

    public static void Install()
    {
        var farm = EditorSceneManager.OpenScene(Farm);
        var house = GameObject.Find("Plaster walls").transform.parent;
        var wall = house.Find("Plaster walls");
        var plaster = wall.GetComponent<Renderer>().sharedMaterial;
        var frame = house.Find("Door frame");
        var timber = frame.GetComponent<Renderer>().sharedMaterial;
        var sill = house.Find("Front sill");
        var floor = house.Find("Stone foundation");
        var overview = Camera.main;
        var origin = new GameObject("Farmhouse interior").transform;
        origin.SetParent(house, false);
        var source = EditorSceneManager.OpenScene("Assets/Scenes/FarmKitchen.unity", OpenSceneMode.Additive);
        SceneManager.SetActiveScene(farm);
        foreach(var group in source.GetRootGameObjects().Where(obj =>
            obj.name.StartsWith("03 ") || obj.name.StartsWith("05 ") || obj.name.StartsWith("06 ")))
        {
            var copy = Object.Instantiate(group, origin, false);
            copy.name = group.name;
        }
        var stones = source.GetRootGameObjects().Single(obj => obj.name.StartsWith("01 ")).transform;
        foreach (Transform stone in stones)
            if (stone.name == "Flagstone") Object.Instantiate(stone.gameObject, origin, false).name = "Kitchen flagstone";
        EditorSceneManager.CloseScene(source, true);
        origin.localPosition = new Vector3(4.4f,.49f,3.70f);
        origin.localScale = new Vector3(.89f,.81f,.66f);

        Box(house,"West plaster wall",plaster,.53f,1.92f,3.70f,.26f,3.03f,5.4f);
        Box(house,"East plaster wall",plaster,8.27f,1.92f,3.70f,.26f,3.03f,5.4f);
        Box(house,"Rear plaster wall",plaster,4.4f,1.92f,6.27f,8,3.03f,.26f);
        Box(house,"Front plaster left of entry",plaster,2.74f,1.92f,1.13f,4.68f,3.03f,.26f);
        Box(house,"Front plaster right of entry",plaster,7.55f,1.92f,1.13f,1.70f,3.03f,.26f);
        Box(house,"Plaster above entry",plaster,5.88f,3.22f,1.13f,1.60f,.43f,.26f);
        Object.DestroyImmediate(wall.gameObject);
        Object.DestroyImmediate(frame.gameObject);
        sill.localPosition = new Vector3(2.73f,.61f,1.24f);
        sill.localScale = new Vector3(4.78f,.19f,.18f);
        Box(house,"Right sill",timber,7.55f,.61f,1.24f,1.69f,.19f,.18f);
        Box(house,"Left door jamb",timber,5.08f,1.73f,1.08f,.12f,2.48f,.29f);
        Box(house,"Right door jamb",timber,6.68f,1.73f,1.08f,.12f,2.48f,.29f);
        Box(house,"Door lintel",timber,5.88f,3.00f,1.08f,1.74f,.14f,.29f);
        Collision(floor.gameObject);
        Collision(GameObject.Find("Meadow base"));
        foreach(Transform part in house)
            if(part.name == "Doorstep") Collision(part.gameObject);
        Box(house,"Low entry threshold",timber,5.88f,.52f,1.18f,1.48f,.10f,.38f);

        var pivot=new GameObject("Front door — right hinge").transform;
        pivot.SetParent(house,false);
        pivot.localPosition=new Vector3(6.615f,0,1.01f);
        foreach(var part in house.Cast<Transform>().Where(part =>
            part.name=="Door plank" || part.name=="Door knob" ||
            (part.name.StartsWith("Window") || part.name=="Golden glazing" || part.name=="Recessed window frame") &&
            Mathf.Abs(part.localPosition.x-5.86f)<.06f).ToArray())
            part.SetParent(pivot,true);
        var collider=pivot.gameObject.AddComponent<BoxCollider>();
        collider.center=new Vector3(-.73f,1.79f,0);
        collider.size=new Vector3(1.47f,2.28f,.14f);
        var body=pivot.gameObject.AddComponent<Rigidbody>();
        body.isKinematic=true;
        body.useGravity=false;
        body.interpolation=RigidbodyInterpolation.Interpolate;
        var door=pivot.gameObject.AddComponent<FarmhouseDoor>();

        var light=new GameObject("Warm kitchen fill").AddComponent<Light>();
        light.transform.SetParent(house,false);
        light.transform.localPosition=new Vector3(4.5f,2.75f,3.3f);
        light.type=LightType.Point;
        light.color=new Color(1,.85f,.66f);
        light.range=8;
        light.intensity=2.1f;
        var player=new GameObject("Farmhouse walkthrough (F, WASD, E)");
        player.transform.position=new Vector3(5.88f,.01f,-1.65f);
        var capsule=player.AddComponent<CharacterController>();
        capsule.center=new Vector3(0,.83f,0);
        capsule.height=1.66f;
        capsule.radius=.235f;
        capsule.stepOffset=.32f;
        var eyes=new GameObject("Walkthrough camera").AddComponent<Camera>();
        eyes.transform.SetParent(player.transform,false);
        eyes.transform.localPosition=new Vector3(0,1.53f,0);
        eyes.enabled=false;
        eyes.clearFlags=overview.clearFlags;
        eyes.backgroundColor=overview.backgroundColor;
        eyes.nearClipPlane=.045f;
        var walk=player.AddComponent<FarmhouseWalkthrough>();
        walk.overview=overview;
        walk.eyes=eyes;
        walk.walker=capsule;
        walk.door=door;
        Physics.SyncTransforms();
        if (!Physics.Raycast(new Vector3(5.88f,1.6f,-.35f),Vector3.forward,out var hit,2.4f) || hit.collider!=collider)
            throw new InvalidOperationException("The closed doorway must hit the moving door leaf.");
        pivot.localRotation=Quaternion.Euler(0,96,0);
        Physics.SyncTransforms();
        if (Physics.Raycast(new Vector3(5.88f,1.6f,-.35f),Vector3.forward,2.4f))
            throw new InvalidOperationException("The open doorway must be clear.");
        pivot.localRotation=Quaternion.identity;
        AddSideWindows(house);
        if(!EditorSceneManager.SaveScene(farm)) throw new InvalidOperationException("Scene save failed.");
        Debug.Log("Farmhouse installed. Closed and open doorway collision checks passed.");
    }

    public static void InstallSideWindows()
    {
        var scene = EditorSceneManager.OpenScene(Farm);
        var wall = GameObject.Find("West plaster wall");
        if (wall == null) throw new InvalidOperationException("The farmhouse side wall was not found.");
        AddSideWindows(wall.transform.parent);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Scene save failed.");
    }

    static void AddSideWindows(Transform house)
    {
        var timber = house.Find("Left door jamb").GetComponent<Renderer>().sharedMaterial;
        const string shared = "Assets/Scenery/HarvestFarm/";
        var oak = AssetDatabase.LoadAssetAtPath<Material>(shared + "Honey oak.mat");
        var iron = AssetDatabase.LoadAssetAtPath<Material>(shared + "Iron.mat");
        var brass = AssetDatabase.LoadAssetAtPath<Material>("Assets/Scenery/FarmKitchen/Aged brass.mat");
        var decorative = house.Find("Side window frames");
        if (decorative != null) Object.DestroyImmediate(decorative.gameObject);

        foreach (int side in new[] { -1, 1 })
        {
            bool order = side == 1;
            var wall = house.Find(order ? "East plaster wall" : "West plaster wall");
            var plaster = wall.GetComponent<Renderer>().sharedMaterial;
            float x = wall.localPosition.x;
            float front = wall.localPosition.z - wall.localScale.z / 2;
            float back = wall.localPosition.z + wall.localScale.z / 2;
            float bottom = wall.localPosition.y - wall.localScale.y / 2;
            float top = wall.localPosition.y + wall.localScale.y / 2;
            float near = order ? 2.62f : 2.14f;
            float far = order ? 4.88f : 4.79f;
            float sill = order ? 1.38f : 1.46f;
            const float head = 2.81f;
            var group = new GameObject(order ? "East — Order handover window" : "West — Kitchen garden casement").transform;
            group.SetParent(house, false);

            void Section(string name, float a, float b, float y0, float y1)
                => Box(group,name,plaster,x,(y0+y1)/2,(a+b)/2,.26f,y1-y0,b-a);
            Section("Front wall pier",front,near,bottom,top);
            Section("Rear wall pier",far,back,bottom,top);
            Section("Wall below opening",near,far,bottom,sill);
            Section("Wall above opening",near,far,head,top);
            Object.DestroyImmediate(wall.gameObject);

            float center = (near + far) / 2;
            foreach(float end in new[] { near, far })
                Box(group,"Timber jamb",timber,x,(sill+head)/2,end,.35f,head-sill+.13f,.14f);
            Box(group,"Timber lintel",timber,x,head,center,.36f,.16f,far-near+.22f);
            Box(group,order ? "Order handover counter" : "Window sill",oak,x,sill,center,order?.76f:.46f,.13f,far-near+.27f);

            if (order)
            {
                for(int i=0;i<8;i++)
                {
                    float boardWidth=(far-near+.18f)/8;
                    var board=Box(group,"Raised shutter plank",i%3==0?timber:oak,x+.53f,head-.10f,near-.09f+(i+.5f)*boardWidth,1.08f,.092f,boardWidth);
                    board.transform.localRotation=Quaternion.Euler(0,0,-12);
                }
                foreach(float end in new[]{near+.12f,far-.12f})
                {
                    var a=new Vector3(x+.19f,head-.70f,end);
                    var b=new Vector3(x+.92f,head-.20f,end);
                    var mid=(a+b)/2;
                    var brace=Box(group,"Shutter support",iron,mid.x,mid.y,mid.z,.052f,(a-b).magnitude,.052f);
                    brace.transform.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
                }
                Box(group,"Bell bracket",iron,x+.24f,2.31f,near-.32f,.34f,.055f,.07f);
                var bell=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                bell.name="Brass order bell";
                bell.transform.SetParent(group,false);
                bell.transform.localPosition=new Vector3(x+.39f,2.19f,near-.32f);
                bell.transform.localScale=new Vector3(.145f,.092f,.145f);
                bell.GetComponent<Renderer>().sharedMaterial=brass;
                Box(group,"Bell pull",oak,x+.39f,2.02f,near-.32f,.025f,.22f,.025f);
            }
            else
            {
                Box(group,"Center mullion",oak,x,(sill+head)/2,center,.096f,head-sill,.075f);
                Box(group,"Window transom",oak,x,2.13f,center,.085f,.063f,far-near);
            }
            Physics.SyncTransforms();
            if (Physics.Raycast(new Vector3(x+side*1.1f,2.38f,center+.32f),Vector3.left*side,2.2f))
                throw new InvalidOperationException("The side window opening is obstructed.");
        }
        Debug.Log("Both side window openings passed their collider checks.");
    }

    static void Collision(GameObject obj)
    {
        if (!obj.TryGetComponent<Collider>(out _)) obj.AddComponent<BoxCollider>();
    }

    static GameObject Box(Transform parent,string title,Material mat,float x,float y,float z,float width,float height,float depth)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name=title;
        go.transform.SetParent(parent,false);
        go.transform.localPosition=new Vector3(x,y,z);
        go.transform.localScale=new Vector3(width,height,depth);
        go.GetComponent<Renderer>().sharedMaterial=mat;
        return go;
    }
}
