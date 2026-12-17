using UnityEngine;

// One visit owns the approach, pose, camera and props. Only the interface can
// exchange inventory, after the entire visit finishes without interruption.
public sealed class PastureVisit
{
    public enum Action { Feed, Collect, Milk, Refill, Brush, Shear }
    public readonly Action Job;
    public readonly PastureAnimal Animal;
    public string Interruption { get; private set; }
    public bool Stepping { get; private set; }
    public float Progress => Mathf.Clamp01(elapsed/duration);
    public string Caption => Interruption!=null ? "收起工具" : !arrived ? "走近一点…" :
        Job==Action.Collect ? "轻轻捡起鸡蛋" : Job==Action.Milk ? "挤牛奶" :
        Job==Action.Brush ? "轻梳被毛" : Job==Action.Shear ? "梳取羊毛" :
        Job==Action.Refill ? "装取饲料" : "撒下饲料";

    readonly FarmhouseWalkthrough player;
    readonly Transform hero;
    readonly PlayerAnim actor;
    readonly Camera camera;
    readonly Vector3 eyeStart, destination, face, focus;
    readonly Quaternion eyeRotation;
    readonly float fov, duration;
    readonly PastureMotion motion;
    Vector3 view;
    float elapsed, approach, blend, speed, stalled;
    bool arrived;

    public static Vector3 Flat(Vector3 v) => new Vector3(v.x,0,v.z);
    public static Transform Prop(string key,Transform parent=null)
    {
        var root=new GameObject(key).transform;
        root.SetParent(parent,false);
        var model=Object.Instantiate(Resources.Load<GameObject>("Pasture/"+key),root,false);
        if(key.StartsWith("Plate",System.StringComparison.Ordinal))
            model.AddComponent<CuisineFinish>().Apply();
        return root;
    }

    public PastureVisit(Action job,FarmhouseWalkthrough player,PastureAnimal animal,FarmWildlife yard,Transform egg)
    {
        Job=job;
        Animal=animal;
        this.player=player;
        hero=player.transform;
        actor=player.chef.GetComponentInChildren<PlayerAnim>();
        camera=player.eyes;
        eyeStart=camera.transform.localPosition;
        eyeRotation=camera.transform.localRotation;
        fov=camera.fieldOfView;
        duration=job==Action.Milk?4.85f:job==Action.Feed?3.38f:2.78f;
        if (animal) animal.Attend(true,job==Action.Feed);
        if (job==Action.Milk || job==Action.Shear || job==Action.Brush)
        {
            var side=Flat(animal.transform.right).normalized;
            if (Vector3.Dot(side,hero.position-animal.transform.position)<0) side=-side;
            face=-side;
            focus=animal.transform.position-animal.transform.forward*.10f;
            destination=focus+side*(job==Action.Milk?.871f:Mathf.Clamp(.43f+animal.Size*.45f,.54f,.96f));
        }
        else if (job==Action.Collect)
        {
            focus=egg.position;
            face=new Vector3(.78f,0,.626f).normalized;
            destination=focus-face*.622f;
        }
        else if (job==Action.Refill)
        {
            var side=Flat(yard.Manger.forward).normalized;
            face=Vector3.Dot(side,hero.position-yard.Manger.position)>0?-side:side;
            var offset=Mathf.Clamp(Vector3.Dot(hero.position-yard.Manger.position,yard.Manger.right),-.52f,.52f);
            focus=yard.Manger.position+yard.Manger.right*offset-face*.18f+Vector3.up*.77f;
            destination=focus-face*.565f;
        }
        else
        {
            focus=animal.transform.position;
            face=Flat(focus-hero.position).normalized;
            if(face.sqrMagnitude<.01f)face=Flat(hero.forward).normalized;
            destination=focus-face*(.762f+animal.Size*1.17f);
        }
        motion=new PastureMotion(player,job,animal,egg,focus);
        actor.Visit=this;
    }

    // Only a real obstacle between the player and the animal blocks feeding.
    public static bool Blocked(Transform visitor,PastureAnimal animal)
    {
        Vector3 origin=visitor.position+Vector3.up*.78f;
        Vector3 path=animal.transform.position+Vector3.up*Mathf.Clamp(animal.Size,.38f,.9f)-origin;
        foreach(var hit in Physics.SphereCastAll(origin,.07f,path.normalized,path.magnitude,~0,QueryTriggerInteraction.Ignore))
        {
            if(hit.transform.IsChildOf(visitor) || hit.transform.IsChildOf(animal.transform))continue;
            return true;
        }
        return false;
    }

    public void Cancel()
    {
        if (Interruption==null) Interruption="已取消  没有消耗物品";
    }

