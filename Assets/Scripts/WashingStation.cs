using System;
using UnityEngine;

[RequireComponent(typeof(BoxCollider),typeof(Rigidbody))]
public sealed class WashingStation : MonoBehaviour
{
    enum Phase { Idle, Entering, Ready, Washing, Result, Returning }

    [SerializeField] FarmhouseWalkthrough player;
    [SerializeField] Transform stance, cameraPoint, basin;
    [SerializeField] CuttingIngredient[] ingredients;
    [SerializeField] LayerMask cameraObstacles=~0;
    [SerializeField] KeyCode interact=KeyCode.E, drag=KeyCode.Mouse0, cancel=KeyCode.Escape;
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
    Transform arm, elbow, hand;
    Quaternion armPose, elbowPose;
    bool near, dragging, poseCaptured;
    int selected, reversals, brushDirection;
    float elapsed, progress, previousX, pending, sweep, splash;

    void Awake()
    {
        var rig=player.chef?player.chef.GetComponent<Animator>():null;
        if(!rig || !rig.isHuman) return;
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
        if(Input.GetKeyDown(cancel) && phase!=Phase.Returning)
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
                ui.ShowWashing(item.displayName);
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
        var wheel=Input.mouseScrollDelta.y;
        if(wheel!=0) selected=(selected+(wheel>0?1:ingredients.Length-1))%ingredients.Length;
        var choice=ingredients[selected];
        if(ui.UnwashedCount(choice.inventoryIndex)==0 && wheel==0)
        {
            int available=Array.FindIndex(ingredients,i=>ui.UnwashedCount(i.inventoryIndex)>0);
            if(available>=0) choice=ingredients[selected=available];
        }
        if(ui.UnwashedCount(choice.inventoryIndex)==0)
        {
            ui.HintAtBoard("请先准备未清洗的食材",this);
            return;
        }
        ui.HintAtBoard($"E：开始洗菜\n{choice.displayName} ×1 · 滚轮更换食材",this);
        if(Input.GetKeyDown(interact)) BeginWash(choice);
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
        food=Instantiate(item.model,hand?hand:basin);
        food.transform.localPosition=hand?new Vector3(.025f,-.035f,.06f):Vector3.zero;
        food.transform.localRotation=item.model.transform.localRotation;
        var bounds=food.GetComponentInChildren<Renderer>().bounds;
        food.transform.localScale*=.17f/Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z);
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
            main.startSpeed=.28f;
            main.startSize=.032f;
            main.gravityModifier=.65f;
            main.startColor=new Color(.52f,.83f,.91f,.88f);
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            var emission=droplets.emission;
            emission.enabled=false;
            var shape=droplets.shape;
            shape.angle=32;
            shape.radius=.07f;
            effect.transform.localRotation=Quaternion.Euler(-90,0,0);
        }
        droplets.Emit(4);
    }

    void LateUpdate()
    {
        if(!food || !arm || !elbow || !hand || (phase!=Phase.Ready && phase!=Phase.Washing)) return;
        var goal=basin.position+Vector3.forward*sweep+Vector3.up*(.065f+(phase==Phase.Ready?.16f*(1-Mathf.Clamp01(elapsed/Mathf.Max(.01f,pickupSeconds))):0));
        Aim(arm,elbow.position,Vector3.Lerp(arm.position,goal,.5f)+player.transform.right*.13f);
        Aim(elbow,hand.position,goal);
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

    void OnDisable()
    {
        if(phase==Phase.Idle) return;
        ClearProps();
        Restore();
    }
}

