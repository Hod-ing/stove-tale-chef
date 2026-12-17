using UnityEngine;
using Job = PastureVisit.Action;
using Bone = UnityEngine.HumanBodyBones;

// Sampled after the humanoid animator. Absolute goals are in the chef's frame,
// so a slow machine gets the same contacts, arcs and pour as a fast one.
sealed class PastureMotion
{
    sealed class Limb
    {
        public readonly Transform upper, lower, end, tip;
        public Limb(Animator rig, Bone a, Bone b, Bone c, Bone d)
        {
            upper=rig.GetBoneTransform(a);
            lower=rig.GetBoneTransform(b);
            end=rig.GetBoneTransform(c);
            tip=rig.GetBoneTransform(d);
        }

        public void Reach(Vector3 point, Vector3 pole, Vector3 heading, float weight)
        {
            var delta=point-upper.position;
            float a=(lower.position-upper.position).magnitude;
            float b=(end.position-lower.position).magnitude;
            float d=Mathf.Clamp(delta.magnitude,Mathf.Abs(a-b)+.001f,a+b-.0005f);
            float along=(a*a-b*b+d*d)/(2*d);
            var bend=Vector3.ProjectOnPlane(pole,delta).normalized;
            var elbow=delta.normalized*along+bend*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            void Aim(Transform from,Transform to,Vector3 goal)
            {
                var turn=Quaternion.FromToRotation(to.position-from.position,goal);
                from.rotation=Quaternion.Slerp(Quaternion.identity,turn,weight)*from.rotation;
            }
            Aim(upper,lower,elbow);
            Aim(lower,end,point-lower.position);
            if (tip) Aim(end,tip,heading);
        }

        public Vector3 Palm => tip ? Vector3.Lerp(end.position,tip.position,.86f) : end.position;
    }

    readonly Job job;
    readonly PastureAnimal animal;
    readonly Transform hero,hips,spine,neck,egg,props,scoop,mix,pail,milk,stream,comb;
    readonly Limb left,right,legL,legR;
    readonly Transform[] grain;
    readonly Vector3[] launch;
    readonly Vector3 target;
    readonly Quaternion shell;
    readonly Vector3 nest;

    public PastureMotion(FarmhouseWalkthrough player,Job action,PastureAnimal animal,Transform egg,Vector3 target)
    {
        job=action;
        this.animal=animal;
        this.egg=egg;
        this.target=target;
        shell=egg.rotation;
        nest=egg.position;
        hero=player.transform;
        var rig=player.chef.GetComponentInChildren<Animator>();
        hips=rig.GetBoneTransform(Bone.Hips);
        spine=rig.GetBoneTransform(Bone.Spine);
        neck=rig.GetBoneTransform(Bone.Neck);
        left=new Limb(rig,Bone.LeftUpperArm,Bone.LeftLowerArm,Bone.LeftHand,Bone.LeftIndexIntermediate);
        right=new Limb(rig,Bone.RightUpperArm,Bone.RightLowerArm,Bone.RightHand,Bone.RightIndexIntermediate);
        legL=new Limb(rig,Bone.LeftUpperLeg,Bone.LeftLowerLeg,Bone.LeftFoot,Bone.LeftToes);
        legR=new Limb(rig,Bone.RightUpperLeg,Bone.RightLowerLeg,Bone.RightFoot,Bone.RightToes);
        props=new GameObject("Pasture tools").transform;
        props.gameObject.SetActive(false);
        if (job==Job.Feed || job==Job.Refill)
        {
            scoop=PastureVisit.Prop("FeedScoop",props);
            mix=PastureVisit.Prop("FeedMix",scoop);
            grain=new Transform[21];
            launch=new Vector3[grain.Length];
            var material=mix.GetComponentInChildren<MeshRenderer>(true).sharedMaterial;
            for(int i=0;i<grain.Length;i++) grain[i]=Drop(material);
        }
        if(job==Job.Shear || job==Job.Brush)comb=PastureVisit.Prop(job==Job.Shear?"WoolComb":"GroomingBrush",props);
        if (job==Job.Milk)
        {
            pail=PastureVisit.Prop("MilkPail",props);
            milk=PastureVisit.Prop("FreshMilk",pail);
            stream=Drop(milk.GetComponentInChildren<MeshRenderer>(true).sharedMaterial);
        }
    }

