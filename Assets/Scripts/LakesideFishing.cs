using UnityEngine;

public sealed class LakesideFishing : MonoBehaviour
{
    enum Phase { Idle, Charge, Cast, Wait, Bite, Reel, Land, Release }

    [SerializeField, Min(.1f)] float interactionDistance = 2.4f;
    [SerializeField, Min(.1f)] float chargeSeconds = 1.4f;
    [SerializeField, Min(.1f)] float flightSeconds = .7f;
    [SerializeField] Vector2 biteDelay = new Vector2(2, 5);
    [SerializeField, Min(.1f)] float hookSeconds = 7;

    FarmInterface ui;
    FarmhouseWalkthrough player;
    Transform rod, bobber, alert;
    LineRenderer line;
    Material lineMaterial;
    Vector3 forward, basePosition, target, farTarget, tip;
    Quaternion restingRotation;
    Phase phase;
    float elapsed, wait;
    PlayerAnim actor;
    Transform grip,shoulder,elbow,fish;
    Vector3 oldEye,bank,rodHome;
    Quaternion oldLook,oldFacing;
    int species;
    bool chargeStarted,waitRelease;
    readonly Transform[] catches=new Transform[10];
    float oldFov, tension, landed, entrance, strain, length;
    Vector3 launchPoint;
    GameObject parked;

    public void Initialize(FarmInterface view, FarmhouseWalkthrough actor, Bounds water)
    {
        ui = view;
        player = actor;
        // The furthest deck plank, measured toward the lake, is the fishing end.
        Renderer end = null;
        float nearest = float.PositiveInfinity;
        foreach (Transform child in transform)
        {
            if (child.name != "Deck plank" || !child.TryGetComponent<Renderer>(out var plank)) continue;
            Vector3 difference = Vector3.ProjectOnPlane(water.center - plank.bounds.center, Vector3.up);
            if (difference.sqrMagnitude >= nearest) continue;
            nearest = difference.sqrMagnitude;
            end = plank;
        }
        if (!end) { enabled = false; return; }

        Vector3 deck = end.bounds.center;
        deck.y = end.bounds.max.y;
        forward = Vector3.ProjectOnPlane(water.center - deck, Vector3.up).normalized;
        Vector3 side = Vector3.Cross(Vector3.up, forward);
        basePosition = deck - side * .56f - forward * .18f;
        target = Vector3.MoveTowards(deck, new Vector3(water.center.x, deck.y, water.center.z), 3.7f);
        target.y = water.max.y + .06f;
        farTarget=target;

        foreach (var candidate in FindObjectsOfType<Transform>())
        {
            if (candidate is RectTransform || (candidate.position - deck).sqrMagnitude > 9f) continue;
            string name = candidate.name;
            if (!name.StartsWith("钓竿") && !name.StartsWith("鱼竿") &&
                !name.StartsWith("Fishing Rod", System.StringComparison.OrdinalIgnoreCase) && name != "Rod") continue;
            rod = candidate;
            basePosition = rod.position;
            break;
        }
        if (rod) parked=rod.gameObject;
        {
            rod = new GameObject("钓竿").transform;
            rod.SetParent(transform, false);
            rod.position = basePosition;
            rod.rotation = Quaternion.LookRotation(forward, Vector3.up);
            Piece(PrimitiveType.Cylinder, rod, "握柄", new Vector3(0, .23f, 0), new Vector3(.10f, .23f, .10f), new Color(.47f, .22f, .08f));
            Piece(PrimitiveType.Cylinder, rod, "杆身", new Vector3(0, 1.04f, 0), new Vector3(.031f, .81f, .031f), new Color(.93f, .65f, .24f));
            Piece(PrimitiveType.Sphere, rod, "绕线轮", new Vector3(.08f, .34f, 0), new Vector3(.18f, .13f, .13f), new Color(.77f, .48f, .17f));
            rod.rotation *= Quaternion.Euler(29, 0, 0);
        }
        bank=deck;
        rodHome=rod.position;
        restingRotation = rod.rotation;
        rod.gameObject.SetActive(!parked);
        this.actor=player.chef.GetComponentInChildren<PlayerAnim>();
        var rig=this.actor.GetComponent<Animator>();
        shoulder=rig.GetBoneTransform(HumanBodyBones.RightUpperArm);
        elbow=rig.GetBoneTransform(HumanBodyBones.RightLowerArm);
        grip=rig.GetBoneTransform(HumanBodyBones.RightHand);
        string[] extras={"RiverPrawn","RedCrab","FishingBoot","DriftBottle"};
        for(int i=0;i<catches.Length;i++)
        {
            catches[i]=PastureVisit.Prop(i<6?"Freshwater"+i:extras[i-6],transform);
            catches[i].gameObject.SetActive(false);
        }
        fish=catches[0];
        var effect = new GameObject("钓鱼浮标与鱼线");
        effect.transform.SetParent(transform, false);
        line = effect.AddComponent<LineRenderer>();
        line.positionCount = 3;
        line.startWidth = .021f;
        line.endWidth = .012f;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lineMaterial = new Material(Shader.Find("Sprites/Default"));
        line.sharedMaterial = lineMaterial;
        line.startColor = line.endColor = new Color(1, .93f, .72f);
        line.enabled = false;
        bobber = new GameObject("浮标").transform;
        bobber.SetParent(effect.transform, false);
        Piece(PrimitiveType.Sphere, bobber, "白色漂身", Vector3.zero, new Vector3(.16f, .10f, .16f), Color.white);
        Piece(PrimitiveType.Sphere, bobber, "红色漂顶", Vector3.up * .07f, new Vector3(.09f, .10f, .09f), new Color(.89f, .12f, .08f));
        var hook=new GameObject("水下钩线").AddComponent<LineRenderer>();
        hook.transform.SetParent(bobber,false);
        hook.useWorldSpace=false;
        hook.sharedMaterial=lineMaterial;
        hook.startColor=hook.endColor=new Color(.13f,.22f,.24f);
        hook.startWidth=hook.endWidth=.012f;
        hook.positionCount=5;
        hook.SetPositions(new[]{Vector3.zero,new Vector3(0,-.19f,0),new Vector3(.02f,-.21f,.025f),
            new Vector3(.025f,-.20f,.05f),new Vector3(.022f,-.165f,.05f)});
        var sign = new GameObject("咬钩提示").AddComponent<TextMesh>();
        alert = sign.transform;
        alert.SetParent(bobber, false);
        alert.localPosition = Vector3.up * .52f;
        sign.text = "!";
        sign.fontSize = 80;
        sign.fontStyle = FontStyle.Bold;
        sign.characterSize = .09f;
        sign.anchor = TextAnchor.MiddleCenter;
        sign.color = new Color(1, .05f, .025f);
        alert.gameObject.SetActive(false);
        bobber.gameObject.SetActive(false);
    }

