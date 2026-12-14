using UnityEngine;

public sealed class FarmhouseWalkthrough : MonoBehaviour
{
    public Camera overview;
    public Camera eyes;
    public CharacterController walker;
    public FarmhouseDoor door;
    public Transform chef;

    public bool MenusOpen { get; set; }
    public bool IsWalking => walking;
    float pitch;
    float verticalSpeed;
    bool walking;

    void Update()
    {
        if (MenusOpen) return;
        if (Input.GetKeyDown(KeyCode.F))
        {
            walking = !walking;
            overview.enabled = !walking;
            eyes.enabled = walking;
            Cursor.lockState = walking ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !walking;
        }
        if (!walking) return;

        transform.Rotate(0, Input.GetAxis("Mouse X") * 2.5f, 0);
        pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 2.5f, -75, 75);
        var viewRotation = Quaternion.Euler(pitch, 0, 0);
        eyes.transform.localRotation = viewRotation;
        var move = Vector3.ClampMagnitude(new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical")), 1);
        verticalSpeed = walker.isGrounded && verticalSpeed < 0 ? -2f : verticalSpeed + Physics.gravity.y * Time.deltaTime;
        walker.Move((transform.TransformDirection(move) * 2.7f + Vector3.up * verticalSpeed) * Time.deltaTime);
        if (chef)
        {
            var anchor = new Vector3(0,1.42f,0);
            var offset = viewRotation * Vector3.back * 3f;
            Vector3 start = transform.TransformPoint(anchor);
            float distance = Physics.Raycast(start,transform.TransformDirection(offset.normalized),out var wall,offset.magnitude,~0,QueryTriggerInteraction.Ignore)
                ? Mathf.Max(.12f,wall.distance-.18f) : offset.magnitude;
            eyes.transform.localPosition=anchor+offset.normalized*distance;
        }
        if (Input.GetKeyDown(KeyCode.E) && Vector3.Distance(transform.position, door.transform.position) < 2.5f)
            door.Toggle();
    }

    public void SetWalking(bool value)
    {
        walking = value;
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


