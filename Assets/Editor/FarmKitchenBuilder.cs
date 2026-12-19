using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

public static class FarmKitchenBuilder
{
    const string ScenePath = "Assets/Scenes/FarmKitchen.unity";
    const string Folder = "Assets/Materials/FarmKitchen";
    static Transform root;
    static Mesh facets, tapered;
    static Material plaster, wood, oak, iron, sage, sageLight, brass, ceramic, apple, green, sunlit, flame, tile, charcoal;
    static Material[] floor;

    [MenuItem("Tools/Kitchen Story/Build Farm Kitchen")]
    public static void Build()
    {
        if (!Application.isBatchMode)
        {
            if (System.IO.File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("Build Farm Kitchen", "Replace the saved FarmKitchen scene?", "Replace", "Cancel")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        }
        var randomState = Random.state;
        try
        {
            Random.InitState(1591);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Palette();
            Shell();
            Counters();
            Hearth();
            ServiceWindow();
            Orchard();
            Lighting();
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new System.InvalidOperationException("Failed to save the farmhouse kitchen scene.");
        }
        finally { Random.state = randomState; }
    }

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static T SharedAsset<T>(string name) where T : Object => AssetDatabase.LoadAssetAtPath<T>((typeof(T)==typeof(Material) ? "Assets/Materials/HarvestFarm/" : "Assets/Models/Scenery/HarvestFarm/") + name);

    static void Palette()
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Materials", "FarmKitchen");
        facets = SharedAsset<Mesh>("Faceted stone.asset");
        tapered = SharedAsset<Mesh>("Pine bough.asset");
        plaster = SharedAsset<Material>("Lime plaster.mat");
        wood = SharedAsset<Material>("Honey oak.mat");
        oak = SharedAsset<Material>("Dark oak.mat");
        iron = SharedAsset<Material>("Iron.mat");
        ceramic = SharedAsset<Material>("Ivory.mat");
        apple = SharedAsset<Material>("Apple red.mat");
        green = SharedAsset<Material>("Orchard green.mat");
        sunlit = SharedAsset<Material>("Sunlit foliage.mat");
        tile = SharedAsset<Material>("Tile terracotta.mat");
        sage = Paint("Muted sage", "73805B");
        sageLight = Paint("Sage inset", "89936B");
        brass = Paint("Aged brass", "C59140");
        charcoal = Paint("Hearth soot", "4C362D");
        flame = Paint("Firelight", "FFAF39", .9f);
        floor = new[] { Paint("Sandstone", "B99A79"), Paint("Ochre flagstone", "C3A27F"), Paint("Taupe flagstone", "A88C77"), Paint("Pale flagstone", "C9AE90") };
    }