    Transform Drop(Material material)
    {
        var obj=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        obj.transform.SetParent(props,false);
        obj.GetComponent<Collider>().enabled=false;
        obj.GetComponent<MeshRenderer>().sharedMaterial=material;
        obj.SetActive(false);
        return obj.transform;
    }

    static float Ease(float a,float b,float t) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    Vector3 Point(float x,float y,float z) => hero.TransformPoint(new Vector3(x,y,z));

    public void Sample(float t,float w,bool cancelled)
    {
        props.gameObject.SetActive(w>.015f);
        bool low=job==Job.Milk || (comb && animal.Size<.76f);
        bool feed=job==Job.Feed;
        float reach=Ease(.29f,.96f,t)*(1-Ease(low?3.74f:1.39f,low?4.44f:2.18f,t));
        float pull=low ? Mathf.Sin((t-1.1f)*Mathf.PI*3.4f) : 0;
        float drop=low?.426f:feed?.116f:.052f;
        float lean=low?48:feed?14+reach*17:8+reach*28;
        hips.position=Vector3.Lerp(hips.position,Point(0,.803f-drop+.006f*pull,low?-.135f:-.046f*reach),w);
        spine.rotation=Quaternion.AngleAxis(lean*w,hero.right)*spine.rotation;
        neck.rotation=Quaternion.AngleAxis((low?-21:feed?10:4)*w,hero.right)*neck.rotation;
        void Plant(Limb leg,int side)
        {
            float stance=low?.145f:.09f;
            leg.Reach(Point(stance*side,.146f,side*.048f-.019f),
                hero.forward+hero.right*side*(low?.64f:.24f),
                hero.rotation*Quaternion.Euler(44,side*12,0)*Vector3.forward,w);
        }
        Plant(legL,-1);
        Plant(legR,1);

        Vector3 handL,handR;
        if(comb)
        {
            float height=Mathf.Clamp(animal.Size*.96f,.28f,1.04f);
            // Follow the animal rather than stroking a fixed distance in mid-air.
            float depth=Mathf.Clamp(Vector3.Dot(animal.transform.position-hero.position,hero.forward)
                -animal.Size*.40f,.27f,.51f);
            float sweep=Mathf.Sin((t-.72f)*8.6f);
            float travel=Ease(.24f,.69f,t)*(1-Ease(2.06f,2.58f,t));
            handL=Point(-.135f,height+.085f,depth-.06f);
            handR=Vector3.Lerp(Point(.21f,height+.17f,.24f),Point(.073f+.102f*sweep,height+.045f+.037f*Mathf.Cos(t*8.6f),depth-.055f*Mathf.Max(0,-Mathf.Cos((t-.72f)*8.6f))),travel);
        }
        else if (low)
        {
            handL=Point(-.076f,.343f+.037f*pull,.383f);
            handR=Point(.076f,.343f-.037f*pull,.383f);
        }
        else if (feed)
        {
            float sweep=Ease(.66f,1.43f,t);
            handL=Point(-.187f,.689f,.21f);
            handR=Vector3.Lerp(Point(.17f,.82f,.203f),Point(.274f-.28f*sweep,.658f+.048f*Mathf.Sin(sweep*Mathf.PI),.405f),reach);
        }
        else
        {
            handL=Vector3.Lerp(Point(-.158f,.889f,.237f),target-hero.forward*.173f-hero.right*.105f,reach);
            handR=Vector3.Lerp(Point(.117f,.918f,.251f),target-hero.forward*.136f+hero.right*.064f,reach);
        }
        void Arm(Limb limb,int sign,Vector3 wrist)
        {
            var aim=hero.forward+hero.right*(feed && sign==1?-.12f:-sign*.46f)
                +Vector3.up*(low?-.42f:feed?-.35f:.18f);
            limb.Reach(wrist,hero.right*sign*.78f-hero.up-hero.forward*.48f,aim,w);
        }
        Arm(left,-1,handL);
        Arm(right,1,handR);
        if(comb)
        {
            comb.SetPositionAndRotation(right.Palm+hero.forward*.028f-hero.up*.041f,
                hero.rotation*Quaternion.Euler(-8,7*Mathf.Sin(t*8.6f),0));
            comb.localScale=Vector3.one*.74f*w;
        }
        else if (job==Job.Collect)
        {
            float lift=Ease(1.16f,1.58f,t)*(cancelled?w:1);
            var palms=(left.Palm+right.Palm)*.5f;
            egg.position=Vector3.Lerp(nest,palms+hero.up*.054f,lift)+hero.up*(.094f*Mathf.Sin(lift*Mathf.PI));
            egg.rotation=Quaternion.Slerp(shell,hero.rotation,lift);
            egg.localScale=Vector3.one*(1-Ease(2.09f,2.43f,t)*(cancelled?w:1));
        }
        else if (low) Pour(t,w,pull);
        else Scatter(t,w,feed);
    }

