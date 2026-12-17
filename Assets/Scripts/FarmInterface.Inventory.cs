using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class FarmInterface
{
    int inventorySelection = -1;
    int inventoryQuality = -1; // -1 is uncut stock, 0..3 are individual chopping grades.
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

    static string CutName(int item) => items[item]+(item==9?"丁":item==10?"丝":item==34?"块":"片");

    static string StockName(int item,int quality)
    {
        if(item==WaterCan) return "浇水壶";
        if(quality<0) return items[item];
        return CutName(item)+"  "+QualityName((ChopQuality)quality);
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
            Heading(card,"只列出食材和料理  选择后确认数量",19,Wood,-158,174,451,45);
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
        var entries=new List<int>();
        foreach(int k in sorted)
        {
            int i=Item(k),q=Grade(k);
            int tab=i==5 || i==WaterCan ? 3 : i>=FirstSeed && i<FirstSeed+SeedStock.Length ? 4 : 1;
            if(binMode && (tab!=1 || i==KitchenOrders.Feed || i==40 || i==54 || i==55)) continue;
            if(category==2) { if(CleanInPart(k)==0) continue; }
            else if(category!=0 && category!=tab) continue;
            entries.Add(k);
        }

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
        int index=entries.IndexOf(bagKey);
        if(index<0) index=0;
        if(index>=columns*rows) grid.anchoredPosition=Vector2.up*((index/columns-rows+1)*104);

        var tiles=new FarmSurface[entries.Count];
        RectTransform details=null;
        void Select(int n)
        {
            if(details) tiles[index].color=Light;
            index=n;
            tiles[n].color=swapSource==entries[n]?Gold:new Color32(255,231,182,255);
            bagKey=entries[n];inventorySelection=Item(bagKey);inventoryQuality=Grade(bagKey);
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
            int k=entries[slot],item=Item(k),q=Grade(k);
            int tier=q>=0?q:item>=56?(item-56)%3+1:item==4?1:item==16?2:item==17?3:
                item>=18 && item<=20?item-17:item>=24 && item<=32?(item-24)%3+1:item>=35 && item<=37?item-34:-1;
            if(tier>=0)
            {
                Color trim=tier==3?Gold:tier==2?Green:tier==1?Sage:Amber;
                Surface(tile,"品质",Middle,0,-42,78,4,trim,2);
                Diamond(tile,-37,32,10,trim);
            }
            if(q>=0)Heading(tile,"切",13,Edge,-34,15,22,23);
            if(k>=Portion)Heading(tile,"分",13,Edge,-35,1,22,23);
            Icon(tile,StockIcon(item,q),-3,11,60);
            if(item!=WaterCan)
            {
                var count=Surface(tile,"数量",Middle,33,30,34,24,Pine,10);
                Heading(count,"×"+PartCount(k),14,Cream,0,0,34,22);
            }
            int clean=CleanInPart(k);
            if(clean>0)
            {
                var flag=Surface(tile,"已清洗",Middle,-20,29,62,24,WaterBlue,10);
                Surface(flag,"水滴",Middle,-22,-1,9,10,Cream,5);
                Diamond(flag,-22,2,6,Cream);
                Heading(flag,"已洗 "+clean,12,Cream,6,0,49,22);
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
            if(!binMode)DragTarget(tile,k);
            btn.onClick.AddListener(()=>{ if(binMode) Select(n); else ClickStock(k); });
        }
        if(entries.Count>0) Select(index);
        else
        {
            inventorySelection=inventoryQuality=-1;
            Icon(card,"Basket",224,26,104);
            Label(card,"这个分类还是空的",20,Wood,224,-59,272,42);
        }
        if(!binMode) BagBar(card);
        else Label(card,"丢弃前请核对数量  未洗食材优先丢弃",17,Wood,0,-217,600,41);
    }

    void StockDetails(RectTransform panel,int item,int q)
    {
        bool can=item==WaterCan;
        bool food=!binMode && q<0 && CanEat(item);
        Icon(panel,StockIcon(item,q),0,111,105);
        Heading(panel,StockName(item,q),item>=30?22:25,Ink,0,33,275,40);
        string note=can?"常备工具  不占背包格":q>=0 ? (q==0?"切配受损，无法烹饪":"切配完成，可用于烹饪"):
            item>=FirstSeed && item<FirstSeed+SeedStock.Length?"到空菜地按 E 播种":
            binMode?"厨余处理  丢弃后无法恢复":
            VillageLife.Prep(item)==VillageLife.Preparation.Trim?"做土豆炖肉前，到砧板切块":
            VillageLife.Prep(item)==VillageLife.Preparation.Rinse?(WashedCount(item)>0?"已洗的可以在灶台用来做菜":"先到水槽清洗"):
            WashedCount(item)>0 ? $"本组已洗 {CleanInPart(bagKey)}  未洗 {PartCount(bagKey)-CleanInPart(bagKey)}\n到砧板按 E 切配":
            item==40?"带两份羊毛去林中修桥":
            item==45?"在牧场手账中堆肥":
            item==55?"月亮、繁星、日出  林中灯谜":
            item==41?"试试用松露和鸡蛋做料理":
            item==38?"可以制饵或研发点心":
            item==KitchenOrders.Feed?"靠近家畜按 E 投喂":
            item==KitchenOrders.Egg?"可做田园煎蛋、鲜奶蒸蛋":
            item==KitchenOrders.Milk?"可做鲜奶蒸蛋、奶香南瓜羹":
            food?$"食用可恢复 {FoodEnergy(item)} 点体力":item==5?"常备工具  可在工坊升级":"烹饪食材";
        Label(panel,Controls.Caption(note)+(can || (!binMode && q<0 && WashedCount(item)>0)?"":$"\n本组 {PartCount(bagKey)}  共 {StockCount(item,q)}"+(q<0?WashedLabel(item):"")),
            17,Wood,0,-23,265,76);
        if(can)
        {
            Action(panel,garden.HasCan?"收起浇水壶":"拿起浇水壶",0,-132,220,48,()=>{garden.ToggleCan();Open("背包");},Green);
            return;
        }
        if(food)Action(panel,"食用 ×1",0,-91,228,45,()=>UseStock(bagKey,true),Green);
        if(item==5)
        {
            Action(panel,"装备到快捷栏",0,-122,228,44,()=>UseStock(bagKey,true),Green);
            return;
        }
        var drop=Action(panel,"丢弃",0,food?-147:-122,228,44,()=>RequestDiscard(item,q));
        Icon(drop.transform,"Bin",-52,0,30);
    }

    void CancelDiscard()
    {
        Remove(ref discardPanel);
        modal.GetComponent<CanvasGroup>().interactable=true;
        if(bagPopup)bagPopup.gameObject.SetActive(true);
        BlockFrame();
    }

    void RequestDiscard(int item,int quality)
    {
        if(discardPanel || !CanDiscard(item,quality)) return;
        int address=bagKey>=0 && BaseKey(bagKey)==Key(item,quality)?bagKey:Key(item,quality);
        int available=PartCount(address);
        if(available<=0) return;
        var group=modal.GetComponent<CanvasGroup>();
        if(!group) group=modal.gameObject.AddComponent<CanvasGroup>();
        if(bagPopup)bagPopup.gameObject.SetActive(false);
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
            if(!discardPanel || !ConsumePart(address,quantity)) return;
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
        => item>=0 && item<items.Length && item!=7 && item!=5 && item!=6 && quality>=-1 && quality<4;

    bool TryDiscard(int item,int quality,int quantity)
    {
        if(!CanDiscard(item,quality) || quantity<=0) return false;
        if(quality<0) return TryRemoveItem(item,quantity);
        if(chopped[item,quality]<quantity) return false;
        chopped[item,quality]-=quantity;
        return true;
    }


}
