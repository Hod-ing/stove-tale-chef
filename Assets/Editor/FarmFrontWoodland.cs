using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Random = UnityEngine.Random;

public static class FarmFrontWoodland
{
    const string Farm = "Assets/Scenes/HarvestFarm.unity";
    const string AssetsPath = "Assets/Scenery/HarvestFarm/";

    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene(Farm);
        var terrain = UnityEngine.Object.FindObjectOfType<Terrain>();
        var original = terrain.terrainData;
        var origin = terrain.transform.position;
        const float extension = 40;
        var expandedOrigin = origin - Vector3.forward * extension;
        var size = original.size + Vector3.forward * extension;
        const int samples = 513, paint = 512;
        var expanded = new TerrainData
        {
            heightmapResolution = samples,
            alphamapResolution = paint,
            size = size,
            terrainLayers = original.terrainLayers
        };

        float Ground(float worldX, float worldZ)
        {
            float u = Mathf.InverseLerp(origin.x,origin.x+size.x,worldX);
            float v = Mathf.InverseLerp(origin.z,origin.z+original.size.z,worldZ);
            float baseY = original.GetInterpolatedHeight(u,v);
            float weight = Mathf.SmoothStep(0,1,Mathf.InverseLerp(-22,-57,worldZ));
            float waves = Mathf.PerlinNoise(worldX*.063f+8,worldZ*.061f+12)*4.8f;
            float corridor = Mathf.SmoothStep(.42f,1,Mathf.InverseLerp(2,11,Mathf.Abs(worldX-PathCenter(worldZ))));
            return baseY + weight * waves * corridor;
        }

        var heights = new float[samples,samples];
        for(int z=0;z<samples;z++)
        for(int x=0;x<samples;x++)
            heights[z,x] = Ground(expandedOrigin.x+x*size.x/(samples-1),expandedOrigin.z+z*size.z/(samples-1))/size.y;
        expanded.SetHeights(0,0,heights);

