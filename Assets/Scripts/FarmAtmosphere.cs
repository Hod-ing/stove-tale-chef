using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class FarmAtmosphere : MonoBehaviour
{
    Transform[] clouds, smoke;
    Vector3[] cloudOrigins, smokePath, smokeSizes;
    float elapsed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded-=Install;
        SceneManager.sceneLoaded+=Install;
        Install(SceneManager.GetActiveScene(),LoadSceneMode.Single);
    }

    static void Install(Scene scene,LoadSceneMode mode)
    {
        if(scene.name!="HarvestFarm" || scene.GetRootGameObjects().Any(r=>r.GetComponent<FarmAtmosphere>())) return;
        var props=scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<Transform>()).ToArray();
        var clouds=props.Where(t=>t.name=="Cloud").ToArray();
        var smoke=props.Where(t=>t.name=="Chimney smoke").OrderBy(t=>t.position.y).ToArray();
        if(clouds.Length==0 || smoke.Length<2) return;
        var host=new GameObject("Farm atmosphere motion");
        SceneManager.MoveGameObjectToScene(host,scene);
        host.AddComponent<FarmAtmosphere>().Configure(clouds,smoke);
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
        gameObject.AddComponent<FarmDetail>().Dress();
        RenderSettings.fogStartDistance=16;
        RenderSettings.fogEndDistance=88;
        RenderSettings.fogColor=new Color(.71f,.801f,.822f);
        clouds=cloudPieces;
        smoke=smokePuffs;
        cloudOrigins=clouds.Select(cloud=>cloud.localPosition).ToArray();
        smokePath=smoke.Select(puff=>puff.localPosition).ToArray();
        smokeSizes=smoke.Select(puff=>puff.localScale).ToArray();
    }

    void Update()
    {
        elapsed+=Time.deltaTime;
        Sample(elapsed);
    }

    void Sample(float seconds)
    {
        var drift=new Vector3(Mathf.Sin(seconds*.032f)*13f,Mathf.Sin(seconds*.047f)*.36f,Mathf.Sin(seconds*.025f)*4.1f);
        for(int i=0;i<clouds.Length;i++)
            if(clouds[i]) clouds[i].localPosition=cloudOrigins[i]+drift;
        const float lifetime=7f;
        for(int i=0;i<smoke.Length;i++)
        {
            if(!smoke[i]) continue;
            float age=Mathf.Repeat(seconds/lifetime+i/(float)smoke.Length,1);
            float distance=age*(smokePath.Length-1);
            int start=Mathf.Min(Mathf.FloorToInt(distance),smokePath.Length-2);
            float fraction=distance-start;
            Vector3 trail=Vector3.Lerp(smokePath[start],smokePath[start+1],fraction);
            float sway=Mathf.Sin(seconds*1.2f-age*6.5f)*age;
            smoke[i].localPosition=trail+new Vector3(sway*.12f,0,sway*.21f);
            float envelope=Mathf.SmoothStep(.08f,1,Mathf.InverseLerp(0,.13f,age))
                *(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.77f,1,age)));
            smoke[i].localScale=Vector3.Lerp(smokeSizes[start],smokeSizes[start+1],fraction)*envelope;
        }
    }
}
