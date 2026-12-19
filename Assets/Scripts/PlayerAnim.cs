using UnityEngine;

[RequireComponent(typeof(Animator))]
public class PlayerAnim : MonoBehaviour
{
    static readonly int Speed = Animator.StringToHash("Speed");
    public PastureVisit Visit { get; set; }
    public float Seated { get; set; }
    public Vector3 Seat { get; set; }
    public bool Carrying;
    public bool Aiming { get; set; }
    public LakesideFishing Fishing { get; set; }
    Animator animator;
    bool hasSeat;
    static readonly int SittingState=Animator.StringToHash("Base Layer.Sitting Idle");
    CharacterController controller;
    FarmhouseWalkthrough walkthrough;
    Vector3 modelOffset;
    Quaternion modelFacing;
    Transform hips, spine, neck;
    Limb left, right;
    float yaw, running, duck;

    sealed class Limb
    {
        public readonly Transform thigh, shin, foot, toes, arm, forearm, hand;
        public Limb(Animator rig,bool left)
        {
            Transform Bone(HumanBodyBones a,HumanBodyBones b) => rig.GetBoneTransform(left?a:b);
            thigh=Bone(HumanBodyBones.LeftUpperLeg,HumanBodyBones.RightUpperLeg);
            shin=Bone(HumanBodyBones.LeftLowerLeg,HumanBodyBones.RightLowerLeg);
            foot=Bone(HumanBodyBones.LeftFoot,HumanBodyBones.RightFoot);
            toes=Bone(HumanBodyBones.LeftToes,HumanBodyBones.RightToes);
            arm=Bone(HumanBodyBones.LeftUpperArm,HumanBodyBones.RightUpperArm);
            forearm=Bone(HumanBodyBones.LeftLowerArm,HumanBodyBones.RightLowerArm);
            hand=Bone(HumanBodyBones.LeftHand,HumanBodyBones.RightHand);
        }
    }

    void Awake()
    {
        animator = GetComponent<Animator>();
        controller = GetComponentInParent<CharacterController>();
        walkthrough = GetComponentInParent<FarmhouseWalkthrough>();
        hasSeat=System.Array.Exists(animator.parameters,p=>p.name=="Seated" && p.type==AnimatorControllerParameterType.Bool);
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        modelOffset=transform.localPosition;
        modelFacing=transform.localRotation;
        if (!animator.isHuman) return;
        hips=animator.GetBoneTransform(HumanBodyBones.Hips);
        spine=animator.GetBoneTransform(HumanBodyBones.Spine);
        neck=animator.GetBoneTransform(HumanBodyBones.Neck);
        left=new Limb(animator,true);
        right=new Limb(animator,false);
    }

    void LateUpdate()
    {
        ApplyPose();
        // Props must sample both hands after the final arm pose for this frame.
        if(walkthrough && walkthrough.World)walkthrough.World.AttachProps();
    }

