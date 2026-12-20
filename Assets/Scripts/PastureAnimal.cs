using System.Collections.Generic;
using UnityEngine;
using Species = FarmWildlife.Species;

// State and random stream belong to one animal. None of the wandering decisions
// affect cooking, fishing or the player's save.
public sealed class PastureAnimal : MonoBehaviour
{
    public Species Kind { get; private set; }
    public float Speed { get; private set; }
    public float Foraging { get; private set; }
    public float Attention { get; private set; }
    public float HomeDistance => Normalized(position).magnitude;
    public bool Retreating { get; private set; }

    public float Size => size;
    public int Tag { get; private set; }
    public bool Calm { get; set; }
    public bool Tending { get; private set; }
    public float Feeding { get; set; }
    public float TurnRemaining { get; private set; }
    bool faceGuest;

    public void Attend(bool active, bool face)
    {
        Tending=active;
        faceGuest=face;
        Feeding=0;
        TurnRemaining=active && face ? 180 : 0;
        Retreating=false;
        curiosity=0;
        responseDelay=1.7f;
        Rest();
        if (!active && face && Foraging>.3f) feedTime=1.17f;
    }

    Terrain terrain;
    AnimalPose pose;
    Animator motion;
    static readonly int Activity = Animator.StringToHash("Activity");
    System.Random dice;
    Vector2 center, radius, position, goal, forward;
    float size, clearance, speedLimit, yaw, dwell, time, untilNextTrip, blinkIn;
    float curiosity, feedIn, feedTime, gait, glance, alertTime, responseDelay, calmTime;
    Vector2 lastGuest;
    bool going;
    bool GrazingPet => Bird || Kind==Species.Cow;
    bool Bird => Kind==Species.Hen;
    bool Wild => Kind==Species.Boar;
    float Range(float a,float b) => Mathf.Lerp(a,b,(float)dice.NextDouble());
    Vector2 Normalized(Vector2 p) => (p-center)/radius;

    public static Vector3 Surface(Terrain land,Vector3 point)
    {
        var rel=point-land.transform.position;
        var data=land.terrainData;
        return data.GetInterpolatedNormal(rel.x/data.size.x,rel.z/data.size.z);
    }

    public void Setup(Species kind,Terrain land,SkinnedMeshRenderer skin,Vector2 home,
        Vector2 extent,Vector2 start,float heading,float scale, Material shade,int index)
    {
        Kind=kind;Tag=index;
        terrain=land;
        center=home;
        radius=extent;
        position=start;
        yaw=heading;
        size=scale;
        dice=new System.Random(941+157*index);
        clearance=size*(Bird?.804f:.946f);
        speedLimit=kind==Species.Cow?.59f:Wild?.69f:Bird?.407f:kind==Species.Sheep?.515f:.45f;
        speedLimit*=Range(.91f,1.08f);
        time=Range(0,8);
        gait=Range(0,1);
        blinkIn=Range(1.4f,4.2f);
        untilNextTrip=Range(1.3f,5.1f);
        feedIn=Range(.1f,1.7f);
        var hull=gameObject.AddComponent<CapsuleCollider>();
        hull.direction=2;
        hull.radius=size*(Bird?.545f:Wild?.453f:.565f);
        hull.height=size*(Bird?1.32f:1.69f);
        hull.center=Vector3.up*(size*(Wild?.56f:.73f));
        SetGroundPose();
        motion=GetComponent<Animator>();
        if(!motion) motion=gameObject.AddComponent<Animator>();
        if(!motion.runtimeAnimatorController)
            motion.runtimeAnimatorController=Resources.Load<RuntimeAnimatorController>("AnimalMotion/"+kind+"/"+kind);
        motion.applyRootMotion=false;
        motion.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        pose=new AnimalPose(kind,skin,size,transform,shade,land,index);
        Pose(0);
    }

    void SetGroundPose()
    {
        Vector3 p=new Vector3(position.x,0,position.y);
        p.y=terrain.SampleHeight(p)+terrain.transform.position.y;
        var up=Surface(terrain,p);
        transform.SetPositionAndRotation(p,Quaternion.FromToRotation(Vector3.up,up)*Quaternion.Euler(0,yaw,0));
    }