    static void Piece(PrimitiveType shape, Transform parent, string title, Vector3 position, Vector3 scale, Color color)
    {
        var item = GameObject.CreatePrimitive(shape);
        item.name = title;
        item.transform.SetParent(parent, false);
        item.transform.localPosition = position;
        item.transform.localScale = scale;
        var collider = item.GetComponent<Collider>();
        collider.enabled = false;
        Destroy(collider);
        var properties = new MaterialPropertyBlock();
        properties.SetColor("_Color", color);
        item.GetComponent<Renderer>().SetPropertyBlock(properties);
    }

    void Update()
    {
        if (!ui || !player || !rod) return;
        if (phase == Phase.Idle)
        {
            bool near=ui.CanApproachBoard && ui.Level>=2 &&
                (player.transform.position-bank).sqrMagnitude<=interactionDistance*interactionDistance;
            if(near) ui.Offer(bank,"栈桥垂钓  抛竿消耗 6 体力",Begin,held:5);
            return;
        }

        if(ui.InputBlocked)return;
        if (FarmControls.Cancel)
        {
            Finish(null);
            return;
        }

        float delta = Time.unscaledDeltaTime;
        elapsed += delta;
        entrance=Mathf.Min(1,entrance+delta*1.6f);
        switch (phase)
        {
            case Phase.Charge:
                bool held=Input.GetMouseButton(0) || ui.Controls.HeldAction;
                if(waitRelease){waitRelease=held;elapsed=0;break;}
                if(!chargeStarted)
                {
                    elapsed=0;
                    if(held)chargeStarted=true;
                }
                float aim=elapsed/chargeSeconds;
                ui.SetFishingStatus(chargeStarted?(aim<.34f?"浅滩":aim>.74f?"深水":"湖湾")+"  松开抛竿":"长按左键或空格蓄力",elapsed/chargeSeconds);
                if(chargeStarted && !held)
                {
                    if(elapsed>=.14f)Cast();
                    else {chargeStarted=false;elapsed=0;}
                }
                break;
            case Phase.Cast:
                float flight = Mathf.Clamp01(elapsed / flightSeconds);
                bobber.position = Vector3.Lerp(tip, target, flight) + Vector3.up * (1.1f * Mathf.Sin(flight * Mathf.PI));
                if (flight >= 1)
                {
                    ui.Splash();SetPhase(Phase.Wait);
                    ui.SetFishingStatus("等待鱼咬钩…", 1);
                }
                break;
            case Phase.Wait:
                if (elapsed >= wait)
                {
                    SetPhase(Phase.Bite);
                    alert.gameObject.SetActive(true);
                }
                break;
            case Phase.Bite:
                if (elapsed >= hookSeconds) Finish("鱼溜走了");
                else if (Input.GetMouseButtonDown(0) || ui.Controls.Activated) Catch();
                else ui.SetFishingStatus($"左键 / 空格  剩余 {hookSeconds - elapsed:0.0} 秒", (hookSeconds - elapsed) / hookSeconds);
                break;
            case Phase.Reel:
                Reel(delta,Input.GetMouseButton(0) || ui.Controls.HeldAction);
                break;
            case Phase.Land:
                if(elapsed>=1.12f) Land();
                break;
        }
    }

