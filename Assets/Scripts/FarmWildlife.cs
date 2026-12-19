using System.Collections.Generic;
using UnityEngine;

// All positions are on the shared farm terrain. Keep the occupied areas clear of the
// garden, the pier approach and the route from the farmhouse to the southern woods.
public sealed class FarmWildlife : MonoBehaviour
{
    public enum Species { Cow, Sheep, Hen, Pig, Boar }
    readonly List<PastureAnimal> herd = new List<PastureAnimal>();
    readonly Dictionary<Material,Material> timber = new Dictionary<Material,Material>();
    public IReadOnlyList<PastureAnimal> Herd => herd;
    [field:SerializeField] public Transform Nest { get; private set; }
    [field:SerializeField] public Transform Manger { get; private set; }

    [SerializeField] List<GameObject> placedAnimals=new List<GameObject>();
    int nextAnimal;
    Terrain ground;
    Transform guest;
    Material shade;

    public void Populate(Terrain terrain, Transform player)
    {
        if (!terrain || herd.Count != 0) return;
        ground=terrain;
        guest=player;
        if(Application.isPlaying) shade=new Material(Resources.Load<Shader>("Villagers/ContactShade"));
        if(Application.isPlaying) DressGround();
        if(!Nest){
        BuildYard();
        }
        nextAnimal=0;
        PopulateHerd(terrain);
    }

    void BuildYard()
    {
        var house=Place("Coop",14.6f,-3.2f,0,2.42f,1.54f,2.07f);
        Nest=new GameObject("Straw nest").transform;
        Nest.SetParent(house,false);
        Nest.localPosition=new Vector3(-1.16f,.935f,-.334f);
        var ramp=house.gameObject.AddComponent<BoxCollider>();
        ramp.center=new Vector3(0,.16f,-1.105f);
        ramp.size=new Vector3(.59f,.32f,1.04f);
        Place("FeedingGround",14.05f,-6.6f,16);
        Place("FeedingGround",15.52f,-7.44f,93).localScale=Vector3.one*.61f;
        Place("Rails",17.35f,-6.24f,90,3.49f,.19f,.93f);
        Place("Rails",16.55f,-9.37f,119,3.49f,.19f,.93f);

        Manger=Place("Hayrack",-12.77f,-7.7f,80,1.84f,.75f,.84f);
        Place("Rails",-20.4f,-6.31f,90,3.5f,.2f,.96f);
        Place("Rails",-19.56f,-9.46f,60,3.5f,.2f,.96f);
        Place("Hayrack",-10.93f,-12.58f,14,1.84f,.75f,.84f);
        Place("Rails",-8.42f,-15.23f,7,3.5f,.2f,.96f);
        Place("Rails",-5.08f,-15.67f,8,3.5f,.2f,.96f);

        }
    void PopulateHerd(Terrain terrain)
    {
        // Home ellipses provide free space for a full turn, including head and tail.
        Add(Species.Cow, -16.72f,-6.74f,2.42f,2.48f, -15.48f,-6.72f,119,.974f);
        Add(Species.Sheep,-6.35f,-12.24f,3.04f,1.75f, -5.93f,-11.87f,132,.555f);
        Add(Species.Sheep,-6.35f,-12.24f,3.04f,1.75f, -4.34f,-12.81f,35,.448f);
        Add(Species.Hen,14.05f,-6.88f,1.98f,1.52f, 14.12f,-6.47f,210,.325f);
        Add(Species.Hen,14.05f,-6.88f,1.98f,1.52f, 13.29f,-6.95f,127,.216f);
        Add(Species.Hen,14.05f,-6.88f,1.98f,1.52f, 14.63f,-7.32f,278,.201f);
        var pig=System.Array.Find(terrain.gameObject.scene.GetRootGameObjects(),go=>go.name=="小猪");
        if (!pig && nextAnimal<placedAnimals.Count) pig=placedAnimals[nextAnimal];
        if (pig) Add(Species.Pig,-2.03f,-17.52f,1.18f,1.44f,
            pig.transform.position.x,pig.transform.position.z,pig.transform.eulerAngles.y,.647f,pig);

    }

    void Add(Species kind,float x,float z,float rx,float rz,float px,float pz,float yaw,float size,GameObject existing=null)
    {
        int index=nextAnimal++;
        if(index<placedAnimals.Count && placedAnimals[index]){
            var saved=placedAnimals[index];
            var at=saved.transform.position;
            var active=saved.AddComponent<PastureAnimal>();
            active.Setup(kind,ground,saved.GetComponentInChildren<SkinnedMeshRenderer>(),new Vector2(x+at.x-px,z+at.z-pz),
                new Vector2(rx,rz),new Vector2(at.x,at.z),saved.transform.eulerAngles.y,size,shade,herd.Count);
            herd.Add(active);
            return;
        }
        var root=new GameObject(kind.ToString());
        root.transform.SetParent(transform,false);
        var model=existing ? existing : Instantiate(Resources.Load<GameObject>("Pasture/"+kind));
        model.transform.SetParent(root.transform,false);
        model.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
        model.transform.localScale=Vector3.one*size;
        var skin=model.GetComponentInChildren<SkinnedMeshRenderer>();
        skin.sharedMaterial=Resources.Load<Material>("Pasture/"+kind+"Coat");
        if(!Application.isPlaying){
            root.transform.SetPositionAndRotation(new Vector3(px,ground.SampleHeight(new Vector3(px,0,pz))+ground.transform.position.y,pz),Quaternion.Euler(0,yaw,0));
            placedAnimals.Add(root);
            return;
        }
        var animal=root.AddComponent<PastureAnimal>();
        animal.Setup(kind,ground,skin,new Vector2(x,z),new Vector2(rx,rz),
            new Vector2(px,pz),yaw,size,shade,herd.Count);
        herd.Add(animal);
    }

