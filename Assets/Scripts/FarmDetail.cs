using System.Collections.Generic;
using UnityEngine;

// Dress the existing farm in place. Its colliders, stations, harvest anchors and wind rigs
// keep their authored transforms, and repeated shapes use the same few meshes.
public sealed class FarmDetail : MonoBehaviour
{
    enum Finish { Stone, Wood, Meadow, Leaf, Post, Glazing, PaintedDoor }
    readonly Dictionary<string,Mesh> forms=new Dictionary<string,Mesh>();
    readonly Dictionary<(Material,Finish),Material> palette=new Dictionary<(Material,Finish),Material>();
    Shader shader;
    public GameObject cottageDecor, wellDecor;

    public static GameObject PlaceWell(GameObject well, Vector3 center, Transform parent)
    {
        // Preserve the FBX root's Z-up to Y-up conversion. Replacing it tips the well over.
        var body=Instantiate(well,parent,false);
        body.transform.position=new Vector3(center.x,0,center.z);
        return body;
    }

    public void Dress()
    {
        shader=Resources.Load<Shader>("FarmFinish");
        var source=Resources.Load<GameObject>("GardenForms");
        if (!source || !shader || !shader.isSupported) return;
        var orchard=Resources.Load<GameObject>("OrchardForms");
        if (!orchard) return;
        foreach (var library in new[]{source,orchard})
        foreach (var part in library.GetComponentsInChildren<MeshFilter>())
        {
            // Apply FBX axis conversion once per mesh instead of rotating scene anchors.
            var form = new Mesh { name=part.name };
            form.CombineMeshes(new[] { new CombineInstance
                {mesh=part.sharedMesh, transform=part.transform.localToWorldMatrix} });
            forms.Add(part.name,form);
        }
        var cottage=Resources.Load<GameObject>("Cottage");
        var gable=GameObject.Find("Front gable plaster");
        bool facade=cottage && gable;
        if(facade)
        {
            var decor=cottageDecor ? cottageDecor : Instantiate(cottage,transform,false);
            if(!cottageDecor) decor.transform.position=gable.transform.position+new Vector3(0,-3.39f,-.33f);
            var front=decor.GetComponentInChildren<MeshRenderer>();
            var paints=front.sharedMaterials;
            for(int i=0;i<paints.Length;i++)
            {
                string name=paints[i].name;
                if(name.StartsWith("Fired brick") || name.StartsWith("Kiln tile")) paints[i]=FinishFor(paints[i],Finish.Stone);
                else if(name=="Oiled chestnut" || name=="End grain" || name=="Sage paint")
                    paints[i]=FinishFor(paints[i],Finish.Wood);
            }
            front.sharedMaterials=paints;
        }
        var well=Resources.Load<GameObject>("Stonewell");
        var water=GameObject.Find("Well water");
        if (water && well)
        {
            var center=water.transform.position;
            var body=wellDecor ? wellDecor : PlaceWell(well,center,transform);
            var renderer=body.GetComponentInChildren<MeshRenderer>();
            var materials=renderer.sharedMaterials;
            for(int i=0;i<materials.Length;i++)
            {
                string n=materials[i].name;
                if(n.StartsWith("Fieldstone") || n.StartsWith("Kiln tile"))
                    materials[i]=FinishFor(materials[i],Finish.Stone);
                else if(n=="Oiled chestnut" || n=="Honey oak" || n=="End grain")
                    materials[i]=FinishFor(materials[i],Finish.Wood);
            }
            renderer.sharedMaterials=materials;
        }

        Material grass=null;
        foreach(var root in gameObject.scene.GetRootGameObjects())
        foreach(var part in root.GetComponentsInChildren<MeshFilter>(true))
        {
            if (!part.TryGetComponent<MeshRenderer>(out var renderer) || !renderer.sharedMaterial) continue;
            var t=part.transform;
            var pos=t.position;
            int index=Mathf.Abs(Mathf.RoundToInt(pos.x*57+pos.y*89+pos.z*113))%3;
            if (part.name=="Grass tuft" || part.name=="Flower stem" ||
                part.name=="Daisy center" || part.name=="Daisy petal")
            {
                // Retain the wind rig, but keep the coop ramp, scattered grain and mangers clear.
                if ((pos.x>13.08f && pos.x<15.97f && pos.z>-5.17f && pos.z< -2.35f) ||
                    (pos.x>12.63f && pos.x<16.26f && pos.z> -8.47f && pos.z< -5.51f) ||
                    (Mathf.Abs(pos.x+12.77f)<.61f && Mathf.Abs(pos.z+7.7f)<1.02f) ||
                    (Mathf.Abs(pos.x+10.93f)<1.08f && Mathf.Abs(pos.z+12.58f)<.62f))
                {
                    renderer.enabled=false;
                    continue;
                }
            }
            string shape=null;
            Finish finish;
            switch (part.name)
            {
                case "Ridge cap" when facade:
                    renderer.enabled=false;
                    continue;
                case "Well masonry": case "Well upright": case "Well ridge": case "Well roof tile":
                    if (well && water) renderer.enabled=false;
                    continue;
                case "Grass tuft": case "Woodland grass": case "Trail grass":
                    shape="Grass"+index; finish=Finish.Leaf;
                    renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    break;
                case "Potted foliage": case "Tomato foliage":
                    shape="Herbs"+index; finish=Finish.Leaf; break;
                case "Broadleaf crown": case "Canopy":
                    // Spend the extra triangles on the orchard and near woodland.
                    shape=(part.name=="Canopy" || pos.sqrMagnitude<19*19 ? "Orchard":
                        pos.sqrMagnitude<41*41 ? "Grove":"Crown")+index;
                    finish=Finish.Leaf; break;
                case "Fir tier": case "Fir bough":
                    shape=(pos.sqrMagnitude<34*34 ? "Needles":"Fir")+index; finish=Finish.Leaf; break;
                case "Shore stone": case "Moss rock": case "Rocky hillside":
                case "Woodland stone": case "Bank boulder": case "Entrance rock shoulder":
                    shape="Boulder"+index; finish=Finish.Stone; break;
                case "Flagstone": case "Small flagstone": case "Kitchen flagstone": case "Footpath stepping stone":
                    shape="Cobble"+index; finish=Finish.Stone; break;
                case "Clay pot": shape="Pot"; finish=Finish.Stone; break;
                case "Apple": shape="Apple"; finish=Finish.Stone; break;
                case "Meadow base": finish=Finish.Meadow; break;
                case "Trunk": case "Tree trunk":
                    shape=pos.sqrMagnitude<35*35 ? "Roots"+index : "Bark"; finish=Finish.Post; break;
                case "Branch": case "Carrot top": case "Pumpkin stem":
                    shape="Bough"; finish=Finish.Post; break;
                case "Stacked firewood": case "Split firewood":
                    shape="Log"; finish=Finish.Wood; break;
                case "Cut log end": case "Door knob": case "Brass door knob": case "Scalloped valance":
                case "Lantern hood": case "Cabbage leaf": case "Ripe tomato": case "Pumpkin lobe":
                case "Harvest apples": case "Fresh produce": case "Daisy petal": case "Daisy center":
                case "Mushroom cap":
                    shape="Round"; finish=Finish.Stone; break;
                case "Carrot":
                    shape="Carrot"; finish=Finish.Stone; break;
                case "Climbing ivy" when facade:
                    renderer.enabled=false;
                    continue;
                case "Climbing ivy": case "Squash leaf":
                    shape="Vine"; finish=Finish.Leaf; break;
                case "Rock overhang": case "Deep shaded rock":
                    shape="Boulder"+index; finish=Finish.Stone; break;
                case "Golden glazing": case "Lantern glass":
                    shape="EasedBlock"; finish=Finish.Glazing; break;
                case "Door plank":
                    shape="EasedBlock"; finish=Finish.PaintedDoor; break;
                case "Fence post": case "Pier pile": case "Bench leg":
                case "Door jamb": case "Well post": case "Corner timber":
                case "Gable rake": case "Gable brace": case "Window mullion":
                    shape="EasedBlock"; finish=Finish.Post; break;
                case "Deck plank": case "Crate slat": case "Crate side slat": case "Fence rail":
                case "Front header": case "Front sill": case "Roof decking": case "Window transom":
                case "Potting bench": case "Window sill": case "Side handrail": case "Countertop oak plank":
                    shape="EasedBlock"; finish=Finish.Wood; break;
                case "Overlapping clay tile":
                    shape="Pantile"; finish=Finish.Stone; break;
                case "Chimney cap": case "Ridge cap": case "Striped awning":
                case "Doorstep": case "Stone foundation": case "Solid cave side":
                case "Chimney masonry": case "Foundation block": case "Framed cupboard door":
                    shape="EasedBlock"; finish=Finish.Stone; break;
                default:
                    switch (renderer.sharedMaterial.name)
                    {
                        case "Lime plaster": case "Garden soil": case "Dusty path":
                            finish=Finish.Stone; break;
                        case "Honey oak": case "Dark oak":
                            finish=t.lossyScale.y>t.lossyScale.x && t.lossyScale.y>t.lossyScale.z
                                ? Finish.Post : Finish.Wood; break;
                        default: continue;
                    }
                    break;
            }
            // Retain the UV2 layout of lightmapped roof boards and foundation.
            if (shape!=null && (renderer.lightmapIndex<0 || renderer.lightmapIndex>=LightmapSettings.lightmaps.Length))
            {
                part.sharedMesh=forms[shape];
                if (shape=="Carrot") t.localRotation=Quaternion.identity;
            }
            renderer.sharedMaterial=FinishFor(renderer.sharedMaterial,finish);
            if (!grass && part.name=="Grass tuft") grass=renderer.sharedMaterial;
        }
        var terrain=FindObjectOfType<Terrain>();
        if (grass && terrain) PastureGrass(grass,terrain);
        gameObject.AddComponent<OrchardLake>().Build(forms);
    }