    void Reel(float dt,bool held)
    {
        float pull=species==49?.17f*Mathf.Sin(2.8f*elapsed):species==51?.14f*Mathf.Cos(elapsed*7):0;
        tension=Mathf.Clamp01(tension+(pull+((held?.52f:-.64f)+(species==51 || species==50?.25f:.096f)*Mathf.Sin(5*elapsed)))*dt);
        bool good=tension>.24f && tension<.81f;
        strain=good?0:strain+dt;
        landed=Mathf.Clamp01(landed+dt*(good?(held?.42f:.17f):-.09f));
        ui.SetTension(tension,landed,good?tension>.63f?"松开缓一缓":"按住收线":tension>.8f?"线太紧了  松开":"按住加力");
        if (strain>ui.BreakDelay || elapsed>15) {Finish("鱼挣脱了  让张力保持在绿色段"); return;}
        if (landed<1) return;
        launchPoint=bobber.position;
        fish=catches[species-46];
        fish.gameObject.SetActive(true);
        length=ui.FishLength(species);
        fish.localScale=Vector3.one*(species>=52?1.14f:.63f+length*.008f);
        ui.Splash();SetPhase(Phase.Land);
        ui.SetFishingStatus("上钩了！",1);
    }

    public void Pose()
    {
        if (phase == Phase.Idle || !player || !rod) return;
        float blend=Mathf.SmoothStep(0,1,entrance);
        float charge=phase==Phase.Charge?Mathf.Clamp01(elapsed/chargeSeconds):0;
        float swing=phase==Phase.Land?Mathf.SmoothStep(0,1,elapsed/.46f):phase==Phase.Release?1:0;
        float angle=phase==Phase.Charge?42-charge*47:phase==Phase.Cast?Mathf.SmoothStep(-5,68,elapsed/.3f):
            phase==Phase.Reel?49+11*Mathf.Sin(elapsed*8)*tension:65-49*swing;
        var body=player.transform;
        var side=Vector3.Cross(Vector3.up,forward);
        body.rotation=Quaternion.Slerp(oldFacing,Quaternion.LookRotation(forward),blend);
        void Bend(Transform bone,Transform child,Vector3 v)
        {
            var rot=Quaternion.FromToRotation(child.position-bone.position,v);
            bone.rotation=Quaternion.Slerp(Quaternion.identity,rot,blend)*bone.rotation;
        }
        Bend(shoulder,elbow,forward*(.63f+charge*.42f+swing*.57f)-Vector3.up*(1-.87f*swing)+side*.31f);
        Bend(elbow,grip,forward*(1-.59f*swing-.6f*charge)+Vector3.up*(.26f+swing+charge)-side*.32f);
        rod.SetPositionAndRotation(grip.position+forward*.045f-Vector3.up*.16f,
            Quaternion.AngleAxis(angle,side)*Quaternion.LookRotation(forward));
        tip=rod.TransformPoint(Vector3.up*1.85f);

        var eye=player.eyes;
        var center=Vector3.Lerp(body.position,target,.46f)+Vector3.up*(1.09f+.29f*swing);
        // Keep the lens on the pier side of the orchard canopy even at the
        // outer edge of the interaction area. Widen the framing for a long cast.
        const float distance=5.04f;
        var vantage=Vector3.Lerp(bank,target,.46f)+side*distance+Vector3.up*(2.24f+.22f*swing)-forward*.63f;
        float span=Vector3.Distance(body.position,target)+2.05f;
        float framing=2*Mathf.Atan(span/(2*distance*eye.aspect))*Mathf.Rad2Deg;
        eye.transform.position=Vector3.Lerp(body.TransformPoint(oldEye),vantage,blend);
        eye.transform.rotation=Quaternion.Slerp(body.rotation*oldLook,Quaternion.LookRotation(center-vantage),blend);
        eye.fieldOfView=Mathf.Lerp(oldFov,Mathf.Clamp(framing,49,72),blend);
        alert.rotation=eye.transform.rotation;
        if (!line.enabled) return;
        if (phase==Phase.Wait || phase==Phase.Bite)
            bobber.position=target+Vector3.up*(.047f*Mathf.Sin(Time.unscaledTime*(phase==Phase.Bite?16:5)));
        if (phase==Phase.Reel)
            bobber.position=Vector3.Lerp(target,bank+forward*1.1f,landed*.88f)+side*(.26f*Mathf.Sin(elapsed*6))+Vector3.up*.07f;
        if (phase==Phase.Land || phase==Phase.Release)
        {
            float t=phase==Phase.Release?1:Mathf.Clamp01(elapsed/1.12f);
            float wave=Mathf.Sin(Time.unscaledTime*18);
            var caught=body.position+forward*.96f+Vector3.up*1.23f+side*.13f;
            fish.position=Vector3.Lerp(launchPoint,caught,t)+Vector3.up*(1.24f*4*t*(1-t)+.033f*wave);
            fish.rotation=Quaternion.LookRotation(forward)*Quaternion.Euler(22*wave+(1-t)*65,10*wave,14*wave);
            bobber.position=fish.position+Vector3.up*.15f;
        }
        line.SetPosition(0, tip);
        line.SetPosition(1, Vector3.Lerp(tip, bobber.position, .56f) - Vector3.up * .13f);
        line.SetPosition(2,fish.gameObject.activeSelf?fish.position:bobber.position);
    }

