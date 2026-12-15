using UnityEngine;

[RequireComponent(typeof(Animator))]
public class AnimalRandomBehaviour : MonoBehaviour
{
    public Animator anim;
    public float walkSpeed = 2f;
    public float runSpeed = 5f;
    public float changeIntervalMin = 2f;
    public float changeIntervalMax = 5f;
    [SerializeField, Range(0,35)] float headDownDegrees = 18f;

    static readonly int Speed = Animator.StringToHash("Speed");
    float timer, currentSpeed;
    Vector3 localHeading = Vector3.forward;
    Quaternion heading;
    Terrain terrain;
    float hoofOffset;
    Transform headBone;
    Quaternion lastHeadPose, animationHeadPose;
    bool headPoseApplied;

    void Awake()
    {
        if(!anim) anim=GetComponent<Animator>();
        anim.applyRootMotion=false;
        heading=Quaternion.Euler(0,transform.eulerAngles.y,0);
        transform.rotation=heading;
        Transform head=null, hips=null;
        float lowestHoof=float.PositiveInfinity;
        foreach(var bone in GetComponentsInChildren<Transform>())
        {
            if(bone.name=="Head") head=bone;
            else if(bone.name=="Hips") hips=bone;
            if(bone.name.EndsWith("ToeBase")) lowestHoof=Mathf.Min(lowestHoof,bone.position.y);
        }
        terrain=Terrain.activeTerrain;
        if(!float.IsInfinity(lowestHoof)) hoofOffset=transform.position.y-lowestHoof+.015f;
        PlaceOnTerrain(transform.position);
        if(head && hips)
        {
            headBone=head;
            var facing=transform.InverseTransformDirection(head.position-hips.position);
            facing.y=0;
            if(facing.sqrMagnitude>.0001f) localHeading=facing.normalized;
        }
    }

    void Start() => SetRandomState();

    void Update()
    {
        timer-=Time.deltaTime;
        if(timer<=0) SetRandomState();
        Advance(Time.deltaTime);
    }

    void Advance(float delta)
    {
        float speed=Mathf.Max(0,currentSpeed);
        PlaceOnTerrain(transform.position+heading*localHeading*(speed*delta));
        anim.SetFloat(Speed,speed);
    }

    void LateUpdate()
    {
        transform.rotation=heading;
        if(!headBone) return;
        // Adjust the pose the Animator produced, without accumulating on skipped animation frames.
        if(!headPoseApplied || Quaternion.Angle(headBone.localRotation,lastHeadPose)>.01f)
            animationHeadPose=headBone.localRotation;
        Vector3 right=Vector3.Cross(Vector3.up,heading*localHeading).normalized;
        Vector3 axis=headBone.parent.InverseTransformDirection(right);
        lastHeadPose=Quaternion.AngleAxis(headDownDegrees,axis)*animationHeadPose;
        headBone.localRotation=lastHeadPose;
        headPoseApplied=true;
    }

    void PlaceOnTerrain(Vector3 position)
    {
        if(terrain)
        {
            var origin=terrain.transform.position;
            var size=terrain.terrainData.size;
            position.x=Mathf.Clamp(position.x,origin.x+.25f,origin.x+size.x-.25f);
            position.z=Mathf.Clamp(position.z,origin.z+.25f,origin.z+size.z-.25f);
            position.y=terrain.SampleHeight(position)+origin.y+hoofOffset;
        }
        transform.position=position;
    }

    void SetRandomState()
    {
        int state=Random.Range(0,3);
        currentSpeed=state==0?0:state==1?walkSpeed:runSpeed;
        if(currentSpeed>0) heading=Quaternion.Euler(0,Random.Range(-90f,90f),0)*heading;
        timer=Random.Range(changeIntervalMin,changeIntervalMax);
    }
}