    void PastureGrass(Material grass,Terrain terrain)
    {
        // Short grazed grass inside, taller clumps along the fence and the forest margin.
        var rng=new System.Random(283);
        float Range(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
        var bunches=new List<CombineInstance>();
        void Patch(float x,float z,float width,float length,int count,float height)
        {
            for(int i=0;i<count;i++)
            {
                var mesh=forms["Grass"+rng.Next(3)];
                float h=height*Range(.55f,1.24f);
                var p=new Vector3(x+width*Range(-.5f,.5f),0,z+length*Range(-.5f,.5f));
                p.y=terrain.SampleHeight(p)+terrain.transform.position.y-mesh.bounds.min.y*h-.017f;
                bunches.Add(new CombineInstance {mesh=mesh,transform=Matrix4x4.TRS(p,
                    Quaternion.Euler(0,Range(0,360),0),new Vector3(h*.74f,h,h*.74f))});
            }
        }
        Patch(10.25f,-22.9f,1.8f,8,42,.37f);
        Patch(7.35f,-26.97f,6.6f,1.8f,37,.34f);
        Patch(7.02f,-22.56f,5.8f,6.8f,51,.143f);
        Patch(-19.83f,-7.6f,1.7f,5.6f,25,.27f);
        Patch(-16.66f,-6.55f,5.7f,5.2f,72,.106f);
        Patch(-6.4f,-12.31f,6.8f,3.7f,53,.105f);
        Patch(-6.7f,-15.36f,6.2f,.74f,29,.22f);
        Patch(17.07f,-6.78f,.64f,4.1f,18,.236f);
        Patch(14.79f,-2.33f,3.8f,.65f,14,.178f);
        var field=new GameObject("Pasture grasses",typeof(MeshFilter),typeof(MeshRenderer));
        field.transform.SetParent(transform,true);
        var blades=new Mesh {name="Meadow verge",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        blades.CombineMeshes(bunches.ToArray());
        forms.Add(blades.name,blades);
        field.GetComponent<MeshFilter>().sharedMesh=blades;
        field.GetComponent<MeshRenderer>().sharedMaterial=grass;
        field.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    Material FinishFor(Material original, Finish finish)
    {
        if (palette.TryGetValue((original,finish),out var surface)) return surface;
        var paint=original.color;
        if (finish==Finish.Leaf && paint.g>=paint.r*.82f && paint.b<paint.g*.84f)
            paint=Color.Lerp(paint,new Color(.17f,.41f,.21f),.36f);
        if(original.name=="Sage paint" || finish==Finish.PaintedDoor)
            paint=new Color(.34f,.46f,.21f)*Mathf.Lerp(.88f,1.18f,paint.r);
        if (original.name=="Lime plaster") paint=new Color(.87f,.786f,.663f);
        surface=new Material(shader) {color=paint,enableInstancing=true,name=original.name+" finish"};
        bool upright=finish==Finish.Post || finish==Finish.PaintedDoor;
        surface.SetFloat("_Kind",upright ? 1 : (int)finish);
        surface.SetFloat("_Vertical",upright ? 1 : 0);
        palette.Add((original,finish),surface);
        return surface;
    }

    void OnDestroy()
    {
        foreach(var item in palette.Values) Destroy(item);
        foreach(var form in forms.Values) Destroy(form);
    }
}