    void Begin()
    {
        if (!ui.CanFish()) return;
        if (parked) parked.SetActive(false);
        rod.gameObject.SetActive(true);
        actor.Fishing=this;
        oldEye=player.eyes.transform.localPosition;
        oldLook=player.eyes.transform.localRotation;
        oldFacing=player.transform.rotation;
        oldFov=player.eyes.fieldOfView;
        entrance=0;
        ui.HintAtBoard(null, this);
        ui.ChoppingActive = true;
        player.MenusOpen = true;
        player.SetCursor();
        ChargeAgain();
    }
    void ChargeAgain()
    {
        if(phase==Phase.Release && !ui.CanFish()){Finish(null);return;}
        target=farTarget;
        chargeStarted=false;waitRelease=Input.GetMouseButton(0) || ui.Controls.HeldAction;
        bobber.gameObject.SetActive(false);fish.gameObject.SetActive(false);line.enabled=false;
        ui.ShowFishing();ui.SetFishingStatus("长按左键或空格蓄力");
        SetPhase(Phase.Charge);
    }

    void Cast()
    {
        if (!ui.TryCast()) { Finish(null); return; }
        target=farTarget-forward*(1.85f*(1-Mathf.Clamp01(elapsed/chargeSeconds)));
        bobber.position = tip;
        bobber.gameObject.SetActive(true);
        line.enabled = true;
        species=ui.RollFish(Mathf.Clamp01(elapsed/chargeSeconds));
        wait = Random.Range(biteDelay.x, biteDelay.y)*ui.WaitScale;
        SetPhase(Phase.Cast);
        ui.SetFishingStatus("抛竿", 1);
    }

    void Catch()
    {
        alert.gameObject.SetActive(false);
        tension=.39f;
        landed=strain=0;
        SetPhase(Phase.Reel);
        ui.SetTension(tension,landed,"按住收线  松开减压");
    }

    void Land()
    {
        if (phase!=Phase.Land) return;
        SetPhase(Phase.Release);
        ui.ContinueFishing=ChargeAgain;
        ui.CatchCard(species,(int)length,()=>Finish(null));
    }

    void SetPhase(Phase next)
    {
        phase = next;
        elapsed = 0;
    }

    void Finish(string notice)
    {
        if (phase == Phase.Idle) return;
        SetPhase(Phase.Idle);
        if (alert) alert.gameObject.SetActive(false);
        if (bobber) bobber.gameObject.SetActive(false);
        if (line) line.enabled = false;
        if (actor) actor.Fishing=null;
        if (fish) fish.gameObject.SetActive(false);
        if (rod)
        {
            rod.SetPositionAndRotation(rodHome,restingRotation);
            rod.gameObject.SetActive(!parked);
        }
        if(parked) parked.SetActive(true);
        if (player)
        {
            player.transform.rotation=oldFacing;
            player.eyes.transform.SetLocalPositionAndRotation(oldEye,oldLook);
            player.eyes.fieldOfView=oldFov;
            player.MenusOpen = false;
            player.SetCursor();
        }
        if (!ui) return;
        ui.ChoppingActive = false;
        ui.ContinueFishing=null;
        ui.CloseFishing();
        if (!string.IsNullOrEmpty(notice)) ui.FishingNotice(notice);
    }

    void OnDisable()
    {
        if (ui) ui.HintAtBoard(null, this);
        Finish(null);
    }

    void OnDestroy()
    {
        if (lineMaterial) Destroy(lineMaterial);
    }
}
