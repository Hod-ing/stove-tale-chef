using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using Cinemachine;

// Bind the shot references after the animal and the player have settled.
internal sealed class PastureSequence
{
    readonly PlayableDirector director;
    readonly CinemachineBrain brain;
    readonly bool wasEnabled;
    readonly CinemachineBrain.UpdateMethod previous;

    readonly float length;
    public float Time => (float)director.time;
    public float Duration => length;
    public PastureSequence(PastureVisit.Action action,Camera eye,Vector3 target,Vector3 offset,float lens)
    {
        var asset=Resources.Load<TimelineAsset>("PastureShots/"+action);
        var root=new GameObject("Pasture Director - "+action);

        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,eye.gameObject.scene);
        director=root.AddComponent<PlayableDirector>();
        director.playOnAwake=false;
        director.playableAsset=asset;
        director.extrapolationMode=DirectorWrapMode.Hold;
        director.timeUpdateMode=DirectorUpdateMode.GameTime;
        length=(float)asset.duration;
        brain=eye.GetComponent<CinemachineBrain>();
        wasEnabled=brain && brain.enabled;
        if(!brain)brain=eye.gameObject.AddComponent<CinemachineBrain>();
        previous=brain.m_UpdateMethod;
        brain.m_UpdateMethod=CinemachineBrain.UpdateMethod.LateUpdate;
        brain.enabled=true;
        void Shot(string name,Vector3 p,Quaternion q,float fov)
        {
            var go=new GameObject(name);
            go.transform.SetParent(root.transform,false);
            go.transform.SetPositionAndRotation(p,q);
            var cam=go.AddComponent<CinemachineVirtualCamera>();
            cam.Priority=0;
            cam.m_Lens.FieldOfView=fov;
            cam.m_Lens.NearClipPlane=eye.nearClipPlane;
            cam.m_Lens.FarClipPlane=eye.farClipPlane;
            director.SetReferenceValue(new PropertyName(name),cam);

        }
        Shot("Return",eye.transform.position,eye.transform.rotation,eye.fieldOfView);
        // Keep the hat and the animal in frame even beside a fence.
        lens=Mathf.Max(lens,2*Mathf.Atan2(1.08f,offset.magnitude*.94f)*Mathf.Rad2Deg);
        Shot("Side",target+offset,Quaternion.LookRotation(-offset),lens+5);
        Shot("Detail",target+offset*.94f,Quaternion.LookRotation(-offset),lens);
        foreach(var track in asset.GetOutputTracks())
            if(track is CinemachineTrack)director.SetGenericBinding(track,brain);
        director.Play();
        director.Evaluate();
        brain.ManualUpdate();
    }
    public void Stop()
    {
        director.Stop();
        director.gameObject.SetActive(false);
        brain.enabled=wasEnabled;
        brain.m_UpdateMethod=previous;
        Object.Destroy(director.gameObject);
    }
}


