using UnityEngine;

[RequireComponent(typeof(Animator))]
public class PlayerAnim : MonoBehaviour
{
    static readonly int Speed = Animator.StringToHash("Speed");
    Animator animator;
    CharacterController controller;
    FarmhouseWalkthrough walkthrough;

    void Awake()
    {
        animator = GetComponent<Animator>();
        controller = GetComponentInParent<CharacterController>();
        walkthrough = GetComponentInParent<FarmhouseWalkthrough>();
        animator.applyRootMotion = false;
    }

    void LateUpdate()
    {
        if (!controller) return;
        Vector3 velocity = controller.velocity;
        velocity.y = 0;
        animator.SetFloat(Speed, walkthrough && walkthrough.MenusOpen ? 0 : velocity.magnitude);
    }
}
