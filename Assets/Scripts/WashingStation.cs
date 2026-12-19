using System;
using UnityEngine;

[DefaultExecutionOrder(80)]
[RequireComponent(typeof(BoxCollider),typeof(Rigidbody))]
public sealed class WashingStation : MonoBehaviour
{
    enum Phase { Idle, Entering, Ready, Washing, Result, Returning }

    [SerializeField] FarmhouseWalkthrough player;
    [SerializeField] Transform stance, cameraPoint, basin;
    [SerializeField] CuttingIngredient[] ingredients;
    [SerializeField] LayerMask cameraObstacles=~0;
    [SerializeField] KeyCode drag=KeyCode.Mouse0, cancel=KeyCode.Escape;
    [SerializeField,Min(.1f)] float cameraSeconds=.68f;
    [SerializeField,Min(0)] float pickupSeconds=.42f;
    [SerializeField,Min(.1f)] float screenWidthsForClean=1.8f;
    [SerializeField,Min(1)] int excellentReversals=5;

    readonly KitchenStationSession session=new KitchenStationSession();
    FarmInterface ui;
    Phase phase;
    CuttingIngredient item;
    GameObject food;
    ParticleSystem droplets;
    Transform arm, elbow, hand, spine;
    Renderer[] parts;
    Quaternion armPose, elbowPose;
    bool near, dragging, poseCaptured;
    int reversals, brushDirection;
    float elapsed, progress, previousX, pending, sweep, splash;

    void Awake()
    {
        ingredients=Array.FindAll(ingredients,i=>i && VillageLife.Prep(i.inventoryIndex)!=VillageLife.Preparation.Trim);
        var rig=player.chef?player.chef.GetComponent<Animator>():null;
        if(!rig || !rig.isHuman) return;
        spine=rig.GetBoneTransform(HumanBodyBones.Spine);
        arm=rig.GetBoneTransform(HumanBodyBones.RightUpperArm);
        elbow=rig.GetBoneTransform(HumanBodyBones.RightLowerArm);
        hand=rig.GetBoneTransform(HumanBodyBones.RightHand);
    }

    void OnTriggerEnter(Collider other) { if(other==player.walker) near=true; }
    void OnTriggerExit(Collider other) { if(other==player.walker) near=false; }

    void Update()
    {
        if(!ui) ui=FindObjectOfType<FarmInterface>();
        if(!ui) return;
        if(phase==Phase.Idle)
        {
            if(near && ui.CanApproachBoard) Offer();
            else ui.HintAtBoard(null,this);
            return;
        }
        if((Input.GetKeyDown(cancel) || Input.GetMouseButtonDown(1)) && phase!=Phase.Returning)
        {
            BeginReturn();
            return;
        }

        float delta=Time.unscaledDeltaTime;
        elapsed+=delta;
        switch(phase)
        {
            case Phase.Entering:
                if(!session.Enter(stance,delta)) break;
                if(Vector3.Distance(player.transform.position,stance.position)>.22f) BeginReturn();
                else Pickup();
                break;
            case Phase.Ready:
                if(elapsed<pickupSeconds) break;
                ui.HintAtBoard(null,this);
                ui.ShowWashing(item);
                phase=Phase.Washing;
                break;
            case Phase.Washing:
                ReadDrag();
                break;
            case Phase.Returning:
                if(session.Exit(delta)) Restore();
                break;
        }
    }

    void Offer()
    {
        int selectedItem=ui.ActiveStock;
        int index=Array.FindIndex(ingredients,i=>i.inventoryIndex==selectedItem && ui.UnwashedCount(selectedItem)>0);
        if(index<0) index=Array.FindIndex(ingredients,i=>ui.UnwashedCount(i.inventoryIndex)>0);
        if(index<0) { ui.Offer(stance.position,"水槽  没有待洗食材",null,1); return; }
        var choice=ingredients[index];
        ui.Offer(stance.position,$"清洗{choice.displayName}  待洗 {ui.UnwashedCount(choice.inventoryIndex)} 份",
            ()=>BeginWash(choice),-.4f);
    }

    void BeginWash(CuttingIngredient choice)
    {
        if(!session.Begin(player,ui,cameraPoint,cameraSeconds,cameraObstacles))
        {
            ui.HintAtBoard("镜头路径受阻，请站到水槽正前方",this);
            return;
        }
        item=choice;
        elapsed=0;
        phase=Phase.Entering;
        ui.HintAtBoard("正在进入水槽站位",this);
    }