    Transform Place(string key,float x,float z,float angle,float width=0,float depth=0,float height=0)
    {
        var prop=Instantiate(Resources.Load<GameObject>("Pasture/"+key),transform,false);
        var p=new Vector3(x,0,z);
        p.y=ground.SampleHeight(p)+ground.transform.position.y;
        var slope=PastureAnimal.Surface(ground,p);
        var rot=Quaternion.FromToRotation(Vector3.up,slope)*Quaternion.Euler(0,angle,0);
        // The FBX root carries Blender's axis conversion. Give colliders a Y-up parent.
        var mount=new GameObject(key).transform;
        mount.SetParent(transform,false);
        mount.SetPositionAndRotation(p,rot);
        prop.transform.SetParent(mount,false);
        if (width>0)
        {
            var box=mount.gameObject.AddComponent<BoxCollider>();
            box.center=Vector3.up*height*.5f;
            box.size=new Vector3(width,height,depth);
        }
        var render=prop.GetComponentInChildren<MeshRenderer>();
        var materials=render.sharedMaterials;
        for(int i=0;i<materials.Length;i++)
        {
            var m=materials[i];
            if (m.name!="Oiled chestnut" && m.name!="Honey oak" && m.name!="Sage paint"
                && !m.name.StartsWith("Kiln tile")) continue;
            if (!timber.TryGetValue(m,out var surface))
            {
                surface=new Material(Resources.Load<Shader>("FarmFinish")) {color=m.color};
                surface.SetFloat("_Kind",m.name.StartsWith("Kiln tile")?0:1);
                surface.SetFloat("_Vertical",m.name=="Sage paint"?1:0);
                timber.Add(m,surface);
            }
            materials[i]=surface;
        }
        render.sharedMaterials=materials;
        return mount;
    }

    void Update()
    {
        if (!guest || Time.deltaTime<=0) return;
        Advance(Time.deltaTime,guest.position);
    }

    public void Advance(float seconds,Vector3 visitor)
    {
        if (seconds<=0) return;
        // Keep response distances and step arcs stable even at low frame rates.
        int steps=Mathf.Clamp(Mathf.CeilToInt(seconds*35),1,12);
        var point=new Vector2(visitor.x,visitor.z);
        for (int i=0;i<steps;i++)
            foreach(var a in herd) if (a.gameObject.activeSelf) a.Travel(seconds/steps,point,herd);
        foreach(var a in herd) if (a.gameObject.activeSelf) a.Pose(seconds);
    }

    // A single conforming mesh for trampled patches, with feathering in the shader.
    Mesh loam;
    Material earth;
    void DressGround()
    {
        var vertices=new List<Vector3>();
        var colors=new List<Color>();
        var indices=new List<int>();
        void Patch(float x,float z,float width,float length,float opacity)
        {
            const int n=16;
            for(int i=0;i<=n;i++)
            for(int j=0;j<=n;j++)
            {
                float u=j/(float)n, v=i/(float)n;
                var p=new Vector3(x+(u-.5f)*width,0,z+(v-.5f)*length);
                p.y=ground.SampleHeight(p)+ground.transform.position.y+.005f;
                int k=vertices.Count;
                vertices.Add(transform.InverseTransformPoint(p));
                colors.Add(new Color(u,v,opacity,1));
                if(i==0 || j==0) continue;
                indices.Add(k-n-2);indices.Add(k-1);indices.Add(k);
                indices.Add(k-n-2);indices.Add(k);indices.Add(k-n-1);
            }
        }
        Patch(14.32f,-5.81f,5.66f,6.39f,.85f);
        Patch(15.63f,-7.41f,2.68f,2.05f,.68f);
        Patch(-12.92f,-7.61f,4.5f,4.75f,.51f);
        Patch(-10.86f,-12.55f,4.91f,3.65f,.53f);
        Patch(-2.13f,-17.16f,3.84f,3.29f,.57f);
        Patch(7.8f,-22.44f,4.12f,5.8f,.33f);
        var surface=new GameObject("Worn grass",typeof(MeshRenderer),typeof(MeshFilter));
        surface.transform.SetParent(transform,false);
        earth=new Material(Resources.Load<Shader>("Pasture/Loam"));
        loam=new Mesh {name="Meadow wear"};
        loam.SetVertices(vertices);
        loam.SetColors(colors);
        loam.SetTriangles(indices,0);
        loam.RecalculateNormals();
        surface.GetComponent<MeshFilter>().sharedMesh=loam;
        var renderer=surface.GetComponent<MeshRenderer>();
        renderer.sharedMaterial=earth;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void OnDestroy()
    {
        void Release(Object m)
        {
            if (Application.isPlaying) Destroy(m);
            else DestroyImmediate(m);
        }
        if (shade) Release(shade);
        if (earth) Release(earth);
        if (loam) Release(loam);
        if(Application.isPlaying) foreach(var m in timber.Values) Release(m);
    }
}
