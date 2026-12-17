using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public sealed partial class FarmInterface
{
    sealed class Find
    {
        public Transform root, lid;
        public float cooldown;
        public int number;
        public bool Treasure => lid;
    }

    readonly List<Find> finds=new List<Find>();
    int opened,trailXP;
    float boundaryHint,respawn,strikeDelay;
    PastureAnimal boar;
    Terrain land;
    Transform caster,hand,otherHand;
    PlayerAnim avatar;
    RectTransform crosshair;
    Text aimHint;
    bool aiming;
    internal bool Aiming => aiming;
    internal bool InDeepWoods => Level>=4 && player.transform.position.z< -34;
    readonly List<Seed> seeds=new List<Seed>();
    sealed class Seed
    {
        public Transform light;
        public Vector3 end;
        public float life;
    }

    // The lake and the farm share one scene. Fence the actual walkable meadow
    // and the south path, not the much larger background terrain.
    // The east side of the well is at x=11.3. Leave room for the controller
    // between the stonework and the henhouse (its west wall is at x=13.39).
    const float YardEast=12.6f;
    public static Vector3 Allowed(Vector3 p,int level)
    {
        float south=level==1?-10.2f:level==2?-18.6f:level==3?-34:-64;
        p.x=Mathf.Clamp(p.x,level==1?-10.5f:-22f,level==1?YardEast:21f);
        p.z=Mathf.Clamp(p.z,south,level==1?7.4f:12f);
        // Shoreline, including the planks projecting onto the water.
        float x=(p.x+15)/14.8f;
        if (Mathf.Abs(x)<1)
        {
            float limit=17-13.22f*Mathf.Sqrt(1-x*x);
            float pier=Mathf.Max(0,Mathf.Abs(p.x+12.83f)-1.2f);
            limit=Mathf.Min(limit,2.88f+2*pier);
            p.z=Mathf.Min(p.z,limit);
        }
        return p;
    }

    internal Vector3 LimitMotion(Vector3 start,Vector3 motion)
    {
        Vector3 end=start+motion;
        Vector3 result=Allowed(end,Level);
        if ((end-result).sqrMagnitude>.000001f && Time.unscaledTime>boundaryHint)
        {
            boundaryHint=Time.unscaledTime+2.4f;
            Notice(Level==1 && end.x>YardEast?"沿井边可以通行。交付盐炒萝卜升到 2 级后可进鸡舍。":
                Level==1?"先完成第一单，升到 2 级就能去鱼塘和牧场。":
                end.z<-18.6f && Level==2?"交付清汤鱼升到 3 级  开放南林":
                end.z<-34 && Level==3?"交付鲜奶蒸蛋升到 4 级  开放深林":"已到可通行区域边缘");
        }
        return result-start;
    }

    static bool NeedsRecovery(Vector3 p) =>
        p.y< -4 || float.IsNaN(p.sqrMagnitude) || float.IsInfinity(p.sqrMagnitude);

    internal void EnforceBounds(Vector3 start)
    {
        // Move can slide along an obstacle past the intended endpoint. Keep
        // height, heading and jump state when correcting that last bit of drift.
        Vector3 p=player.transform.position;
        if(NeedsRecovery(p)){CheckSpawn();return;}
        Vector3 edge=Allowed(p,Level);
        if((p-edge).sqrMagnitude<.000001f)return;
        player.walker.Move(edge-p);
        p=player.transform.position;
        if((Allowed(p,Level)-p).sqrMagnitude<.000001f)return;

        // A collider occupies the projected point. Return only to the last
        // legal horizontal position, never to the door for an ordinary bump.
        start.y=p.y;
        player.walker.enabled=false;
        player.transform.position=Allowed(start,Level);
        player.walker.enabled=true;
    }

    void CheckSpawn()
    {
        Vector3 p=player.transform.position;
        if(NeedsRecovery(p))
            p=new Vector3(5.88f,.01f,-1.65f);
        player.Relocate(Allowed(p,Level),player.transform.rotation);
    }

    void InstallTrail()
    {
        player.World=this;
        bin=PastureVisit.Prop("Compost",transform);
        bin.name="厨余桶";
        bin.SetPositionAndRotation(new Vector3(7.43f,.514f,1.82f),Quaternion.Euler(0,-32,0));
        var box=bin.gameObject.AddComponent<BoxCollider>();
        box.size=new Vector3(.48f,.68f,.48f);
        box.center=Vector3.up*.34f;

        land=FindObjectOfType<Terrain>();
        if (!land) return;
        void Place(float z,float side,bool treasure)
        {
            float x=2+5*Mathf.Sin((z+18)*.084f)+side;
            Vector3 point=new Vector3(x,0,z);
            point.y=land.SampleHeight(point)+land.transform.position.y;
            var item=new Find {number=finds.Count,root=PastureVisit.Prop(treasure?"TrailChest":"Porcini",transform)};
            item.root.SetPositionAndRotation(point,Quaternion.Euler(0,180+side*17,0));
            if(treasure)
            {
                item.lid=PastureVisit.Prop("ChestTop",item.root);
                item.lid.localPosition=new Vector3(0,.435f,.275f);
                var wall=item.root.gameObject.AddComponent<BoxCollider>();
                wall.size=new Vector3(.88f,.68f,.56f);
                wall.center=Vector3.up*.345f;
            }
            finds.Add(item);
        }
        Place(-21.5f,.93f,false);
        Place(-24.6f,-1.2f,true);
        Place(-27.8f,1.05f,false);
        Place(-31.2f,-.95f,false);
        Place(-38.6f,1.37f,false);
        Place(-46,-1.21f,true);
        Place(-53.8f,.8f,false);
        Place(-59,1.34f,true);
        caster=PastureVisit.Prop("AcornCaster",transform);
        var rig=player.chef.GetComponentInChildren<Animator>();
        avatar=rig.GetComponent<PlayerAnim>();
        hand=rig.GetBoneTransform(HumanBodyBones.RightHand);
        otherHand=rig.GetBoneTransform(HumanBodyBones.LeftHand);
        caster.gameObject.SetActive(false);
        crosshair=Rect(canvas,"果核瞄准",Middle,0,0,44,44);
        for(int i=0;i<4;i++)
        {
            var a=i*Mathf.PI*.5f;
            Plate(crosshair,"准线",Middle,14*Mathf.Cos(a),14*Mathf.Sin(a),i%2==0?10:3,i%2==0?3:10,Gold);
        }
        Surface(crosshair,"准心",Middle,0,0,5,5,Cream,2.5f);
        var tag=Surface(crosshair,"深林提示",Middle,0,-56,206,38,Pine,15);
        aimHint=Heading(tag,"",17,Cream,0,0,204,31);
        crosshair.gameObject.SetActive(false);
    }

    bool Opened(Find f) => (opened & (1<<f.number))!=0;
    void LoadTrail(bool resume)
    {
        opened=resume?PlayerPrefs.GetInt(Save+"Chests"):0;
        trailXP=resume?PlayerPrefs.GetInt(Save+"TrailXP"):0;
        respawn=resume?Mathf.Clamp(PlayerPrefs.GetFloat(Save+"Boar"),0,32):0;
        foreach(var f in finds)
        {
            if(f.Treasure) f.lid.localRotation=Quaternion.Euler(Opened(f)?108:0,0,0);
            else
            {
                f.cooldown=resume?Mathf.Clamp(PlayerPrefs.GetFloat(Save+"Patch"+f.number),0,50):0;
                f.root.gameObject.SetActive(f.cooldown<=0);
            }
        }
        foreach(var a in FindObjectsOfType<PastureAnimal>(true))
            if(a.Kind==FarmWildlife.Species.Boar) boar=a;
        if (boar) { boar.Hunting=false; boar.gameObject.SetActive(Level>=4 && respawn<=0); }
        strikeDelay=1;
        EndAim();
    }

    void SaveTrail()
    {
        PlayerPrefs.SetInt(Save+"Chests",opened);
        PlayerPrefs.SetInt(Save+"TrailXP",trailXP);
        PlayerPrefs.SetFloat(Save+"Boar",respawn);
        foreach (var f in finds)
            if(!f.Treasure) PlayerPrefs.SetFloat(Save+"Patch"+f.number,f.cooldown);
    }

    void Gather(Find f)
    {
        if(Level<3 || !f.root.gameObject.activeSelf || Opened(f)) return;
        if(f.Treasure)
        {
            life.clues++;
            opened|=1<<f.number;
            coins+=25;
            trailXP+=30;
            feedback.PlayOneShot(bell,soundVolume*.75f);
            Notice("发现林间宝箱  金币 +25  积分 +30");
        }
        else
        {
            if (!TryPickCrop(KitchenOrders.Mushroom)) return;
            f.root.gameObject.SetActive(false);
            f.cooldown=50;
            Notice("林地蘑菇 ×1 已入包");
        }
        Persist();
    }

    void TickTrail()
    {
        if(stamina<=0) { BeginRest(true); return; }
        float dt=Time.deltaTime;
        var pos=player.transform.position;
        foreach (var f in finds)
        {
            if(f.Treasure && Opened(f))
            {
                f.lid.localRotation=Quaternion.RotateTowards(f.lid.localRotation,Quaternion.Euler(108,0,0),175*dt);
                continue;
            }
            if(f.cooldown>0)
            {
                f.cooldown=Mathf.Max(0,f.cooldown-dt);
                if(f.cooldown==0) f.root.gameObject.SetActive(true);
                continue;
            }
            if(Level>=3 && (Level>=4 || f.root.position.z>=-34) && Vector3.Distance(pos,f.root.position)<1.85f)
                Offer(f.root.position,f.Treasure?"打开林间宝箱":"采集林地蘑菇  体力 −"+GatherCost,()=>Gather(f));
        }
        if(!boar) return;
        if(Level<4) return;
        if(respawn>0)
        {
            respawn=Mathf.Max(0,respawn-dt);
            if(respawn==0) boar.gameObject.SetActive(true);
        }
        if (respawn<=0 && !boar.gameObject.activeSelf) boar.gameObject.SetActive(true);
        bool deep=InDeepWoods;
        var distance=PastureVisit.Flat(boar.transform.position-pos).magnitude;
        boar.Hunting=deep && respawn<=0 && distance<(player.Sneaking && !boar.Hunting?5:10);
        strikeDelay=Mathf.Max(0,strikeDelay-dt);
        if (!deep) { EndAim(); return; }
        if (!aiming && respawn<=0) Offer(pos,"深林  右键瞄准   左键发射果核弹",null,5);
        if(respawn>0)
        {
            EndAim();
            Offer(pos,$"野猪回到深林  {Mathf.CeilToInt(respawn)} 秒后可再寻找",null,5);
            return;
        }
        if(Input.GetMouseButton(1) && !aiming && garden && garden.HasCan) garden.ToggleCan();
        aiming=Input.GetMouseButton(1);
        avatar.Aiming=aiming;
        caster.gameObject.SetActive(aiming);
        crosshair.gameObject.SetActive(aiming);
        if(aiming && !player.Jumping)
        {
            var viewport=player.eyes.WorldToViewportPoint(boar.transform.position+Vector3.up*.49f);
            bool locked=respawn<=0 && distance<=14 && viewport.z>0 &&
                Vector2.Distance(new Vector2(viewport.x,viewport.y),new Vector2(.5f,.5f))<.112f;
            aimHint.text=locked?"已瞄准  左键发射":"瞄准野猪";
            if(Input.GetMouseButtonDown(0) && seeds.Count==0 && CanGather())
                Launch(locked);
        }
        AdvanceSeeds(dt);
        if (boar.Hunting && distance<1.39f && strikeDelay==0 && !player.Jumping) BoarHit();
    }

    void BoarHit()
    {
        stamina=Mathf.Max(0,stamina-18);
        strikeDelay=2.1f;
        boar.Recoil();
        if(stamina==0) { EndAim(); BeginRest(true); return; }
        Notice("被野猪撞到  体力 −18");
        Persist();
    }

    void Launch(bool locked)
    {
        var ball=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.name="金色果核弹";
        ball.GetComponent<Collider>().enabled=false;
        ball.transform.localScale=Vector3.one*.145f;
        var properties=new MaterialPropertyBlock();
        properties.SetColor("_Color",Gold);
        properties.SetColor("_EmissionColor",Gold);
        ball.GetComponent<Renderer>().SetPropertyBlock(properties);
        ball.transform.position=hand.position+player.transform.forward*.32f;
        var glow=ball.AddComponent<Light>();
        glow.color=Gold;glow.range=.95f;glow.intensity=1.6f;
        seeds.Add(new Seed {light=ball.transform,life=.94f,end=locked?
            boar.transform.position+Vector3.up*.49f:player.eyes.ViewportToWorldPoint(new Vector3(.5f,.5f,18))});
    }

    void AdvanceSeeds(float dt)
    {
        foreach(var seed in seeds)
        {
            Vector3 from=seed.light.position;
            Vector3 next=Vector3.MoveTowards(from,seed.end,dt*24);
            var direction=next-from;
            var hits=Physics.SphereCastAll(from,.10f,direction.normalized,direction.magnitude,~0,QueryTriggerInteraction.Ignore);
            float near=float.PositiveInfinity;
            Transform contact=null;
            foreach(var hit in hits)
                if(!hit.transform.IsChildOf(player.transform) && hit.distance<near)
                {near=hit.distance;contact=hit.transform;}
            seed.light.position=next;
            seed.life-=dt;
            // A short step may start inside the moving animal's capsule.
            if (respawn<=0 && (boar.GetComponent<Collider>().ClosestPoint(from)-from).sqrMagnitude<.01f)
                contact=boar.transform;
            if (contact==boar.transform && respawn<=0) HarvestBoar();
            if (contact || next==seed.end || seed.life<=0)
            {
                seed.life=0;
                Destroy(seed.light.gameObject);
            }
        }
        seeds.RemoveAll(s=>!s.light || s.life<=0 || s.light.position==s.end);
    }

    void HarvestBoar()
    {
        if(respawn>0 || !boar.gameObject.activeSelf || !TryAddItem(KitchenOrders.BoarMeat)) return;
        trailXP+=45;
        respawn=32;
        boar.Hunting=false;
        boar.gameObject.SetActive(false);
        feedback.PlayOneShot(bell,soundVolume*.6f);
        Persist();
        Notice("获得野猪肉 ×1  积分 +45");
    }

    void EndAim()
    {
        if(boar) boar.Hunting=false;
        if(crosshair) crosshair.gameObject.SetActive(false);
        if(caster) caster.gameObject.SetActive(false);
        if (avatar) avatar.Aiming=false;
        aiming=false;
        foreach(var s in seeds) if(s.light) Destroy(s.light.gameObject);
        seeds.Clear();
    }
}