    static Material Paint(string title, string hex, float emission = 0)
    {
        var path = Folder + "/" + title + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(mat, path);
        }
        ColorUtility.TryParseHtmlString("#" + hex, out var color);
        mat.color = color;
        mat.SetFloat("_Glossiness", title == "Aged brass" ? .36f : .14f);
        if (emission > 0)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * emission);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void Group(string name) => root = new GameObject(name).transform;

    static GameObject Shape(string name, Material material, Vector3 pos, Vector3 scale, Mesh mesh, Vector3 rotation = default)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        Set(go, material, pos, scale, rotation);
        return go;
    }

    static GameObject Block(string name, Material material, Vector3 pos, Vector3 scale, Vector3 rotation = default, bool solid = false)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        if (!solid) Object.DestroyImmediate(go.GetComponent<Collider>());
        Set(go, material, pos, scale, rotation);
        return go;
    }

    static void Set(GameObject go, Material material, Vector3 pos, Vector3 scale, Vector3 rotation)
    {
        go.transform.SetParent(root, false);
        go.transform.SetLocalPositionAndRotation(pos, Quaternion.Euler(rotation));
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = material;
    }

    static void Beam(string name, Material material, Vector3 a, Vector3 b, float thickness)
    {
        var go = Block(name, material, (a + b) / 2, V(thickness, (a - b).magnitude, thickness));
        go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
    }

    static void Shell()
    {
        Group("01 — Masonry, openings and floor");
        Block("Floor slab", floor[2], V(0,-.15f,0), V(8.55f,.30f,7.54f), solid:true);
        for (int row=0; row<12; row++)
        for (int col=0; col<14; col++)
        {
            float x=-3.84f+col*.59f, z=-3.45f+row*.627f;
            Shape("Flagstone", floor[Random.Range(0,floor.Length)], V(x+Random.Range(-.07f,.07f),.011f,z+Random.Range(-.07f,.07f)),
                V(Random.Range(.33f,.41f),.08f,Random.Range(.34f,.43f)), facets, V(0,Random.Range(-180f,180f),0));
        }
        Block("Back lime plaster wall", plaster, V(0,1.65f,3.65f), V(8.55f,3.3f,.28f), solid:true);
        for (int side=-1; side<=1; side+=2)
        {
            Block("Entrance wall return", plaster, V(side*2.62f,1.65f,-3.65f), V(3.28f,3.3f,.28f), solid:true);
            Block("Main door jamb", oak, V(side*.98f,1.57f,-3.62f), V(.19f,3.14f,.32f));
            for (int end=-1; end<=1; end+=2)
                Block("Oak corner post", wood, V(side*4.04f,1.68f,end*3.51f), V(.24f,3.36f,.23f));
        }
        Block("Door header plaster", plaster, V(0,2.94f,-3.65f), V(2,.72f,.28f), solid:true);
        Block("Oak doorway lintel", wood, V(0,2.58f,-3.60f), V(2.23f,.23f,.33f));
        SideWall(-4.14f,-2.12f,1.02f,1.20f,2.72f);
        SideWall(4.14f,-1.52f,1.25f,1.13f,2.66f);
        Block("Entrance step",floor[1],V(0,-.07f,-3.93f),V(2.12f,.22f,.68f),solid:true);

        Group("02 — Roof and overhead beams • hide for cutaway");
        for (int side=-1; side<=1; side+=2)
        {
            Block("Sloped timber roof", oak, V(side*2.18f,4.13f,0), V(4.73f,.19f,7.95f), V(0,0,-side*21));
            Block("Terracotta roof skin", tile, V(side*2.28f,4.23f,0), V(4.83f,.14f,8.03f), V(0,0,-side*21));
            for (int i=0; i<4; i++)
                Beam("Sloping oak rafter", wood, V(0,4.88f,-3.50f+i*2.30f), V(side*4.12f,3.24f,-3.50f+i*2.30f), .18f);
            Block("Long wall plate", wood, V(side*4.0f,3.24f,0), V(.24f,.22f,7.27f));
        }
        for (int i=0;i<3;i++)
            Beam("Transverse oak tie", wood, V(-4.07f,3.42f,-2.34f+i*2.34f), V(4.07f,3.42f,-2.34f+i*2.34f), .22f);
        // Gable filler strips follow the slope on both ends, behind the outer rafters.
        for(int i=0;i<32;i++)
        {
            float x=(i-15.5f)*.26f;
            float height=1.51f-Mathf.Abs(x)*.355f;
            foreach(float z in new[]{-3.65f,3.65f})
                Block("Gable infill",plaster,V(x,3.29f+height*.5f,z),V(.264f,height,.25f));
        }
        Beam("Pendant chain", iron, V(0,3.39f,0), V(0,2.94f,0), .038f);
        Block("Lantern glass",flame,V(0,2.73f,0),V(.23f,.31f,.23f));
        Shape("Lantern cap",iron,V(0,2.94f,0),V(.20f,.14f,.20f),tapered);
        Block("Lantern base",iron,V(0,2.55f,0),V(.34f,.065f,.34f));
        foreach(int x in new[]{-1,1})
        foreach(int z in new[]{-1,1})
            Beam("Lantern cage",iron,V(x*.14f,2.56f,z*.14f),V(x*.13f,2.92f,z*.13f),.025f);
    }

    static void SideWall(float x, float near, float far, float sill, float head)
    {
        void Section(string title,float a,float b,float bottom,float top)
        {
            Block(title,plaster,V(x,(bottom+top)/2,(a+b)/2),V(.28f,top-bottom,b-a),solid:true);
        }
        Section("Solid wall towards entrance",-3.55f,near,0,3.3f);
        Section("Solid wall towards rear",far,3.55f,0,3.3f);
        Section("Plaster below window",near,far,0,sill);
        Section("Plaster above window",near,far,head,3.3f);
        foreach(float z in new[]{near,far})
            Block("Solid timber jamb",wood,V(x,(sill+head)/2,z),V(.34f,head-sill+.22f,.16f));
        Block("Timber window lintel",oak,V(x,head,(near+far)/2),V(.36f,.18f,far-near+.24f));
        Block("Deep wooden sill",wood,V(x,sill,(near+far)/2),V(.57f,.14f,far-near+.23f));
    }
    static void Cabinet(float width, int bays)
    {
        Block("Sage cabinet carcass",sage,V(0,.46f,0),V(width,.86f,.73f),solid:true);
        Block("Recessed plinth",oak,V(0,.095f,0),V(width-.11f,.12f,.62f));
        for(int i=0;i<bays;i++)
        {
            float bay=width/bays;
            float x=-width/2+bay*(i+.5f);
            Block("Framed cupboard door",sageLight,V(x,.403f,-.38f),V(bay-.044f,.56f,.065f));
            Block("Recessed sage door panel",sage,V(x,.403f,-.418f),V(bay-.17f,.42f,.018f));
            Block("Shallow drawer front",sageLight,V(x,.776f,-.39f),V(bay-.043f,.143f,.063f));
            Shape("Brass door knob",brass,V(x+bay*.28f,.565f,-.45f),V(.032f,.056f,.035f),facets);
            Shape("Brass drawer pull",brass,V(x,.774f,-.439f),V(.075f,.042f,.03f),facets);
        }
        for(int i=0;i<4;i++)
            Block("Countertop oak plank",i==0?oak:wood,V(0,.943f,-.348f+i*.224f),V(width+.15f,.13f,.224f));
    }

    static void Counters()
    {
        Group("03 — Left prep cabinet and garden casement");
        Cabinet(3.52f,4);
        Block("Chopping board",oak,V(.69f,1.026f,-.14f),V(.55f,.05f,.35f),V(0,-8,0));
        Shape("Ceramic mixing bowl",ceramic,V(-.76f,1.12f,-.07f),V(.27f,.24f,.24f),facets);
        Shape("Bowl interior",floor[3],V(-.76f,1.23f,-.07f),V(.207f,.035f,.184f),facets);
        Basket(V(-.15f,1.12f,.09f),.74f);
        var prep=root;
        prep.SetPositionAndRotation(V(-3.53f,0,-.58f),Quaternion.Euler(0,-90,0));
        Group("04 — Garden casement and potted herbs");
        for(int i=0;i<3;i++)
            Block("Window mullion",wood,V(-4.11f,1.99f,-1.95f+1.39f*i),V(.12f,1.47f,.075f));
        Block("Window transom",wood,V(-4.11f,2.12f,-.55f),V(.11f,.078f,2.92f));
        foreach(float z in new[]{-2.08f,.99f})
        {
            Beam("Open casement upright",wood,V(-3.63f,1.25f,z),V(-3.63f,2.64f,z),.075f);
            foreach(float y in new[]{1.27f,1.91f,2.63f})
                Beam("Casement glazing bar",wood,V(-4.11f,y,z),V(-3.63f,y,z),.065f);
        }
        Pot(V(-3.51f,1.17f,.84f),true);
        Pot(V(-3.61f,.25f,-2.75f),true);

        Group("05 — Back pantry and pottery shelves");
        Cabinet(3.72f,4);
        for(int shelf=0;shelf<2;shelf++)
        {
            float y=1.64f+shelf*.60f;
            Block("Floating oak shelf",wood,V(0,y,.12f),V(3.48f,.12f,.52f));
            foreach(float x in new[]{-1.30f,1.30f})
                Beam("Shelf bracket",oak,V(x,y-.27f,.32f),V(x,y-.04f,-.11f),.072f);
            for(int i=0;i<6;i++)
            {
                float x=-1.46f+i*.49f;
                var plate=Shape(shelf==0?"Stack of bowls":"Display plate",ceramic,V(x,y+(shelf==0?.151f:.24f),.06f),
                    shelf==0?V(.16f,.18f,.16f):V(.174f,.075f,.174f),facets);
                if(shelf!=0) plate.transform.Rotate(78,0,0);
            }
        }
        Basket(V(-1.24f,1.14f,.02f),.89f);
        for(int i=0;i<3;i++) Pot(V(-.46f+i*.42f,1.15f,.02f),false);
        Pot(V(1.36f,1.15f,.01f),true);
        root.position=V(-1.16f,0,3.02f);
    }

    static void Pot(Vector3 pos, bool plant)
    {
        Shape("Hand-thrown pottery",plant?tile:ceramic,pos,V(.15f,.26f,.15f),facets);
        Shape("Pottery rim",plant?oak:floor[3],pos+V(0,.1f,0),V(.137f,.053f,.137f),facets);
        if(!plant) return;
        for(int i=0;i<8;i++)
        {
            var offset=V(Random.Range(-.19f,.19f),Random.Range(.13f,.37f),Random.Range(-.17f,.17f));
            Shape("Potted leaf",i%3==0?sunlit:green,pos+offset,V(.076f,.15f,.092f),facets,V(29,i*37,0));
        }
    }

    static void Basket(Vector3 pos,float size)
    {
        Shape("Wicker basket base",oak,pos,V(.33f,.29f,.26f)*size,facets);
        for(int i=0;i<4;i++)
            Shape("Wicker coil",wood,pos+V(0,-.078f+i*.052f,0)*size,V(.29f+i*.014f,.058f,.23f+i*.012f)*size,facets);
        for(int i=0;i<9;i++)
            Shape("Harvest apples",i%4==0?brass:apple,pos+V(Random.Range(-.22f,.22f),Random.Range(.13f,.21f),Random.Range(-.17f,.17f))*size,V(.106f,.16f,.105f)*size,facets);
    }

    static void Hearth()
    {
        Group("06 — Wood-burning stove and cookware");
        const float x=2.44f, z=2.87f;
        Block("Stone hearth plinth",floor[3],V(x,.08f,z),V(2.25f,.16f,1.40f),solid:true);
        Block("Firebox back",charcoal,V(x,.45f,z+.49f),V(1.65f,.77f,.11f));
        for(int side=-1;side<=1;side+=2)
        {
            Block("Masonry firebox pier",plaster,V(x+side*.79f,.50f,z),V(.53f,.86f,1.23f),solid:true);
            Block("Upper niche wall",plaster,V(x+side*.84f,1.46f,z+.10f),V(.38f,.85f,1.03f));
        }
        Block("Stone cooktop slab",floor[3],V(x,1.026f,z-.06f),V(2.18f,.16f,1.38f));
        Block("Cooktop niche backing",floor[2],V(x,1.52f,z+.54f),V(1.66f,.89f,.14f));
        for(int i=0;i<9;i++)
        {
            float angle=i*Mathf.PI/8;
            Block("Firebox arch stone",floor[i%4],V(x+Mathf.Cos(angle)*.55f,.48f+Mathf.Sin(angle)*.37f,z-.64f),
                V(.20f,.20f,.21f),V(0,0,angle*Mathf.Rad2Deg-90));
            Block("Cooktop arch stone",plaster,V(x+Mathf.Cos(angle)*.79f,1.67f+Mathf.Sin(angle)*.41f,z-.44f),
                V(.29f,.24f,.22f),V(0,0,angle*Mathf.Rad2Deg-90));
        }
        // Stepped hood is capped above the niche so the masonry reads as one chimney.
        for(int i=0;i<7;i++)
            Block("Tapered plaster chimney hood",plaster,V(x,2.11f+i*.173f,z+.11f+i*.038f),
                V(2.05f-i*.176f,.19f,1.02f-i*.084f));
        for(int i=0;i<5;i++)
        {
            var pos=V(x-.34f+i*.17f,.24f,z-.13f+(i%2)*.075f);
            Shape("Split firewood",i%2==0?wood:oak,pos,V(.075f,.41f,.079f),facets,V(82,0,i*12));
            Shape("Faceted fire",flame,pos+V(.018f,.13f,.006f),V(.079f,.29f+(i%3)*.045f,.067f),tapered,V(0,0,8-i*4));
        }
        Shape("Cast iron cookpot",iron,V(x-.13f,1.32f,z-.20f),V(.33f,.42f,.29f),facets);
        Shape("Iron lid",iron,V(x-.13f,1.515f,z-.20f),V(.32f,.081f,.29f),facets);
        Shape("Lid finial",iron,V(x-.13f,1.573f,z-.20f),V(.048f,.070f,.048f),facets);
        Pot(V(x+.55f,1.24f,z-.24f),false);
        Beam("Wall-mounted pan rail",iron,V(3.52f,2.44f,3.47f),V(3.93f,2.44f,3.47f),.044f);
        for(int i=0;i<2;i++)
        {
            float panX=3.61f+i*.25f;
            float panY=2.13f-i*.13f;
            Beam("Hanging pan handle",iron,V(panX,2.43f,3.43f),V(panX,panY+.08f,3.43f),.034f);
            Shape("Copper pan",tile,V(panX,panY,3.41f),V(.116f,.065f,.116f),facets,V(90,0,0));
            Shape("Copper interior",brass,V(panX,panY,3.37f),V(.09f,.018f,.09f),facets,V(90,0,0));
        }
        Point("Firebox warm light",V(x,.40f,z-.42f),new Color(1,.47f,.17f),1.7f,2.5f);
    }

    static void ServiceWindow()
    {
        Group("07 — Order handover window and hinged shutter");
        const float x=4.12f, near=-1.52f, far=1.25f;
        for(int i=0;i<9;i++)
            Block("Lift-up shutter board",i%3==0?oak:wood,V(x+.48f,2.55f,near+.11f+i*.322f),
                V(1.04f,.095f,.322f),V(0,0,-17));
        foreach(float z in new[]{near+.17f,far-.17f})
        {
            Beam("Iron diagonal support",iron,V(x+.19f,1.72f,z),V(x+.93f,2.36f,z),.049f);
            Block("Shutter hinge strap",iron,V(x+.10f,2.68f,z),V(.22f,.044f,.078f));
        }
        Block("Deep handover counter",wood,V(x-.08f,1.17f,-.135f),V(.76f,.16f,3.15f),solid:true);
        Basket(V(x-.25f,1.35f,.55f),.79f);
        Pot(V(x-.27f,1.37f,-.75f),true);
        Beam("Bell hanger",iron,V(x-.1f,2.41f,near-.30f),V(x-.36f,2.41f,near-.30f),.043f);
        var bell=Shape("Brass order bell",brass,V(x-.36f,2.29f,near-.30f),V(.105f,.176f,.105f),tapered);
        bell.transform.Rotate(0,25,0);
        Beam("Bell pull",ceramic,V(x-.36f,2.24f,near-.30f),V(x-.36f,2.02f,near-.30f),.023f);
        Basket(V(3.47f,.24f,-2.58f),1.23f);
    }

    static void Orchard()
    {
        Group("08 — Orchard visible through the openings");
        Block("Exterior garden lawn",green,V(0,-.33f,0),V(37,.25f,35),solid:true);
        for(int side=-1;side<=1;side+=2)
        for(int i=0;i<6;i++)
        {
            float x=side*(6.7f+i%2*2.4f), z=-7+i*2.9f;
            Beam("Apple tree trunk",wood,V(x,-.2f,z),V(x+.16f,2.47f,z),.31f);
            for(int j=0;j<6;j++)
            {
                float a=j*Mathf.PI/3;
                var center=V(x+Mathf.Cos(a)*.72f,2.34f+(j%3)*.26f,z+Mathf.Sin(a)*.72f);
                Shape("Faceted orchard canopy",j%3==0?sunlit:green,center,V(.91f,1.46f,.87f),facets,V(0,j*43,0));
                Shape("Orchard apple",apple,center+V(Mathf.Cos(a)*.60f,-.40f,Mathf.Sin(a)*.62f),V(.108f,.18f,.108f),facets);
            }
        }
        for(int i=0;i<7;i++)
            Shape("Approach paver",floor[i%4],V((i%2-.5f)*.25f,-.177f,-4.26f-i*.45f),V(.72f,.12f,.31f),facets,V(0,i*36,0));
    }

    static void Point(string title,Vector3 pos,Color color,float intensity,float range)
    {
        var light=new GameObject(title).AddComponent<Light>();
        light.transform.SetParent(root,false);
        light.transform.position=pos;
        light.type=LightType.Point;
        light.color=color;
        light.intensity=intensity;
        light.range=range;
    }

    static Camera View(string title,Vector3 pos,Vector3 target,float fov,bool enabled)
    {
        var camera=new GameObject(title).AddComponent<Camera>();
        camera.transform.SetParent(root,false);
        camera.transform.position=pos;
        camera.transform.LookAt(target);
        camera.fieldOfView=fov;
        camera.nearClipPlane=.055f;
        camera.farClipPlane=80;
        camera.backgroundColor=new Color(.47f,.68f,.86f);
        camera.clearFlags=CameraClearFlags.SolidColor;
        camera.enabled=enabled;
        return camera;
    }

    static void Lighting()
    {
        Group("09 — Daylight and reference cameras");
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.66f,.66f,.71f);
        RenderSettings.ambientEquatorColor=new Color(.61f,.55f,.45f);
        RenderSettings.ambientGroundColor=new Color(.40f,.34f,.29f);
        var sunlight=new GameObject("Morning sun through west window").AddComponent<Light>();
        sunlight.transform.SetParent(root,false);
        sunlight.transform.rotation=Quaternion.LookRotation(V(.85f,-.45f,.25f));
        sunlight.type=LightType.Directional;
        sunlight.color=new Color(1,.88f,.68f);
        sunlight.intensity=1.35f;
        sunlight.shadows=LightShadows.Soft;
        RenderSettings.sun=sunlight;
        Point("Soft indoor bounce",V(-1.3f,2.69f,-.75f),new Color(1,.90f,.78f),1.55f,9);
        Point("Reflected window light",V(2.97f,2.51f,-1.12f),new Color(1,.93f,.82f),.81f,8);
        var main=View("Entrance view",V(-.16f,1.85f,-3.49f),V(.12f,1.48f,1.99f),67,true);
        main.tag="MainCamera";
        main.gameObject.AddComponent<AudioListener>();
        View("Reverse view",V(-3.38f,1.85f,2.37f),V(2.66f,1.60f,-1.14f),63,false);
        View("Cutaway view · hide roof group",V(-8.8f,10.5f,-10.3f),V(0,.54f,0),43,false);
        if(SceneView.lastActiveSceneView!=null) SceneView.lastActiveSceneView.AlignViewToObject(main.transform);
    }
}
