using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class FarmInterface
{
    int inventorySelection = -1;
    int inventoryQuality = -1; // -1 is uncut stock, 0..3 are individual chopping grades.
    bool reverseInventory;
    RectTransform discardPanel;
    const int WaterCan = -2;

    bool TryAddItem(int item)
    {
        counts[item]++;
        if (UsedSlots() <= capacity) return true;
        counts[item]--;
        return false;
    }

    bool TryRemoveItem(int item, int quantity)
    {
        if (quantity < 1 || counts[item] < quantity) return false;
        int washedToUse = Mathf.Max(0, quantity - UnwashedCount(item));
        ConsumeWashed(item, washedToUse);
        counts[item] -= quantity;
        return true;
    }

    static bool CanEat(int item) => item == 0 || item == 1 || KitchenOrders.IsDish(item) || item == 8 || item == 10;

    static string CutIcon(int item)
    {
        switch(item)
        {
            case 0: return "CarrotCuts";
            case 3: return "Fillets";
            case 8: return "TomatoCuts";
            case 9: return "PotatoCuts";
            default: return iconNames[item];
        }
    }

    static string StockName(int item,int quality)
    {
        if(item==WaterCan) return "浇水壶";
        if(quality<0) return items[item];
        return items[item]+(item==9?"丁":"片")+"·"+QualityName((ChopQuality)quality);
    }

    int StockCount(int item,int quality)
        => item==WaterCan ? 1 : quality<0 ? counts[item] : chopped[item,quality];

    static string StockIcon(int item,int quality)
        => item==WaterCan ? "WaterCan" : quality<0 ? iconNames[item] : CutIcon(item);

    void Inventory(RectTransform card)
    {
        if(binMode)
        {
            FarmSceneUi.Find<Text>(card,"模块标题").text="厨余桶";
            Heading(card,"只列出食材和料理 · 选择后确认数量",19,Wood,-158,174,451,45);
        }
        else
        {
            string[] tabs={"全部","食材","已洗","工具","种子"};
            for(int i=0;i<tabs.Length;i++)
            {
                int tab=i;
                Action(card,tabs[i],-340+i*91,174,85,43,()=>{category=tab;Open("背包");},category==i?Green:Paper);
            }
        }
        var entries=new List<(int item,int quality)>();
        foreach(int k in sorted)
        {
            int i=Item(k),q=Grade(k);
            int tab=i==5 || i==6 || i==WaterCan ? 3 : i>=FirstSeed && i<FirstSeed+SeedStock.Length ? 4 : 1;
            if(binMode && (tab!=1 || i==KitchenOrders.Feed)) continue;
            if(category==2) { if(i<0 || q>=0 || WashedCount(i)==0) continue; }
            else if(category!=0 && category!=tab) continue;
            entries.Add((i,q));
        }
        if(reverseInventory) entries.Reverse();

        const int columns=4, rows=3;
        int totalRows=Mathf.Max(rows,(entries.Count+columns-1)/columns);
        var view=Plate(card,"背包物品",Middle,-158,-20,460,316,Color.clear);
        view.GetComponent<Image>().raycastTarget=true;
        view.gameObject.AddComponent<RectMask2D>();
        var grid=Rect(view,"物品网格",new Vector2(.5f,1),0,0,460,totalRows*104+4);
        grid.pivot=new Vector2(.5f,1);
        var scroll=view.gameObject.AddComponent<ScrollRect>();
        scroll.viewport=view;
        scroll.content=grid;
        scroll.horizontal=false;
        scroll.scrollSensitivity=44;
        scroll.movementType=ScrollRect.MovementType.Clamped;
        int index=entries.IndexOf((inventorySelection,inventoryQuality));
        if(index<0) index=0;
        if(index>=columns*rows) grid.anchoredPosition=Vector2.up*((index/columns-rows+1)*104);

        var tiles=new FarmSurface[entries.Count];
        RectTransform details=null;
        void Select(int n)
        {
            if(details) tiles[index].color=Light;
            index=n;
            tiles[n].color=swapSource==Key(entries[n].item,entries[n].quality)?Gold:new Color32(255,231,182,255);
            (inventorySelection,inventoryQuality)=entries[n];
            Remove(ref details);
            details=Surface(card,"物品详情",Middle,232,10,292,378,Light,19,3,1.5f,Gold);
            StockDetails(details,inventorySelection,inventoryQuality);
        }
        for(int slot=0;slot<Mathf.Max(columns*rows,entries.Count);slot++)
        {
            bool occupied=slot<entries.Count;
            var tile=Surface(grid,"背包格",new Vector2(0,1),59+slot%columns*114,-54-slot/columns*104,
                105,95,occupied?Light:new Color32(180,132,58,30),13,1,1.4f,new Color32(173,123,60,92));
            if(!occupied) continue;
            var (item,q)=entries[slot];
            Icon(tile,StockIcon(item,q),-3,11,60);
            if(item!=WaterCan)
            {
                var count=Surface(tile,"数量",Middle,33,30,34,24,Pine,10);
                Heading(count,"×"+StockCount(item,q),14,Cream,0,0,34,22);
            }
            if(item>=0 && q<0 && WashedCount(item)>0)
            {
                var flag=Surface(tile,"已清洗",Middle,-20,29,62,24,WaterBlue,10);
                Heading(flag,"已洗 "+WashedCount(item),13,Cream,0,0,61,22);
            }
            var title=Heading(tile,StockName(item,q),16,Ink,0,-29,100,27);
            title.resizeTextForBestFit=true;
            title.resizeTextMinSize=12;
            title.resizeTextMaxSize=16;
            int n=slot;
            tiles[n]=tile.GetComponent<FarmSurface>();
            tiles[n].raycastTarget=true;
            var btn=tile.gameObject.AddComponent<Button>();
            btn.targetGraphic=tiles[n];
            if(!binMode)DragTarget(tile,Key(item,q));
            btn.onClick.AddListener(()=>{ if(binMode) Select(n); else ChooseSlot(Key(item,q)); });
        }
        if(entries.Count>0) Select(index);
        else
        {
            inventorySelection=inventoryQuality=-1;
            Icon(card,"Basket",224,26,104);
            Label(card,"这个分类还是空的",20,Wood,224,-59,272,42);
        }
        if(!binMode) BagBar(card);
        else Label(card,"丢弃前请核对数量 · 未洗食材优先丢弃",17,Wood,0,-217,600,41);
    }

    void StockDetails(RectTransform panel,int item,int q)
    {
        bool can=item==WaterCan;
        bool food=!binMode && q<0 && CanEat(item);
        Icon(panel,StockIcon(item,q),0,111,105);
        Heading(panel,StockName(item,q),item>=30?22:25,Ink,0,33,275,40);
        string note=can?"常备工具 · 不占背包格":q>=0 ? (q==0?"切配受损，无法烹饪":"切配完成，可用于烹饪"):
            item>=FirstSeed && item<FirstSeed+SeedStock.Length?"到空菜地按 E 播种":
            binMode?"厨余处理 · 丢弃后无法恢复":
            WashedCount(item)>0 ? $"已洗 {WashedCount(item)} · 未洗 {UnwashedCount(item)}\n到砧板按 E 切配":
            item==40?"带两份羊毛去林中修桥":
            item==45?"在牧场手账中堆肥":
            item==55?"月亮、繁星、日出 · 林中灯谜":
            item==41?"试试用松露和鸡蛋做料理":
            item==38?"可以制饵或研发点心":
            item==KitchenOrders.Feed?"靠近家畜按 E 投喂":
            item==KitchenOrders.Egg?"可做田园煎蛋、鲜奶蒸蛋":
            item==KitchenOrders.Milk?"可做鲜奶蒸蛋、奶香南瓜羹":
            food?$"食用可恢复 {FoodEnergy(item)} 点体力":item==5 || item==6?"工具 · 可在商店购入":"烹饪食材";
        Label(panel,note+(can || (!binMode && q<0 && WashedCount(item)>0)?"":$"\n持有 {StockCount(item,q)}"+(q<0?WashedLabel(item):"")),
            17,Wood,0,-23,265,76);
        if(can)
        {
            Action(panel,garden.HasCan?"收起浇水壶":"拿起浇水壶",0,-132,220,48,()=>{garden.ToggleCan();Open("背包");},Green);
            return;
        }
        if(food) Action(panel,"食用 ×1",0,-91,228,45,EatInventoryFood,Green);
        var drop=Action(panel,"丢弃",0,food?-147:-122,228,44,()=>RequestDiscard(item,q));
        Icon(drop.transform,"Bin",-52,0,30);
    }

    void CancelDiscard()
    {
        Remove(ref discardPanel);
        modal.GetComponent<CanvasGroup>().interactable=true;
    }

    void RequestDiscard(int item,int quality)
    {
        if(discardPanel || !CanDiscard(item,quality)) return;
        int available=StockCount(item,quality);
        if(available<=0) return;
        var group=modal.GetComponent<CanvasGroup>();
        if(!group) group=modal.gameObject.AddComponent<CanvasGroup>();
        group.interactable=false;
        discardPanel=Full("丢弃确认",new Color(.10f,.066f,.028f,.62f));
        var box=Frame(discardPanel,"丢弃物品",Middle,0,0,534,380);
        string name=StockName(item,quality);
        Heading(box,"丢弃物品",28,Ink,0,133,325,48);
        Icon(box,StockIcon(item,quality),-114,64,64);
        Heading(box,name,22,Ink,43,75,245,34);
        Label(box,"持有 "+available+" 件",17,Wood,43,44,242,28);
        int quantity=1;
        var count=Heading(box,"1",24,Ink,-40,-9,110,44);
        Button minus=null, plus=null, all=null, confirm=null;
        minus=Action(box,"−",-131,-9,49,44,()=>Change(quantity-1));
        plus=Action(box,"+",51,-9,49,44,()=>Change(quantity+1));
        all=Action(box,"全部",133,-9,92,44,()=>Change(available));
        Label(box,"丢弃后无法找回",17,Edge,0,-59,390,33);
        Action(box,"取消",-94,-117,158,50,CancelDiscard);
        confirm=Action(box,"确认丢弃",94,-117,158,50,()=>
        {
            if(!discardPanel || !TryDiscard(item,quality,quantity)) return;
            CancelDiscard();
            swapSource=Empty;
            Persist();
            Open("背包");
            Notice($"已丢弃 {name} ×{quantity}");
        },Amber);
        void Change(int n)
        {
            quantity=Mathf.Clamp(n,1,available);
            count.text=quantity.ToString();
            minus.interactable=quantity>1;
            plus.interactable=all.interactable=quantity<available;
            confirm.GetComponentInChildren<Text>().text="确认丢弃 ×"+quantity;
        }
        Change(1);
    }

    // The watering can is permanent equipment, and capacity upgrades are applied on purchase.
    static bool CanDiscard(int item,int quality)
        => item>=0 && item<items.Length && item!=7 && quality>=-1 && quality<4;

    bool TryDiscard(int item,int quality,int quantity)
    {
        if(!CanDiscard(item,quality) || quantity<=0) return false;
        if(quality<0) return TryRemoveItem(item,quantity);
        if(chopped[item,quality]<quantity) return false;
        chopped[item,quality]-=quantity;
        return true;
    }

    void EatInventoryFood()
    {
        int item = inventorySelection;
        if (inventoryQuality>=0 || !CanEat(item)) return;
        int energy = Mathf.Min(staminaLimit - stamina, FoodEnergy(item));
        if (energy <= 0) { Notice("体力已满，食物留着稍后再吃吧"); return; }
        if (!TryRemoveItem(item, 1)) return;
        stamina += energy;
        swapSource=Empty;
        Persist();
        Open("背包");
        Notice($"食用 {items[item]} ×1 · 体力 +{energy}");
    }
}
