using System.Collections.Generic;
using UnityEngine;
using Species = FarmWildlife.Species;

// Rotate in body space: the FBXs have different local axes on the same named joints.
// Rebuild from the bind pose each frame so small neck and breathing motions never drift.
sealed class AnimalPose
{
    readonly Species kind;
    readonly Transform root, hips, neck, head;
    readonly Transform[] bones;
    readonly Quaternion[] rest;
    readonly Vector3 hipRest,neckRest;
    readonly Dictionary<string,Transform> rig=new Dictionary<string,Transform>();
    readonly Leg[] legs;
    readonly SkinnedMeshRenderer skin;
    readonly MaterialPropertyBlock coat=new MaterialPropertyBlock();
    readonly float size, rhythm, seed;
    static readonly int Blink=Shader.PropertyToID("_Blink");
    static readonly int Tint=Shader.PropertyToID("_Color");
    public bool Animated;
    public float Strength,Turning;
    bool Bird => kind==Species.Hen;

    public AnimalPose(Species species,SkinnedMeshRenderer mesh,float scale,Transform body,Material shadow,Terrain terrain,int variant)
    {
        kind=species;
        root=body;
        skin=mesh;
        size=scale;
        seed=variant*2.348f;
        rhythm=(Bird?1.79f:kind==Species.Cow?.89f:1.19f)*(1+.074f*Mathf.Cos(seed));
        // Keep the animation bounds valid even when the muzzle reaches past the FBX rest bounds.
        var bounds=skin.localBounds;
        bounds.Expand(bounds.size.magnitude*.48f);
        skin.localBounds=bounds;
        var tint=variant==2?new Color(.91f,.827f,.733f):
            variant==4?new Color(1,.77f,.49f):variant==5?new Color(.98f,.88f,.71f):Color.white;
        coat.SetColor(Tint,tint);
        bones=skin.rootBone.GetComponentsInChildren<Transform>();
        rest=new Quaternion[bones.Length];
        for(int i=0;i<bones.Length;i++)
        {
            rig[bones[i].name]=bones[i];
            rest[i]=bones[i].localRotation;
        }
        hips=rig["Hips"];
        neck=rig["Neck"];
        head=rig["Head"];
        if (kind==Species.Cow)
        {
            var udder=PastureVisit.Prop("Udder",root);
            udder.localScale=Vector3.one*size;
            udder.SetParent(hips,true);
        }
        hipRest=hips.localPosition;
        neckRest=neck.localPosition;
        // Four-beat lateral walk. The opposite legs start half a cycle apart.
        legs=new Leg[Bird?2:4];
        for(int i=0;i<legs.Length;i++)
        {
            var side=i%2==0?"Left":"Right";
            bool front=i>=2;
            legs[i]=new Leg(root,terrain,scale,rig[side+(front?"Arm":"UpLeg")],
                rig[side+(front?"ForeArm":"Leg")], rig[side+(front?"FrontToeBase":"HindToeBase")],
                (i%2)*.5f+(front?.25f:0),Bird,front);
        }
        var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name="Contact";
        quad.GetComponent<Collider>().enabled=false;
        var shade=quad.transform;
        shade.SetParent(root,false);
        shade.localPosition=Vector3.up*.009f;
        shade.localRotation=Quaternion.Euler(90,0,0);
        shade.localScale=new Vector3(Bird?1.52f:1.69f,Bird?1.47f:2.24f,1)*size;
        var renderer=quad.GetComponent<MeshRenderer>();
        renderer.sharedMaterial=shadow;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void Rotate(string name,float pitch,float yaw=0,float roll=0)
    {
        if(!rig.TryGetValue(name,out var bone)) return;
        bone.rotation=root.rotation*Quaternion.Euler(pitch,yaw,roll)*Quaternion.Inverse(root.rotation)*bone.rotation;
    }

    public void Apply(float time,float dt,float gait,float feed,float glance,float alert,float blink)
    {
        for(int i=0;i<bones.Length;i++) bones[i].localRotation=rest[i];
        hips.localPosition=hipRest;
        neck.localPosition=neckRest;
        float t=time*rhythm;
        float phase=gait*2*Mathf.PI;
        float wave=Mathf.Sin(phase)*Strength;
        float breath=Mathf.Sin(t*2.14f);
        float dip=Mathf.SmoothStep(0,1,feed);
        float chew=Mathf.Sin(t*5.8f+seed)*dip;
        float bob=Mathf.Cos(phase*2)*Strength;
        float scan=Mathf.Sin(t*1.41f)+.42f*Mathf.Sin(t*3.07f+seed);
        float swish=Mathf.Pow(Mathf.Max(0,Mathf.Cos(t*1.67f)),5);
        hips.position+=size*(root.up*(.0045f*breath-.009f-.013f*Strength-.009f*bob-.018f*dip)
            +root.right*(Bird?.035f:.017f)*wave);
        Rotate("Hips",.69f*bob,1.6f*wave,1.31f*wave);
        Rotate("Spine1",-.92f*breath,-2*wave,-1.07f*wave);
        float pitch=kind==Species.Cow?41:kind==Species.Sheep?45:Bird?47:kind==Species.Pig?34:29;
        float lower=kind==Species.Cow?.218f:kind==Species.Sheep?.281f:Bird?.112f:kind==Species.Boar?.002f:.09f;
        Rotate("Spine3",dip*pitch+.85f*breath);
        neck.position+=size*(root.forward*(.103f*dip+(Bird?.048f*bob:0))-root.up*(lower*dip));
        float forage=kind==Species.Boar||kind==Species.Pig?chew*4:chew*1.3f;
        float look=glance+scan*(Bird?10:5.5f)*(1-alert)+Mathf.Clamp(Turning*.12f,-11,11);
        Rotate("Neck",dip*(Bird?34:19)+forage+1.67f*bob-6*alert,look*.54f);
        Rotate("Neck1",dip*(Bird?12:8),look*.27f);
        if(!Animated) ApplyDetails(dip,breath,forage,look,scan,wave,t,swish,alert);
        foreach(var leg in legs) leg.Step(dt,gait,Strength);
        coat.SetFloat(Blink,blink);
        skin.SetPropertyBlock(coat);
    }

    void ApplyDetails(float dip,float breath,float forage,float look,float scan,float wave,float t,float swish,float alert)
    {
        head.rotation=root.rotation*Quaternion.Euler(5*dip-1.2f*breath+forage,look*.19f,2.47f*scan-1.77f*wave)
            *Quaternion.Inverse(root.rotation)*head.rotation;
        Rotate("Jaw",dip*(2+2*Mathf.Sin(t*8)));
        if(Bird)
        {
            float shake=swish*Mathf.Sin(t*17)*7;
            Rotate("LeftShoulder",0,3*wave,-shake);
            Rotate("RightShoulder",0,-3*wave,shake);
        }
        else
        {
            // The outer ears have separate skin weights, so they can orient independently.
            float twitch=Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*1.33f+seed)),14)*Mathf.Sin(t*21);
            Rotate("LeftEar",0,-6*alert-4*twitch,10*twitch+wave*3+2*breath);
            Rotate("RightEar",0,6*alert-3*twitch,-5*twitch-wave*2-1.7f*scan);
            float flick=(swish+.14f)*Mathf.Sin(t*9.55f);
            Rotate("Tail1",4*breath,19*flick+6*wave);
            Rotate("Tail2",2*breath,11*flick);
            Rotate("Tail3",0,9*Mathf.Sin(t*9.55f-.64f)*swish);
        }
    }

    // A planted hoof keeps a world-space target through turns. During swing, the
    // next landing is projected onto the terrain and the knee folds towards its pole.
    sealed class Leg
    {
        readonly Transform root,upper,knee,toe;
        readonly Terrain ground;
        readonly Vector3 sole,toeRest;
        readonly Quaternion soleRotation;
        readonly float offset,phase,scale;
        readonly bool bird,front;
        Vector3 plant,lift;
        bool swinging;

        public Leg(Transform body,Terrain terrain,float size,Transform top,Transform middle,
            Transform end,float delay,bool hen,bool fore)
        {
            root=body;ground=terrain;upper=top;knee=middle;toe=end;
            scale=size;phase=delay;bird=hen;front=fore;
            sole=root.InverseTransformPoint(toe.position);
            toeRest=toe.localPosition;
            soleRotation=Quaternion.Inverse(root.rotation)*toe.rotation;
            offset=sole.y;
            plant=lift=toe.position;
        }

        public void Step(float dt,float cycle,float power)
        {
            toe.localPosition=toeRest;
            float u=Mathf.Repeat(cycle+phase,1);
            float swing=bird?.46f:.37f;
            Vector3 home=root.TransformPoint(sole);
            float reach=scale*(bird?.105f:.151f);
            float height=0;
            if (power<.04f)
            {
                plant=Vector3.MoveTowards(plant,home,scale*dt*.91f);
                swinging=false;
            }
            else if(u<swing)
            {
                if(!swinging) lift=plant;
                swinging=true;
                float f=u/swing;
                plant=Vector3.Lerp(lift,home+root.forward*(power*reach),Mathf.SmoothStep(0,1,f));
                height=scale*power*(bird?.072f:.085f)*Mathf.Sin(Mathf.PI*f);
            }
            else swinging=false;
            plant=home+Vector3.ClampMagnitude(plant-home,reach*1.16f);
            plant.y=ground.SampleHeight(plant)+ground.transform.position.y+offset-.003f;
            Vector3 target=plant+root.up*height;
            float a=Vector3.Distance(upper.position,knee.position);
            float b=Vector3.Distance(knee.position,toe.position);
            Vector3 axis=target-upper.position;
            float d=Mathf.Clamp(axis.magnitude,Mathf.Abs(a-b)+.00001f,a+b-.00001f);
            axis.Normalize();
            Vector3 bend=Vector3.ProjectOnPlane(root.forward*(front?-1:1),axis).normalized;
            float along=(a*a+d*d-b*b)/(2*d);
            Vector3 elbow=axis*along+bend*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            var orientation=root.rotation*soleRotation;
            var thigh=Quaternion.FromToRotation(knee.position-upper.position,elbow);
            upper.rotation=Quaternion.RotateTowards(Quaternion.identity,thigh,32)*upper.rotation;
            var shin=Quaternion.FromToRotation(toe.position-knee.position,target-knee.position);
            knee.rotation=Quaternion.RotateTowards(Quaternion.identity,shin,47)*knee.rotation;
            // Finish the last few millimetres of extension without forcing
            // a nearly straight joint to flip as the hoof meets a slope.
            toe.position=Vector3.MoveTowards(toe.position,target,.043f*scale);
            toe.rotation=orientation;
        }
    }
}
