using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class FarmAtmosphere : MonoBehaviour
{
    bool configured;
    Mesh vapour;
    Material skyMaterial;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded-=Install;
        SceneManager.sceneLoaded+=Install;
        Install(SceneManager.GetActiveScene(),LoadSceneMode.Single);
    }

    static void Install(Scene scene,LoadSceneMode mode)
    {
        if(scene.name!="HarvestFarm") return;
        var host=scene.GetRootGameObjects().Select(r=>r.GetComponent<FarmAtmosphere>()).FirstOrDefault(h=>h);
        if(!host){
            var root=new GameObject("Farm atmosphere motion");
            SceneManager.MoveGameObjectToScene(root,scene);
            host=root.AddComponent<FarmAtmosphere>();
        }
        if(host.configured)return;
        host.configured=true;
        var props=scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<Transform>()).ToArray();
        var clouds=props.Where(t=>t.name=="Cloud").ToArray();
        var smoke=props.Where(t=>t.name=="Chimney smoke").OrderBy(t=>t.position.y).ToArray();

        host.Configure(clouds,smoke);
    }

    void Configure(Transform[] cloudPieces,Transform[] smokePuffs)
    {
        // Keep detail in the chef's white hat and faces under the warm afternoon sun.
        var sun = RenderSettings.sun;
        if (sun && sun.name == "Late afternoon sun")
        {
            sun.intensity = .68f;
            sun.color = new Color(1f, .91f, .79f);
        }
        (GetComponent<FarmDetail>() ?? gameObject.AddComponent<FarmDetail>()).Dress();
        var walker=FindObjectOfType<FarmhouseWalkthrough>();
        if (walker) (GetComponent<FarmWildlife>() ?? gameObject.AddComponent<FarmWildlife>()).Populate(FindObjectOfType<Terrain>(),walker.transform);
        RenderSettings.fogStartDistance=16;
        RenderSettings.fogEndDistance=88;
        RenderSettings.fogColor=new Color(.71f,.801f,.822f);
        if(!GetComponent<MeshFilter>()) BuildSky(cloudPieces,smokePuffs);
    }

    public void BuildSky(Transform[] cloudPieces, Transform[] smokePuffs)
    {
        var shader=Resources.Load<Shader>("FarmSky");
        if (!shader || !shader.isSupported || cloudPieces.Length+smokePuffs.Length==0) return;

        // Bake all cloud and chimney anchors into one transparent draw. The shader
        // expands the quads in view space so the wisps read from both cameras.
        var centers=new List<Vector3>();
        var corners=new List<Vector2>();
        var parcels=new List<Vector3>();
        var triangles=new List<int>();
        void Quad(Vector3 point,Vector3 parcel)
        {
            int k=centers.Count;
            for(int i=0;i<4;i++)
            {
                centers.Add(point);
                corners.Add(new Vector2(i==0 || i==3 ? -1 : 1,i<2 ? -1 : 1));
                parcels.Add(parcel);
            }
            triangles.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
        }
        foreach(var cloud in cloudPieces)
        {
            var size=cloud.lossyScale;
            float phase=Mathf.Repeat(cloud.position.x*.147f,1);
            Quad(cloud.position,new Vector3(size.x*1.59f,size.y*1.08f,phase));
            Quad(cloud.position+Vector3.up*size.y*.42f,new Vector3(size.x,size.y,phase+.41f));
        }
        if (smokePuffs.Length>0)
        {
            var mouth=smokePuffs[0].position-Vector3.up*.16f;
            for(int i=0;i<36;i++) Quad(mouth,new Vector3(0,0,i/36f));
        }
        vapour=new Mesh {name="天空与炊烟"};
        vapour.SetVertices(centers);
        vapour.SetUVs(0,corners);
        vapour.SetUVs(1,parcels);
        vapour.SetTriangles(triangles,0);
        var bounds=vapour.bounds;
        bounds.Expand(new Vector3(48,18,24));
        vapour.bounds=bounds;
        gameObject.AddComponent<MeshFilter>().sharedMesh=vapour;
        var renderer=gameObject.AddComponent<MeshRenderer>();
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        skyMaterial=new Material(shader);
        renderer.sharedMaterial=skyMaterial;
        foreach(var part in cloudPieces.Concat(smokePuffs))
            if(part.TryGetComponent<Renderer>(out var old)) old.enabled=false;
    }

    void OnDestroy()
    {
        if(!Application.isPlaying)return;
        if(vapour) Destroy(vapour);
        if(skyMaterial) Destroy(skyMaterial);
    }
}
