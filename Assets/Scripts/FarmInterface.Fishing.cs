using UnityEngine;
using UnityEngine.UI;

public sealed partial class FarmInterface
{
    const int LakeFish = 3;
    RectTransform fishingPanel;
    Image fishingCharge;
    Text fishingStatus;

    void InstallFishing()
    {
        var pier = GameObject.Find("Lakeshore landing and fishing pier");
        var shore = GameObject.Find("Meadow and lakeshore");
        var lake = shore ? shore.transform.Find("Lake") : null;
        if (pier && lake && lake.TryGetComponent<Renderer>(out var water))
            pier.AddComponent<LakesideFishing>().Initialize(this, player, water.bounds);
    }

    internal bool CanFish()
    {
        if(Level<2 || !CanGather() || !HasStamina(CastCost)) return false;
        if(garden && garden.HasCan) garden.ToggleCan();
        if (toast) toast.gameObject.SetActive(false);
        hud.gameObject.SetActive(false);
        return true;
    }

    internal bool TryStoreLakeFish()
    {
        if (!TryAddItem(LakeFish)) return false;
        Persist();
        return true;
    }

    internal void ShowFishing()
    {
        CloseFishing();
        fishingPanel = Frame(canvas, "钓鱼", new Vector2(.5f,0), 0, 106, 402, 180);
        ItemIcon(fishingPanel,5,-77,57,34);
        Label(fishingPanel, "湖畔钓鱼", 23, Ink, 19, 57, 191, 38);
        fishingStatus = Label(fishingPanel, "", 18, Ink, 0, 6, 280, 40);
        var bar = Plate(fishingPanel, "蓄力槽", new Vector2(.5f, .5f), 0, -55, 250, 16, Wood);
        fishingCharge = Plate(bar, "蓄力", new Vector2(.5f, .5f), 0, 0, 242, 10, Green).GetComponent<Image>();
        fishingCharge.type = Image.Type.Filled;
        fishingCharge.fillMethod = Image.FillMethod.Horizontal;
        fishingCharge.fillAmount = 0;
    }

    internal void SetFishingStatus(string status, float progress = 0)
    {
        if (progress>=1 && tensionMarker)
        {
            tensionMarker.parent.gameObject.SetActive(false);
            fishingStatus.rectTransform.anchoredPosition=Vector2.zero;
        }
        if (fishingStatus.text != status) fishingStatus.text = status;
        fishingCharge.fillAmount = Mathf.Clamp01(progress);
    }

    RectTransform tensionMarker;
    internal void SetTension(float amount,float distance,string words)
    {
        if(!tensionMarker)
        {
            var bar=Plate(fishingPanel,"张力",Middle,0,20,250,12,Amber);
            Plate(bar,"适宜张力",Middle,6,0,142,12,Green);
            tensionMarker=Plate(bar,"浮标",Middle,0,0,6,20,Ink);
            fishingStatus.rectTransform.anchoredPosition=Vector2.down*15;
            fishingStatus.rectTransform.sizeDelta=new Vector2(320,40);
        }
        tensionMarker.anchoredPosition=new Vector2(amount*250-125,0);
        SetFishingStatus(words+"  "+Mathf.FloorToInt(distance*100)+"%",distance);
    }

    internal void CatchCard(int length,bool stored,System.Action done)
    {
        CloseFishing();
        feedback.PlayOneShot(bell,soundVolume*.6f);
        fishingPanel=Frame(canvas,"本次渔获",new Vector2(1,.5f),-184,0,322,390);
        Heading(fishingPanel,"湖畔渔获",24,Wood,0,139,262,40);
        ItemIcon(fishingPanel,LakeFish,0,64,108);
        Heading(fishingPanel,"湖鱼 ×1",27,Ink,0,-9,256,42);
        Label(fishingPanel,length+" 厘米   ·   "+(stored?"已收入背包":"背包已满"),19,Wood,0,-59,270,37);
        Action(fishingPanel,stored?"收竿":"放生",0,-123,206,46,done,Green);
    }

    internal void CloseFishing()
    {
        tensionMarker=null;
        Remove(ref fishingPanel);
        if (hud && !ChoppingActive) hud.gameObject.SetActive(true);
    }
    internal void FishingNotice(string result) => Notice(result);
}
