using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class ForestFarmTerrain
{
    const string ScenePath = "Assets/Scenes/HarvestFarm.unity";

    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var forest = GameObject.Find("Connected forest valley").transform;
        var terrain = forest.GetComponentInChildren<Terrain>();
        var source = terrain.terrainData;
        var data = Object.Instantiate(source);
        data.name = "Forest Farm Terrain";
        AssetDatabase.CreateAsset(data,"Assets/Scenery/HarvestFarm/Forest Farm Terrain.asset");
        forest.position = Vector3.zero;
        forest.name = "Woodland around the farmhouse";
        terrain.terrainData = data;
        terrain.GetComponent<TerrainCollider>().terrainData = data;
        terrain.name = "Shared Terrain — Farmstead and woodland";
        Object.DestroyImmediate(forest.Find("Cascade basin and rock ledges").gameObject);
        var river = GameObject.Find("Continuous flowing channel").GetComponent<MeshFilter>();
        var ribbon = river.sharedMesh.vertices;
        var terrainOrigin = terrain.transform.position;
        const float yard = -.03f;
        int n = data.heightmapResolution;
        var heights = source.GetHeights(0,0,n,n);
        for(int iz=0;iz<n;iz++)
        for(int ix=0;ix<n;ix++)
        {
            float x=terrainOrigin.x+ix*data.size.x/(n-1);
            float z=terrainOrigin.z+iz*data.size.z/(n-1);
            float original=terrainOrigin.y+heights[iz,ix]*data.size.y;
            float clearing=Clearing(x,z);
            float y=Mathf.Lerp(yard,Mathf.Max(original,.18f),clearing);
            float lake=new Vector2((x+15)/15.5f,(z-17)/13.7f).magnitude;
            float basin=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.83f,.985f,lake));
            float channel=RiverBed(new Vector2(x,z),ribbon);
            y=Mathf.Lerp(y,-1.15f,Mathf.Max(basin,channel));
            heights[iz,ix]=(y-terrainOrigin.y)/data.size.y;
        }
        data.SetHeights(0,0,heights);

        // Keep the farm clearing grassy while retaining the outer woodland trail texture.
        int w=data.alphamapWidth,h=data.alphamapHeight;
        var splat=data.GetAlphamaps(0,0,w,h);
        for(int iz=0;iz<h;iz++)
        for(int ix=0;ix<w;ix++)
        {
            float x=terrainOrigin.x+ix*data.size.x/(w-1),z=terrainOrigin.z+iz*data.size.z/(h-1);
            float clearing=Clearing(x,z);
            splat[iz,ix,0]=Mathf.Lerp(1,splat[iz,ix,0],clearing);
            splat[iz,ix,1]*=clearing;
            splat[iz,ix,2]*=clearing;
        }
        data.SetAlphamaps(0,0,splat);
        FitWoodland(forest,source,terrain,ribbon);
        Object.DestroyImmediate(GameObject.Find("Meadow base"));
        Object.DestroyImmediate(GameObject.Find("Farm to forest trail"));
        var mountain=GameObject.Find("Continuous mountain ridge");
        if(mountain) mountain.transform.position=new Vector3(0,0,26);
        Physics.SyncTransforms();
        if(!Physics.Raycast(new Vector3(4.7f,5,-2.15f),Vector3.down,out var hit,10) ||
            hit.collider != terrain.GetComponent<TerrainCollider>())
            throw new InvalidOperationException("Farm entrance floor must be the shared terrain collider.");
        foreach(var sample in new[]{new Vector2(0,-24),new Vector2(22,8),new Vector2(-32,2),new Vector2(2,32)})
            if(!Physics.Raycast(new Vector3(sample.x,35,sample.y),Vector3.down,40))
                throw new InvalidOperationException("Woodland perimeter has no ground.");
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Scene save failed.");
        Debug.Log("One terrain supports the farmhouse and woodland perimeter.");
    }

    static float Clearing(float x,float z)
    {
        float radius=new Vector2((x+3)/34,(z-6)/29).magnitude;
        return Mathf.SmoothStep(0,1,Mathf.InverseLerp(.75f,1.28f,radius));
    }

    static float RiverBed(Vector2 position,Vector3[] ribbon)
    {
        float result=0;
        for(int i=0;i<ribbon.Length-2;i+=2)
        {
            var a=(ribbon[i]+ribbon[i+1])*.5f;
            var b=(ribbon[i+2]+ribbon[i+3])*.5f;
            var center=new Vector2(a.x,a.z);
            var direction=new Vector2(b.x-a.x,b.z-a.z);
            float t=Mathf.Clamp01(Vector2.Dot(position-center,direction)/direction.sqrMagnitude);
            float width=Vector3.Distance(ribbon[i],ribbon[i+1])*.5f;
            result=Mathf.Max(result,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(width*.64f,width*1.10f,(position-center-direction*t).magnitude)));
        }
        return result;
    }

    static void FitWoodland(Transform forest,TerrainData source,Terrain terrain,Vector3[] ribbon)
    {
        float Shift(Vector3 p)
        {
            var relative=p-terrain.transform.position;
            float u=relative.x/source.size.x,v=relative.z/source.size.z;
            return terrain.terrainData.GetInterpolatedHeight(u,v)-source.GetInterpolatedHeight(u,v);
        }
        var plants=forest.Find("Mixed woodland and meadow understory");
        var culled=new List<GameObject>();
        bool hideTree=false;
        float offset=0;
        foreach(Transform part in plants)
        {
            var p=part.position;
            bool hide=Clearing(p.x,p.z)<.18f || RiverBed(new Vector2(p.x,p.z),ribbon)>.14f ||
                new Vector2((p.x+15)/16,(p.z-17)/14).magnitude<1.04f;
            if(part.name=="Tree trunk")
            {
                hideTree=hide;
                offset=Shift(p);
            }
            bool crown=part.name=="Fir bough" || part.name=="Broadleaf crown";
            if(crown || part.name=="Tree trunk")
            {
                if(hideTree) culled.Add(part.gameObject);
                else part.position+=Vector3.up*offset;
            }
            else if(hide) culled.Add(part.gameObject);
            else part.position+=Vector3.up*Shift(p);
        }
        foreach(var obj in culled) Object.DestroyImmediate(obj);
        var breeze=plants.GetComponent<FarmBreeze>();
        breeze.foliage=Array.FindAll(breeze.foliage,t=>t);
        var cave=forest.Find("Lantern cave and mushroom clearing");
        cave.position+=Vector3.up*Shift(cave.Find("Cave floor").position);
    }
}


