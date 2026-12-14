using System;
using UnityEngine;

[RequireComponent(typeof(BoxCollider),typeof(Rigidbody))]
public sealed class CuttingBoard : MonoBehaviour
{
    enum Phase { Idle, Entering, Preparing, Timing, Result, Returning }

    [SerializeField] FarmhouseWalkthrough player;
    [SerializeField] Transform standingPoint, cameraPoint, foodPoint;
    [SerializeField] CuttingIngredient[] ingredients;
    [SerializeField] GameObject knifeModel;
    [SerializeField] LayerMask cameraObstacles=~0;
    [SerializeField, Min(.1f)] float cameraSeconds=.65f;
    [SerializeField, Min(0)] float preparationSeconds=.65f, resultSeconds=1.5f;
    [SerializeField] KeyCode begin=KeyCode.Mouse1, stop=KeyCode.Mouse0, cancel=KeyCode.Escape;

    readonly KitchenCameraController cameraMove=new KitchenCameraController();
    FarmInterface ui;
    Phase phase;
    CuttingIngredient current;
    bool near;
    int selection, batch;
    float phaseTime, timing;
    GameObject food, knife;
    Vector3 startPosition, originalCameraPosition;
    Quaternion startRotation, originalCameraRotation;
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
            else ui.HintAtBoard(null);
            return;
        }
        if(Input.GetKeyDown(cancel) && phase!=Phase.Returning)
        {
            Return();
            return;
        }

        float delta=Time.unscaledDeltaTime;
        phaseTime+=delta;
        switch(phase)
        {
            case Phase.Entering:
                MovePlayer(standingPoint.position,standingPoint.rotation,delta);
                bool cameraReady=cameraMove.Tick(delta);
                if(cameraReady)
                {
                    if(Vector3.Distance(player.transform.position,standingPoint.position)>.22f)
                    {
                        ui.HintAtBoard("请移到砧板前的空位");
                        Return();
                    }
                    else Prepare();
                }
                break;
            case Phase.Preparing:
                if(phaseTime>=preparationSeconds)
                {
                    SetPhase(Phase.Timing);
                    timing=0;
                    ui.ShowChopping(current,batch);
                    ui.UpdateChopping(current.seconds,0);
                }
                break;
            case Phase.Timing:
                // Sample the last displayed location on the click, then stop the round.
                if(Input.GetKeyDown(stop))
                {
                    Resolve(current.Judge(Position(timing,current.speed)));
                    break;
                }
                timing=Mathf.Min(current.seconds,timing+delta);
                ui.UpdateChopping(current.seconds-timing,Position(timing,current.speed));
                if(timing>=current.seconds) Resolve(ChopQuality.Failed);
                break;
            case Phase.Result:
                if(phaseTime>=resultSeconds) Return();
                break;
            case Phase.Returning:
                MovePlayer(startPosition,startRotation,delta);
                if(cameraMove.Tick(delta)) Restore();
                break;
        }
    }

    public static float Position(float elapsed,float speed) => Mathf.PingPong(elapsed*speed,1);

    void Offer()
    {
        var scroll=Input.mouseScrollDelta.y;
        if(scroll!=0) selection=(selection+(scroll>0?1:ingredients.Length-1))%ingredients.Length;
        var ingredient=ingredients[selection];
        if(ui.IngredientCount(ingredient.inventoryIndex)<1 && scroll==0)
        {
            int available=Array.FindIndex(ingredients,i=>ui.IngredientCount(i.inventoryIndex)>0);
            if(available>=0) ingredient=ingredients[selection=available];
        }
        int availableCount=ui.IngredientCount(ingredient.inventoryIndex);
        if(availableCount<1)
        {
            ui.HintAtBoard("请先准备食材");
            return;
        }
        int quantity=Mathf.Min(ingredient.batchSize,availableCount);
        if(!ui.CanFitChopping(ingredient.inventoryIndex,quantity))
        {
            ui.HintAtBoard("背包空间不足 · 滚轮更换食材");
            return;
        }
        ui.HintAtBoard($"鼠标右键：开始切菜\n{ingredient.displayName} ×{quantity}  ·  滚轮更换食材");
        if(!Input.GetKeyDown(begin)) return;
        BeginRound(ingredient,quantity);
    }

    void BeginRound(CuttingIngredient ingredient,int quantity)
    {
        startPosition=player.transform.position;
        startRotation=player.transform.rotation;
        originalCameraPosition=player.eyes.transform.position;
        originalCameraRotation=player.eyes.transform.rotation;
        if(!cameraMove.Begin(player.eyes,cameraPoint,cameraSeconds,cameraObstacles))
        {
            ui.HintAtBoard("镜头路径受阻，请到砧板正前方再试");
            return;
        }
        current=ingredient;
        batch=quantity;
        settled=false;
        ui.ChoppingActive=true;
        player.MenusOpen=true;
        player.SetCursor();
        ui.HintAtBoard(null);
        SetPhase(Phase.Entering);
    }

    void MovePlayer(Vector3 goal,Quaternion facing,float delta)
    {
        var root=player.transform;
        var next=Vector3.MoveTowards(root.position,goal,3.5f*delta);
        player.walker.Move(next-root.position);
        root.rotation=Quaternion.RotateTowards(root.rotation,facing,440*delta);
    }

    void Prepare()
    {
        food=Prop(current.model,foodPoint,.21f);
        if(knifeModel && hand)
        {
            if(arm) armRest=arm.localRotation;
            if(forearm) forearmRest=forearm.localRotation;
            knife=Prop(knifeModel,hand,.28f);
            knife.transform.localRotation=Quaternion.Euler(90,0,0);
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
        ui.ChoppingResult(ui.SettleChopping(current,batch,quality));
        if(food)
        {
            food.transform.localScale*=quality==ChopQuality.Failed?.72f:.55f;
            food.transform.Rotate(0,24,0);
        }
    }

    void Return()
    {
        if(phase==Phase.Returning) return;
        ui.CloseChopping();
        if(food) Destroy(food);
        if(knife)
        {
            Destroy(knife);
            if(arm) arm.localRotation=armRest;
            if(forearm) forearm.localRotation=forearmRest;
        }
        cameraMove.Move(originalCameraPosition,originalCameraRotation,cameraSeconds);
        SetPhase(Phase.Returning);
    }

    void Restore()
    {
        cameraMove.Dispose();
        if(ui)
        {
            ui.CloseChopping();
            ui.HintAtBoard(null);
            ui.ChoppingActive=false;
        }
        if(player)
        {
            player.MenusOpen=false;
            player.SetCursor();
        }
        SetPhase(Phase.Idle);
    }

    void SetPhase(Phase value) { phase=value; phaseTime=0; }
    void OnDisable()
    {
        if(phase!=Phase.Idle)
        {
            if(food) Destroy(food);
            if(knife) Destroy(knife);
            Restore();
        }
    }
}

