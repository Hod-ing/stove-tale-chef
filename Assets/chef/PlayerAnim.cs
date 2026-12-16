using UnityEngine;

[RequireComponent(typeof(Animator))]
public class PlayerAnim : MonoBehaviour
{
    static readonly int Speed = Animator.StringToHash("Speed");
    Animator animator;
    CharacterController controller;
    FarmhouseWalkthrough walkthrough;
    Vector3 modelOffset;
    Quaternion modelFacing;

    void Awake()
    {
        animator = GetComponent<Animator>();
        controller = GetComponentInParent<CharacterController>();
        walkthrough = GetComponentInParent<FarmhouseWalkthrough>();
        animator.applyRootMotion = false;
        modelOffset=transform.localPosition;
        modelFacing=transform.localRotation;
    }

    void LateUpdate()
    {
        if (!controller) return;
        // Keep animation curves from moving the visible avatar away from its capsule.
        transform.SetLocalPositionAndRotation(modelOffset,modelFacing);
        Vector3 velocity = controller.velocity;
        velocity.y = 0;
        // The controller already accelerates and brakes. A second filter kept walking
        // after the capsule had stopped, delaying the transition back to idle.
        animator.SetFloat(Speed, walkthrough && walkthrough.MenusOpen ? 0 : velocity.magnitude);
    }
}
