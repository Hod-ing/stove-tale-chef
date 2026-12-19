using System;
using UnityEngine;

[RequireComponent(typeof(BoxCollider),typeof(Rigidbody))]
public sealed class CuttingBoard : MonoBehaviour
{
    enum InputMode { AutomaticStop, ClickAdvance }
    enum Phase { Idle, Entering, Preparing, Timing, Result, Returning }

    [SerializeField] FarmhouseWalkthrough player;
    [SerializeField] Transform standingPoint, cameraPoint, foodPoint;
    [SerializeField] CuttingIngredient[] ingredients;
    [SerializeField] GameObject knifeModel;
    [SerializeField] GameObject restingKnife;
    [SerializeField] LayerMask cameraObstacles=~0;
    [SerializeField, Min(.1f)] float cameraSeconds=.65f;
    [SerializeField, Min(0)] float preparationSeconds=.65f, sheathSeconds=.42f;
    [SerializeField] KeyCode stop=KeyCode.Mouse0, cancel=KeyCode.Escape;
    [SerializeField] InputMode inputMode=InputMode.AutomaticStop;
    [SerializeField, Range(.01f,1)] float clickStep=.04f;
    [SerializeField, Min(1)] int maxClicks=30;
    [SerializeField] KeyCode confirm=KeyCode.Return;

    readonly KitchenStationSession session=new KitchenStationSession();
    FarmInterface ui;
    Phase phase;
    CuttingIngredient current;
    bool near;
    int batch;
    float phaseTime, timing;
    float clickPosition;
    int clicks;
    GameObject food, knife;
    Transform arm, forearm, hand;
    Quaternion armRest, forearmRest;
    ChopQuality lastQuality;
    bool settled;

    void Awake()
    {
        var trigger=GetComponent<BoxCollider>();
        trigger.isTrigger=true;
        var body=GetComponent<Rigidbody>();
        body.isKinematic=true;
        body.useGravity=false;
        var animator=player.chef?player.chef.GetComponent<Animator>():null;
        if(animator && animator.isHuman)
        {
            arm=animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            forearm=animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            hand=animator.GetBoneTransform(HumanBodyBones.RightHand);
        }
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
            else Hint(null);
            return;
        }
        if((Input.GetKeyDown(cancel) || Input.GetMouseButtonDown(1)) && phase!=Phase.Returning)
        {
            Return();
            return;
        }