    // Select among several reachable destinations instead of pushing neighbours
    // apart after they overlap. The boar favours the deeper end of the forest.
    void ChooseGoal(Vector2 guest,List<PastureAnimal> herd,bool flee)
    {
        float score=float.NegativeInfinity;
        for(int i=0;i<16;i++)
        {
            float a=Range(0,2*Mathf.PI);
            var sample=new Vector2(Mathf.Sin(a),Mathf.Cos(a))*Range(.21f,.93f);
            var dest=center+sample*radius;
            var delta=dest-position;
            if(delta.magnitude<(Bird?.53f:.92f)) continue;
            float space=Vector2.Distance(dest,guest)-clearance-.38f;
            foreach(var other in herd)
                if (other!=this) space=Mathf.Min(space,(other.position-dest).magnitude-clearance-other.clearance);
            if(space<.09f) continue;
            if (flee && Vector2.Dot(delta.normalized,(guest-position).normalized)>.12f) continue;
            float rating=Range(0,1)+Vector2.Dot(forward,delta.normalized)*.65f+Mathf.Min(space,1)*.36f;
            if(flee) rating+=(dest-guest).magnitude*1.7f+(Wild?-sample.y*1.43f:0);
            else if (Bird) rating-=.41f*(dest-center).magnitude;
            if(rating<=score) continue;
            score=rating;
            goal=dest;
        }
        going=score>float.NegativeInfinity;
        untilNextTrip=going?Range(5,10):.65f;
        dwell=0;
    }

    void Rest()
    {
        going=false;
        untilNextTrip=Bird?Range(.91f,2.8f):Wild?Range(2,5):Range(3.4f,7.5f);
        feedIn=GrazingPet ? Mathf.Max(feedIn,Bird?Range(.45f,1f):Range(.9f,1.6f)) : Range(.21f,.72f);
        dwell=0;
    }

    public bool Hunting { get; set; }
    float windup;
    bool returning;
    public void Recoil() => windup=.63f;

    void Pursue(float dt,Vector2 guest)
    {
        var v=(Hunting?guest:center)-position;
        windup=Mathf.Max(0,windup-dt);
        if(!Hunting && v.magnitude<.45f) { returning=false; Rest(); return; }
        var initial=yaw;
        yaw=Mathf.MoveTowardsAngle(yaw,Mathf.Atan2(v.x,v.y)*Mathf.Rad2Deg,198*dt);
        forward=new Vector2(Mathf.Sin(yaw*Mathf.Deg2Rad),Mathf.Cos(yaw*Mathf.Deg2Rad));
        float turn=Mathf.DeltaAngle(initial,yaw);
        Attention=Mathf.MoveTowards(Attention,1,dt*5);
        Foraging=Mathf.MoveTowards(Foraging,0,dt*6);
        float speed=windup>0?-.87f:v.magnitude<1.04f && Hunting?0:2.68f*Mathf.Max(0,Vector2.Dot(forward,v.normalized));
        Speed=Mathf.MoveTowards(Speed,speed,dt*9);
        var next=position+forward*(Speed*dt);
        next.y=Mathf.Clamp(next.y,-63,-34.65f);
        if(Hunting && (guest-next).magnitude<.93f && Speed>0) Speed=0;
        else position=next;
        pose.Turning=turn/dt;
        pose.Strength=Mathf.MoveTowards(pose.Strength,Mathf.Clamp01(Mathf.Abs(Speed)+Mathf.Abs(turn)*.25f),5*dt);
        gait=Mathf.Repeat(gait+(Mathf.Abs(Speed)*dt+Mathf.Abs(turn)*.003f)/.68f,1);
    }

