using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class HarvestLandscapeUpdate
{
    static Material Existing(string name) => AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/HarvestFarm/" + name + ".mat");

    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/HarvestFarm.unity");
        var roots = scene.GetRootGameObjects();
        var oldBridge = roots.Single(r => r.name == "Arched timber footbridge");
        var hills = roots.Single(r => r.name == "Hills, pines and waterfall").transform;
        var shore = roots.Single(r => r.name == "Meadow and lakeshore").transform;
        var lake = shore.Find("Lake").GetComponent<Renderer>();
        lake.sharedMaterial = Water("Running lake", new Color(.21f,.55f,.64f), new Vector4(0,0,-1,.65f));
        var current = Water("Falling water", new Color(.38f,.72f,.78f), new Vector4(0,-1,0,2.0f));
        foreach (Transform piece in hills)
            if (piece.name == "Waterfall") piece.GetComponent<Renderer>().sharedMaterial = current;
        foreach (var piece in shore.Cast<Transform>().Where(t => t.name == "Ripples").ToArray())
            Object.DestroyImmediate(piece.gameObject);

        Object.DestroyImmediate(oldBridge);
        Dock(lake.bounds);
        foreach (var piece in hills.Cast<Transform>().Where(t => t.name == "Distant mountain").ToArray())
            Object.DestroyImmediate(piece.gameObject);
        Mountain(hills);

        var trees = roots.Where(r => r && (r.name == "Orchard" || r.name.StartsWith("Hills,"))).SelectMany(r => r.GetComponentsInChildren<Transform>());
        var meadow = roots.Single(r => r && r.name == "Wildflowers and meadow tufts").GetComponentsInChildren<Transform>();
        var crops = roots.Single(r => r && r.name == "Raised vegetable beds").GetComponentsInChildren<Transform>();
        var wind = new GameObject("Meadow and orchard breeze").AddComponent<FarmBreeze>();
        wind.foliage = trees.Concat(meadow).Concat(crops).Where(t =>
            t.name == "Canopy" || t.name == "Fir tier" || t.name == "Branch" ||
            t.name == "Grass tuft" || t.name == "Flower stem" || t.name.Contains("foliage") ||
            t.name.Contains("leaf") || t.name == "Carrot top" || t.name == "Apple stem" || t.name == "Apple").ToArray();
        wind.flowers = meadow.Where(t => t.name == "Daisy petal" || t.name == "Daisy center").ToArray();
        if (wind.foliage.Length == 0 || wind.flowers.Length == 0) throw new InvalidOperationException("Missing vegetation.");
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Scene save failed.");
        Debug.Log($"Landscape saved with {wind.foliage.Length} moving plants and {wind.flowers.Length} flower pieces.");
    }

    static Material Water(string name, Color color, Vector4 flow)
    {
        var shader = Shader.Find("Kitchen Story/Flowing Water");
        if (!shader || !shader.isSupported) throw new InvalidOperationException("Water shader is unavailable.");
        var mat = new Material(shader);
        mat.color = color;
        mat.SetVector("_Flow", flow);
        AssetDatabase.CreateAsset(mat, "Assets/Materials/HarvestFarm/" + name + ".mat");
        return mat;
    }

    static void Block(Transform parent,string title,Material material,Vector3 p,Vector3 size,bool solid=false)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name=title;
        go.transform.SetParent(parent,false);
        go.transform.localPosition=p;
        go.transform.localScale=size;
        go.GetComponent<Renderer>().sharedMaterial=material;
        if(!solid) Object.DestroyImmediate(go.GetComponent<Collider>());
    }

    static void Dock(Bounds lake)
    {
        var dock=new GameObject("Lakeshore landing and fishing pier").transform;
        // Approach from the near bank, with the deck ending over the shallows.
        float z=lake.min.z-.60f;
        float x=lake.center.x+1.7f;
        var wood=Existing("Honey oak");
        var dark=Existing("Dark oak");
        var sand=Existing("Dusty path");
        for(int i=0;i<13;i++)
            Block(dock,"Deck plank",i%4==0?dark:wood,new Vector3(x,.25f,z+i*.25f),new Vector3(2.4f,.15f,.247f),true);
        for(int i=0;i<3;i++)
            Block(dock,"Shore approach step",sand,new Vector3(x,.015f+i*.048f,z-.83f+i*.24f),new Vector3(2.28f,.10f+i*.10f,.29f),true);
        foreach(int sign in new[]{-1,1})
        {
            float side=x+sign*1.13f;
            for(int i=0;i<4;i++)
                Block(dock,"Pier pile",dark,new Vector3(side,.31f,z+.20f+i*.89f),new Vector3(.18f,1.30f,.18f));
            Block(dock,"Side handrail",wood,new Vector3(side,.76f,z+1.54f),new Vector3(.135f,.12f,2.85f),true);
        }
        for(int i=0;i<12;i++)
        {
            var p=Vector3.Lerp(new Vector3(-8.4f,.017f,3.9f),new Vector3(x,.017f,z-1.04f),i/11f);
            var rock=new GameObject("Footpath stepping stone",typeof(MeshFilter),typeof(MeshRenderer));
            rock.transform.SetParent(dock,false);
            rock.transform.position=p;
            rock.transform.localScale=new Vector3(.54f,.06f,.36f);
            rock.GetComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Models/Scenery/HarvestFarm/Faceted stone.asset");
            rock.GetComponent<MeshRenderer>().sharedMaterial=Existing("Warm limestone");
        }
    }

    static void Mountain(Transform parent)
    {
        const int width=90, depth=30;
        var vertices=new Vector3[(width+1)*(depth+1)];
        var indices=new List<int>[] {new List<int>(),new List<int>(),new List<int>(),new List<int>()};
        for(int j=0;j<=depth;j++)
        for(int i=0;i<=width;i++)
        {
            float x=-67+i*1.5f, z=31+j*1.39f;
            float front=34+3*Mathf.Sin(x*.104f);
            float ridge=49+5*Mathf.Sin(x*.103f)+2*Mathf.Sin(x*.26f);
            float summit=10+7*Mathf.PerlinNoise(x*.035f+8,6)+8*Mathf.Pow(.5f+.5f*Mathf.Sin(x*.125f+.5f),3);
            float slope=z<ridge?Mathf.InverseLerp(front,ridge,z):Mathf.InverseLerp(73,ridge,z);
            float noise=(Mathf.PerlinNoise(x*.21f+18,z*.16f)-.5f)*3.4f;
            float y=-.28f+Mathf.Max(0,slope)*(summit+noise);
            vertices[j*(width+1)+i]=new Vector3(x,y,z);
        }
        for(int j=0;j<depth;j++)
        for(int i=0;i<width;i++)
        {
            int a=j*(width+1)+i,b=a+1,c=a+width+1,d=c+1;
            Add(a,c,b);
            Add(b,c,d);
        }
        void Add(int a,int b,int c)
        {
            var p=(vertices[a]+vertices[b]+vertices[c])/3;
            var normal=Vector3.Cross(vertices[b]-vertices[a],vertices[c]-vertices[a]).normalized;
            float band=Mathf.PerlinNoise(p.x*.095f+2,p.y*.23f);
            int material=normal.y < .53f && p.y>2.8f ? (band>.53f?2:3) : (band>.50f?0:1);
            indices[material].AddRange(new[]{a,b,c});
        }
        var mesh=new Mesh {name="Eroded ridge terrain",vertices=vertices,subMeshCount=4};
        for(int i=0;i<4;i++) mesh.SetTriangles(indices[i],i);
        mesh.RecalculateNormals();
        AssetDatabase.CreateAsset(mesh,"Assets/Models/Scenery/HarvestFarm/Eroded ridge terrain.asset");
        var terrain=new GameObject("Continuous mountain ridge",typeof(MeshFilter),typeof(MeshRenderer));
        terrain.transform.SetParent(parent,false);
        terrain.GetComponent<MeshFilter>().sharedMesh=mesh;
        terrain.GetComponent<MeshRenderer>().sharedMaterials=new[]{Existing("Meadow moss"),Existing("Fir green"),Existing("Warm limestone"),Existing("Rose granite")};
    }
}

