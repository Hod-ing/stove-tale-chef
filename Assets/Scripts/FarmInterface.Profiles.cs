using UnityEngine;
using UnityEngine.UI;

public sealed partial class FarmInterface
{
    void ChooseSave()
    {
        if(menu.Find("存档切换"))
        {
            var saved=Bind(menu,"存档切换",()=>Open("选择存档"));
            saved.GetComponentInChildren<Text>().text="存档 "+(slot+1)+"  切换";
            Bind(menu,"课堂演示",()=>Open("课堂演示"));
            return;
        }
        var tag=Action(menu,"存档 "+(slot+1)+"  切换",-154,-61,218,57,()=>Open("选择存档"),Pine);
        tag.name="存档切换";
        var rect=tag.GetComponent<RectTransform>();
        rect.anchorMax=rect.anchorMin=Vector2.one;
        var demo=Action(menu,"课堂演示",-154,-128,218,51,()=>Open("课堂演示"),Gold).GetComponent<RectTransform>();
        demo.anchorMax=demo.anchorMin=Vector2.one;
    }
    void Slots(RectTransform card)
    {
        Heading(card,"每个存档分别保留农田、任务、营业和背包",18,Wood,0,165,642,39);
        for(int i=0;i<3;i++)
        {
            int index=i;
            string prefix=SlotKey(i);
            string note=PlayerPrefs.HasKey(prefix+"Game")?PlayerPrefs.GetString(prefix+"Summary","旧版进度  可继续").Replace("\u00b7"," "):"尚未开始";
            var btn=Action(card,"",0,85-i*102,650,87,()=>{
                slot=index;ShowMenu();
            },slot==i?Gold:Light);
            Heading(btn.transform,"存档 "+(i+1),21,Ink,-237,0,130,47);
            Label(btn.transform,note,18,Ink,72,0,452,54);
        }
        Label(card,"选择后返回主菜单，再选开始游戏或继续游戏。",17,Wood,0,-191,621,34);
    }
    void DragTarget(Transform cell,int key)
    {
        var drag=cell.gameObject.AddComponent<StockDrag>();
        drag.inventory=this;drag.address=key;
    }
    internal Sprite DragSprite(int address)
    {
        int k=address>=0?address:belt[-address-2];
        return k==Empty?null:skin[StockIcon(Item(k),Grade(k))];
    }
    internal void DragSwap(int from,int to)
    {
        if(binMode || screen!="背包" || from==to || (from<0 && belt[-from-2]==Empty))return;
        swapSource=from;ChooseSlot(to);
    }
}

