using UnityEngine;

[RequireComponent(typeof(Animator))]
public class AnimalRandomBehaviour : MonoBehaviour
{
    public Animator anim;
    public float walkSpeed = 2f;
    public float runSpeed = 5f;
    public float changeIntervalMin = 2f;
    public float changeIntervalMax = 5f;

    static readonly int Speed = Animator.StringToHash("Speed");
    float timer, currentSpeed;
    Vector3 localHeading = Vector3.forward;

    void Awake()
    {
        if(!anim) anim=GetComponent<Animator>();
        anim.applyRootMotion=false;
        Transform head=null, hips=null;
        foreach(var bone in GetComponentsInChildren<Transform>())
        {
            if(bone.name=="Head") head=bone;
            else if(bone.name=="Hips") hips=bone;
        }
        if(head && hips)
        {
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
        var forward=Vector3.ProjectOnPlane(transform.TransformDirection(localHeading),Vector3.up).normalized;
        transform.position+=forward*(speed*delta);
        anim.SetFloat(Speed,speed);
    }

    void SetRandomState()
    {
        int state=Random.Range(0,3);
        currentSpeed=state==0?0:state==1?walkSpeed:runSpeed;
        if(currentSpeed>0) transform.Rotate(0,Random.Range(-90f,90f),0,Space.World);
        timer=Random.Range(changeIntervalMin,changeIntervalMax);
    }
}
