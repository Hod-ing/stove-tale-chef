using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
public sealed class FarmhouseDoor : MonoBehaviour
{
    Rigidbody body;
    Quaternion closed;
    bool open;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        closed = body.rotation;
    }

    internal void OpenForGuide()=>open=true;
    public void Toggle() => open = !open;

    void FixedUpdate()
    {
        var destination = closed * Quaternion.Euler(0, open ? 96 : 0, 0);
        body.MoveRotation(Quaternion.RotateTowards(body.rotation, destination, 150 * Time.fixedDeltaTime));
    }
}

