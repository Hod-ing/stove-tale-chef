using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

public static class ForestValleyBuilder
{
    const string Folder = "Assets/Scenery/ForestValley";
    static Transform group;
    static Mesh rock, fir;
    static Material grass, leaf, gold, wood, stone, dark, water, foam, amber;
    static readonly Vector2[] Trail = {
        new Vector2(2,-34),new Vector2(1,-19),new Vector2(3,-5),new Vector2(10,5),
        new Vector2(25,8),new Vector2(21,23),new Vector2(5,31),new Vector2(-25,32),
        new Vector2(-36,19),new Vector2(-34,4),new Vector2(-23,-10),new Vector2(1,-19)
    };

    public static void Build()
    {
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        if(!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Scenery","ForestValley");
        rock=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Models/Scenery/HarvestFarm/Faceted stone.asset");
        fir=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Models/Scenery/HarvestFarm/Pine bough.asset");
        grass=Mat("Meadow moss"); leaf=Mat("Orchard green"); gold=Mat("Sunlit foliage");
        wood=Mat("Honey oak"); stone=Mat("Warm limestone"); dark=Mat("Dark oak");
        water=Mat("Running lake"); foam=Mat("Water glints"); amber=Mat("Amber window");
        var previous=Random.state;
        try
        {
            Random.InitState(424);
            Ground();
            Waterfall();
            Cave();
            Plants();
            LightScene();
            AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(scene,"Assets/Scenes/ForestValley.unity"))
                throw new InvalidOperationException("Forest scene could not be saved.");
        }
        finally { Random.state=previous; }
    }

    static Material Mat(string name)=>AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/HarvestFarm/"+name+".mat");
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    static void Group(string name)=>group=new GameObject(name).transform;
    static float R(float a,float b)=>Random.Range(a,b);
    static float PathDistance(float x,float z)
    {
        var p=new Vector2(x,z);
        float best=200;
        for(int i=1;i<Trail.Length;i++)
        {
            Vector2 a=Trail[i-1], delta=Trail[i]-a;
            best=Mathf.Min(best,(p-a-delta*Mathf.Clamp01(Vector2.Dot(p-a,delta)/delta.sqrMagnitude)).magnitude);
        }
        return best;
    }