        float delta=Time.unscaledDeltaTime;
        phaseTime+=delta;
        switch(phase)
        {
            case Phase.Entering:
                bool cameraReady=session.Enter(standingPoint,delta);
                if(cameraReady)
                {
                    if(Vector3.Distance(player.transform.position,standingPoint.position)>.22f)
                    {
                        Hint("请移到砧板前的空位");
                        Return();
                    }
                    else Prepare();
                }
                break;
            case Phase.Preparing:
                if(phaseTime>=preparationSeconds)
                {
                    SetPhase(Phase.Timing);
                    Hint(null);
                    timing=0;
                    clicks=0;
                    clickPosition=0;
                    ui.ShowChopping(current,batch,inputMode==InputMode.AutomaticStop
                        ?"左键或空格停止  Esc 取消":"左键推进  Enter 判定  Esc 取消");
                    ui.UpdateChopping(current.seconds,0);
                }
                break;
            case Phase.Timing:
                // Sample the last displayed location on the click, then stop the round.
                if(inputMode==InputMode.AutomaticStop && (Input.GetKeyDown(stop) || ui.Controls.Activated))
                {
                    Resolve(current.Judge(Position(timing,current.speed)));
                    break;
                }
                if(inputMode==InputMode.ClickAdvance)
                {
                    if(Input.GetKeyDown(confirm))
                    {
                        Resolve(current.Judge(clickPosition));
                        break;
                    }
                    if((Input.GetKeyDown(stop) || ui.Controls.Activated) && clicks<maxClicks)
                    {
                        clicks++;
                        clickPosition=Mathf.Clamp01(clickPosition+clickStep);
                        if(clicks>=maxClicks)
                        {
                            ui.UpdateChopping(current.seconds-timing,clickPosition);
                            Resolve(current.Judge(clickPosition));
                            break;
                        }
                    }
                }
                timing=Mathf.Min(current.seconds,timing+delta);
                ui.UpdateChopping(current.seconds-timing,inputMode==InputMode.AutomaticStop?Position(timing,current.speed):clickPosition);
                if(timing>=current.seconds) Resolve(ChopQuality.Failed);
                break;
            case Phase.Result:
                if(knife && phaseTime>=sheathSeconds) StowKnife();
                break;
            case Phase.Returning:
                if(session.Exit(delta)) Restore();
                break;
        }
    }

    public static float Position(float elapsed,float speed) => Mathf.PingPong(elapsed*speed,1);

    void Offer()
    {
        int id=ui.ActiveStock;
        int index=Array.FindIndex(ingredients,i=>i.inventoryIndex==id && ui.BoardCount(id)>0);
        if(index<0) index=Array.FindIndex(ingredients,i=>ui.BoardCount(i.inventoryIndex)>0);
        if(index<0) { ui.Offer(standingPoint.position,"砧板  先到水槽清洗食材",null,1); return; }
        var item=ingredients[index];
        int count=Mathf.Min(item.batchSize,ui.BoardCount(item.inventoryIndex));
        if(!ui.CanFitChopping(item.inventoryIndex,count))
            ui.Offer(standingPoint.position,"切配需要留出背包空间",null);
        else ui.Offer(standingPoint.position,$"切配{item.displayName} ×{count}",()=>BeginRound(item,count),-.4f);
    }

    void BeginRound(CuttingIngredient ingredient,int quantity)
    {
        if(!ui.CanFitChopping(ingredient.inventoryIndex,quantity))
        {
            Hint("请先在左侧水槽洗净食材，并留出背包空间");
            return;
        }
        if(!session.Begin(player,ui,cameraPoint,cameraSeconds,cameraObstacles))
        {
            Hint("镜头路径受阻，请到砧板正前方再试");
            return;
        }
        current=ingredient;
        batch=quantity;
        settled=false;
        Hint("正在进入切菜站位");
        SetPhase(Phase.Entering);
    }

    void Prepare()
    {
        Hint("正在准备食材与菜刀");
        if(food) Destroy(food);
        food=Prop(current.model,foodPoint,.21f);
        if(knifeModel && hand)
        {
            if(arm) armRest=arm.localRotation;
            if(forearm) forearmRest=forearm.localRotation;
            knife=Prop(knifeModel,hand,.28f);
            knife.transform.localRotation=Quaternion.Euler(90,0,0);
            if(restingKnife) restingKnife.SetActive(false);
        }
        SetPhase(Phase.Preparing);
    }

    static GameObject Prop(GameObject prefab,Transform parent,float maxSize)
    {
        var obj=Instantiate(prefab,parent);
        obj.transform.localPosition=Vector3.zero;
        var renderers=obj.GetComponentsInChildren<Renderer>();
        var bounds=renderers[0].bounds;
        foreach(var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        obj.transform.localScale*=maxSize/Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z);
        return obj;
    }

    void LateUpdate()
    {
        if(!knife || !arm || !forearm || !hand || (phase!=Phase.Preparing && phase!=Phase.Timing && phase!=Phase.Result)) return;
        float bob=phase==Phase.Timing ? .09f+.13f*Mathf.Abs(Mathf.Sin(phaseTime*8)) :
            phase==Phase.Result && lastQuality==ChopQuality.Failed?.21f:.12f;
        var goal=foodPoint.position+Vector3.up*bob;
        Aim(arm,forearm.position,Vector3.Lerp(arm.position,goal,.48f)+player.transform.right*.15f);
        Aim(forearm,hand.position,goal);
        if(phase==Phase.Result)
        {
            float blend=Mathf.Clamp01(phaseTime/Mathf.Max(.01f,sheathSeconds));
            arm.localRotation=Quaternion.Slerp(arm.localRotation,armRest,blend);
            forearm.localRotation=Quaternion.Slerp(forearm.localRotation,forearmRest,blend);
        }
    }

    static void Aim(Transform bone,Vector3 endpoint,Vector3 goal)
    {
        bone.rotation=Quaternion.FromToRotation(endpoint-bone.position,goal-bone.position)*bone.rotation;
    }

    void Resolve(ChopQuality quality)
    {
        if(phase!=Phase.Timing || settled) return;
        settled=true;
        lastQuality=quality;
        SetPhase(Phase.Result);
        ui.ChoppingResult(ui.SettleChopping(current,batch,quality),Repeat,Return);
        if(food)
        {
            if(quality==ChopQuality.Failed) food.transform.Rotate(0,24,0);
            else ShowSlices();
        }
    }

    void Repeat()
    {
        if(phase!=Phase.Result) return;
        batch=Mathf.Min(current.batchSize,ui.BoardCount(current.inventoryIndex));
        if(!ui.CanFitChopping(current.inventoryIndex,batch))
        {
            ui.ChoppingResult(batch==0?"请先在左侧水槽洗净食材":"背包空间不足",null,Return);
            return;
        }
        StowKnife();
        settled=false;
        ui.CloseChopping();
        Prepare();
    }

    void ShowSlices()
    {
        var renderer=food.GetComponentInChildren<Renderer>();
        var material=renderer.sharedMaterials[0];
        Destroy(food);
        food=new GameObject("Cut ingredient pieces");
        food.transform.SetParent(foodPoint,false);
        int pieces=lastQuality==ChopQuality.Normal?4:6;
        for(int i=0;i<pieces;i++)
        {
            var slice=GameObject.CreatePrimitive(current.inventoryIndex==3?PrimitiveType.Cube:PrimitiveType.Cylinder);
            Destroy(slice.GetComponent<Collider>());
            slice.transform.SetParent(food.transform,false);
            slice.transform.localPosition=new Vector3(-.08f+(i%3)*.08f,.012f,-.04f+(i/3)*.08f);
            slice.transform.localRotation=Quaternion.Euler(0,i*23,0);
            slice.transform.localScale=new Vector3(.062f,.012f,.058f);
            slice.GetComponent<Renderer>().sharedMaterial=material;
        }
    }

    void StowKnife()
    {
        if(knife)
        {
            Destroy(knife);
            knife=null;
            if(arm) arm.localRotation=armRest;
            if(forearm) forearm.localRotation=forearmRest;
        }
        if(restingKnife) restingKnife.SetActive(true);
    }

    void Return()
    {
        if(phase==Phase.Returning) return;
        ui.CloseChopping();
        if(food) Destroy(food);
        StowKnife();
        session.Return(cameraSeconds);
        SetPhase(Phase.Returning);
    }

    void Restore()
    {
        session.Restore();
        if(ui)
        {
            ui.CloseChopping();
            Hint(null);
        }
        SetPhase(Phase.Idle);
    }

    void Hint(string text) => ui.HintAtBoard(text,this);
    void SetPhase(Phase value) { phase=value; phaseTime=0; }
    void OnDisable()
    {
        if(phase!=Phase.Idle)
        {
            if(food) Destroy(food);
            StowKnife();
            Restore();
        }
    }
}



