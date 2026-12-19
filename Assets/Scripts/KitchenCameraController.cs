using Cinemachine;
using UnityEngine;

public sealed class KitchenCameraController
{
    Camera camera;
    CinemachineBrain brain;
    CinemachineVirtualCamera rig;
    Vector3 originalLocalPosition, from, to;
    Quaternion originalLocalRotation, fromRotation, toRotation;
    float elapsed, duration;

    public bool Begin(Camera source, Transform target, float seconds, LayerMask obstacleMask)
    {
        camera=source;
        originalLocalPosition=camera.transform.localPosition;
        originalLocalRotation=camera.transform.localRotation;
        if (Blocked(camera.transform.position,target.position,obstacleMask)) return false;
        brain=camera.GetComponent<CinemachineBrain>();
        if (!brain) brain=camera.gameObject.AddComponent<CinemachineBrain>();
        brain.enabled=true;
        brain.m_DefaultBlend=new CinemachineBlendDefinition(CinemachineBlendDefinition.Style.Cut,0);
        brain.m_UpdateMethod=CinemachineBrain.UpdateMethod.ManualUpdate;
        rig=new GameObject("Kitchen station live camera").AddComponent<CinemachineVirtualCamera>();
        rig.Priority=1000;
        rig.m_Lens=LensSettings.FromCamera(camera);
        rig.transform.SetPositionAndRotation(camera.transform.position,camera.transform.rotation);
        Move(target.position,target.rotation,seconds);
        return true;
    }

    public static bool Blocked(Vector3 start,Vector3 end,LayerMask mask)
    {
        var delta=end-start;
        if(delta.sqrMagnitude<.0001f) return false;
        foreach(var hit in Physics.SphereCastAll(start,.065f,delta.normalized,delta.magnitude,mask,QueryTriggerInteraction.Ignore))
            if(!(hit.collider is CharacterController)) return true;
        return false;
    }

    public void Move(Vector3 position,Quaternion rotation,float seconds)
    {
        from=rig.transform.position;
        fromRotation=rig.transform.rotation;
        to=position;
        toRotation=rotation;
        elapsed=0;
        duration=Mathf.Max(.01f,seconds);
    }

    public void Return(float seconds)
    {
        var parent=camera.transform.parent;
        Move(parent.TransformPoint(originalLocalPosition),parent.rotation*originalLocalRotation,seconds);
    }

    public bool Tick(float dt)
    {
        elapsed+=dt;
        float t=Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/duration));
        rig.transform.SetPositionAndRotation(Vector3.Lerp(from,to,t),Quaternion.Slerp(fromRotation,toRotation,t));
        brain.ManualUpdate();
        return elapsed>=duration;
    }

    public void Dispose()
    {
        if(brain) brain.enabled=false;
        if(rig) Object.Destroy(rig.gameObject);
        if(camera) camera.transform.SetLocalPositionAndRotation(originalLocalPosition,originalLocalRotation);
    }
}


