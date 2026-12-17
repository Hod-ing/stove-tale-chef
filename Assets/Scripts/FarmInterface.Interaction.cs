using System;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class FarmInterface
{
    float bestOffer=float.PositiveInfinity;
    Action interact;
    string prompt;
    Transform bin;
    RectTransform restPanel, recovery;
    Text restStatus;
    float rested;
    int beforeRest;
    Vector3 seatView;
    Quaternion seatLook;
    bool exhausted,binMode;

    // All world actions compete in the same frame. Only the highlighted action
    // receives the E press, even where the kitchen triggers overlap.
    internal void Offer(Vector3 point,string description,Action use,float bias=0)
    {
        var d=PastureVisit.Flat(point-player.transform.position);
        float score=d.magnitude-.75f*Vector3.Dot(d.normalized,player.transform.forward)+bias;
        if (score>=bestOffer) return;
        bestOffer=score;
        prompt=use==null?description:"E   "+description;
        interact=use;
    }

    void LateUpdate()
    {
        if (!player) return;
        Crown();
        if(tray && tray.gameObject.activeSelf)
        {
            if(!CanApproachBoard) {tray.gameObject.SetActive(false);avatar.Carrying=false;}
            else tray.SetPositionAndRotation((hand.position+otherHand.position)*.5f+Vector3.up*.061f,player.transform.rotation);
        }
        if ((aiming || (boar && boar.Hunting)) && !CanApproachBoard) EndAim();
        if (aiming)
            caster.SetPositionAndRotation(hand.position+player.transform.forward*.067f,player.eyes.transform.rotation);
        TrackVillager();
        var use=interact;
        var caption=prompt;
        bestOffer=float.PositiveInfinity;
        interact=null;
        prompt=null;
        if (!CanApproachBoard)
        {
            HintAtBoard(null,this);
            return;
        }
        HintAtBoard(caption,this);
        if (use!=null && Input.GetKeyDown(KeyCode.E))
        {
            HintAtBoard(null,this);
            use();
        }
    }

    bool CanGather()
    {
        if (UsedSlots()<capacity) return true;
        Notice("背包已满 · 按 B 整理后再来");
        return false;
    }

    bool NearBin() => bin && At(bin) && Vector3.Distance(player.transform.position,bin.position)<1.46f;
    void OpenBin()
    {
        binMode=true;
        category=1;
        swapSource=-1;
        Open("背包");
    }

    void BeginRest(bool forced)
    {
        if (restPanel) return;
        if(!forced && stamina>=staminaLimit) { Notice("体力已充沛"); return; }
        if (toast) toast.gameObject.SetActive(false);
        if (garden && garden.HasCan) garden.ToggleCan();
        exhausted=forced;
        if (forced) player.Relocate(new Vector3(3.58f,.53f,2.43f),Quaternion.Euler(0,180,0));
        seatView=player.eyes.transform.localPosition;
        seatLook=player.eyes.transform.localRotation;
        player.MenusOpen=true;
        hud.gameObject.SetActive(false);
        HintAtBoard(null,this);
        rested=0;
        beforeRest=stamina;
        restPanel=Surface(canvas,"长凳休息",new Vector2(.5f,0),0,98,498,122,Pine,23,7,1);
        Heading(restPanel,forced?"体力耗尽 · 已送回厨房":"厨房长凳 · 稍歇片刻",22,Gold,0,34,450,32);
        Plate(restPanel,"恢复进度",Middle,0,1,398,10,Hairline);
        recovery=Plate(restPanel,"体力",Middle,-199,1,0,10,Sage);
        recovery.pivot=new Vector2(0,.5f);
        restStatus=Label(restPanel,"",17,Cream,0,-31,462,33);
        TickRest(0);
        Persist();
    }

    void TickRest(float dt)
    {
        rested=Mathf.Min(4,rested+dt);
        stamina=Mathf.FloorToInt(Mathf.Lerp(beforeRest,staminaLimit,rested/4));
        float sit=Mathf.SmoothStep(0,1,Mathf.Min(rested,4-rested)/.59f);
        if (restBench && avatar)
        {
            avatar.Seat=restBench.position;
            avatar.Seated=sit;
            var camera=player.eyes.transform;
            var eye=restBench.position+new Vector3(1.12f,1.16f,2.14f);
            var look=Quaternion.LookRotation(restBench.position+Vector3.up*.79f-eye);
            camera.SetPositionAndRotation(Vector3.Lerp(player.transform.TransformPoint(seatView),eye,sit),
                Quaternion.Slerp(player.transform.rotation*seatLook,look,sit));
        }
        recovery.sizeDelta=new Vector2(398f*stamina/staminaLimit,10);
        restStatus.text=$"体力  {stamina} / {staminaLimit}     {4-rested:0.0} 秒"+(exhausted?"":"    Esc 起身");
        if (rested<4 && (exhausted || !Input.GetKeyDown(KeyCode.Escape))) return;
        if (avatar) avatar.Seated=0;
        player.eyes.transform.SetLocalPositionAndRotation(seatView,seatLook);
        Remove(ref restPanel);
        hud.gameObject.SetActive(true);
        player.MenusOpen=false;
        player.SetCursor();
        Persist();
        Notice(stamina==staminaLimit?"休息好了 · 体力已恢复":"已起身 · 保留恢复的体力");
    }
}
