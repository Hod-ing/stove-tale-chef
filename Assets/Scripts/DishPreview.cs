using UnityEngine;
using UnityEngine.UI;

// Separate small render target. The cooking station can pause the world clock.
public sealed class DishPreview : MonoBehaviour
{
    Transform studio,meal;
    RenderTexture target;
    Camera lens;
    Renderer food;
    Material[] finishes;
    bool[] browning;
    Color[] original;
    float garnishHeight;
    readonly Transform[] puffs=new Transform[9];
    readonly Transform[] topping=new Transform[6];
    Material steam,herb;
    bool cold;
    public void Setup(RawImage view,string name,bool chilled)
    {
        cold=chilled;
        studio=new GameObject("料理小景").transform;
        studio.position=Vector3.up*570;
        meal=PastureVisit.Prop(name,studio);
        food=meal.GetComponentInChildren<Renderer>();
        finishes=food.materials;
        browning=new bool[finishes.Length];original=new Color[finishes.Length];
        for(int i=0;i<finishes.Length;i++)
        {
            original[i]=finishes[i].color;string m=finishes[i].name;
            if(!m.Contains("Celadon") && !m.Contains("porcelain") && !m.Contains("piping"))
                browning[i]=true;
        }
        lens=new GameObject("料理镜头").AddComponent<Camera>();lens.transform.SetParent(studio,false);
        lens.clearFlags=CameraClearFlags.SolidColor;lens.backgroundColor=Color.clear;
        lens.orthographic=true;lens.orthographicSize=.184f;lens.nearClipPlane=.01f;lens.farClipPlane=2;
        lens.transform.rotation=Quaternion.Euler(34,0,0);
        // The camera stays fixed. The standalone set sits in front of it.
        meal.localPosition=lens.transform.forward*.74f-Vector3.up*(name=="Plate10" || name=="Plate20" || name=="Plate24"?.092f:.05f);
        garnishHeight=food.bounds.max.y-meal.position.y-.002f;
        var source=new GameObject("灶灯").AddComponent<Light>();
        source.transform.SetParent(studio,false);source.transform.localPosition=meal.localPosition+new Vector3(-.23f,.43f,-.24f);
        source.range=1.1f;source.intensity=1.3f;source.color=new Color(1,.9f,.75f);
        target=new RenderTexture(352,304,16,RenderTextureFormat.ARGB32){antiAliasing=2};
        lens.targetTexture=target;view.texture=target;
        steam=new Material(Shader.Find("Sprites/Default")){color=new Color(.87f,.86f,.8f,.038f)};
        herb=new Material(food.sharedMaterial);
        Transform Bead(Material mat)
        {
            var obj=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            obj.GetComponent<Collider>().enabled=false;
            obj.GetComponent<Renderer>().sharedMaterial=mat;
            obj.transform.SetParent(meal,false);return obj.transform;
        }
        for(int i=0;i<puffs.Length;i++)puffs[i]=Bead(steam);
        for(int i=0;i<topping.Length;i++)topping[i]=Bead(herb);
    }
    public void Simmer(float progress,float heat,int spice)
    {
        float time=Time.unscaledTime;
        meal.rotation=Quaternion.Euler(0,time*14,0);
        for(int i=0;i<finishes.Length;i++)
            if(browning[i] && !cold)finishes[i].color=Color.Lerp(Color.Lerp(original[i],new Color(.84f,.71f,.58f),.45f),original[i],progress)*Color.Lerp(Color.white,new Color(.45f,.23f,.15f),Mathf.InverseLerp(.68f,1,heat));
        for(int i=0;i<puffs.Length;i++)
        {
            float u=Mathf.Repeat(time*.68f+i*.37f,1);
            puffs[i].localPosition=new Vector3(.048f*Mathf.Sin(i*3.4f+u),.08f+u*.15f,.057f*Mathf.Cos(i));
            puffs[i].localScale=new Vector3(.036f,.061f,.036f)*((cold?0:heat)*Mathf.Sin(u*Mathf.PI));
        }
        if(spice>=0)herb.color=spice==0?new Color(.34f,.7f,.13f):spice==1?new Color(1,.78f,.12f):new Color(.83f,.17f,.07f);
        for(int i=0;i<topping.Length;i++)
        {
            float a=2.4f*i;
            topping[i].localPosition=new Vector3(.023f*Mathf.Sin(a),garnishHeight,.033f*Mathf.Cos(a));
            topping[i].localScale=spice<0?Vector3.zero:new Vector3(.021f,.006f,.008f);
        }
    }
    void OnDisable(){if(studio)studio.gameObject.SetActive(false);}
    void OnDestroy()
    {
        if(lens)lens.targetTexture=null;
        if(target){target.Release();Destroy(target);}
        if(finishes!=null)foreach(var m in finishes)Destroy(m);
        if(steam)Destroy(steam);
        if(herb)Destroy(herb);
        if(studio)Destroy(studio.gameObject);
    }
}
