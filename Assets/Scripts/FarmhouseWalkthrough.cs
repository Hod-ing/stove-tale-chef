using UnityEngine;

public sealed class FarmhouseWalkthrough : MonoBehaviour
{
    public Camera overview;
    public Camera eyes;
    public CharacterController walker;
    public FarmhouseDoor door;
    public Transform chef;

    public const float WalkSpeed=2.7f, RunSpeed=4.65f;
    bool menusOpen;
    public bool MenusOpen
    {
        get => menusOpen;
        set
        {
            menusOpen=value;
            if (value) planarVelocity=Vector3.zero;
        }
    }
    public bool IsWalking => walking;
    float pitch;
    float verticalSpeed;
    Vector3 planarVelocity;
    float followDistance=3f, followVelocity;
    Quaternion viewRotation=Quaternion.identity;
    readonly RaycastHit[] cameraHits=new RaycastHit[24];
    bool walking;
    internal FarmInterface World { get; set; }
    public bool Jumping { get; private set; }
    public float Lift => verticalSpeed;
    float groundedGrace, pendingJump, shoulder, indoors;

    internal void StepJump(bool pressed,float dt)
    {
        if (walker.isGrounded && verticalSpeed<=0)
        {
            Jumping=false;
            groundedGrace=.09f;
            verticalSpeed=-2;
        }
        else
        {
            groundedGrace-=dt;
            verticalSpeed=Mathf.Max(-24,verticalSpeed-17.5f*dt);
        }
        pendingJump=pressed?.11f:pendingJump-dt;
        if (pendingJump>0 && groundedGrace>0 && !Jumping)
        {
            Jumping=true;
            verticalSpeed=5.12f;
            pendingJump=groundedGrace=0;
        }
    }

    public void Relocate(Vector3 point, Quaternion facing)
    {
        walker.enabled=false;
        transform.SetPositionAndRotation(point,facing);
        walker.enabled=true;
        planarVelocity=Vector3.zero;
        pendingJump=groundedGrace=verticalSpeed=0;
        Jumping=false;
        pitch=0;
        viewRotation=Quaternion.identity;
    }

    void Update()
    {
        if (MenusOpen) return;
        if (!Jumping && Input.GetKeyDown(KeyCode.F))
        {
            SetWalking(!walking);
        }
        if (!walking) return;

        float sensitivity=World?World.Sensitivity:2.5f;
        transform.Rotate(0, Input.GetAxis("Mouse X") * sensitivity, 0);
        pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * sensitivity, -75, 75);
        viewRotation = Quaternion.Euler(pitch, 0, 0);
        var move = Vector3.ClampMagnitude(new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical")), 1);
        StepJump(Input.GetKeyDown(KeyCode.Space),Time.deltaTime);
        bool run = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        var target = transform.TransformDirection(move) * (run ? RunSpeed : WalkSpeed);
        float acceleration = move.sqrMagnitude == 0 ? 52f :
            Vector3.Dot(target,planarVelocity)<0 ? 34f : run ? 22f : 18f;
        planarVelocity = Vector3.MoveTowards(planarVelocity,target,acceleration*Time.deltaTime);
        var motion=(planarVelocity + Vector3.up * verticalSpeed)*Time.deltaTime;
        if (World) motion=World.LimitMotion(transform.position,motion);
        var hit=walker.Move(motion);
        if ((hit&CollisionFlags.Above)!=0) verticalSpeed=Mathf.Min(0,verticalSpeed);
        if (World) World.EnforceBounds();
    }

    void LateUpdate()
    {
        if (!walking || MenusOpen) return;
        var p=transform.position;
        bool inside=p.x>.62f && p.x<8.18f && p.z>1.22f && p.z<6.18f && p.y>.32f;
        indoors=Mathf.MoveTowards(indoors,inside?1:0,Time.deltaTime*4);
        float offset=World && World.InDeepWoods ? (World.Aiming?.74f:.59f) : p.z< -10.3f && p.z> -16 && p.x>2 && p.x<12.5f ? .91f : indoors*.74f;
        shoulder=Mathf.MoveTowards(shoulder,offset,Time.deltaTime*4);
        eyes.transform.localRotation=Quaternion.Euler(Mathf.Clamp(pitch+indoors*16+shoulder*12,-75,75),0,0);
        if (chef)
        {
            var anchor=new Vector3(0,1.42f,0);
            float range=3f-indoors*.47f-shoulder*.69f;
            var travel=eyes.transform.localRotation*(Vector3.back*range)+Vector3.right*shoulder;
            var direction=travel.normalized;
            Vector3 start = transform.TransformPoint(anchor);
            float limit=travel.magnitude;
            int count=Physics.SphereCastNonAlloc(start,.18f,transform.TransformDirection(direction),cameraHits,limit,~0,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)
            {
                var hit=cameraHits[i];
                if(hit.collider.transform.IsChildOf(transform)) continue;
                limit=Mathf.Min(limit,Mathf.Max(.05f,hit.distance-.16f));
            }
            if(followDistance>limit)
            {
                followDistance=limit;
                followVelocity=0;
            }
            else followDistance=Mathf.SmoothDamp(followDistance,limit,ref followVelocity,.15f);
            eyes.transform.localPosition=anchor+direction*followDistance;
        }
    }

    public void SetWalking(bool value)
    {
        walking = value;
        planarVelocity=Vector3.zero;
        verticalSpeed=0;
        overview.enabled = !value;
        eyes.enabled = value;
        SetCursor();
    }

    public void SetCursor()
    {
        bool locked = walking && !MenusOpen;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    void OnDisable()
    {
        if (!walking) return;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}