    void Scatter(float t,float w,bool feeding)
    {
        float tilt=feeding ? Ease(.69f,1.14f,t)*(1-Ease(1.36f,1.84f,t)) : 0;
        scoop.SetPositionAndRotation(right.Palm,hero.rotation*Quaternion.Euler(tilt*51,-8,tilt*28));
        scoop.localScale=Vector3.one*Ease(.04f,.48f,w);
        float amount=feeding?1-Ease(.86f,1.43f,t):Ease(1.13f,1.6f,t);
        mix.localPosition=Vector3.down*((1-amount)*.034f);
        mix.gameObject.SetActive(amount>.17f);
        if (!feeding) return;
        var center=target+animal.transform.forward*(animal.Size*.88f);
        for (int i=0;i<grain.Length;i++)
        {
            var g=grain[i];
            float u=(t-.83f-i*.023f)/(.37f+.023f*(i%5));
            if (u<0 || launch[i]==Vector3.zero) launch[i]=scoop.TransformPoint(0,.033f,.233f);
            g.gameObject.SetActive(u>=0 && t<2.49f+.018f*i);
            if (!g.gameObject.activeSelf) continue;
            float phase=i*2.4f;
            float r=.048f+.0065f*i;
            var end=center+hero.right*(r*Mathf.Cos(phase))+hero.forward*(r*Mathf.Sin(phase));
            end.y=target.y+.017f;
            float arc=Mathf.Clamp01(u);
            float bounce=.03f*Mathf.Sin(Mathf.PI*Mathf.Clamp01((u-1)*3));
            g.position=Vector3.Lerp(launch[i],end,arc)+Vector3.up*(.81f*arc*(1-arc)+bounce);
            g.localScale=new Vector3(.027f,.019f,.022f)*w*(1-Ease(2.32f+.018f*i,2.49f+.018f*i,t));
            g.rotation=Quaternion.Euler(0,i*37,0);
        }
    }

    void Pour(float t,float w,float pull)
    {
        float put=Ease(.18f,.92f,t)*(1-Ease(3.94f,4.76f,t));
        var carry=right.Palm-hero.up*.143f-hero.right*.118f;
        var basePoint=Point(0,0,.481f);
        basePoint.y=target.y+.004f;
        pail.SetPositionAndRotation(Vector3.Lerp(carry,basePoint,put),hero.rotation);
        pail.localScale=Vector3.one*Ease(.02f,.46f,w);
        float fill=Mathf.InverseLerp(1.05f,3.86f,t);
        float level=.031f+fill*.124f;
        milk.gameObject.SetActive(fill>0);
        milk.localPosition=Vector3.up*level;
        milk.localScale=Vector3.one*(.84f+.16f*fill);
        float pressure=Mathf.Abs(pull)*Ease(.97f,1.23f,t)*(1-Ease(3.65f,3.91f,t));
        stream.gameObject.SetActive(pressure>.035f);
        Vector3 from=(pull>0?right:left).Palm+hero.forward*.017f-hero.up*.027f;
        Vector3 to=basePoint+hero.up*level;
        stream.SetPositionAndRotation((from+to)*.5f,Quaternion.FromToRotation(Vector3.up,from-to));
        stream.localScale=new Vector3(.014f*pressure,(from-to).magnitude*.52f,.014f*pressure);
    }

    public void Release()
    {
        if (egg) egg.localScale=Vector3.one;
        Object.Destroy(props.gameObject);
    }
}
