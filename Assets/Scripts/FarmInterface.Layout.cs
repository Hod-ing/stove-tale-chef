using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public sealed partial class FarmInterface
{
    readonly Transform[] furniture=new Transform[24];
    static readonly string[] models={"GardenFlowers","Picket","Pathstone","Lamplight","BistroChair","BerryBush"};
    static readonly string[] catalog={"花丛","木篱","踏石","庭灯","座椅","莓丛"};
    static readonly int[] costs={6,9,3,14,16,10};
    int DecorationCount=>life.decor.Count(v=>v!=0);
    int design,turns,moving=-1;
    Transform preview;
    Text layoutStatus;
    Vector3 cameraPos;
    Quaternion cameraLook;
    float savedFov;
    Vector3 GardenCell(int i)=>FloorPoint(12.45f+i%6*1.08f,-12.82f-i/6*1.08f);
    static float FurnitureScale(int type)=>type==3?1.4f:type==4?1:.94f;

    void PlaceDecoration(int i)
    {
        if(furniture[i])Destroy(furniture[i].gameObject);
        int code=life.decor[i];
        if(code==0)return;
        int type=(code-1)/4;
        var pos=GardenCell(i);
        var obj=furniture[i]=Outdoor(models[type],pos.x,pos.z,FurnitureScale(type),((code-1)%4)*90);
        if(type==3)
        {
            var light=new GameObject("庭灯").AddComponent<Light>();
            light.transform.SetParent(obj,false);light.transform.localPosition=Vector3.up*.64f;
            light.color=Gold;light.range=2.32f;light.intensity=1.26f;
        }
    }

    void LayoutView(RectTransform card)
    {
        if(!player.IsWalking){Label(card,Controls.Caption("按 F 回到人物视角再布置庭院"),22,Ink,0,0,680,62);return;}
        if(Level<2){Label(card,"完成第一份委托后可布置庭院",22,Ink,0,0,680,62);return;}
        var eye=player.eyes;
        cameraPos=eye.transform.localPosition;cameraLook=eye.transform.localRotation;savedFov=eye.fieldOfView;
        var center=(GardenCell(0)+GardenCell(23))*.5f;
        eye.transform.SetPositionAndRotation(center+new Vector3(0,7.54f,-4.51f),Quaternion.Euler(59,0,0));
        eye.fieldOfView=49;
        card.gameObject.SetActive(false);
        var shade=modal.GetComponent<Image>();
        if(shade){shade.color=Color.clear;shade.raycastTarget=false;}
        foreach(var g in modal.GetComponentsInChildren<Graphic>())g.enabled=false;
        var title=Surface(modal,"布置提示",new Vector2(.5f,1),0,-55,866,74,Pine,18);
        layoutStatus=Heading(title,"",19,Cream,0,0,844,64);
        var strip=Surface(modal,"图册",new Vector2(.5f,0),0,68,1000,91,Pine,18);
        for(int j=0;j<6;j++)
        {
            int i=j;
            Action(strip,catalog[i]+" "+costs[i]+"金",-419+i*137,0,132,53,()=>ChooseFurniture(i),Cream);
        }
        Action(strip,"完成",408,0,144,53,Back,Green);
        for(int i=0;i<24;i++)
        {
            var p=eye.WorldToViewportPoint(GardenCell(i)+Vector3.up*.08f);
            var dot=Surface(modal,"地块",p,0,0,12,12,new Color(1,.91f,.63f,.7f),6);
            dot.GetComponent<Image>().raycastTarget=false;
        }
        ChooseFurniture(0);
    }

    void ChooseFurniture(int type)
    {
        if(preview)Destroy(preview.gameObject);
        if(moving>=0 && furniture[moving])furniture[moving].gameObject.SetActive(true);
        moving=-1;design=type;
        preview=Outdoor(models[type],0,0,FurnitureScale(type));
    }

    void RestoreLayout()
    {
        if(!preview)return;
        if(moving>=0 && furniture[moving])furniture[moving].gameObject.SetActive(true);
        moving=-1;
        Destroy(preview.gameObject);preview=null;
        player.eyes.transform.SetLocalPositionAndRotation(cameraPos,cameraLook);
        player.eyes.fieldOfView=savedFov;
    }

    void ChangePlot(int i,bool remove)
    {
        int value=life.decor[i];
        if(remove)
        {
            if(moving>=0){ChooseFurniture(design);return;}
            if(value==0)return;
            coins+=costs[(value-1)/4];life.decor[i]=0;
        }
        else if(value!=0)
        {
            if(moving>=0 && i!=moving)return;
            if(moving<0)
            {
                ChooseFurniture((value-1)/4);
                moving=i;turns=(value-1)%4;
                furniture[i].gameObject.SetActive(false);
                return;
            }
            life.decor[i]=1+design*4+turns;moving=-1;
        }
        else
        {
            if(moving<0 && coins<costs[design]){Notice("金币不够");return;}
            if(moving>=0){life.decor[moving]=0;PlaceDecoration(moving);moving=-1;}
            else coins-=costs[design];
            life.decor[i]=1+design*4+turns;
        }
        PlaceDecoration(i);Persist();
    }

    void TickLayout()
    {
        if(!preview)return;
        if(Controls.Down(FarmKey.Recipe))turns=(turns+1)%4;
        var ray=player.eyes.ScreenPointToRay(Input.mousePosition);
        var firstCell=GardenCell(0);
        new Plane(Vector3.up,firstCell).Raycast(ray,out float distance);
        var delta=(ray.GetPoint(distance)-firstCell)/1.08f;
        int x=Mathf.RoundToInt(delta.x),z=Mathf.RoundToInt(-delta.z);
        int i=z*6+x;
        bool hit=distance>0 && x>=0 && z>=0 && x<6 && z<4 &&
            (!EventSystem.current || !EventSystem.current.IsPointerOverGameObject());
        preview.gameObject.SetActive(hit && (life.decor[i]==0 || moving==i));
        layoutStatus.text=$"东庭   ·   {coins} 金   ·   {(moving<0?"选中":"移动")} {catalog[design]}   ·   好评小费 +{Mathf.Min(8,DecorationCount)}\n左键放置或拿起   ·   {Controls.Name(FarmKey.Recipe)} 旋转   ·   右键拆除退款或取消移动   ·   Esc 完成";
        if(!hit)return;
        preview.SetPositionAndRotation(GardenCell(i),Quaternion.Euler(0,turns*90,0));
        bool remove=Input.GetMouseButtonDown(1);
        if(remove || Input.GetMouseButtonDown(0))ChangePlot(i,remove);
    }
}
