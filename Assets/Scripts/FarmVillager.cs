using UnityEngine;

// The three rigs share bone names, but their unit scales, pivots and local axes differ.
public sealed class FarmVillager : MonoBehaviour
{
    public enum Role { Aunt, Fisher, Merchant, Sage, Honey }
    [field:SerializeField] public Role Identity { get; private set; }
    public Vector3 Face => head.position + Vector3.up * .09f;
    public Transform Listener { get; set; }

    [SerializeField] Transform chest, head;
    [SerializeField] Quaternion restChest, restHead;
    public bool Speaking;
    internal float MouthOpen;
    [SerializeField] float phase;
    float turn, gesture;
    [SerializeField] SkinnedMeshRenderer expression;
    [SerializeField] int mouth=-1;

    public static FarmVillager Spawn(Role role, Vector3 ground, float yaw, Transform listener)
    {
        string path = "Villagers/" + role;
        var model = role==Role.Sage || role==Role.Honey
            ? Resources.Load<GameObject>(role+"Guest") : null;
        if(!model)model=Resources.Load<GameObject>(path);
        var fabric = Resources.Load<Material>(path + "Fabric");
        if (!model || !fabric)
        {
            Debug.LogError($"缺少村民模型或材质 {path}");
            return null;
        }

        string title = role == Role.Aunt ? "萝卜婶" : role == Role.Fisher ? "阿鲤" : role==Role.Sage?"青禾":role==Role.Honey?"小棠":"铜扣";
        float height = role == Role.Aunt ? 1.60f : role == Role.Fisher ? 1.72f : role==Role.Sage?1.66f:role==Role.Honey?1.58f:1.75f;
        var actor = new GameObject(title).AddComponent<FarmVillager>();
        actor.Identity = role;
        actor.Listener = listener;
        actor.phase = (int)role * 2.1f;
        var body = Instantiate(model, actor.transform, false);
        body.name=role+"(Clone)";
        var skin = body.GetComponentInChildren<SkinnedMeshRenderer>();
        if (!skin || !actor.Fit(body.transform, skin, height))
        {
            Debug.LogError($"{title} 的模型缺少蒙皮或必要的骨骼");
            Discard(actor.gameObject);
            return null;
        }
        skin.sharedMaterial = fabric;
        actor.expression=skin;
        for(int j=0;j<skin.sharedMesh.blendShapeCount;j++)
        {
            var name=skin.sharedMesh.GetBlendShapeName(j).ToLowerInvariant();
            if(name.Contains("jawopen") || name.Contains("mouthopen")){actor.mouth=j;break;}
        }
        if(Application.isPlaying)actor.BindMotion();
        var capsule = actor.gameObject.AddComponent<CapsuleCollider>();
        capsule.height = height;
        capsule.radius = role == Role.Merchant ? .31f : .26f;
        capsule.center = Vector3.up * (height * .5f);
        actor.transform.SetPositionAndRotation(ground, Quaternion.Euler(0, yaw, 0));
        return actor;
    }

    public void Wardrobe(int look)
    {
        string[] names={"青禾","小棠","春苗","阿晴","紫苏","白露"};
        name=names[look];
        float[] shapes={1,.96f,1.04f,.98f,.96f,1.05f};
        transform.localScale=new Vector3(shapes[look],look==1?.91f:look==4?1.045f:1,shapes[look]);
        var tint=new MaterialPropertyBlock();
        tint.SetFloat("_Style",look);
        expression.SetPropertyBlock(tint);
        if(look<2)return;
        var hat=PastureVisit.Prop(look==2 || look==3?"SunHat":"BlueHat");
        var bounds=expression.sharedMesh.bounds;
        var m=expression.transform.localToWorldMatrix;
        float top=m.MultiplyPoint3x4(bounds.center).y+Mathf.Abs(m.m10)*bounds.extents.x+
            Mathf.Abs(m.m11)*bounds.extents.y+Mathf.Abs(m.m12)*bounds.extents.z;
        var center=head.position;center.y=top-(look>=4?.068f:.079f);
        hat.SetPositionAndRotation(center+transform.forward*.025f,transform.rotation*Quaternion.Euler(-7,0,look%2==0?7:-9));
        hat.localScale=Vector3.one*(look>=4?1.19f:1.27f);
        hat.SetParent(head,true);
    }

    static void Discard(Object item)
    {
        if (Application.isPlaying) Destroy(item);
        else DestroyImmediate(item);
    }

