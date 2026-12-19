using UnityEngine;
using System.Collections.Generic;

public sealed class ValleyWorld : MonoBehaviour
{
    public const float Base=160;
    public Terrain ground;
    public Transform gate,crate,bridge,sign,mine,book,flowers;
    public Transform[] plants=new Transform[6],lamps=new Transform[3],loot=new Transform[8];
    public GameObject wildPig;
    readonly List<PastureAnimal> animals=new List<PastureAnimal>();
    Transform visitor;
    Material shade;
    public static float River(float x){
        float t=x+3.73f;
        return -33.43f+Mathf.SmoothStep(0,1,Mathf.Abs(t)/5f)*(1.15f*Mathf.Sin(t*.36f)+.036f*t);
    }
    public PastureAnimal Wake(Transform player){
        visitor=player;
        var a=wildPig.AddComponent<PastureAnimal>();
        var p=wildPig.transform.position;
        shade=new Material(Resources.Load<Shader>("Villagers/ContactShade"));
        a.Setup(FarmWildlife.Species.Boar,ground,wildPig.GetComponentInChildren<SkinnedMeshRenderer>(),
            new Vector2(p.x,p.z),new Vector2(2.4f,2.6f),new Vector2(p.x,p.z),18,.718f,shade,7);
        animals.Add(a);
        return a;
    }
    void Update(){
        if(!visitor || animals.Count==0 || !wildPig.activeSelf || Time.deltaTime<=0)return;
        var a=animals[0];
        int n=Mathf.Clamp(Mathf.CeilToInt(Time.deltaTime*35),1,12);
        for(int i=0;i<n;i++)a.Travel(Time.deltaTime/n,new Vector2(visitor.position.x,visitor.position.z),animals);
        a.Pose(Time.deltaTime);
    }
    void OnDestroy(){if(shade)Destroy(shade);}
}
