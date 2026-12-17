using System.Collections.Generic;
using UnityEngine;

// A single, non-colliding marker placed on the next stone behind the crate.
public sealed class BoxFootprints : MonoBehaviour
{
    Mesh mesh;
    Material material;

    public static Transform Create(Transform parent)
    {
        var root=new GameObject("推箱站位").transform;
        root.SetParent(parent,false);
        root.gameObject.AddComponent<BoxFootprints>().Build();
        root.gameObject.SetActive(false);
        return root;
    }

    void Build()
    {
        var vertices=new List<Vector3>();
        var colors=new List<Color32>();
        var indices=new List<int>();
        var gold=new Color32(255,209,86,255);
        void Patch(float x,float z,float w,float h,Color32 color)
        {
            int start=vertices.Count;
            vertices.Add(new Vector3(x,0,z));
            colors.Add(color);
            for(int i=0;i<40;i++)
            {
                float a=i*Mathf.PI/20;
                vertices.Add(new Vector3(x+Mathf.Sin(a)*w,0,z+Mathf.Cos(a)*h));
                colors.Add(color);
                indices.Add(start);indices.Add(start+1+i);indices.Add(start+1+(i+1)%40);
            }
        }
        Patch(0,0,.399f,.399f,gold);
        Patch(0,0,.366f,.366f,new Color32(36,73,53,255));
        foreach(int sign in new[]{-1,1})
        {
            float offset=.041f*sign;
            Patch(sign*.105f,-.117f+offset,.06f,.061f,gold);
            Patch(sign*.111f,.04f+offset,.076f,.105f,gold);
        }
        for(int i=-5;i<=5;i++)Patch(i*.022f,.283f-.016f*Mathf.Abs(i),.024f,.024f,gold);
        mesh=new Mesh{name="落脚点"};
        mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(indices,0);
        material=new Material(Shader.Find("Sprites/Default"));
        gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
    }

    void OnDestroy()
    {
        if(mesh)Destroy(mesh);
        if(material)Destroy(material);
    }
}