    bool Fit(Transform body, SkinnedMeshRenderer skin, float height)
    {
        var bones = body.GetComponentsInChildren<Transform>(true);
        Transform Bone(string key) => System.Array.Find(bones, b => b.name == key);
        head = Bone("Head");
        chest = Bone("Spine2");
        var left = Bone("LeftFoot");
        var right = Bone("RightFoot");
        var toeL = Bone("LeftToeBase");
        var toeR = Bone("RightToeBase");
        if (!head || !chest || !left || !right || !toeL || !toeR) return false;
        restHead = head.localRotation;
        restChest = chest.localRotation;

        Vector3 forward = toeL.position - left.position + toeR.position - right.position;
        forward.y = 0;
        if (forward.sqrMagnitude < .000001f) return false;
        body.rotation = Quaternion.Inverse(Quaternion.LookRotation(forward)) * body.rotation;

        // The relaxed pose is the FBX bind pose. Map its vertical bounds to metres once.
        // Using the skinned renderer's padded bounds can leave feet floating above the ground.
        var bounds = skin.sharedMesh.bounds;
        var m = skin.transform.localToWorldMatrix;
        var e = bounds.extents;
        float halfHeight = Mathf.Abs(m.m10 * e.x) + Mathf.Abs(m.m11 * e.y) + Mathf.Abs(m.m12 * e.z);
        if (halfHeight < .001f) return false;
        float bottom = m.MultiplyPoint3x4(bounds.center).y - halfHeight;
        var anchor = (left.position + right.position) * .5f;
        anchor.y = bottom;
        float scale = height / (2 * halfHeight);
        body.localScale *= scale;
        body.localPosition = (body.localPosition - anchor) * scale;
        return true;
    }

    Animator motion;
    BistroGuest traveller;
    internal bool HasMotion => motion && motion.isActiveAndEnabled && motion.isHuman && motion.runtimeAnimatorController;
    void Start()
    {
        if(!HasMotion)BindMotion();
        // Fisher's bind pose is centred at the hips. Humanoid playback already
        // puts the soles at the animator origin. BistroGuest owns seated offsets.
        if(Identity==Role.Fisher && HasMotion && !GetComponent<BistroGuest>())
        {
            var body=motion.transform;
            var offset=body.localPosition;
            offset.y=0;
            body.localPosition=offset;
        }
    }
    void BindMotion()
    {
        if(!expression)return;
        var body=expression.transform;
        while(body.parent && body.parent!=transform)body=body.parent;
        var source=Resources.Load<GameObject>("Villagers/"+Identity);
        var rig=source?source.GetComponent<Animator>():null;
        var controller=Resources.Load<RuntimeAnimatorController>("VillageMotion");
        if(!rig || !rig.avatar || !rig.avatar.isHuman || !controller)return;
        motion=body.GetComponent<Animator>();
        if(!motion)motion=body.gameObject.AddComponent<Animator>();
        motion.avatar=rig.avatar;
        motion.runtimeAnimatorController=controller;
        motion.applyRootMotion=false;
        motion.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        motion.enabled=true;
        motion.Rebind();
        motion.Play("Idle",0,Mathf.Repeat(phase,1));
    }
    void Update()
    {
        if(!HasMotion)return;
        if(!traveller)traveller=GetComponent<BistroGuest>();
        float pace=traveller && traveller.seated<.1f?traveller.walking:0;
        motion.SetBool("Seated",traveller && traveller.seated>.12f);
        bool dine=traveller && traveller.seated>.5f && traveller.eating && !Speaking;
        motion.SetFloat("BiteOffset",Mathf.Repeat((int)Identity*.37f,1));
        motion.SetBool("Eating",dine);
        float weight=motion.GetLayerWeight(1);
        motion.SetLayerWeight(1,Mathf.MoveTowards(weight,dine?1:0,Time.deltaTime*4));
        motion.SetFloat("Speed",pace);
        motion.speed=pace>.12f?.63f:1;
    }
    void LateUpdate()
    {
        float wave = Mathf.Sin(Time.unscaledTime * 1.85f + phase);
        gesture=Mathf.MoveTowards(gesture,Speaking?1:0,Time.unscaledDeltaTime*6);
        float nod=gesture*(2.8f*Mathf.Sin(Time.unscaledTime*7.3f+phase)+1.9f);
        if(mouth>=0)expression.SetBlendShapeWeight(mouth,MouthOpen*39);
        float target = 0;
        if (Listener)
        {
            var offset = transform.InverseTransformPoint(Listener.position);
            offset.y = 0;
            if (offset.z > 0 && offset.sqrMagnitude < 12.25f)
                target = Mathf.Clamp(Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg, -27, 27);
        }
        turn = Mathf.MoveTowards(turn, target, 68 * Time.unscaledDeltaTime);
        Vector3 axis = chest.parent.InverseTransformDirection(transform.right);
        chest.localRotation = Quaternion.AngleAxis(.8f * wave+nod*.44f, axis) * (HasMotion ? chest.localRotation : restChest);
        head.localRotation = Quaternion.AngleAxis(turn, head.parent.InverseTransformDirection(Vector3.up))
            * Quaternion.AngleAxis((Identity == Role.Merchant ? 5f : 1.5f) - 1.3f * wave+nod, head.parent.InverseTransformDirection(transform.right)) * (HasMotion ? head.localRotation : restHead);
    }
}



