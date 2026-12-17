using UnityEngine;
using UnityEngine.UI;

public sealed partial class FarmInterface
{
    Transform feast, headBone, reservedSeat;
    readonly BistroGuest[] company=new BistroGuest[5];
    Vector3 beforeFeast;
    Quaternion feastRotation;
    float film,dayTime,nextToast,lastToastStart;
    int toastLine;
    Text subtitle;

    void BeginFeast()
    {
        Back();if(toast)toast.gameObject.SetActive(false);
        beforeFeast=player.transform.position;feastRotation=player.transform.rotation;
        var eye=player.eyes;
        cameraPos=eye.transform.localPosition;cameraLook=eye.transform.localRotation;savedFov=eye.fieldOfView;
        dayTime=life.hour;life.hour=19.85f;SetWeather(true);life.hour=dayTime;
        market.gameObject.SetActive(false);
        cup.gameObject.SetActive(true);chefBand.gameObject.SetActive(true);
        player.MenusOpen=true;player.SetCursor();hud.gameObject.SetActive(false);
        modal=Full("全村长桌宴",Color.clear);screen="全村长桌宴";
        var captions=Surface(modal,"席间对白",new Vector2(.5f,0),0,92,841,103,Pine,23,2,1,Gold);
        subtitle=Heading(captions,"",23,Cream,0,0,812,90);
        var skip=Action(modal,"跳过",551,-58,133,49,EndFeast,Pine).GetComponent<RectTransform>();
        skip.anchorMin=skip.anchorMax=new Vector2(.5f,1);
        foreach(var local in villagers)local.gameObject.SetActive(false);
        feast=Outdoor("HarvestBanquet",7.74f,-18.96f);
        Transform Prop(string model,float x,float z,float y,float yaw=0)
        {
            var t=PastureVisit.Prop(model,feast);
            t.SetLocalPositionAndRotation(new Vector3(x,y,z),Quaternion.Euler(0,yaw,0));return t;
        }
        Prop("FestivalLights",0,-1.54f,0);
        Prop("GoldenChef",1.57f,0,.84f);
        for(int j=0;j<3;j++)
        {
            var l=new GameObject("宴席灯").AddComponent<Light>();
            l.transform.SetParent(feast,false);
            l.transform.localPosition=new Vector3((j-1)*1.74f,2.65f,-.12f);
            l.color=new Color(1,.7f,.4f);l.range=4.3f;l.intensity=1.7f;
            foreach(float side in new[]{-1,1})Prop(PlateName(j==0?0:j==1?3:6+life.signature),(j-1)*1.23f,side*.354f,.83f);
        }
        // Keep the place opposite the centre guest free. Pull the chair out
        // and turn it slightly towards the chef on the end of the table.
        reservedSeat=Prop("BistroChair",-.06f,1.16f,0,199);
        reservedSeat.name="米团的座位";
        for(int i=0;i<company.Length;i++)
        {
            bool far=i<3;float x=far?(i-1)*1.23f:i==3?-1.23f:1.23f;
            var chair=Prop("BistroChair",x,far?-.87f:.87f,0,far?0:180);
            var diner=FarmVillager.Spawn((FarmVillager.Role)i,chair.position,far?0:180,player.transform);
            diner.transform.SetParent(feast,true);
            diner.GetComponent<Collider>().enabled=false;
            if(i>=3)diner.Wardrobe(i-3);
            var guest=company[i]=diner.gameObject.AddComponent<BistroGuest>();
            guest.Seat=chair;guest.seated=1;guest.eating=true;
        }
        player.Relocate(feast.position+new Vector3(-2.38f,.013f,.15f),Quaternion.Euler(0,59,0));
        film=nextToast=0;toastLine=0;TickFeast();
    }

    void Crown()
    {
        if(!playing || !Master || !chefBand)return;
        if(!headBone)headBone=avatar.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head);
        if(!headBone)return;
        if(chefBand.parent!=headBone)
        {
            // Keep the measured world dimensions when parenting to the imported rig.
            chefBand.SetPositionAndRotation(headBone.position+headBone.rotation*new Vector3(-.005f,.274f,.022f),headBone.rotation);
            chefBand.localScale=new Vector3(1.45f,.82f,1.45f);
            chefBand.SetParent(headBone,true);
        }
        chefBand.gameObject.SetActive(!framed);
    }
    void TickFeast()
    {
        film+=Time.deltaTime;
        if(Input.GetKeyDown(KeyCode.Escape)){EndFeast();return;}
        float t=Mathf.SmoothStep(0,1,film/9);
        var camera=player.eyes;
        camera.fieldOfView=47;
        var point=feast.position+Vector3.Lerp(new Vector3(2.87f,3.15f,5.67f),new Vector3(-2.54f,2.19f,4.67f),t);
        // Settle on the empty seat when Aunt invites the chef to sit down.
        float invite=toastLine==VillageLine.Feast.Length?
            Mathf.SmoothStep(0,1,(film-lastToastStart)/3.1f):0;
        camera.transform.position=Vector3.Lerp(point,feast.position+new Vector3(-1.47f,2.41f,3.65f),invite);
        camera.transform.LookAt(Vector3.Lerp(feast.position+new Vector3(-.16f-t*.53f,.95f,0),
            reservedSeat.position+new Vector3(-.24f,.79f,-.86f),invite));
        if(film<nextToast)return;
        if(toastLine>=VillageLine.Feast.Length){EndFeast();return;}
        lastToastStart=film;
        var cue=VillageLine.Feast[toastLine++];
        int index=(int)cue.Actor;
        subtitle.text=writers[index]+"    "+cue.Words;
        PlayVoice(cue,company[index].GetComponent<FarmVillager>());
        nextToast=film+Mathf.Max(4f,voice.clip?voice.clip.length+.42f:cue.Words.Length*.23f);
    }
    void EndFeast()
    {
        if(!feast)return;
        StopVoice();
        Destroy(feast.gameObject);feast=reservedSeat=null;
        foreach(var local in villagers)local.gameObject.SetActive(true);
        player.Relocate(beforeFeast,feastRotation);
        player.eyes.transform.SetLocalPositionAndRotation(cameraPos,cameraLook);
        player.eyes.fieldOfView=savedFov;
        market.gameObject.SetActive(MarketOpen);SetWeather(true);
        Persist();Open("大厨授勋");
    }
}
