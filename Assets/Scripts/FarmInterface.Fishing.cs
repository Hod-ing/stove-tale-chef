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
        if(Level<2 || counts[5]<1 || !CanGather() || !HasStamina(CastCost)) return false;
        if(garden && garden.HasCan) garden.ToggleCan();
        if (toast) toast.gameObject.SetActive(false);
        hud.gameObject.SetActive(false);
        return true;
    }

    internal float WaitScale=>(1-.09f*Skill(3))*(Trusted(1)?.8f:1)*(Improved(0)?.64f:1)*(Today==Weather.Rain?.6f:Today==Weather.Wind?1.2f:1);
    static readonly int[] fishSize={24,53,39,73,62,92,14,19};
    internal int FishLength(int id)=>id>=54?0:Mathf.RoundToInt(fishSize[id-46]*Random.Range(.44f,1.12f));
    internal float BreakDelay=>life.braid?1.92f:1.42f;
    internal int RollFish(float cast)
    {
        bool bait=life.bait>0;
        if(bait){life.bait--;Persist();}
        if(life.catches==0 || (orders.Completed==1 && counts[3]==0 && orders.Prepared(3)==0))
            return Random.Range(46,49);
        float r=Random.value;
        if(!bait && r<.12f)return Random.value<.5f?54:55;
        if(cast<.34f && r<.72f)return Random.Range(52,54);
        if(r>.99f-(cast>.74f?.05f:0)-(bait?.075f:0)-(Today==Weather.Rainbow?.12f:0))return 51;
        if(Dark && r<.57f)return 49;
        if((Today==Weather.Rain || Today==Weather.Rainbow || bait) && r>.62f)return 50;
        if(r<.42f && cast<.75f)return Random.Range(52,54);
        return Random.Range(46,49);
    }

    void FishBook(RectTransform card)
    {
        string[] hint={"全天","全天","全天","入夜","雨天或鱼饵","雨后易见","浅滩","浅滩"};
        Heading(card,$"起竿 {life.catches} 次  放生 {life.released} 次  鱼饵 {life.bait} 份",19,Wood,0,171,650,32);
        for(int i=0;i<8;i++)
        {
            var cell=Surface(card,items[46+i],Middle,(i%4-1.5f)*171,84-i/4*138,159,129,Paper,15);
            ItemIcon(cell,46+i,0,28,61);
            Heading(cell,items[46+i],18,Ink,0,-13,142,32);
            Label(cell,life.lengths[i]==0?hint[i]:life.lengths[i]+" 厘米  "+life.fishCounts[i]+" 次",16,Wood,0,-43,148,29);
        }
        Label(card,"轻抛钓虾蟹，远投更易遇见锦鲤。长度为历史最大值，次数从本版起计。",15,Wood,0,-209,706,27);
        Action(card,"用一份面粉制作三份鱼饵",0,-161,347,48,()=>{
            if(!TryRemoveItem(38,1)){Back();Notice("商店可以买到面粉");return;}
            life.bait+=3;Persist();Open("鱼类图鉴");
        },Green);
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

    internal System.Action ContinueFishing;
    internal void CatchCard(int id,int length,System.Action done)
    {
        CloseFishing();
        bool living=id<54;
        bool record=living && life.lengths[id-46]<length;
        if(record)life.lengths[id-46]=length;
        if(living){Practice(3);life.fishCounts[id-46]++;life.catches++;AdvanceFestival(0);}
        Persist();
        feedback.PlayOneShot(bell,soundVolume*.6f);
        fishingPanel=Frame(canvas,"本次渔获",new Vector2(1,.5f),-198,0,351,528);
        Label(fishingPanel,"← → 选择    回车确认",16,Wood,0,-226,280,32);
        var f=fishingPanel;
        Heading(f,record?"新长度纪录":living?"湖畔渔获":"水底奇遇",25,Wood,0,184,275,42);
        ItemIcon(f,id,0,102,117);
        Heading(f,items[id],28,Ink,0,22,264,42);
        float kg=length*length*length*.000015f;
        Label(f,living?$"{length} 厘米  约 {kg:0.00} 千克":id==55?"信上写着「沿南路，找三盏灯」":"旧靴也能卖给杂货商",18,Wood,0,-21,324,40);
        int value=prices[id]+length/7;
        int stock=id<52?LakeFish:id;
        bool taken=false;
        void Choose(int c)
        {
            if(taken)return;
            if(c==0 && !TryAddItem(stock)){Notice("背包满了");return;}
            taken=true;
            if(c==0 && id==55)life.letters++;
            if(c==1)coins+=value;
            if(c==2 && living){life.released++;life.chefXP+=2;}
            Persist();
            if(ContinueFishing==null){done();return;}
            Remove(ref fishingPanel);
            fishingPanel=Frame(canvas,"下一竿",new Vector2(1,.5f),-199,0,349,304);
            Heading(fishingPanel,c==0?"已收入背包":c==1?"出售 +"+value+" 金币":living?"已放生":"已放弃",21,Ink,0,86,284,44);
            Action(fishingPanel,"继续钓鱼",0,20,264,51,ContinueFishing,Green);
            Action(fishingPanel,"收竿",0,-44,264,49,done);
            Label(fishingPanel,"← → 选择    回车确认",16,Wood,0,-105,270,34);
            BlockFrame();
        }
        Action(f,stock==LakeFish?"收为湖鱼  可洗切":"收入背包",0,-77,262,49,()=>Choose(0),Green);
        Action(f,$"出售   +{value} 金",0,-132,262,47,()=>Choose(1));
        Action(f,living?"放生   +2 积分":"放弃",0,-184,262,43,()=>Choose(2));
    }

    internal void CloseFishing()
    {
        tensionMarker=null;
        Remove(ref fishingPanel);
        if (hud && !ChoppingActive) hud.gameObject.SetActive(true);
    }
    internal void FishingNotice(string result) => Notice(result);
}
