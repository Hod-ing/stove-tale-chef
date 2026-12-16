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

    void Update()
    {
        if (MenusOpen) return;
        if (Input.GetKeyDown(KeyCode.F))
        {
            SetWalking(!walking);
        }
        if (!walking) return;

        transform.Rotate(0, Input.GetAxis("Mouse X") * 2.5f, 0);
        pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 2.5f, -75, 75);
        viewRotation = Quaternion.Euler(pitch, 0, 0);
        var move = Vector3.ClampMagnitude(new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical")), 1);
        verticalSpeed = walker.isGrounded && verticalSpeed < 0 ? -2f : verticalSpeed + Physics.gravity.y * Time.deltaTime;
        bool run = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        var target = transform.TransformDirection(move) * (run ? RunSpeed : WalkSpeed);
        float acceleration = move.sqrMagnitude == 0 ? 52f :
            Vector3.Dot(target,planarVelocity)<0 ? 34f : run ? 22f : 18f;
        planarVelocity = Vector3.MoveTowards(planarVelocity,target,acceleration*Time.deltaTime);
        walker.Move((planarVelocity + Vector3.up * verticalSpeed) * Time.deltaTime);
        if (door && Input.GetKeyDown(KeyCode.E) && Vector3.Distance(transform.position, door.transform.position) < 2.5f)
            door.Toggle();
    }

    void LateUpdate()
    {
        if (!walking || MenusOpen) return;
        eyes.transform.localRotation = viewRotation;
        if (chef)
        {
            var anchor = new Vector3(0,1.42f,0);
            var direction = viewRotation * Vector3.back;
            Vector3 start = transform.TransformPoint(anchor);
            int count=Physics.SphereCastNonAlloc(start,.10f,transform.TransformDirection(direction),cameraHits,3f,~0,QueryTriggerInteraction.Ignore);
            float limit=3f;
            for(int i=0;i<count;i++)
            {
                var hit=cameraHits[i];
                if(hit.collider.transform.IsChildOf(transform)) continue;
                limit=Mathf.Min(limit,Mathf.Max(.05f,hit.distance-.12f));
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