    static float Pond(float x,float z)=>new Vector2((x+15)/14,(z-12)/17).magnitude;
    static float Height(float x,float z)
    {
        float pond=Pond(x,z);
        float meadow=.65f+Mathf.PerlinNoise(x*.052f+11,z*.054f+8)*1.6f;
        float basin=Mathf.SmoothStep(-1.35f,meadow,Mathf.InverseLerp(.76f,1.13f,pond));
        float rim=Mathf.SmoothStep(0,1,Mathf.InverseLerp(24,44,Mathf.Abs(x))) *
            (4+8*Mathf.PerlinNoise(x*.06f+6,z*.08f+5));
        float ridge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(29,39,z)) *
            (7+12*Mathf.PerlinNoise(x*.055f+8,z*.081f+4));
        float knoll=2.5f*Mathf.Exp(-((x-24)*(x-24)+(z-13)*(z-13))/95);
        return basin+rim+ridge+knoll;
    }

    static TerrainLayer Layer(string name, Color color)
    {
        var tex=new Texture2D(8,8,TextureFormat.RGB24,true);
        for(int y=0;y<8;y++) for(int x=0;x<8;x++)
            tex.SetPixel(x,y,color*Mathf.Lerp(.91f,1.07f,Mathf.PerlinNoise(x*.42f+3,y*.44f+7)));
        tex.Apply();
        AssetDatabase.CreateAsset(tex,"Assets/Textures/ForestValley"+"/"+name+" color.asset");
        var layer=new TerrainLayer { diffuseTexture=tex,tileSize=new Vector2(5,5) };
        AssetDatabase.CreateAsset(layer,Folder+"/"+name+".terrainlayer");
        return layer;
    }

    static void Ground()
    {
        const int resolution=257, alpha=256;
        var data=new TerrainData {heightmapResolution=resolution,alphamapResolution=alpha,size=V(128,34,112)};
        data.terrainLayers=new[]{Layer("Moss",new Color(.49f,.59f,.28f)),Layer("Warm trail",new Color(.72f,.51f,.30f)),
            Layer("Rock and mud",new Color(.47f,.40f,.32f))};
        var heights=new float[resolution,resolution];
        for(int z=0;z<resolution;z++) for(int x=0;x<resolution;x++)
            heights[z,x]=(Height(x*128f/256-64,z*112f/256-48)+2)/34;
        data.SetHeights(0,0,heights);
        var colors=new float[alpha,alpha,3];
        for(int z=0;z<alpha;z++) for(int x=0;x<alpha;x++)
        {
            float wx=x*128f/255-64,wz=z*112f/255-48;
            float trail=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.12f,2.25f,PathDistance(wx,wz)+Mathf.PerlinNoise(wx*.39f,wz*.42f)*.48f));
            float slope=Mathf.InverseLerp(23,47,data.GetSteepness(x/255f,z/255f));
            float exposed=Mathf.Max(slope,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.91f,1.10f,Pond(wx,wz))));
            colors[z,x,1]=trail;
            colors[z,x,2]=exposed*(1-trail);
            colors[z,x,0]=(1-trail)*(1-exposed);
        }
        data.SetAlphamaps(0,0,colors);
        AssetDatabase.CreateAsset(data,Folder+"/Forest Terrain.asset");
        var terrain=Terrain.CreateTerrainGameObject(data);
        terrain.name="Forest Valley Terrain • 128 × 112 m";
        terrain.transform.position=V(-64,-2,-48);
    }

    static GameObject Shape(string name,Material mat,Vector3 p,Vector3 size,Mesh mesh=null)
    {
        var go=new GameObject(name,typeof(MeshRenderer),typeof(MeshFilter));
        go.transform.SetParent(group,false);
        go.transform.localPosition=p;
        go.transform.localScale=size;
        go.transform.localRotation=Quaternion.Euler(0,R(0,360),0);
        go.GetComponent<MeshRenderer>().sharedMaterial=mat;
        go.GetComponent<MeshFilter>().sharedMesh=mesh?mesh:rock;
        return go;
    }

    static GameObject Box(string name,Material mat,Vector3 p,Vector3 size,bool solid=false)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name=name;
        go.transform.SetParent(group,false);
        go.transform.localPosition=p;
        go.transform.localScale=size;
        go.GetComponent<Renderer>().sharedMaterial=mat;
        if(!solid) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static void Waterfall()
    {
        Group("Cascade basin and rock ledges");
        var pond=Shape("Flowing pool",water,V(-15,.25f,12),V(14,.08f,17));
        pond.transform.localRotation=Quaternion.identity;
        for(int i=0;i<20;i++)
        {
            float x=-36+i*2.24f;
            float top=7.1f+R(-.8f,2.5f);
            Shape("Cliff column",i%4==0?dark:stone,V(x,top*.41f,30+R(-.5f,1.8f)),V(R(1.1f,2.9f),top,R(2,4)));
        }
        for(int i=0;i<11;i++)
        {
            float x=-17.9f+i*.51f,h=R(6.8f,7.55f);
            var strip=Box("Descending water",Mat("Falling water"),V(x,h*.5f,27.7f+R(-.14f,.12f)),V(.58f,h,.23f));
            strip.transform.localRotation=Quaternion.Euler(7,0,R(-2,2));
            Shape("Splash foam",foam,V(x,.34f,26.8f+R(-.7f,.35f)),V(R(.42f,.68f),R(.14f,.42f),R(.44f,1.0f)));
        }
        for(int i=0;i<38;i++)
        {
            float a=i*Mathf.PI*2/38;
            float x=-15+Mathf.Cos(a)*14.5f,z=12+Mathf.Sin(a)*17;
            Shape("Bank boulder",stone,V(x,Height(x,z)+.04f,z),V(R(.32f,1.12f),R(.5f,1.65f),R(.35f,1.12f)));
        }
    }

    static void Cave()
    {
        Group("Lantern cave and mushroom clearing");
        float x=29,z=9,y=Height(x,z);
        Box("Cave floor",stone,V(x,y-.04f,z+.6f),V(4.5f,.22f,5.1f),true);
        Box("Deep shaded rock",dark,V(x,y+1.23f,z+2.95f),V(4.4f,2.6f,.35f),true);
        for(int side=-1;side<=1;side+=2)
        {
            Box("Solid cave side",stone,V(x+side*1.89f,y+1.2f,z+.7f),V(.84f,2.6f,4.5f),true);
            Shape("Entrance rock shoulder",stone,V(x+side*1.93f,y+1.17f,z-1.7f),V(1.13f,3.15f,1.4f));
            Box("Lantern glass",amber,V(x+side*1.53f,y+1.67f,z-2.24f),V(.21f,.31f,.19f));
            Box("Iron lantern lid",dark,V(x+side*1.53f,y+1.86f,z-2.24f),V(.31f,.07f,.28f));
            var light=new GameObject("Cave lantern light").AddComponent<Light>();
            light.transform.SetParent(group,false);
            light.transform.position=V(x+side*1.43f,y+1.66f,z-2.43f);
            light.color=new Color(1,.57f,.23f);
            light.range=5;
            light.intensity=1.55f;
        }
        Shape("Rock overhang",stone,V(x,y+2.72f,z+.34f),V(3.2f,1.75f,3.42f));
        for(int i=0;i<16;i++)
        {
            float mx=x+R(-5,3),mz=z+R(-7,-3),my=Height(mx,mz);
            Shape("Mushroom stalk",Mat("Ivory"),V(mx,my+.18f,mz),V(.07f,.32f,.07f));
            Shape("Mushroom cap",Mat("Tile terracotta"),V(mx,my+.39f,mz),V(.21f,.20f,.20f));
        }
    }

    static void Plants()
    {
        Group("Mixed woodland and meadow understory");
        for(int i=0;i<480;i++)
        {
            float x=R(-57,56),z=R(-37,56);
            if(Pond(x,z)<1.13f || PathDistance(x,z)<2.9f || Vector2.Distance(new Vector2(x,z),new Vector2(29,9))<5.4f) continue;
            float y=Height(x,z),s=R(.60f,1.64f);
            Box("Tree trunk",wood,V(x,y+1.3f*s,z),V(.37f*s,2.7f*s,.40f*s),true);
            if(i%3==0)
            {
                for(int tier=0;tier<4;tier++)
                    Shape("Fir bough",tier%2==0?grass:leaf,V(x,y+(1.75f+tier*.83f)*s,z),V((1.40f-tier*.24f)*s,1.54f*s,(1.4f-tier*.24f)*s),fir);
            }
            else
            {
                for(int l=0;l<6;l++)
                {
                    float a=l*2.4f;
                    Shape("Broadleaf crown",l%3==0?gold:leaf,V(x+Mathf.Cos(a)*.9f*s,y+R(2.25f,3.7f)*s,z+Mathf.Sin(a)*.9f*s),V(1.03f*s,1.72f*s,1.08f*s));
                }
            }
        }
        for(int i=0;i<670;i++)
        {
            float x=R(-45,43),z=R(-30,39);
            if(Pond(x,z)<1 || PathDistance(x,z)<1.86f) continue;
            float y=Height(x,z);
            Shape(i%6==0?"Moss rock":"Trail grass",i%6==0?stone:i%3==0?gold:grass,V(x,y+.10f,z),
                i%6==0?V(.49f,.38f,.41f):V(.15f,R(.18f,.37f),.12f),i%6==0?rock:fir);
        }
        var foliage=Array.FindAll(group.GetComponentsInChildren<Transform>(), t=>t.name=="Broadleaf crown" || t.name=="Fir bough" || t.name=="Trail grass");
        var breeze=group.gameObject.AddComponent<FarmBreeze>();
        breeze.foliage=foliage;
        breeze.flowers=Array.Empty<Transform>();
    }

    static void LightScene()
    {
        Group("Forest sun and overlook camera");
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.64f,.72f,.79f);
        RenderSettings.ambientEquatorColor=new Color(.55f,.59f,.39f);
        RenderSettings.ambientGroundColor=new Color(.39f,.33f,.25f);
        RenderSettings.fog=true;
        RenderSettings.fogColor=new Color(.64f,.73f,.70f);
        RenderSettings.fogMode=FogMode.Linear;
        RenderSettings.fogStartDistance=28;
        RenderSettings.fogEndDistance=115;
        var sun=new GameObject("Warm forest sun").AddComponent<Light>();
        sun.type=LightType.Directional;
        sun.transform.rotation=Quaternion.Euler(42,-36,0);
        sun.color=new Color(1,.87f,.67f);
        sun.intensity=1.27f;
        sun.shadows=LightShadows.Soft;
        RenderSettings.sun=sun;
        var camera=new GameObject("Forest valley preview").AddComponent<Camera>();
        camera.tag="MainCamera";
        camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=new Color(.43f,.67f,.85f);
        camera.transform.position=V(5,6,-18);
        camera.transform.LookAt(V(1,3.5f,16));
        camera.fieldOfView=60;
        camera.gameObject.AddComponent<AudioListener>();
    }
}