    void Pickup()
    {
        ClearProps();
        if(arm && elbow)
        {
            armPose=arm.localRotation;
            elbowPose=elbow.localRotation;
            poseCaptured=true;
        }
        food=Instantiate(item.model);
        parts=food.GetComponentsInChildren<Renderer>();
        var bounds=BoundsOfFood();
        food.transform.localScale*=.23f/Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z);
        food.transform.position+=basin.position-bounds.center;
        progress=0;
        dragging=false;
        reversals=brushDirection=0;
        pending=sweep=splash=elapsed=0;
        phase=Phase.Ready;
        ui.HintAtBoard("正在拿起食材",this);
    }

    void ReadDrag()
    {
        if(!Input.GetKey(drag))
        {
            dragging=false;
            return;
        }
        float x=Input.mousePosition.x/Mathf.Max(1,Screen.width);
        if(dragging) Scrub(x-previousX);
        dragging=true;
        previousX=x;
    }

    void Scrub(float horizontal)
    {
        if(phase!=Phase.Washing || Mathf.Abs(horizontal)<.0007f) return;
        progress=Mathf.Clamp01(progress+Mathf.Abs(horizontal)/screenWidthsForClean);
        sweep=Mathf.Clamp(sweep+horizontal*1.65f,-.14f,.14f);
        pending=Mathf.Sign(pending)==Mathf.Sign(horizontal)?pending+horizontal:horizontal;
        if(Mathf.Abs(pending)>=.023f)
        {
            int direction=(int)Mathf.Sign(pending);
            if(brushDirection!=0 && direction!=brushDirection) reversals++;
            brushDirection=direction;
            pending=0;
        }
        splash+=Mathf.Abs(horizontal);
        if(splash>.036f)
        {
            splash=0;
            Splash();
        }
        ui.UpdateWashing(progress);
        if(progress>=1) Complete();
    }

    void Splash()
    {
        if(!droplets)
        {
            var effect=new GameObject("Rinse droplets");
            effect.transform.SetParent(basin,false);
            droplets=effect.AddComponent<ParticleSystem>();
            droplets.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=droplets.main;
            main.loop=false;
            main.startLifetime=.32f;
            main.startSpeed=new ParticleSystem.MinMaxCurve(.48f,1.05f);
            main.startSize=new ParticleSystem.MinMaxCurve(.009f,.021f);
            main.gravityModifier=.65f;
            main.startColor=new ParticleSystem.MinMaxGradient(new Color32(47,163,255,230),new Color32(118,227,255,255));
            if (!waterMaterial) waterMaterial=new Material(Shader.Find("Sprites/Default")) {color=Color.white};
            var renderer=effect.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial=waterMaterial;
            renderer.renderMode=ParticleSystemRenderMode.Mesh;
            renderer.mesh=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            var emission=droplets.emission;
            emission.enabled=false;
            var shape=droplets.shape;
            shape.angle=52;
            shape.radius=.07f;
            effect.transform.localRotation=Quaternion.Euler(-90,0,0);
        }
        droplets.transform.position=basin.position+Vector3.forward*sweep+Vector3.up*.01f;
        droplets.Emit(6);
    }

    Bounds BoundsOfFood()
    {
        var bounds=parts[0].bounds;
        for(int i=1;i<parts.Length;i++) bounds.Encapsulate(parts[i].bounds);
        return bounds;
    }

    void LateUpdate()
    {
        if(!food || (phase!=Phase.Ready && phase!=Phase.Washing)) return;
        float reach=phase==Phase.Ready ? Mathf.SmoothStep(0,1,elapsed/Mathf.Max(.01f,pickupSeconds)) : 1;
        var goal=basin.position+Vector3.forward*sweep+Vector3.up*(-.057f+.29f*(1-reach));
        if(arm && elbow && hand)
        {
            // The animator supplies a fresh pose each frame. Lean over the
            // counter, then guide the food from the palm rather than its FBX pivot.
            if(spine) spine.rotation=Quaternion.AngleAxis(33*reach,player.transform.right)*spine.rotation;
            var palm=goal-player.transform.forward*.10f+Vector3.up*.045f;
            Aim(arm,elbow.position,Vector3.Lerp(arm.position,palm,.48f)+player.transform.right*.10f);
            Aim(elbow,hand.position,palm);
            goal=hand.position+player.transform.forward*.105f-Vector3.up*.062f;
        }
        food.transform.rotation=player.transform.rotation*Quaternion.Euler(10+sweep*120,0,67);
        food.transform.position+=goal-BoundsOfFood().center;
    }

    static void Aim(Transform bone,Vector3 tip,Vector3 goal)
        => bone.rotation=Quaternion.FromToRotation(tip-bone.position,goal-bone.position)*bone.rotation;

    void Complete()
    {
        if(phase!=Phase.Washing) return;
        phase=Phase.Result;
        ClearProps();
        ui.KitchenResult("洗菜结果",ui.MarkWashed(item,reversals>=excellentReversals),"继续洗菜",Repeat,BeginReturn);
    }

    void Repeat()
    {
        if(phase!=Phase.Result) return;
        if(ui.UnwashedCount(item.inventoryIndex)==0)
        {
            ui.KitchenResult("洗菜结果","这批食材已经洗好","继续洗菜",null,BeginReturn);
            return;
        }
        ui.CloseChopping();
        Pickup();
    }

    void ClearProps()
    {
        if(food) Destroy(food);
        if(droplets) Destroy(droplets.gameObject);
        food=null;
        droplets=null;
        if(!poseCaptured) return;
        if(arm) arm.localRotation=armPose;
        if(elbow) elbow.localRotation=elbowPose;
        poseCaptured=false;
    }

    void BeginReturn()
    {
        if(phase==Phase.Returning || phase==Phase.Idle) return;
        ClearProps();
        ui.CloseChopping();
        ui.HintAtBoard(null,this);
        session.Return(cameraSeconds);
        phase=Phase.Returning;
    }

    void Restore()
    {
        session.Restore();
        if(ui)
        {
            ui.CloseChopping();
            ui.HintAtBoard(null,this);
        }
        phase=Phase.Idle;
    }

    Material waterMaterial;
    void OnDestroy() { if(waterMaterial) Destroy(waterMaterial); }

    void OnDisable()
    {
        if(phase==Phase.Idle) return;
        ClearProps();
        Restore();
    }
}

