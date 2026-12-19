using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public sealed class GardenPlots : MonoBehaviour
{
    string SaveKey=>ui.Save+"Garden";
    static readonly string[] Anchors = { "Carrot", "Tomato stake", "Cabbage head", "Pumpkin stem" };
    static readonly int[] Produce = { 0, 8, 10, 11 };

    [SerializeField, Min(.1f)] float reach = 1.7f;
    [SerializeField, Min(1)] int growthSeconds = 120;

    [Serializable]
    sealed class PlotState
    {
        public int crop;
        public long readyAt;
    }

    [Serializable]
    sealed class GardenState
    {
        public PlotState[] plots;
    }

    sealed class Plot
    {
        public Vector3 soil;
        public int original;
        public readonly List<Transform> parts = new List<Transform>();
        public PlotState state;
        public GameObject surface;
        public int appearance = -1;
    }

    readonly List<Plot> plots = new List<Plot>();
    readonly Plot[] samples = new Plot[4];
    FarmInterface ui;
    FarmhouseWalkthrough player;
    Transform can, rightHand;
    Material propMaterial;
    Quaternion canRest;
    float pourUntil;
    long lastGrowthCheck;
    int seed;
    bool loaded;
    GardenCabbage cabbages;
    public bool HasCan { get; private set; }

    static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

    public void Initialize(FarmInterface view, FarmhouseWalkthrough actor)
    {
        cabbages = new GardenCabbage();
        ui = view;
        player = actor;
        var children = GetComponentsInChildren<Transform>(true);
        var beds = children.Where(t => t.name == "Raised soil")
            .Select(t => t.GetComponent<Renderer>().bounds).ToArray();

        foreach (var anchor in children.Where(t => Array.IndexOf(Anchors, t.name) >= 0))
        {
            foreach (var bed in beds)
            {
                if (Mathf.Abs(anchor.position.x - bed.center.x) > bed.extents.x ||
                    Mathf.Abs(anchor.position.z - bed.center.z) > bed.extents.z) continue;
                int crop = Array.IndexOf(Anchors, anchor.name);
                plots.Add(new Plot
                {
                    original = crop,
                    soil = new Vector3(anchor.position.x, bed.max.y, anchor.position.z)
                });
                break;
            }
        }

        plots.Sort((a,b) => a.soil.x != b.soil.x ? a.soil.x.CompareTo(b.soil.x) : a.soil.z.CompareTo(b.soil.z));
        foreach (var child in children)
        {
            int crop = PartCrop(child.name);
            if (crop < 0 || !child.GetComponentInChildren<Renderer>(true)) continue;
            Plot nearest = null;
            float best = .75f * .75f;
            foreach (var plot in plots)
            {
                if (plot.original != crop) continue;
                float distance = FlatDistance(child.position, plot.soil);
                if (distance >= best) continue;
                nearest = plot;
                best = distance;
            }
            nearest?.parts.Add(child);
        }
        // Replace the old heads in the menu view as well as after loading a save.
        foreach (var plot in plots.Where(p => p.original == 2))
        {
            plot.state = new PlotState { crop = 2, readyAt = 1 };
            UpdateAppearance(plot, Now);
        }
        // Keep the other crops as the source for replanting.
        foreach (var plot in plots)
            if (plot.parts.Count > 0 && samples[plot.original] == null) samples[plot.original] = plot;
    }

    static int PartCrop(string name)
    {
        if (name == "Carrot" || name == "Carrot top" || name.StartsWith("Carrot ", StringComparison.Ordinal)) return 0;
        if (name == "Tomato foliage" || name == "Ripe tomato" || name.StartsWith("Ripe tomato ", StringComparison.Ordinal)) return 1;
        if (name == "Cabbage head" || name == "Cabbage leaf" || name.StartsWith("Cabbage head ", StringComparison.Ordinal)) return 2;
        if (name == "Pumpkin lobe" || name == "Pumpkin stem" || name == "Squash leaf") return 3;
        return -1;
    }

    static float FlatDistance(Vector3 a, Vector3 b)
    {
        float x = a.x - b.x, z = a.z - b.z;
        return x*x + z*z;
    }

    public void Load(bool resume)
    {
        var saved = resume ? JsonUtility.FromJson<GardenState>(PlayerPrefs.GetString(SaveKey, "{}")) : null;
        long now = Now;
        lastGrowthCheck = now;
        for (int i = 0; i < plots.Count; i++)
        {
            var plot = plots[i];
            var state = saved?.plots != null && saved.plots.Length == plots.Count ? saved.plots[i] : null;
            plot.state = state != null && state.crop >= -1 && state.crop < Produce.Length
                ? state : new PlotState { crop = plot.original, readyAt = 1 };
            plot.appearance = -1;
            UpdateAppearance(plot, now);
        }
        seed = 0;
        HasCan = false;
        if (can) can.gameObject.SetActive(false);
        loaded = true;
    }

    public void Save()
    {
        if (!loaded) return;
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(new GardenState
        {
            plots = plots.Select(plot => plot.state).ToArray()
        }));
    }

    void Update()
    {
        if (!loaded || !ui || !player) return;
        long now = Now;
        if (now != lastGrowthCheck)
        {
            lastGrowthCheck = now;
            foreach (var plot in plots) UpdateAppearance(plot, now);
        }
        if (!ui.CanApproachBoard)
        {
            ui.HintAtBoard(null, this);
            return;
        }
        var nearby = FindPlot();
        if (nearby == null)
        {
            ui.HintAtBoard(null, this);
            return;
        }

        if (nearby.state.crop < 0)
        {
            int chosen=ui.ActiveStock-12;
            if(chosen>=0 && chosen<Produce.Length && ui.HasSeed(chosen)) seed=chosen;
            else if(!ui.HasSeed(seed)) SelectSeed(1);
        }
        bool canAct=nearby.state.crop<0?ui.HasSeed(seed):nearby.state.readyAt<=now;
        ui.Offer(nearby.soil,Hint(nearby,now),canAct?(Action)(()=>Interact(nearby,Now)):null,
            held:nearby.state.crop<0?seed+12:nearby.state.readyAt==0?-2:-1);
    }

    Plot FindPlot()
    {
        Plot best = null;
        float score = float.PositiveInfinity;
        var position = player.transform.position;
        foreach (var plot in plots)
        {
            float distance = FlatDistance(plot.soil, position);
            if (distance > reach * reach || Mathf.Abs(plot.soil.y - position.y) > 1.25f) continue;
            var direction = Vector3.ProjectOnPlane(plot.soil - position, Vector3.up).normalized;
            float aim = Vector3.Dot(player.transform.forward, direction);
            float rank = distance + (1 - aim) * 1.3f;
            if (rank >= score) continue;
            best = plot;
            score = rank;
        }
        return best;
    }

    void SelectSeed(int direction)
    {
        for (int step = 1; step <= Produce.Length; step++)
        {
            int candidate = (seed + Produce.Length + direction * step) % Produce.Length;
            if (!ui.HasSeed(candidate)) continue;
            seed = candidate;
            return;
        }
    }

    string Hint(Plot plot, long now)
    {
        var state = plot.state;
        if (state.crop < 0)
            return ui.HasSeed(seed) ? $"播种{ui.CropName(Produce[seed])}  快捷栏选种" : "空菜地  找铜扣买种子";
        string name = ui.CropName(Produce[state.crop]);
        if (state.readyAt == 0) return HasCan ? $"给{name}浇水" : $"{name}  拿壶浇水";
        long remaining = state.readyAt - now;
        return remaining > 0 ? $"{name}生长中  {remaining / 60}:{remaining % 60:00}" : $"采摘{name}  体力 −{ui.GatherCost}";
    }

    void Interact(Plot plot, long now)
    {
        var state = plot.state;
        if (state.crop < 0)
        {
            if (!ui.TryUseSeed(seed)) return;
            state.crop = seed;
            state.readyAt = 0;
        }
        else if (state.readyAt == 0)
        {
            if (!HasCan) ToggleCan();
            int duration=ui.GrowthTime(state.crop,growthSeconds);
            state.readyAt = now + duration;
            pourUntil = Time.unscaledTime + .65f;
            ui.GardenNotice($"浇水完成  {duration / 60}:{duration % 60:00} 后成熟");
        }
        else if (state.readyAt <= now)
        {
            int item = Produce[state.crop];
            if (!ui.TryPickCrop(item)) return;
            state.crop = -1;
            state.readyAt = 0;
            ui.GardenNotice($"获得 {ui.CropName(item)} ×{1+ui.HarvestExtras(item)}");
        }
        else return;

        UpdateAppearance(plot, now);
        ui.SaveGardenProgress();
    }

    public bool Irrigate(bool dawn)
    {
        bool changed=false;
        long now=Now;
        foreach(var plot in plots)
        {
            var state=plot.state;
            if(state==null || state.crop<0 || (dawn ? state.readyAt<=now : state.readyAt!=0))continue;
            state.readyAt=dawn ? now : now+ui.GrowthTime(state.crop,growthSeconds);
            UpdateAppearance(plot,now);
            changed=true;
        }
        return changed;
    }

    void UpdateAppearance(Plot plot, long now)
    {
        var state = plot.state;
        bool mature = state.crop >= 0 && state.readyAt > 0 && state.readyAt <= now;
        int appearance = mature ? 3 + state.crop : state.crop < 0 ? 0 : state.readyAt == 0 ? 1 : 2;
        if (appearance == plot.appearance) return;
        plot.appearance = appearance;
        bool authored = mature && state.crop == plot.original && state.crop != 2;
        foreach (var part in plot.parts) part.gameObject.SetActive(authored);
        if (plot.surface)
        {
            plot.surface.SetActive(false);
            Destroy(plot.surface);
            plot.surface = null;
        }
        if (appearance == 0 || authored) return;

        plot.surface = new GameObject(mature ? "成熟作物" : "新苗");
        var root = plot.surface.transform;
        root.SetParent(transform, false);
        root.position = plot.soil;
        if (state.crop == 2)
        {
            cabbages.Plant(root, mature ? 2 : appearance - 1);
            return;
        }
        if (mature && samples[state.crop] != null)
        {
            var sample = samples[state.crop];
            foreach (var original in sample.parts)
            {
                var copy = Instantiate(original.gameObject, root).transform;
                copy.position = plot.soil + original.position - sample.soil;
                copy.rotation = original.rotation;
                foreach (var collider in copy.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
                copy.gameObject.SetActive(true);
            }
            return;
        }

        float size = appearance == 1 ? .095f : .16f;
        Color leaf = appearance == 1 ? new Color(.43f,.56f,.18f) : new Color(.36f,.65f,.16f);
        for (int side = -1; side <= 1; side += 2)
        {
            var sprout = Piece(root, PrimitiveType.Sphere, new Vector3(side * size*.37f,size*.37f,0),
                new Vector3(size*.6f,size*.44f,size*1.2f), leaf);
            sprout.localRotation = Quaternion.Euler(17,side*42,0);
        }
    }

    public void ToggleCan()
    {
        if (!can) BuildCan();
        HasCan = !HasCan;
        can.gameObject.SetActive(HasCan);
    }

    void LateUpdate()
    {
        if (!HasCan || !can || !player) return;
        if (rightHand) can.position = rightHand.position + player.transform.forward * .10f;
        float remaining = pourUntil - Time.unscaledTime;
        can.localRotation = canRest * Quaternion.Euler(Mathf.Clamp01(remaining * 3) * 55, 0, 0);
    }

    void BuildCan()
    {
        rightHand = player.GetComponentsInChildren<Transform>(true).FirstOrDefault(t =>
            t.name.EndsWith("RightHand", StringComparison.OrdinalIgnoreCase));
        can = new GameObject("手持浇水壶").transform;
        // Keep the visual in player-scale coordinates even if the imported rig is scaled.
        can.SetParent(player.transform, false);
        can.localPosition = rightHand ? player.transform.InverseTransformPoint(rightHand.position) : new Vector3(.46f,.91f,.36f);
        canRest = can.localRotation;
        Color green = new Color(.27f,.50f,.39f);
        Piece(can, PrimitiveType.Cylinder, Vector3.zero, new Vector3(.28f,.12f,.28f), green);
        Piece(can, PrimitiveType.Cylinder, new Vector3(0,.13f,0), new Vector3(.15f,.024f,.15f), green);
        var spout = Piece(can, PrimitiveType.Cylinder, new Vector3(0,.036f,.21f), new Vector3(.044f,.13f,.044f), green);
        spout.localRotation = Quaternion.Euler(62,0,0);
        Piece(can, PrimitiveType.Sphere, new Vector3(0,.094f,.32f), new Vector3(.083f,.066f,.05f), green);
        Piece(can, PrimitiveType.Cube, new Vector3(0,.071f,-.15f), new Vector3(.04f,.15f,.06f), green);
        Piece(can, PrimitiveType.Cube, new Vector3(0,.14f,-.09f), new Vector3(.04f,.045f,.16f), green);
    }

    Transform Piece(Transform parent, PrimitiveType shape, Vector3 position, Vector3 scale, Color color)
    {
        var piece = GameObject.CreatePrimitive(shape);
        piece.transform.SetParent(parent, false);
        piece.transform.localPosition = position;
        piece.transform.localScale = scale;
        var collider = piece.GetComponent<Collider>();
        collider.enabled = false;
        Destroy(collider);
        if (!propMaterial) propMaterial = new Material(Shader.Find("Standard"));
        var renderer = piece.GetComponent<Renderer>();
        renderer.sharedMaterial = propMaterial;
        var properties = new MaterialPropertyBlock();
        properties.SetColor("_Color", color);
        renderer.SetPropertyBlock(properties);
        return piece.transform;
    }

    void OnDestroy()
    {
        cabbages?.Dispose();
        if (propMaterial) Destroy(propMaterial);
    }
}