    public static readonly Vector2 TruffleSpot=new Vector2(-2.03f,-22.6f);
    public bool AtTruffleSpot=>Guide && (position-TruffleSpot).sqrMagnitude<.36f;
    public bool Guide,Shelter,QuietVisitor;
    bool homing;
    public void ReturnHome()
    {
        if(!homing)return;
        Guide=homing=false;
        position=center;
        SetGroundPose();
    }
    public void Travel(float dt,Vector2 guest,List<PastureAnimal> herd)
    {
        time+=dt;
        untilNextTrip-=dt;
        blinkIn-=dt;
        if (blinkIn<-.17f) blinkIn=Range(2.3f,6.7f);
        if (Wild && (Hunting || returning))
        {
            returning=true;
            Retreating=false;
            Pursue(dt,guest);
            return;
        }
        // Pause route following while an interaction owns position and turning.
        if(!Tending && (Guide || homing))
        {
            homing=true;
            Vector2 trail=Guide?TruffleSpot:center;
            var v=trail-position;
            if(!Guide && v.magnitude<.18f){homing=false;Rest();return;}
            float before=yaw;
            if(v.magnitude>.18f)yaw=Mathf.MoveTowardsAngle(yaw,Mathf.Atan2(v.x,v.y)*Mathf.Rad2Deg,210*dt);
            forward=new Vector2(Mathf.Sin(yaw*Mathf.Deg2Rad),Mathf.Cos(yaw*Mathf.Deg2Rad));
            float guideTurn=Mathf.DeltaAngle(before,yaw);
            Speed=Mathf.MoveTowards(Speed,Mathf.Min(2.4f,v.magnitude*2)*Mathf.Max(0,Vector2.Dot(forward,v.normalized)),dt*6);
            position+=forward*(Speed*dt);
            Foraging=Mathf.MoveTowards(Foraging,Speed<.3f?1:0,dt*4);
            pose.Turning=guideTurn/Mathf.Max(.001f,dt);
            pose.Strength=Mathf.MoveTowards(pose.Strength,Mathf.Clamp01(Speed+Mathf.Abs(guideTurn)*.2f),5*dt);
            gait=Mathf.Repeat(gait+(Speed*dt+Mathf.Abs(guideTurn)*.003f)/.69f,1);
            return;
        }
        var toward=guest-position;
        float dist=toward.magnitude;
        float watch=Wild?6.2f:Bird?1.98f:3.45f;
        float fleeAt=Wild?4.32f:Bird?1.23f:clearance+.94f;
        if(QuietVisitor){watch*=.6f;fleeAt*=.58f;}
        // Livestock settle back into grazing if the visitor stands still.
        if ((lastGuest-guest).sqrMagnitude>.012f || dist>watch) { calmTime=0; lastGuest=guest; }
        else calmTime+=dt;
        if (dist<watch && (Wild || calmTime<2.5f || dist<fleeAt)) alertTime=Wild?1.9f:.65f;
        else alertTime-=dt;
        bool aware=alertTime>0;
        if (!Tending) Attention=Mathf.MoveTowards(Attention,aware?1:0,dt*(aware?4.3f:1.25f));
        curiosity=Mathf.MoveTowards(curiosity,dist<fleeAt?1:0,dt*(Wild?2.55f:4.5f));
        responseDelay-=dt;
        if (Tending)
        {
            // Use the normal turning gait even while planted, never spin the root in one frame.
            float heading=Mathf.Atan2(toward.x,toward.y)*Mathf.Rad2Deg;
            float change=faceGuest ? Mathf.Clamp(Mathf.DeltaAngle(yaw,heading),
                -dt*(Bird?245:105),dt*(Bird?245:105)) : 0;
            yaw+=change;
            TurnRemaining=faceGuest?Mathf.Abs(Mathf.DeltaAngle(yaw,heading)):0;
            forward=new Vector2(Mathf.Sin(yaw*Mathf.Deg2Rad),Mathf.Cos(yaw*Mathf.Deg2Rad));
            Speed=0;
            pose.Turning=change/dt;
            gait=Mathf.Repeat(gait+Mathf.Abs(change)*.012f,1);
            pose.Strength=Mathf.MoveTowards(pose.Strength,Mathf.Clamp01(Mathf.Abs(change)/dt/145),dt*5);
            Foraging=Mathf.MoveTowards(Foraging,Feeding,dt*(Bird?8:1.9f));
            Attention=Mathf.MoveTowards(Attention,1-Feeding,dt*5);
            glance=Mathf.MoveTowards(glance,Mathf.Clamp(Vector2.SignedAngle(toward,forward),-29,29)*(1-Feeding),dt*90);
            return;
        }
        if (!Calm && !Retreating && curiosity>.8f && responseDelay<=0)
        {
            ChooseGoal(guest,herd,true);
            Retreating=going;
            responseDelay=2.1f;
        }
        else if (Retreating && (!going || dist>watch+1.8f))
        {
            Retreating=false;
            Rest();
        }
        if(Shelter && !aware && !Retreating)
        {
            // Keep the animal's ordinary steering and separation checks on its way to cover.
            goal=center+new Vector2(Mathf.Clamp(position.x-center.x,-radius.x*.4f,radius.x*.4f),radius.y*.49f);
            going=(position-goal).magnitude>.21f;
            untilNextTrip=1;
        }
        else if (!going && untilNextTrip<=0 && !aware) ChooseGoal(guest,herd,false);
        if (going && (untilNextTrip<=0 || (goal-position).magnitude<.14f)) Rest();

        var target=goal-position;
        var desired=going ? target.normalized : forward;
        bool blocked=false;
        Vector2 steer=Vector2.zero;
        foreach(var other in herd)
        {
            if (other==this) continue;
            var d=other.position-position;
            float separation=clearance+other.clearance;
            if(d.sqrMagnitude>(separation+.68f)*(separation+.68f)) continue;
            if(Vector2.Dot(desired,d)>.001f)
                steer-=d.normalized*Mathf.Clamp01((separation+.68f-d.magnitude)/.68f)*1.32f;
        }
        if (dist<clearance+1.06f && Vector2.Dot(toward,desired)>0)
            steer-=toward.normalized*1.44f;
        if (going) desired=(desired+steer).normalized;
        var edge=Normalized(position);
        if (edge.magnitude>.79f && Vector2.Dot(desired/radius,edge)>0)
            desired=Vector2.Lerp(desired,-edge.normalized,Mathf.InverseLerp(.79f,.97f,edge.magnitude)).normalized;

        float turnRate=Bird?242:Wild?124:Kind==Species.Cow?64:93;
        float requested=going?Mathf.Atan2(desired.x,desired.y)*Mathf.Rad2Deg:yaw;
        float delta=Mathf.DeltaAngle(yaw,requested);
        float prev=yaw;
        // Finish lifting the muzzle before the shoulders take a step.
        bool moving=going && (!aware || Retreating) && Foraging<.32f;
        if(moving) yaw=Mathf.MoveTowardsAngle(yaw,requested,dt*turnRate);
        float turn=Mathf.DeltaAngle(prev,yaw);
        forward=new Vector2(Mathf.Sin(yaw*Mathf.Deg2Rad),Mathf.Cos(yaw*Mathf.Deg2Rad));
        float rate=speedLimit*(Retreating?(Wild?2.49f:1.63f):1);
        float wanted=moving?Mathf.Min(rate,Mathf.Max(0,target.magnitude-.07f)*2.4f)*
            Mathf.Clamp01(1.23f-Mathf.Abs(delta)/86):0;
        Speed=Mathf.MoveTowards(Speed,wanted,dt*(wanted>Speed?1.65f:3.2f));
        var next=position+forward*Speed*dt;
        if (Normalized(next).sqrMagnitude>1 || Closing(next,guest,clearance+.38f)) blocked=true;
        foreach(var other in herd)
            if(other!=this && Closing(next,other.position,clearance+other.clearance)) blocked=true;
        if(blocked) Speed=0;
        else position=next;
        if(moving && Speed<.045f && Mathf.Abs(turn)<.05f) dwell+=dt;
        else dwell=0;
        if(dwell>.68f) Rest();

        float stride=size*(Bird?.419f:Wild?.554f:.631f);
        float travel=Speed*dt+Mathf.Abs(turn)*Mathf.Deg2Rad*size*.44f;
        gait=Mathf.Repeat(gait+travel/stride,1);
        pose.Strength=Mathf.MoveTowards(pose.Strength,
            Mathf.Clamp01(travel/(dt*speedLimit*.72f)),dt*5.6f);
        pose.Turning=turn/dt;
        feedIn-=dt;
        // Direct tending is handled above. Rest under cover and watch nearby visitors.
        if (going || (aware && !Calm) || (GrazingPet && (Shelter || aware)))
        {
            feedTime=0;
            if(GrazingPet) feedIn=Mathf.Max(feedIn,Bird?.55f:1.1f);
        }
        else if (feedIn<=0)
        {
            feedTime=Bird?Range(.55f,.85f):Kind==Species.Cow?Range(2.2f,3.4f):Range(1.55f,3.8f);
            feedIn=feedTime+(Bird?Range(3f,5f):Kind==Species.Cow?Range(6f,10f):Range(.85f,2.2f));
        }
        feedTime-=dt;
        Foraging=Mathf.MoveTowards(Foraging,feedTime>0?1:0,dt*(Bird?6.35f:aware?4.47f:1.35f));
        var angle=Vector2.SignedAngle(toward,forward);
        glance=Mathf.MoveTowards(glance,Mathf.Clamp(angle,-37,37)*Attention,dt*114);
    }

    bool Closing(Vector2 next,Vector2 point,float margin)
    {
        float distance=(next-point).sqrMagnitude;
        return distance<margin*margin && distance<(position-point).sqrMagnitude;
    }

    public void Pose(float dt)
    {
        SetGroundPose();
        float blink=Mathf.Clamp01(1-Mathf.Abs(blinkIn+.077f)/.077f);
        pose.Animated=motion && motion.isActiveAndEnabled && motion.runtimeAnimatorController;
        if(pose.Animated)
            motion.SetInteger(Activity,Wild && Hunting ? 3 : Foraging>.4f ? 2 : Mathf.Abs(Speed)>.04f ? 1 : 0);
        pose.Apply(time,dt,gait,Foraging,glance,Attention,blink);
    }
}

