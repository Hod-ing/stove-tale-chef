using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class FarmForestMerge
{
    const string Farm = "Assets/Scenes/HarvestFarm.unity";
    static readonly Vector3 ForestOffset = new Vector3(3,0,94.5f);
    static readonly Vector2[] RiverCourse = {
        new Vector2(-8,20),new Vector2(-2.6f,23),new Vector2(-1.9f,29),
        new Vector2(-9,34),new Vector2(-18,36),new Vector2(-26,40),
        new Vector2(-34,40),new Vector2(-43,36)
    };

    public static void Apply()
    {
        var farm = EditorSceneManager.OpenScene(Farm);
        if (GameObject.Find("Connected forest valley")) throw new InvalidOperationException("Forest is already present.");
        var forest = EditorSceneManager.OpenScene("Assets/Scenes/ForestValley.unity",OpenSceneMode.Additive);
        SceneManager.SetActiveScene(farm);
        var merged = new GameObject("Connected forest valley").transform;
        foreach (var root in forest.GetRootGameObjects())
        {
            if (root.GetComponentInChildren<Camera>(true)) continue;
            var copy=UnityEngine.Object.Instantiate(root,merged,false);
            copy.name=root.name;
        }
        EditorSceneManager.CloseScene(forest,true);
        merged.position=ForestOffset;
        var terrain=merged.GetComponentInChildren<Terrain>();
        var ridge=GameObject.Find("Continuous mountain ridge");
        ridge.transform.position+=Vector3.forward*123;
        var camera=Camera.main;
        camera.farClipPlane=Mathf.Max(camera.farClipPlane,220);
        var walker=UnityEngine.Object.FindObjectOfType<FarmhouseWalkthrough>();
        walker.eyes.farClipPlane=Mathf.Max(walker.eyes.farClipPlane,200);
        MakeConnection(terrain);
        MakeRiver();
        Physics.SyncTransforms();
        for(int z=40;z<73;z++)
            if(!Physics.Raycast(new Vector3(5,21,z),Vector3.down,30))
                throw new InvalidOperationException("Missing ground collider at z="+z);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(farm)) throw new InvalidOperationException("Scene save failed.");
        Debug.Log("Combined farm scene saved. Verified ground along the forest entrance.");
    }

    static Material Mat(string name)=>AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/HarvestFarm/"+name+".mat");

    static void MakeConnection(Terrain terrain)
    {
        var root=new GameObject("Farm to forest trail").transform;
        float edge=terrain.transform.position.z;
        const int across=84;
        const int rows=15;
        var vertices=new Vector3[(across+1)*(rows+1)];
        var meadow=new List<int>();
        var trail=new List<int>();
        for(int j=0;j<=rows;j++)
        for(int i=0;i<=across;i++)
        {
            float x=-41.5f+i*83f/across;
            float t=j/(float)rows,z=Mathf.Lerp(39,edge,t);
            float y=Mathf.SmoothStep(-.023f,terrain.SampleHeight(new Vector3(x,0,edge))+terrain.transform.position.y,t);
            vertices[j*(across+1)+i]=new Vector3(x,y,z);
            if(i==across || j==rows) continue;
            int a=j*(across+1)+i,b=a+1,c=a+across+1,d=c+1;
            (Mathf.Abs(x-5.5f)<1.5f?trail:meadow).AddRange(new[]{a,c,b,b,c,d});
        }
        Surface(root,"Graded hillside connector",vertices,new[]{meadow,trail},new[]{Mat("Meadow"),Mat("Dusty path")},true);
        // Keep the foreground route visible before it climbs onto the terrain.
        var path = new List<Vector3>();
        var faces = new List<int>();
        for(int i=0;i<=22;i++)
        {
            float t=i/22f, z=Mathf.Lerp(13,39,t), x=Mathf.Lerp(8,5,t)+Mathf.Sin(t*Mathf.PI)*1.6f;
            float width=1.32f+.17f*Mathf.Sin(i*.61f);
            path.Add(new Vector3(x-width,-.017f,z));
            path.Add(new Vector3(x+width,-.017f,z));
            if(i==22) continue;
            int a=i*2;
            faces.AddRange(new[]{a,a+2,a+1,a+1,a+2,a+3});
        }
        Surface(root,"Dirt approach",path.ToArray(),new[]{faces},new[]{Mat("Dusty path")},false);
    }

    static void MakeRiver()
    {
        var root=new GameObject("Farm lake outlet river").transform;
        Ribbon(root,"Continuous flowing channel",0.80f,.051f,Mat("Running lake"));
        Ribbon(root,"Muddy river edge",1.04f,.020f,Mat("Garden soil"));
        Ribbon(root,"River gravel margin",1.20f,.006f,Mat("Dusty path"));
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Models/Scenery/HarvestFarm/Faceted stone.asset");
        for(int i=8;i<77;i+=3)
        {
            float t=i/80f;
            Vector2 p=Course(t), a=Course(Mathf.Max(0,t-.01f)), b=Course(Mathf.Min(1,t+.01f));
            var direction=(b-a).normalized;
            var side=new Vector2(direction.y,-direction.x);
            for(int bank=-1;bank<=1;bank+=2)
            {
                if((i+bank)%5==0) continue;
                Vector2 position=p+side*bank*(Width(t)*.98f+.23f*Mathf.Sin(i*2.2f+bank));
                var obj=new GameObject("Riverbank stone",typeof(MeshRenderer),typeof(MeshFilter));
                obj.transform.SetParent(root,false);
                obj.transform.localPosition=new Vector3(position.x,.072f,position.y);
                float s=.25f+.29f*Mathf.Abs(Mathf.Sin(i*1.42f+bank));
                obj.transform.localScale=new Vector3(s,s*.71f,s*.81f);
                obj.transform.localRotation=Quaternion.Euler(0,i*37+bank,0);
                obj.GetComponent<MeshFilter>().sharedMesh=mesh;
                obj.GetComponent<MeshRenderer>().sharedMaterial=Mat("Warm limestone");
            }
        }
    }

    static float Width(float t)=>1.98f+.43f*Mathf.Sin(t*11)+.57f*(1-t);

    static Vector2 Course(float t)
    {
        float x=t*(RiverCourse.Length-1);
        int n=Mathf.Min(Mathf.FloorToInt(x),RiverCourse.Length-2);
        float u=x-n;
        var a=RiverCourse[Mathf.Max(0,n-1)];
        var b=RiverCourse[n];
        var c=RiverCourse[n+1];
        var d=RiverCourse[Mathf.Min(RiverCourse.Length-1,n+2)];
        return .5f*((2*b)+(-a+c)*u+(2*a-5*b+4*c-d)*u*u+(-a+3*b-3*c+d)*u*u*u);
    }

    static void Ribbon(Transform parent,string title,float widthScale,float y,Material mat)
    {
        const int count=100;
        var verts=new Vector3[(count+1)*2];
        var tris=new List<int>();
        for(int i=0;i<=count;i++)
        {
            float t=i/(float)count;
            var p=Course(t);
            var dir=(Course(Mathf.Min(1,t+.005f))-Course(Mathf.Max(0,t-.005f))).normalized;
            var offset=new Vector2(dir.y,-dir.x)*Width(t)*widthScale;
            int a=i*2;
            verts[a]=new Vector3(p.x-offset.x,y,p.y-offset.y);
            verts[a+1]=new Vector3(p.x+offset.x,y,p.y+offset.y);
            if(i<count) tris.AddRange(new[]{a,a+2,a+1,a+1,a+2,a+3});
        }
        Surface(parent,title,verts,new[]{tris},new[]{mat},false);
    }

    static void Surface(Transform root,string name,Vector3[] vertices,List<int>[] faces,Material[] materials,bool solid)
    {
        var mesh=new Mesh { name=name,vertices=vertices,subMeshCount=faces.Length };
        for(int i=0;i<faces.Length;i++) mesh.SetTriangles(faces[i],i);
        mesh.uv=vertices.Select(v=>new Vector2(v.x,v.z)).ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        AssetDatabase.CreateAsset(mesh,"Assets/Models/Scenery/HarvestFarm/"+name+".asset");
        var surface=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
        surface.transform.SetParent(root,false);
        surface.GetComponent<MeshFilter>().sharedMesh=mesh;
        surface.GetComponent<MeshRenderer>().sharedMaterials=materials;
        if(solid) surface.AddComponent<MeshCollider>().sharedMesh=mesh;
    }
}

