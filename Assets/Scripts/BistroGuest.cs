using System.Collections.Generic;
using UnityEngine;

// Articulated animation for the imported village rigs. Restore bind rotations
// each frame so the diner can return to walking without cumulative rotations.
[DefaultExecutionOrder(120)]
public sealed class BistroGuest : MonoBehaviour
{
    readonly Dictionary<string,Transform> bones=new Dictionary<string,Transform>();
    readonly Dictionary<Transform,Quaternion> rest=new Dictionary<Transform,Quaternion>();
    Transform mesh;
    Vector3 start;
    public float seated, walking;
    public bool eating;
    public Transform Seat;
    float phase;
    FarmVillager villager;
    void Awake()
    {
        foreach(var t in GetComponentsInChildren<Transform>(true))
        {
            bones[t.name]=t;
            rest[t]=t.localRotation;
        }
        villager=GetComponent<FarmVillager>();
        mesh=transform.GetChild(0);
        start=mesh.localPosition;
    }
    void Point(string a,string b,Vector3 direction,float weight)
    {
        if(!bones.TryGetValue(a,out var p)||!bones.TryGetValue(b,out var q)) return;
        p.localRotation=rest[p];
        var turn=Quaternion.FromToRotation(q.position-p.position,transform.TransformDirection(direction));
        p.rotation=Quaternion.Slerp(Quaternion.identity,turn,weight)*p.rotation;
    }
    void LateUpdate()
    {
        if(!mesh)return;
        if(villager && villager.HasMotion && seated<=0){mesh.localPosition=start;return;}
        phase+=Time.deltaTime*7.1f;
        float bite=eating?Mathf.Pow(.5f-.5f*Mathf.Cos(phase*.37f),2):0;
        mesh.localPosition=start+Vector3.up*(.032f*walking*Mathf.Abs(Mathf.Cos(phase)));
        if(bones.TryGetValue("LeftUpLeg",out var hip))
            mesh.position+=Vector3.up*(transform.position.y+.54f+Mathf.Max(0,1-transform.localScale.y)*1.6f-hip.position.y)*seated;
        if(villager && villager.HasMotion)return;
        for(int i=0;i<2;i++)
        {
            string s=i==0?"Left":"Right";
            float side=i*2-1, swing=side*Mathf.Sin(phase)*walking;
            float blend=Mathf.Max(walking,seated);
            Point(s+"UpLeg",s+"Leg",new Vector3(side*.13f,-1+seated*.86f,seated+swing*.54f),blend);
            Point(s+"Leg",s+"Foot",new Vector3(0,-1,.14f*seated+Mathf.Min(0,swing)*.82f),blend);
            Point(s+"Foot",s+"ToeBase",new Vector3(0,-.48f,1),blend);
            float lift=i*seated*bite;
            Point(s+"Arm",s+"ForeArm",new Vector3(side*.22f,-1+seated*.36f,.68f*seated-swing*.35f),blend);
            Point(s+"ForeArm",s+"Hand",new Vector3(-side*.32f,-.73f+seated*.78f+lift, .44f+seated*.44f-lift*1.4f-swing*.22f),blend);
        }
    }
}

