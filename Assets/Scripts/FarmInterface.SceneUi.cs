using System;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class FarmInterface
{
    Button Bind(RectTransform root,string objectName,Action action)
    {
        var button=FarmSceneUi.Find<Button>(root,objectName);
        button.onClick.AddListener(()=>
        {
            feedback.PlayOneShot(feedback.clip,soundVolume);
            action();
        });
        return button;
    }

#if UNITY_EDITOR
    [UnityEditor.MenuItem("Tools/Kitchen Story/Check inventory and artwork")]
    public static void CheckInventory()
    {
        if (Application.isPlaying) throw new InvalidOperationException("请在编辑模式下检查背包。");
        var probe = new GameObject("Inventory check").AddComponent<FarmInterface>();
        void Check(bool ok,string issue)
        {
            if(!ok) throw new InvalidOperationException(issue);
        }
        try
        {
            probe.LoadStyle();
            Check(iconNames.Length==items.Length && items.Length==KitchenOrders.ItemCount && items.Length==probe.prices.Length,"图标表与存档物品数量不符");
            var unique=new System.Collections.Generic.HashSet<Sprite>();
            for(int i=0;i<items.Length;i++)
            {
                var icon=probe.skin[iconNames[i]];
                Check(icon && (KitchenOrders.IsDish(i) || unique.Add(icon)),items[i]+" 的物品图标缺失或重复");
            }
            foreach(int dish in new[]{4,18,24,27,30})
                Check(unique.Add(probe.skin[iconNames[dish]]),"成品菜图标重复");
            foreach(int item in new[]{0,3,8,9})
                Check(unique.Add(probe.skin[CutIcon(item)]),"切配图标重复");
            foreach(string key in new[]{"Toque","Cloche","Gear","Market","Cookbook","Coins","Order","Flame",
                "WaterCan","Bin","Basket","OrchardCottage","OrchardFrame"})
                Check(probe.skin[key],key+" 图标缺失");

            probe.capacity=1;
            probe.laying=probe.milking=0;
            probe.counts[KitchenOrders.Feed]=1;
            probe.SettleVisit(PastureVisit.Action.Collect,null);
            probe.SettleVisit(PastureVisit.Action.Milk,null);
            Check(probe.laying==0 && probe.milking==0 && probe.UsedSlots()==1,"满包丢失蛋奶");
            probe.counts[KitchenOrders.Feed]=0;
            probe.capacity=2;
            for(int i=0;i<2;i++)
            {
                probe.SettleVisit(PastureVisit.Action.Collect,null);
                probe.SettleVisit(PastureVisit.Action.Milk,null);
            }
            Check(probe.counts[KitchenOrders.Egg]==1 && probe.counts[KitchenOrders.Milk]==1 &&
                probe.laying<0 && probe.milking<0,"产物重复领取");
            Check(probe.TryDiscard(KitchenOrders.Egg,-1,1) && probe.TryDiscard(KitchenOrders.Milk,-1,1),
                "蛋奶丢弃失败");

            probe.counts[0]=6;
            probe.washed[0]=5;
            probe.pristine[0]=3;
            probe.chopped[0,0]=2;
            probe.chopped[0,2]=1;
            Check(!probe.TryDiscard(WaterCan,-1,1) && !probe.TryDiscard(0,-1,-1) &&
                !probe.TryDiscard(0,0,3) && !probe.TryDiscard(0,4,1),"非法数量、品质或常备工具未拦截");
            Check(probe.TryDiscard(0,-1,2) && probe.counts[0]==4 && probe.washed[0]==4 &&
                probe.pristine[0]==3 && probe.UsedSlots()==3,"清洗数或容量计算错误");
            Check(probe.TryDiscard(0,0,2) && probe.chopped[0,0]==0 && probe.chopped[0,2]==1 &&
                probe.UsedSlots()==2,"丢弃影响了其他品质");
            Check(probe.TryDiscard(0,-1,4) && probe.washed[0]==0 && probe.pristine[0]==0 &&
                probe.UsedSlots()==1,"清空食材后仍有清洗记录");
        }
        finally { DestroyImmediate(probe.gameObject); }
        Debug.Log("背包丢弃与图标检查通过。");
    }

    public static void CreateEditableLayout()
    {
        var builder=new GameObject("UI editor layout builder").AddComponent<FarmInterface>();
        try
        {
            builder.LoadStyle();
            builder.canvas=CreateCanvas(null);
            builder.canvas.name="游戏 UI Canvas（可编辑）";
            var layout=builder.canvas.gameObject.AddComponent<FarmSceneUi>();
            layout.StyleVersion=3;
            builder.BuildMenuLayout();
            layout.MainMenu=builder.menu;
            builder.BuildHudLayout();
            layout.Hud=builder.hud;
            builder.RefreshHud();
            builder.BuildModuleLayout("模块标题");
            layout.Module=builder.modal;
            layout.Module.name="模块通用外框";
            layout.Hud.gameObject.SetActive(false);
            layout.Module.gameObject.SetActive(false);
            layout.GetComponent<Canvas>().enabled=false;
        }
        finally { DestroyImmediate(builder.gameObject); }
    }
#endif
}
