using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class FarmInterface
{
    // A reserved portion is a second view into the same stock. Crafting, eating
    // and sales always debit the original grade exactly once, even after reload.
    const int Portion=1000;
    readonly int[] split=new int[Portion];
    int bagKey=-1,previousClick=-1;
    float clickAt;
    RectTransform bagPopup,tipBox;
    static int BaseKey(int k)=>k%Portion;
    int ResolveSlot(int address)=>address>=0?address:address==Empty?Empty:belt[-address-2];
    int PartCount(int k)
    {
        if(k<0)return 0;
        int id=BaseKey(k),total=StockCount(Item(id),Grade(id));
        return k>=Portion?split[id]:Mathf.Max(0,total-split[id]);
    }
    int CleanInPart(int k)
    {
        if(k<10 || Grade(k)>=0)return 0;
        int clean=WashedCount(Item(k));
        return k<Portion?Mathf.Min(PartCount(k),clean):Mathf.Max(0,clean-PartCount(BaseKey(k)));
    }
    void RestorePortions(bool resume)
    {
        Array.Clear(split,0,split.Length);bagKey=previousClick=-1;
        if(!resume)return;
        foreach(var pair in PlayerPrefs.GetString(Save+"Portions","").Split(','))
        {
            var p=pair.Split('/');
            if(p.Length==2 && int.TryParse(p[0],out int k) && int.TryParse(p[1],out int n) &&
                k>=10 && k<Portion && Available(k) && n>0 && n<StockCount(Item(k),Grade(k)))split[k]=n;
        }
    }
    // Explicit actions on a split stack must respect the water drops on that tile.
    // World actions, crafting and the belt operate on the combined stock.
    bool ConsumePart(int k,int quantity)
    {
        if(k<10 || !Available(k) || quantity<=0 || quantity>PartCount(k))return false;
        int id=BaseKey(k),item=Item(k),grade=Grade(k);
        if(split[id]==0)return TryDiscard(item,grade,quantity);
        if(grade<0)
        {
            int dry=PartCount(k)-CleanInPart(k);
            ConsumeWashed(item,Mathf.Max(0,quantity-dry));
            counts[item]-=quantity;
        }
        else chopped[item,grade]-=quantity;
        if(k>=Portion)split[id]-=quantity;
        if(split[id]>=StockCount(item,grade))split[id]=0;
        return true;
    }
    bool SplitStock(int address,int quantity)
    {
        if(address<10 || address>=Portion || !Available(address) || quantity<1 || split[address]!=0 || quantity>=PartCount(address))return false;
        split[address]=quantity;
        sorted.Insert(sorted.IndexOf(address)+1,address+Portion);
        return true;
    }
    void SortBag()
    {
        Array.Clear(split,0,split.Length);
        Reconcile();
        sorted.Sort();bagKey=swapSource=Empty;
        Persist();Open("背包");Notice("已按种类和品质合并整理");
    }
    void CloseBagExtras()
    {
        Remove(ref bagPopup);Remove(ref tipBox);
    }
    void ReturnBagLayer()
    {
        bool splitPicker=bagPopup && bagPopup.name=="拆分数量";
        CloseBagExtras();
        if(splitPicker)StockMenu(bagKey);
        BlockFrame();
    }
    bool BagControls()
    {
        if(bagPopup)
        {
            if(FarmControls.Cancel)ReturnBagLayer();
            else Navigate(bagPopup);
            return true;
        }
        int slot=FarmControls.Digit();
        if(slot<0 || binMode || bagKey<0 || !Available(bagKey))return false;
        BindStock(bagKey,slot);return true;
    }
    void BindStock(int k,int slot)
    {
        if(!Available(k))return;
        Swap(-slot-2,BaseKey(k));cursor=slot;swapSource=Empty;
        if(garden && garden.HasCan!=(ActiveStock==WaterCan))garden.ToggleCan();
        Persist();Open("背包");Notice("已放入快捷栏 "+(slot+1));
    }
    void ClickStock(int address)
    {
        if(discardPanel || bagPopup)return;
        int k=ResolveSlot(address);
        if(k>=0 && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)))
        {
            if(!Near(cupboard)){Notice("请在屋前储藏柜旁快速存取");return;}
            if(Grade(k)>=0 || Item(k)<0 || Item(k)==5 || Item(k)==6 || PartCount(k)<=CleanInPart(k))
            {Notice("工具和处理过的食材留在背包");return;}
            Transfer(Item(k),false,false,k);return;
        }
        if(k>=0 && previousClick==address && Time.unscaledTime-clickAt<.34f)
        {
            previousClick=-1;swapSource=-1;UseStock(k,true);return;
        }
        previousClick=address;clickAt=Time.unscaledTime;
        if(k>=0)bagKey=k;
        ChooseSlot(address);
    }
    void UseStock(int key,bool inBag)
    {
        if(key<0 || !Available(key))return;
        int item=Item(key);
        if(Grade(key)<0 && CanEat(item))
        {
            if(stamina>=staminaLimit){Notice("体力已满，食物留着稍后再吃吧");return;}
            if(!(inBag?ConsumePart(key,1):TryRemoveItem(item,1)))return;
            int energy=Mathf.Min(staminaLimit-stamina,FoodEnergy(item));
            stamina+=energy;Persist();
            if(inBag)Open("背包");
            Notice(items[item]+"   体力 +"+energy);return;
        }
        if(inBag)
        {
            int pos=Array.IndexOf(belt,BaseKey(key));
            BindStock(key,pos<0?cursor:pos);
            Back();Notice("已装备 "+StockName(item,Grade(key)));return;
        }
        if(item==WaterCan && garden){garden.ToggleCan();Notice(garden.HasCan?"拿出浇水壶":"收起浇水壶");}
        else if(item==6)Open("菜谱");
        else if(item==5)Notice("走到西边栈桥再抛竿");
        else if(item==23)Notice("靠近饥饿的动物后喂食");
        else if(item>=12 && item<=15)Notice("在空地上播种 "+items[item]);
        else Notice(StockName(item,Grade(key))+"  按 R 查看菜谱");
    }
    internal void StockTip(int address,RectTransform tile)
    {
        Remove(ref tipBox);
        int k=ResolveSlot(address);
        if(k<0 || !tile || !Available(k) || bagPopup || discardPanel || screen!="背包")return;
        var pos=canvas.InverseTransformPoint(tile.position);
        float x=Mathf.Clamp(pos.x,-canvas.rect.width*.5f+152,canvas.rect.width*.5f-152);
        tipBox=Surface(canvas,"物品提示",Middle,x,pos.y+87,290,67,Pine,15);
        tipBox.gameObject.AddComponent<CanvasGroup>().blocksRaycasts=false;
        Heading(tipBox,StockName(Item(k),Grade(k))+" ×"+PartCount(k),17,Cream,0,13,273,31);
        Label(tipBox,"双击使用  右键更多",15,Gold,0,-14,270,28);
    }
    internal void ClearStockTip()=>Remove(ref tipBox);
    internal void StockMenu(int address)
    {
        int k=ResolveSlot(address);
        if(screen!="背包" || binMode || discardPanel || k<0 || !Available(k))return;
        CloseBagExtras();swapSource=-1;previousClick=-1;
        int id=BaseKey(k),item=Item(k),q=Grade(k);
        bagKey=k;inventorySelection=item;inventoryQuality=q;
        bagPopup=Full("物品操作",new Color(.04f,.08f,.05f,.42f));
        var box=Frame(bagPopup,"物品",Middle,0,0,441,501);
        Icon(box,StockIcon(item,q),-132,177,56);
        Heading(box,StockName(item,q)+" ×"+PartCount(k),22,Ink,33,176,253,46);
        Action(box,q<0 && CanEat(item)?"食用一份":"装备",0,102,312,47,()=>{CloseBagExtras();UseStock(k,true);},Green);
        Action(box,"放入快捷栏 "+(cursor+1),0,45,312,47,()=>BindStock(k,cursor));
        Action(box,split[id]>0?"合并同组":"拆分数量",0,-12,312,47,()=>{
            if(split[id]>0){split[id]=0;bagKey=id;Persist();Open("背包");}
            else SplitPicker(k);
        }).interactable=split[id]>0 || PartCount(k)>1;
        Action(box,"查看相关菜谱",0,-69,312,47,()=>Open("相关菜谱")).interactable=item>=0;
        Action(box,"丢弃…",0,-126,312,47,()=>RequestDiscard(item,q),Amber).interactable=CanDiscard(item,q);
        Action(box,"返回",0,-187,176,43,CloseBagExtras,Green);
    }
    void SplitPicker(int k)
    {
        CloseBagExtras();
        bagPopup=Full("拆分数量",new Color(.04f,.08f,.05f,.42f));
        var box=Frame(bagPopup,"拆分",Middle,0,0,520,320);
        int count=PartCount(k),n=count/2;
        Heading(box,"拆分 "+StockName(Item(k),Grade(k)),24,Ink,0,103,407,48);
        var amount=Label(box,"",20,Wood,0,20,253,46);
        void Refresh()=>amount.text="保留 "+(count-n)+"  分出 "+n;
        Refresh();
        Action(box,"−",-168,20,61,46,()=>{n=Mathf.Max(1,n-1);Refresh();});
        Action(box,"+",168,20,61,46,()=>{n=Mathf.Min(count-1,n+1);Refresh();});
        Action(box,"返回",-103,-84,165,49,ReturnBagLayer);
        Action(box,"确认拆分",103,-84,165,49,()=>{
            if(!SplitStock(k,n))return;
            bagKey=k+Portion;Persist();Open("背包");
        },Green);
    }
    void RelatedPage(RectTransform card)
    {
        int id=inventorySelection;
        var recipes=new List<string>();
        foreach(var d in classics)
            if(d.Direct && (d.First==id || d.Second==id) || !d.Direct && (id==0 || id==2 || id==3 && d.FishFillets>0)
                 || Enumerable.Range(1,3).Any(g=>d.Dish(g)==id))recipes.Add(d.Name);
        for(int i=0;i<VillageLife.Menu.Length;i++)
        {
            var d=VillageLife.Menu[i];
            if(d.a==id || d.b==id || (id>=56 && (id-56)/3==i))
                recipes.Add(d.name+(life.Knows(i)?"":"  未研发"));
        }
        Heading(card,items[id]+"  "+recipes.Count+" 道相关料理",23,Ink,0,157,606,45);
        if(recipes.Count==0)Label(card,"暂时没有相关料理",19,Wood,0,7,516,41);
        for(int i=0;i<recipes.Count;i++)
            Label(card,recipes[i],17,Wood,i%2==0?-163:163,94-i/2*45,309,40);
        Action(card,"返回背包",-133,-170,202,49,ReturnLayer);
        Action(card,"翻开菜谱",133,-170,202,49,()=>Open("菜谱"),Green);
    }
}
