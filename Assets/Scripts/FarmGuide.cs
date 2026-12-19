using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;
using System.Collections;

public sealed partial class FarmInterface
{
    void GuideTo(Transform npc)
    {
        Back();
        StartCoroutine(GuideFromFarm(npc));
    }
    IEnumerator GuideFromFarm(Transform npc)
    {
        if(InValley){Travel(false);while(crossing)yield return null;}
        if(!playing || !npc || InValley) yield break;
        waypoint=npc;waypointName=npc.name;
        player.Navigate(npc);
        Notice("自动寻路中 · 移动或跳跃可取消");
    }
    internal void RouteEnd(Transform target,string message)
    {
        if(waypoint==target)waypoint=null;
        if(message!=null)Notice(message);
    }
}

public sealed partial class FarmhouseWalkthrough
{
    Transform destination;
    NavMeshAgent guide;
    NavMeshData mesh;
    NavMeshDataInstance instance;
    GameObject network;
    float stall;
    int waitFrames;
    internal bool Guiding=>destination;
    void OnDestroy()
    {
        if(instance.valid)instance.Remove();
        if(mesh)Destroy(mesh);
        if(network)Destroy(network);
    }
    void BakeFarm()
    {
        network=new GameObject("HarvestFarm Navigation");
        var sources=new List<NavMeshBuildSource>();
        var bounds=new Bounds(new Vector3(0,1,-11),new Vector3(44,9,45));
        NavMeshBuilder.CollectSources(bounds,Physics.DefaultRaycastLayers,NavMeshCollectGeometry.PhysicsColliders,0,new List<NavMeshBuildMarkup>(),sources);
        sources.RemoveAll(s=>s.component is Collider c && (c.isTrigger || c is CharacterController || c.GetComponentInParent<FarmVillager>() || c.GetComponentInParent<FarmhouseDoor>() || c.name=="Doorstep" || c.name=="Shore approach step"));
        void Gap(Vector3 p,Vector3 size)=>sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.ModifierBox,area=1,size=size,transform=Matrix4x4.Translate(p)});
        Gap(new Vector3(5.88f,.5f,.6f),new Vector3(2.5f,3,1.35f));
        Gap(new Vector3(-12.83f,.3f,-.91f),new Vector3(2.8f,2,.76f));
        // Exclude the submerged shore behind the fishing pier.
        Gap(new Vector3(-16,0,5.7f),new Vector3(10,3,5.8f));
        var settings=NavMesh.GetSettingsByIndex(0);
        settings.agentRadius=.29f;settings.agentHeight=1.65f;settings.agentClimb=.25f;
        settings.overrideVoxelSize=true;settings.voxelSize=.075f;settings.minRegionArea=.3f;
        mesh=NavMeshBuilder.BuildNavMeshData(settings,sources,bounds,Vector3.zero,Quaternion.identity);
        if(!mesh)return;
        instance=NavMesh.AddNavMeshData(mesh);
        void Link(string label,Vector3 a,Vector3 b)
        {
            Transform Anchor(string title,Vector3 pos){
                var node=new GameObject(title).transform;node.SetParent(network.transform);
                node.position=NavMesh.SamplePosition(pos,out var h,.85f,NavMesh.AllAreas)?h.position:pos;
                return node;
            }
            var start=Anchor(label,a);var end=Anchor(label+" End",b);
            start.gameObject.SetActive(false);var link=start.gameObject.AddComponent<OffMeshLink>();
            link.startTransform=start;link.endTransform=end;link.biDirectional=true;link.area=0;link.activated=true;start.gameObject.SetActive(true);link.UpdatePositions();
        }
        Link("Kitchen Steps",new Vector3(5.78f,0,-.61f),new Vector3(5.78f,.5f,1.9f));
        Link("Pier Steps",new Vector3(-12.8f,0,-1.82f),new Vector3(-12.8f,.33f,-.04f));
        foreach(var npc in FindObjectsOfType<FarmVillager>()){
            if(npc.GetComponent<BistroGuest>()||!npc.TryGetComponent<CapsuleCollider>(out var cap))continue;
            var block=npc.gameObject.AddComponent<NavMeshObstacle>();
            block.shape=NavMeshObstacleShape.Capsule;block.center=cap.center;block.radius=cap.radius;block.height=cap.height;block.carving=true;
        }
    }
    internal void Navigate(Transform target)
    {
        if(!walking)SetWalking(true);
        if(!network)BakeFarm();
        if(destination)StopRoute();
        Sprinting=Sneaking=false;pendingJump=0;planarVelocity=Vector3.zero;
        destination=target;stall=0;waitFrames=4;
    }
    void StopRoute(string message=null)
    {
        if(guide)Destroy(guide.gameObject);
        guide=null;planarVelocity=Vector3.zero;
        if(World)World.RouteEnd(destination,message);
        destination=null;
    }
    bool FollowRoute(Vector3 input)
    {
        if(!destination){if(guide)StopRoute();return false;}
        if(input.sqrMagnitude>.001f || pendingJump>0 || !walking || World.InValley){StopRoute();return false;}
        if(waitFrames>0){waitFrames--;return true;}
        var p=transform.position;
        const string error="道路暂时不通，请换个位置再试";
        if(!guide){
            if(!instance.valid||!NavMesh.SamplePosition(p,out var start,1.3f,NavMesh.AllAreas)){StopRoute(error);return false;}
            var obj=new GameObject("Chef NavMeshAgent");obj.transform.SetParent(network.transform);obj.transform.position=start.position;
            guide=obj.AddComponent<NavMeshAgent>();
            guide.radius=walker.radius;guide.height=walker.height;guide.speed=3.7f;guide.acceleration=18;guide.angularSpeed=720;
            guide.stoppingDistance=.06f;
                        var path=new NavMeshPath();
            bool pier=destination.TryGetComponent<FarmVillager>(out var npc) && npc.Identity==FarmVillager.Role.Fisher;
            foreach(float yaw in new[]{0f,30,-30,60,-60,90,-90,135,-135,180}){
                var goal=destination.position+Quaternion.Euler(0,yaw,0)*destination.forward*(pier?.84f:1.12f);
                if(NavMesh.SamplePosition(goal,out var h,.48f,NavMesh.AllAreas) && (!pier||h.position.y>.23f) && guide.CalculatePath(h.position,path)&&path.status==NavMeshPathStatus.PathComplete &&guide.SetPath(path))return true;
            }
            StopRoute(error);return false;
        }
        if(!guide.isOnNavMesh){StopRoute(error);return false;}
        if(door && (door.transform.position-p).sqrMagnitude<9)door.OpenForGuide();
        Vector3 Flat(Vector3 d)=>new Vector3(d.x,0,d.z);
        var face=Flat(destination.position-p);
        var delta=Flat(guide.transform.position-p);
        if(!guide.pathPending && guide.remainingDistance<.22f && delta.magnitude<.26f && face.magnitude<1.85f){
            if(face.sqrMagnitude>.001f)transform.rotation=Quaternion.LookRotation(face);
            StopRoute("已到达"+destination.name+"面前，按 "+World.Controls.Name(FarmKey.Interact)+" 交谈");return true;
        }
        float dt=Time.deltaTime;
        if(dt<=0)return true;
        if(!guide.isOnOffMeshLink)guide.isStopped=delta.magnitude>.42f;
        var step=Vector3.ClampMagnitude(delta,4.5f*dt);
        if(step.sqrMagnitude>.000001f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(step),540*dt);
        walker.Move(step+Vector3.down*dt*3);
        planarVelocity=Flat(transform.position-p)/dt;
        stall=planarVelocity.magnitude<.08f?stall+dt:0;
        if(stall>1.6f)StopRoute(error);
        return true;
    }
}