    bool airborne;
    float landing;
    void ApplyPose()
    {
        if (!controller || Time.deltaTime==0) return;
        Vector3 velocity=controller.velocity;
        velocity.y=0;
        bool paused=walkthrough && (walkthrough.MenusOpen || !walkthrough.IsWalking);
        float speed=paused && Visit?.Stepping!=true ? 0 : velocity.magnitude;
        animator.SetFloat(Speed,speed);
        if(hasSeat)animator.SetBool("Seated",Seated>.1f);
        // Match cadence to ground speed, including braking against a wall.
        int air=walkthrough && walkthrough.Jumping ? (walkthrough.Lift>0 ? 1 : 2) : 0;
        float lateral=controller.transform.InverseTransformDirection(velocity).x;
        bool strafe=walkthrough && !paused && walkthrough.Sneaking && Mathf.Abs(lateral)>.8f*speed && speed>.2f && !Aiming && Visit==null && !Fishing && !Carrying;
        animator.SetInteger("MotionMode",strafe?(lateral<0?3:4):air);
        animator.speed=air!=0 || speed<.12f ? 1 : speed>3.1f ?
            Mathf.Clamp(speed/4.2f,.85f,1.24f) : Mathf.Clamp(speed/1.46f,.68f,1.94f);
        var local=controller.transform.InverseTransformDirection(velocity);
        // Hold the last travel heading during braking. Snapping to zero makes
        // the chef visibly step backward on a diagonal stop.
        float facing=speed>.15f ? Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg : yaw;
        if(paused || Visit!=null || Fishing || Carrying)facing=0;
        if (Visit!=null) facing=Mathf.Clamp(facing,-28,28);
        if (Aiming || strafe) facing=0;
        yaw=Mathf.MoveTowardsAngle(yaw,facing,Time.deltaTime*760);
        transform.SetLocalPositionAndRotation(modelOffset,Quaternion.Euler(0,yaw,0)*modelFacing);
        if (!hips || !walkthrough || !animator.enabled) return;
        if(airborne && !walkthrough.Jumping && !paused)landing=.19f;
        airborne=walkthrough.Jumping;
        landing=paused || airborne ? 0 : Mathf.Max(0,landing-Time.deltaTime);
        float absorb=Mathf.Sin(Mathf.PI*landing/.19f);
        duck=Mathf.MoveTowards(duck,walkthrough.Sneaking && !paused?1:0,Time.deltaTime*6);
        float bend=strafe?0:Mathf.Max(duck,absorb*.55f);
        if(bend>0)
        {
            hips.position-=Vector3.up*(bend*.13f);
            spine.rotation=Quaternion.AngleAxis(bend*21,transform.right)*spine.rotation;
            neck.rotation=Quaternion.AngleAxis(-bend*14,transform.right)*neck.rotation;
            foreach(var leg in new[]{left,right})
            {
                leg.thigh.rotation=Quaternion.AngleAxis(-bend*33,transform.right)*leg.thigh.rotation;
                leg.shin.rotation=Quaternion.AngleAxis(bend*68,transform.right)*leg.shin.rotation;
                leg.foot.rotation=Quaternion.AngleAxis(-bend*35,transform.right)*leg.foot.rotation;
            }
        }
        if (Visit!=null)
        {
            running=0;
            Visit.Pose();
            return;
        }
        if (Fishing)
        {
            Fishing.Pose();
            return;
        }
        if(Seated<=0 && Carrying && !walkthrough.Jumping && !Aiming)
        {
            running=1;
            Aim(left.arm,left.forearm,transform.forward*.32f-transform.up);
            Aim(right.arm,right.forearm,transform.forward*.32f-transform.up);
            Aim(left.forearm,left.hand,transform.forward+transform.right*.37f+transform.up*.24f);
            Aim(right.forearm,right.hand,transform.forward-transform.right*.37f+transform.up*.24f);
            running=0;
            return;
        }
        if (Seated>0)
        {
            // Do not push an upright model through the cushion if its clip is missing.
            if(!hasSeat || (animator.GetCurrentAnimatorStateInfo(0).fullPathHash!=SittingState &&
                (!animator.IsInTransition(0) || animator.GetNextAnimatorStateInfo(0).fullPathHash!=SittingState)))return;

            transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.identity,Seated);
            transform.position+=(Seat+new Vector3(0,.53f,.057f)-hips.position)*Seated;
            return;
        }
        if(Aiming)
        {
            var dir=walkthrough.eyes.transform.forward;
            running=1;
            Aim(right.arm,right.forearm,dir-.37f*transform.up+.15f*transform.right);
            Aim(right.forearm,right.hand,dir+.39f*transform.up);
            if(right.hand.childCount>0) Aim(right.hand,right.hand.GetChild(0),dir);
            running=0;
            return;
        }
    }

    void Aim(Transform joint,Transform end,Vector3 direction)
    {
        var turn=Quaternion.FromToRotation(end.position-joint.position,direction);
        joint.rotation=Quaternion.Slerp(Quaternion.identity,turn,running)*joint.rotation;
    }

}
