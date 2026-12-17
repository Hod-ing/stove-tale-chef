using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class FarmInterface
{
    // Store references by item and preparation grade, never duplicate inventory.
    const int Empty=-1;
    static int Key(int item,int grade=-1) => (item+2)*5+grade+1;
    static int Item(int key) => BaseKey(key)/5-2;
    static int Grade(int key) => BaseKey(key)%5-1;
    readonly int[] belt=new int[6];
    readonly List<int> sorted=new List<int>();
    readonly Image[] beltArt=new Image[6];
    readonly FarmSurface[] beltTiles=new FarmSurface[6];
    readonly Text[] beltFlags=new Text[6];
    int cursor,swapSource=-1;
    internal int ActiveStock => belt[cursor]<0 ? -1 : Item(belt[cursor]);
    bool Available(int k) => k==0 ? garden!=null : k>=10 && k<2*Portion && BaseKey(k)>=10 && (k<Portion || split[BaseKey(k)]>0) && Item(k)<counts.Length && Item(k)!=6 && Item(k)!=7 && StockCount(Item(k),Grade(k))>0;

    void LoadBelt(bool resume)
    {
        sorted.Clear();RestorePortions(resume);
        swapSource=-1;
        int[] defaults={0,1,2,KitchenOrders.Feed,5,WaterCan};
        for(int i=0;i<belt.Length;i++)
            belt[i]=resume?PlayerPrefs.GetInt(Save+"Belt"+i,Key(defaults[i])):Key(defaults[i]);
        cursor=resume?Mathf.Clamp(PlayerPrefs.GetInt(Save+"Active"),0,5):0;
        if(resume)
            foreach(var token in PlayerPrefs.GetString(Save+"Sort","").Split(','))
                if(int.TryParse(token,out int k) && Available(k) && !sorted.Contains(k)) sorted.Add(k);
        Reconcile();
    }

    void Reconcile()
    {
        sorted.RemoveAll(k=>!Available(k) || k>=Portion && PartCount(BaseKey(k))==0);
        void Add(int k) { if(Available(k) && !sorted.Contains(k)) sorted.Add(k); }
        for(int i=0;i<items.Length;i++)
            for(int q=-1;q<4;q++)
            {
                int id=Key(i,q);
                Add(id);
                if(split[id]<=0)continue;
                if(split[id]>=StockCount(i,q))split[id]=0;
                else Add(id+Portion);
            }
        Add(0);
        for(int i=0;i<belt.Length;i++)
            if(!Available(belt[i]) || System.Array.IndexOf(belt,belt[i])!=i) belt[i]=Empty;
        foreach(var k in sorted)
        {
            if(k>=Portion)continue;
            int slot=System.Array.IndexOf(belt,Empty);
            if(slot<0) break;
            if(System.Array.IndexOf(belt,k)<0) belt[slot]=k;
        }
    }

    void SaveBelt()
    {
        Reconcile();
        for(int i=0;i<belt.Length;i++) PlayerPrefs.SetInt(Save+"Belt"+i,belt[i]);
        PlayerPrefs.SetInt(Save+"Active",cursor);
        var portions=new List<string>();
        foreach(var k in sorted)if(k>=Portion)portions.Add(BaseKey(k)+"/"+split[BaseKey(k)]);
        PlayerPrefs.SetString(Save+"Portions",string.Join(",",portions));
        PlayerPrefs.SetString(Save+"Sort",string.Join(",",sorted));
    }

    void SelectStock(int id)
    {
        if (garden && garden.HasCan) garden.ToggleCan();
        int index=System.Array.IndexOf(belt,Key(id));
        if(index<0) belt[cursor]=Key(id);
        else cursor=index;
    }

    void InitBelt()
    {
        for(int i=0;i<6;i++)
        {
            var tile=beltCounts[i].transform.parent;
            beltTiles[i]=tile.GetComponent<FarmSurface>();
            beltArt[i]=tile.GetChild(0).GetComponent<Image>();
            beltFlags[i]=Heading(tile,"",13,Pine,-31,19,19,17);
        }
        jumpBox=Surface(hud,"跳跃提示",new Vector2(0,0),101,107,150,48,Pine,18,4,1);
        jumpLabel=Heading(jumpBox,"",17,Cream,0,0,143,40);
        var help=Surface(hud,"操作指南",new Vector2(1,0),-112,107,174,48,Pine,18,4,1);
        helpLabel=Heading(help,"",17,Cream,0,0,158,42);
        var wheel=Surface(hud,"快捷栏提示",new Vector2(1,0),-112,51,174,48,Pine,18,4,1);
        Hotkey(wheel,"滚轮","换物品",-39,0);
        InitGuide();
        order.resizeTextForBestFit=true;
        order.resizeTextMinSize=14;
        order.resizeTextMaxSize=19;
    }

    void DrawBelt()
    {
        for(int i=0;i<6;i++)
        {
            int k=belt[i];
            beltTiles[i].color=i==cursor?Gold:Cream;
            beltFlags[i].text=(i+1).ToString();
            beltArt[i].enabled=k!=Empty;
            if(k==Empty){beltCounts[i].text="";continue;}
            int id=Item(k),q=Grade(k);
            beltArt[i].sprite=skin[StockIcon(id,q)];
            beltCounts[i].text=id==WaterCan?"壶":"×"+StockCount(id,q);
            beltCounts[i].color=id>=0 && q<0 && WashedCount(id)>0?WaterBlue:Ink;
        }
    }

    void UpdateBelt()
    {
        float wheel=Input.mouseScrollDelta.y;
        int next=cursor;
        if(wheel!=0)
            for(int n=0;n<6;n++)
            {
                next=(next+(wheel>0?5:1))%6;
                if(belt[next]!=Empty) break;
            }
        int digit=FarmControls.Digit();if(digit>=0 && belt[digit]!=Empty)next=digit;
        if(next==cursor) return;
        cursor=next;
        DrawBelt();
        if (garden && garden.HasCan!=(ActiveStock==WaterCan)) garden.ToggleCan();
        Notice(StockName(ActiveStock,Grade(belt[cursor])));
    }

    // Bag keys are nonnegative; toolbar positions use -2 through -7.
    void ChooseSlot(int address)
    {
        int k=address<0?belt[-address-2]:address;
        if(swapSource==Empty)
        {
            if(k==Empty) return;
            swapSource=address;
            inventorySelection=Item(k);
            inventoryQuality=Grade(k);
        }
        else
        {
            if(swapSource!=address)
            {
                Swap(swapSource,address);
                if (garden && garden.HasCan!=(ActiveStock==WaterCan)) garden.ToggleCan();
            }
            swapSource=Empty;
            Persist();
        }
        Open("背包");
    }

    void Swap(int a,int b)
    {
        if(a>=0 && b>=0)
        {
            int from=sorted.IndexOf(a),to=sorted.IndexOf(b);
            if(from>=0 && to>=0) (sorted[from],sorted[to])=(sorted[to],sorted[from]);
            return;
        }
        if (a>=0) (a,b)=(b,a);
        if(b>=0)b=BaseKey(b);
        int i=-a-2;
        int j=b<0?-b-2:System.Array.IndexOf(belt,b);
        if(j>=0) (belt[i],belt[j])=(belt[j],belt[i]);
        else
        {
            if(belt[i]>=0) Swap(belt[i],b);
            belt[i]=b;
        }
        cursor=i;
    }

    static readonly Color WaterBlue=new Color32(27,111,161,255);
    void BagBar(RectTransform card)
    {
        var strip=Surface(card,"快捷栏",Middle,0,-226,765,74,Pine,17,3,1);
        Label(strip,$"容量 {UsedSlots()}/{capacity}\n"+(swapSource==Empty?"拖动或点击":"再点一格"),16,Cream,-307,0,136,58);
        for(int i=0;i<6;i++)
        {
            int k=belt[i],addr=-i-2;
            var tile=Action(strip,"",-194+i*83,0,75,57,()=>ClickStock(addr),swapSource==addr?Gold:Cream).transform;
            DragTarget(tile,addr);
            if (k>=0)
            {
                Icon(tile,StockIcon(Item(k),Grade(k)),0,0,46);
                if(k!=0) Heading(tile,"×"+StockCount(Item(k),Grade(k)),14,Ink,23,-15,30,22);
            }
            Heading(tile,(i+1).ToString(),13,Wood,-27,15,16,18);
        }
        Action(strip,swapSource!=Empty?"取消":"整理",315,0,96,44,()=>
        {
            if(swapSource!=Empty) swapSource=Empty;
            else {SortBag();return;}
            Open("背包");
        },Green);
    }
}