        var oldPaint = original.GetAlphamaps(0,0,original.alphamapWidth,original.alphamapHeight);
        int layers = expanded.terrainLayers.Length;
        var colors = new float[paint,paint,layers];
        for(int z=0;z<paint;z++)
        for(int x=0;x<paint;x++)
        {
            float wz=expandedOrigin.z+z*size.z/(paint-1);
            float wx=expandedOrigin.x+x*size.x/(paint-1);
            int oldX=Mathf.RoundToInt(x*(original.alphamapWidth-1f)/(paint-1));
            int oldZ=Mathf.RoundToInt(Mathf.InverseLerp(origin.z,origin.z+original.size.z,wz)*(original.alphamapHeight-1));
            float road=(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.05f,2.35f,Mathf.Abs(wx-PathCenter(wz))))) *
                Mathf.SmoothStep(0,1,Mathf.InverseLerp(-14,-27,wz));
            float fresh=wz<origin.z?1f:0f;
            for(int layer=0;layer<layers;layer++)
            {
                float pasture=Mathf.Lerp(oldPaint[oldZ,oldX,layer],layer==0?1:0,fresh);
                colors[z,x,layer]=Mathf.Lerp(pasture,layer==1?1:0,road);
            }
        }
        expanded.SetAlphamaps(0,0,colors);
        AssetDatabase.CreateAsset(expanded,AssetsPath+"Expanded Farm Terrain.asset");
        terrain.transform.position=expandedOrigin;
        terrain.terrainData=expanded;
        terrain.GetComponent<TerrainCollider>().terrainData=expanded;

        var existing=GameObject.Find("Mixed woodland and meadow understory").transform;
        float treeShift=0;
        foreach(Transform part in existing)
        {
            var p=part.position;
            float delta=terrain.SampleHeight(p)-original.GetInterpolatedHeight(
                Mathf.InverseLerp(origin.x,origin.x+original.size.x,p.x),
                Mathf.InverseLerp(origin.z,origin.z+original.size.z,p.z));
            if(part.name=="Tree trunk") treeShift=delta;
            bool crown=part.name=="Broadleaf crown" || part.name=="Fir bough";
            part.position+=Vector3.up*(crown?treeShift:delta);
        }
        AddWoodland(terrain);

        Physics.SyncTransforms();
        foreach(float z in new[]{-25,-46,-60,-78})
        {
            var point=new Vector3(PathCenter(z),30,z);
            if(!terrain.GetComponent<TerrainCollider>().Raycast(new Ray(point,Vector3.down),out _,40))
                throw new InvalidOperationException("Woodland trail is missing terrain.");
        }
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Scene could not be saved.");
        Debug.Log("Front woodland expanded. Terrain collider covers the approach and extended trail.");
    }

    static float PathCenter(float z) => 2f + Mathf.Sin((z+18)*.084f)*5f;

    static void AddWoodland(Terrain terrain)
    {
        var root=new GameObject("Southern woodland and rolling trail");
        var foliage=new List<Transform>();
        var faceted=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Models/Scenery/HarvestFarm/Faceted stone.asset");
        var pine=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Models/Scenery/HarvestFarm/Pine bough.asset");
        Material Material(string key)=>AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/HarvestFarm/"+key+".mat");
        var timber=Material("Honey oak");
        var leaf=Material("Orchard green");
        var gold=Material("Sunlit foliage");
        var fir=Material("Fir green");
        var rock=Material("Warm limestone");
        Transform Form(string name,Mesh mesh,Material material,Vector3 p,Vector3 size)
        {
            var obj=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            obj.transform.SetParent(root.transform,false);
            obj.transform.SetPositionAndRotation(p,Quaternion.Euler(0,Random.Range(0f,360f),0));
            obj.transform.localScale=size;
            obj.GetComponent<MeshFilter>().sharedMesh=mesh;
            obj.GetComponent<MeshRenderer>().sharedMaterial=material;
            return obj.transform;
        }

        var state=Random.state;
        Random.InitState(1964);
        try
        {
            for(int row=0;row<8;row++)
            for(int col=0;col<19;col++)
            {
                float x=-54+col*6+Random.Range(-2f,2f);
                float z=-45-row*5.5f+Random.Range(-1.8f,1.8f);
                float distance=Mathf.Abs(x-PathCenter(z));
                if(distance<5.4f || (row%3==1 && distance<11f)) continue;
                var p=new Vector3(x,0,z);
                p.y=terrain.SampleHeight(p)+terrain.transform.position.y;
                float s=Random.Range(.75f,1.42f);
                var trunk=Form("Tree trunk",faceted,timber,p+Vector3.up*1.28f*s,new Vector3(.26f,2.8f,.27f)*s);
                var collider=trunk.gameObject.AddComponent<BoxCollider>();
                collider.size=new Vector3(1.25f,.94f,1.25f);
                bool conifer=(row+col)%3!=0;
                for(int tier=0;tier<4;tier++)
                {
                    float a=tier*2.4f;
                    var offset=conifer?new Vector3(0,1.65f+tier*.72f,0):
                        new Vector3(Mathf.Cos(a)*.68f,2.45f+tier*.23f,Mathf.Sin(a)*.68f);
                    float radius=conifer?1.38f-tier*.24f:1.02f;
                    foliage.Add(Form(conifer?"Fir bough":"Broadleaf crown",conifer?pine:faceted,
                        conifer?fir:tier%3==0?gold:leaf,p+offset*s,new Vector3(radius,1.54f,radius)*s));
                }
            }
            for(int i=0;i<220;i++)
            {
                float z=Random.Range(-83,-42),x=Random.Range(-49,49);
                if(Mathf.Abs(x-PathCenter(z))<2.4f) continue;
                var p=new Vector3(x,0,z);
                p.y=terrain.SampleHeight(p)+terrain.transform.position.y+.085f;
                bool boulder=i%9==0;
                var form=Form(boulder?"Woodland stone":"Woodland grass",boulder?faceted:pine,
                    boulder?rock:i%3==0?gold:leaf,p,boulder?new Vector3(.55f,.41f,.45f):new Vector3(.14f,.25f,.13f));
                if(!boulder) foliage.Add(form);
            }
        }
        finally { Random.state=state; }
        var breeze=root.AddComponent<FarmBreeze>();
        breeze.foliage=foliage.ToArray();
        breeze.flowers=Array.Empty<Transform>();
    }
}
