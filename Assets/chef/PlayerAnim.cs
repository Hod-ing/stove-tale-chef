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
    CharacterController controller;
    FarmhouseWalkthrough walkthrough;
    Vector3 modelOffset;
    Quaternion modelFacing;
    Transform hips, spine, neck;
    Limb left, right;
    float yaw, stride, running, duck;

    // The chef has a short stride. Blend a distance-driven running gait over the
    // humanoid walk, keeping root translation entirely on the controller.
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
        // Match cadence to ground speed, including braking against a wall.
        animator.speed=speed<.12f ? 1 : Mathf.Clamp(speed/1.46f,.68f,1.94f);
        var local=controller.transform.InverseTransformDirection(velocity);
        // Hold the last travel heading during braking. Snapping to zero makes
        // the chef visibly step backward on a diagonal stop.
        float facing=speed>.15f ? Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg : yaw;
        if(paused || Visit!=null || Fishing || Carrying)facing=0;
        if (Visit!=null) facing=Mathf.Clamp(facing,-28,28);
        if (Aiming) facing=0;
        yaw=Mathf.MoveTowardsAngle(yaw,facing,Time.deltaTime*760);
        transform.SetLocalPositionAndRotation(modelOffset,Quaternion.Euler(0,yaw,0)*modelFacing);
        if (!hips || !walkthrough || !animator.enabled) return;
        if(airborne && !walkthrough.Jumping && !paused)landing=.19f;
        airborne=walkthrough.Jumping;
        landing=paused || airborne ? 0 : Mathf.Max(0,landing-Time.deltaTime);
        float absorb=Mathf.Sin(Mathf.PI*landing/.19f);
        duck=Mathf.MoveTowards(duck,walkthrough.Sneaking && !paused?1:0,Time.deltaTime*6);
        float bend=Mathf.Max(duck,absorb*.55f);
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
        if(Carrying && !walkthrough.Jumping && !Aiming)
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
            running=Seated;
            transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.identity,Seated);
            transform.position+=(Seat+new Vector3(0,.53f,.057f)-hips.position)*Seated;
            spine.rotation=Quaternion.AngleAxis((8+Mathf.Sin(Time.time*3))*Seated,transform.right)*spine.rotation;
            Sit(left,-1);
            Sit(right,1);
            running=0;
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
        if (walkthrough.Jumping)
        {
            float lift=Mathf.Clamp01((walkthrough.Lift+5)/10);
            float tuck=Mathf.Sin(lift*Mathf.PI);
            running=1;
            spine.rotation=Quaternion.AngleAxis(8*tuck,transform.right)*spine.rotation;
            foreach (int sign in new[]{-1,1})
            {
                var side=sign<0?left:right;
                Aim(side.thigh,side.shin,transform.rotation*new Vector3(.08f*sign,-1,(sign>0?.86f:.22f)*tuck));
                Aim(side.shin,side.foot,transform.rotation*new Vector3(0,-1,-.92f*tuck));
                Aim(side.arm,side.forearm,transform.rotation*new Vector3(sign*(.25f+tuck),-.88f,.39f*tuck));
                Aim(side.forearm,side.hand,transform.rotation*new Vector3(.34f*sign,-.46f,.94f));
            }
            running=0;
            return;
        }
        float blend=Mathf.InverseLerp(FarmhouseWalkthrough.WalkSpeed,FarmhouseWalkthrough.RunSpeed,speed);
        if (running<=0 && blend>0)
            stride=Mathf.Repeat(animator.GetCurrentAnimatorStateInfo(0).normalizedTime-.34f,1);
        running=Mathf.MoveTowards(running,blend,Time.deltaTime*9);
        if (running<=0) return;
        stride=Mathf.Repeat(stride+speed*Time.deltaTime/2.36f,1);
        // The body compresses on contact, then lifts during each aerial phase.
        float bounce=Mathf.Cos(4*Mathf.PI*(stride-.13f));
        var origin=controller.transform.position;
        hips.position+=Vector3.up*running*(.758f-.043f*bounce-(hips.position.y-origin.y));
        spine.rotation=Quaternion.AngleAxis(13*running,transform.right)*spine.rotation;
        if(neck) neck.rotation=Quaternion.AngleAxis(-8*running,transform.right)*neck.rotation;
        Pose(left,-1,stride,origin);
        Pose(right,1,Mathf.Repeat(stride+.5f,1),origin);
    }

    void Sit(Limb side,float sign)
    {
        Aim(side.thigh,side.shin,new Vector3(.17f*sign,-.14f,1));
        Aim(side.shin,side.foot,new Vector3(0,-1,.14f));
        if (side.toes) Aim(side.foot,side.toes,new Vector3(.12f*sign,-.59f,1));
        Aim(side.arm,side.forearm,new Vector3(.21f*sign,-1,.33f));
        Aim(side.forearm,side.hand,new Vector3(-.32f*sign,-.41f,.85f));
    }

    void Aim(Transform joint,Transform end,Vector3 direction)
    {
        var turn=Quaternion.FromToRotation(end.position-joint.position,direction);
        joint.rotation=Quaternion.Slerp(Quaternion.identity,turn,running)*joint.rotation;
    }

    void Pose(Limb side,float sign,float phase,Vector3 origin)
    {
        // The stance foot moves back by exactly the distance the capsule advances.
        const float contact=.25f;
        float flight=Mathf.InverseLerp(contact,1,phase);
        float lift=Mathf.Sin(Mathf.PI*flight);
        float z=.265f-2.36f*phase+2.36f*Mathf.SmoothStep(0,1,flight);
        float y=.145f+.26f*lift*(1.05f-.42f*flight);
        float roll=Mathf.SmoothStep(0,25,Mathf.InverseLerp(.14f,contact,phase))
            +lift*39-25*Mathf.SmoothStep(0,1,flight);
        y+=.085f*Mathf.Sin(roll*Mathf.Deg2Rad);
        Vector3 foot=origin+transform.rotation*new Vector3(.077f*sign,y,z);
        Vector3 target=foot-side.thigh.position;
        float upper=Vector3.Distance(side.thigh.position,side.shin.position);
        float lower=Vector3.Distance(side.shin.position,side.foot.position);
        float d=Mathf.Clamp(target.magnitude,.01f,upper+lower-.001f);
        float along=(upper*upper-lower*lower+d*d)/(2*d);
        var bend=Vector3.ProjectOnPlane(transform.forward,target).normalized;
        var knee=target.normalized*along+bend*Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
        Aim(side.thigh,side.shin,knee);
        Aim(side.shin,side.foot,foot-side.shin.position);
        if(side.toes) Aim(side.foot,side.toes,transform.rotation*Quaternion.Euler(43+roll,0,0)*Vector3.forward);

        float swing=-Mathf.Cos((phase-.843f)*2*Mathf.PI);
        Aim(side.arm,side.forearm,transform.rotation*new Vector3(sign*.28f,-.90f,.87f*swing-.30f));
        Aim(side.forearm,side.hand,transform.rotation*new Vector3(-sign*.12f,.62f*swing+.1f,.91f));
    }
}
