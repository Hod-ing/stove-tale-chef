using UnityEngine;

public sealed partial class FarmhouseWalkthrough : MonoBehaviour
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
            if(value)
            {
                pendingJump=0;planarVelocity=Vector3.zero;
                Sprinting=Sneaking=false;
                if(World)World.Controls.StopRun();
            }
        }
    }
    public bool IsWalking => walking;
    public bool Sneaking {get;private set;}
    public bool Sprinting {get;private set;}
    internal float GroundSpeed=>planarVelocity.magnitude;
    readonly FarmControls fallback=new FarmControls();
    internal void QueueJump()=>pendingJump=.12f;
    float pitch;
    float verticalSpeed;
    Vector3 planarVelocity;
    float duck;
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
        if(pressed)pendingJump=.11f;
        if (pendingJump>0 && groundedGrace>0 && !Jumping)
        {
            Jumping=true;
            verticalSpeed=5.12f;
            pendingJump=groundedGrace=0;
        }
        else pendingJump=Mathf.Max(0,pendingJump-dt);
    }

    public void Relocate(Vector3 point, Quaternion facing)
    {
        if(destination)StopRoute();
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
        if(destination && MenusOpen)StopRoute();
        if (MenusOpen || (World && World.InputBlocked)) return;
        var keys=World?World.Controls:fallback;
        if ((!World || !World.InValley) && !Jumping && keys.Down(FarmKey.View))
        {
            SetWalking(!walking);
        }
        if(FollowRoute(keys.Direction))return;
        if (!walking) return;

        float sensitivity=World?World.Sensitivity:2.5f;
        transform.Rotate(0, Input.GetAxis("Mouse X") * sensitivity, 0);
        pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * sensitivity*(keys.invert?-1:1), -75, 75);
        viewRotation = Quaternion.Euler(pitch, 0, 0);
        var move=keys.Direction;
        StepJump(!World && keys.Down(FarmKey.Jump),Time.deltaTime);
        Sneaking=keys.Crouching && !Jumping;
        bool run=Sprinting=keys.UpdateRun(move.sqrMagnitude>.01f);
        var target=transform.TransformDirection(move)*(Sneaking?1.26f:run?RunSpeed:WalkSpeed);
        float acceleration = move.sqrMagnitude == 0 ? 52f :
            Vector3.Dot(target,planarVelocity)<0 ? 34f : run ? 22f : 18f;
        planarVelocity = Vector3.MoveTowards(planarVelocity,target,acceleration*Time.deltaTime);
        var motion=(planarVelocity + Vector3.up * verticalSpeed)*Time.deltaTime;
        Vector3 start=transform.position;
        if (World) motion=World.LimitMotion(start,motion);
        var hit=walker.Move(motion);
        if ((hit&CollisionFlags.Above)!=0) verticalSpeed=Mathf.Min(0,verticalSpeed);
        if (World) World.EnforceBounds(start);
    }

    float retreat,returnFov;
    Vector3 returnPosition;
    Quaternion returnRotation;
    internal void FinishPortrait()
    {
        if(retreat<=0)return;
        eyes.transform.SetLocalPositionAndRotation(returnPosition,returnRotation);
        eyes.fieldOfView=returnFov;retreat=0;
    }
    internal void ReturnFromPortrait(Vector3 position,Quaternion rotation,float fov)
    {
        returnPosition=position;returnRotation=rotation;returnFov=fov;retreat=.23f;
    }
    void LateUpdate()
    {
        if(retreat>0)
        {
            if(!walking || World && World.CameraOwned)retreat=0;
            else
            {
                float step=Mathf.Clamp01(Time.unscaledDeltaTime/retreat);
                var t=eyes.transform;
                t.SetLocalPositionAndRotation(Vector3.Lerp(t.localPosition,returnPosition,step),
                    Quaternion.Slerp(t.localRotation,returnRotation,step));
                eyes.fieldOfView=Mathf.Lerp(eyes.fieldOfView,returnFov,step);
                retreat-=Time.unscaledDeltaTime;
                return;
            }
        }
        if (!walking || MenusOpen) return;
        var p=transform.position;
        bool inside=p.x>.62f && p.x<8.18f && p.z>1.22f && p.z<6.18f && p.y>.32f;
        indoors=Mathf.MoveTowards(indoors,inside?1:0,Time.deltaTime*4);
        float offset=World && World.InValley ? (World.Aiming?.74f:.76f) : p.z< -10.3f && p.z> -16 && p.x>2 && p.x<12.5f ? .91f : indoors*.74f;
        shoulder=Mathf.MoveTowards(shoulder,offset,Time.deltaTime*4);
        eyes.transform.localRotation=Quaternion.Euler(Mathf.Clamp(pitch+indoors*16+shoulder*12,-75,75),0,0);
        duck=Mathf.MoveTowards(duck,Sneaking?1:0,Time.deltaTime*5);
        if (chef)
        {
            var anchor=new Vector3(0,1.42f-.18f*duck,0);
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







