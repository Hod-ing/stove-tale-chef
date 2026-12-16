using UnityEngine;

public sealed class LakesideFishing : MonoBehaviour
{
    enum Phase { Idle, Charge, Cast, Wait, Bite, Release }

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
    Vector3 forward, basePosition, target, tip;
    Quaternion restingRotation;
    Phase phase;
    float elapsed, wait;
    bool fallbackRod;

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
        if (!rod)
        {
            fallbackRod = true;
            rod = new GameObject("钓竿").transform;
            rod.SetParent(transform, false);
            rod.position = basePosition;
            rod.rotation = Quaternion.LookRotation(forward, Vector3.up);
            Piece(PrimitiveType.Cylinder, rod, "握柄", new Vector3(0, .23f, 0), new Vector3(.10f, .23f, .10f), new Color(.47f, .22f, .08f));
            Piece(PrimitiveType.Cylinder, rod, "杆身", new Vector3(0, 1.04f, 0), new Vector3(.031f, .81f, .031f), new Color(.93f, .65f, .24f));
            Piece(PrimitiveType.Sphere, rod, "绕线轮", new Vector3(.08f, .34f, 0), new Vector3(.18f, .13f, .13f), new Color(.77f, .48f, .17f));
            rod.rotation *= Quaternion.Euler(29, 0, 0);
        }
        restingRotation = rod.rotation;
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
            bool near = ui.CanApproachBoard &&
                (player.transform.position - basePosition).sqrMagnitude <= interactionDistance * interactionDistance;
            ui.HintAtBoard(near ? $"鼠标右键：钓鱼 · 抛竿消耗 {FarmInterface.CastCost} 体力" : null, this);
            if (near && Input.GetMouseButtonDown(1)) Begin();
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape) && phase != Phase.Release)
        {
            Finish(null);
            return;
        }

        float delta = Time.unscaledDeltaTime;
        elapsed += delta;
        switch (phase)
        {
            case Phase.Charge:
                if (!Input.GetMouseButton(0)) elapsed = 0;
                ui.SetFishingStatus("长按鼠标左键蓄力", elapsed / chargeSeconds);
                rod.rotation = Quaternion.AngleAxis(-30 * Mathf.Clamp01(elapsed / chargeSeconds),
                    Vector3.Cross(Vector3.up, forward)) * restingRotation;
                if (elapsed >= chargeSeconds) Cast();
                break;
            case Phase.Cast:
                float flight = Mathf.Clamp01(elapsed / flightSeconds);
                bobber.position = Vector3.Lerp(tip, target, flight) + Vector3.up * (1.1f * Mathf.Sin(flight * Mathf.PI));
                if (flight >= 1)
                {
                    SetPhase(Phase.Wait);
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
                else if (Input.GetMouseButtonDown(0)) Catch();
                else ui.SetFishingStatus($"左键收线 · 剩余 {hookSeconds - elapsed:0.0} 秒", (hookSeconds - elapsed) / hookSeconds);
                break;
        }
    }

    void LateUpdate()
    {
        if (phase == Phase.Idle || !player || !rod) return;
        if (phase != Phase.Release)
        {
            var cameraTransform = player.eyes.transform;
            Vector3 focus = Vector3.Lerp(basePosition + Vector3.up * .4f, target, .7f);
            Vector3 direction = focus - cameraTransform.position;
            if (direction.sqrMagnitude > .01f)
                cameraTransform.rotation = Quaternion.Slerp(cameraTransform.rotation,
                    Quaternion.LookRotation(direction), 1 - Mathf.Exp(-7 * Time.unscaledDeltaTime));
            alert.rotation = cameraTransform.rotation;
        }
        if (!line.enabled) return;
        if (phase == Phase.Wait || phase == Phase.Bite)
            bobber.position = target + Vector3.up * (.035f * Mathf.Sin(Time.unscaledTime * 5));
        line.SetPosition(0, tip);
        line.SetPosition(1, Vector3.Lerp(tip, bobber.position, .56f) - Vector3.up * .13f);
        line.SetPosition(2, bobber.position);
    }

    void Begin()
    {
        ui.HintAtBoard(null, this);
        ui.ChoppingActive = true;
        player.MenusOpen = true;
        player.SetCursor();
        ui.ShowFishing();
        SetPhase(Phase.Charge);
    }

    void Cast()
    {
        if (!ui.TryCast()) { Finish(null); return; }
        rod.rotation = Quaternion.AngleAxis(36, Vector3.Cross(Vector3.up, forward)) * restingRotation;
        tip = fallbackRod ? rod.TransformPoint(Vector3.up * 1.85f) : rod.position + forward * .8f + Vector3.up;
        bobber.position = tip;
        bobber.gameObject.SetActive(true);
        line.enabled = true;
        wait = Random.Range(biteDelay.x, biteDelay.y);
        SetPhase(Phase.Cast);
        ui.SetFishingStatus("抛竿", 1);
    }

    void Catch()
    {
        SetPhase(Phase.Release);
        alert.gameObject.SetActive(false);
        bobber.gameObject.SetActive(false);
        line.enabled = false;
        rod.rotation = restingRotation;
        if (ui.TryStoreLakeFish()) Finish("获得 湖鱼 ×1");
        else ui.ShowFishRelease(() => Finish("湖鱼已放生"));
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
        if (rod) rod.rotation = restingRotation;
        if (player)
        {
            player.MenusOpen = false;
            player.SetCursor();
        }
        if (!ui) return;
        ui.ChoppingActive = false;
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