    public bool Step(float dt)
    {
        Stepping=false;
        if (Interruption!=null)
        {
            blend=Mathf.MoveTowards(blend,0,dt*2.5f);
            return blend==0;
        }
        if (!arrived)
        {
            approach+=dt;
            var delta=Flat(destination-hero.position);
            float distance=delta.magnitude;
            // A small adjustment away from an animal shouldn't make the follow
            // camera spin round twice. The walking rig still tracks displacement.
            var heading=distance>.13f && Vector3.Dot(delta,face)>0 ? delta.normalized : face;
            var turn=Quaternion.LookRotation(heading);
            hero.rotation=Quaternion.RotateTowards(hero.rotation,turn,300*dt);
            float reach=Job==Action.Feed?.145f:.045f;
            if (distance>reach*.75f)
            {
                speed=Mathf.MoveTowards(speed,Mathf.Min(1.74f,distance*7),dt*6);
                float step=Mathf.Min(distance,speed*dt);
                player.walker.Move(delta.normalized*step+Vector3.down*(2*dt));
                float advanced=distance-Flat(destination-hero.position).magnitude;
                stalled=advanced<step*.08f?stalled+dt:0;
                Stepping=true;
            }
            if (distance<reach && Vector3.Dot(hero.forward,face)>.993f && (!Animal || Animal.TurnRemaining<8))
            {
                if(Job==Action.Feed && Blocked(hero,Animal))
                {Interruption="请绕到动物这一侧再喂食";return false;}
                arrived=true;
                Stepping=false;
                view=ChooseView();
            }
            else if (approach>4.2f || stalled>.68f)
                Interruption=Job==Action.Feed && Blocked(hero,Animal)?"请绕到动物这一侧再喂食":
                    distance>reach?"这里站不下，试试从侧面靠近":"还没站稳，请再试一次";
            return false;
        }
        elapsed+=dt;
        blend=Ease(0,.67f,elapsed)*(1-Ease(duration-.66f,duration,elapsed));
        if (Job==Action.Feed)
        {
            bool peck=Animal.Kind==FarmWildlife.Species.Hen;
            float dip=Ease(.94f,1.35f,elapsed);
            if (peck) dip*=1-.53f*Ease(.15f,.95f,Mathf.Cos((elapsed-1.71f)*12));
            Animal.Feeding=dip;
        }
        return elapsed>=duration;
    }

    static float Ease(float a,float b,float t) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));

    // Choose the unobstructed flank; the nest is reached from the open front.
    Vector3 ChooseView()
    {
        if (Job==Action.Collect) return new Vector3(.77f,.215f,-1.91f);
        var center=hero.position+face*.45f+Vector3.up*.84f;
        Vector3 best=Vector3.zero;
        float merit=float.NegativeInfinity;
        float preferred=Animal && Job!=Action.Feed ? Mathf.Sign(Vector3.Dot(hero.right,Animal.transform.forward)) : 1;
        for(int i=0;i<8;i++)
        {
            float sign=(i%2==0?1:-1)*preferred;
            var offset=Animal && Job!=Action.Feed
                ? hero.right*sign*(i<2?2.18f:1.75f)+Vector3.up*.185f-face*(i<2?1.73f:1.99f)
                : hero.right*sign*2.63f+Vector3.up*.42f+face*(i<2?.19f:-1.13f);
            if(i>=4)offset=hero.right*sign*2.12f+Vector3.up*(i<6?.72f:1.12f)-face*.43f;
            float room=offset.magnitude;
            foreach (var hit in Physics.SphereCastAll(center,.12f,offset.normalized,room,~0,QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(hero) || (Animal && hit.transform.IsChildOf(Animal.transform))) continue;
                room=Mathf.Min(room,hit.distance);
            }
            // The center ray can clear an upright while it still hides a hand or the animal.
            float score=Mathf.Min(room,2.35f)-i*.05f;
            var eye=center+offset.normalized*Mathf.Min(room,2.65f);
            for(int j=-1;j<=1;j++)
            {
                Vector3 sight=eye-(center+face*(j*.43f));
                foreach(var hit in Physics.SphereCastAll(eye,.135f,-sight.normalized,sight.magnitude,~0,QueryTriggerInteraction.Ignore))
                    if(!hit.transform.IsChildOf(hero) && !(Animal && hit.transform.IsChildOf(Animal.transform)))score-=2;
            }
            if (score<=merit) continue;
            best=offset.normalized*Mathf.Clamp(room-.06f,1.53f,2.68f);
            merit=score;
        }
        return best;
    }

    public void Pose()
    {
        if (!arrived) return;
        motion.Sample(elapsed,blend,Interruption!=null);
        var center=hero.position+face*(Job==Action.Feed?.69f:.45f)
            +Vector3.up*(Job==Action.Shear || Job==Action.Brush?.73f:Job==Action.Milk?.761f:Job==Action.Feed?.798f:1.071f);
        var start=hero.TransformPoint(eyeStart);
        var eye=camera.transform;
        eye.position=center+Vector3.Slerp(start-center,view,blend);
        eye.rotation=Quaternion.Slerp(hero.rotation*eyeRotation,Quaternion.LookRotation(-view),blend);
        camera.fieldOfView=Mathf.Lerp(fov,Job==Action.Collect?37:Job==Action.Milk?43:44,blend);
    }

    public void Release()
    {
        actor.Visit=null;
        motion.Release();
        if (Animal) Animal.Attend(false,Job==Action.Feed && Interruption==null);
        camera.transform.SetLocalPositionAndRotation(eyeStart,eyeRotation);
        camera.fieldOfView=fov;
    }
}
