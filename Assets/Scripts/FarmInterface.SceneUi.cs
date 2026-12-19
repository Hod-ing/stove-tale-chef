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
            for(int grade=1;grade<=3;grade++)
                Check(items[KitchenOrders.StirFry.Dish(grade)]==KitchenOrders.StirFry.Name+"  "+QualityName((ChopQuality)grade),"盐炒萝卜品名不一致");
            var doubleOrder=new VillageLife.Ticket{dish=0,portions=2};
            probe.counts[4]=1;
            Check(probe.PlateOrder(doubleOrder)==0 && probe.counts[4]==1,"缺一份时不应扣菜");
            probe.counts[17]=1;
            Check(probe.PlateOrder(doubleOrder)==4 && probe.Servings(0)==0,"两种品质的盐炒萝卜未能一起上桌");
            var progress=new VillageLife();
            JsonUtility.FromJsonOverwrite("{\"sales\":2}",progress);
            Check(progress.sales==2 && progress.day==1 && progress.lengths.Length==8 &&
                progress.decor.Length==24 && progress.stockroom.Length==items.Length,"旧进度迁移异常");
            Check(progress.practice.Length==6 && progress.fishCounts.Length==8 && progress.brushedPet.Length==7 &&
                progress.menuPrices.Length==26 && progress.awards==0 && !progress.expanded,"新增玩法的旧档默认值异常");
            progress.stockroom[0]=3;progress.decor[1]=4;progress.bridge=true;
            var restored=JsonUtility.FromJson<VillageLife>(JsonUtility.ToJson(progress));
            Check(restored.stockroom[0]==3 && restored.decor[1]==4 && restored.bridge,"村庄进度未保存");
            foreach(int dish in new[]{4,18,24,27,30,35})
                Check(unique.Add(probe.skin[iconNames[dish]]),"成品菜图标重复");
            for(int r=0;r<VillageLife.Menu.Length;r++)
                Check(unique.Add(probe.skin[iconNames[VillageLife.Result(r,1)]]),"新菜图标重复");
            foreach(int item in new[]{0,3,8,9})
                Check(unique.Add(probe.skin[CutIcon(item)]),"切配图标重复");
            foreach(string key in new[]{"Toque","Cloche","Gear","Market","Cookbook","Coins","Order","Flame",
                "MasterChef","WaterCan","Bin","Basket","OrchardCottage","OrchardFrame"})
                Check(probe.skin[key],key+" 图标缺失");

            foreach(string id in new[]{"StormLamp","PitPick","FishingSpool","CoinStack","BistroTable","FreshMilk","NestEgg","WovenRunner","DaisyJar","CopperClock","Porcini","TrailChest","ChestTop","AcornCaster","OrchardShelter","GroomingBrush","WoolComb","HarvestBanquet","GoldenChef","FestivalLights","GoldBand","Footbridge","GardenFlowers","Picket","LoreBook","AppleCrate","Pathstone","OldMine","Pantry","WildHerb","BerryBush","RiverPerch","Compost","Apiary","Chick","Duck","Lamplight","Butterfly","Honeybee","RiverPrawn","RedCrab","FishingBoot","DriftBottle","Freshwater0","Freshwater1","Freshwater2","Freshwater3","Freshwater4","Freshwater5"})
                Check(Resources.Load<GameObject>("Pasture/"+id),id+" 缺少模型");
            for(int i=0;i<26;i++){
                var plated=Resources.Load<GameObject>("Pasture/"+PlateName(i));
                Check(plated && plated.GetComponentInChildren<MeshFilter>().sharedMesh.vertexCount>300,"料理模型缺失 "+i);
            }
            Check(SlotKey(0)=="KitchenStory.UI." && SlotKey(0)!=SlotKey(1) && SlotKey(1)!=SlotKey(2),"存档键冲突");
            Check(SlotKey(3)!=SlotKey(2) && progress.levelGifts==0,"演示存档或旧版奖励异常");
            var clips=new System.Collections.Generic.HashSet<string>();
            foreach(var cue in VillageLine.All)
            {
                var clip=cue.Clip;
                Check(clips.Add(cue.Path) && clip && clip.channels==1 && clip.length>1 && clip.length<20,"对白录音异常 "+cue.Path);
            }
            Check(VillageLine.Orders.Length==clients.Length && VillageLine.Chapter.Length==patrons.Length,"对白数量不符");
            for(int i=0;i<patrons.Length;i++)Check(VillageLine.Chapter[i].Actor==patrons[i],"委托人音色不符");
            Check(events.Length==targets.Length && events.Length==duration.Length,"庆典配置有遗漏");
            var story=new VillageLife{chapters=5,accepted=true,signature=0};
            probe.life=story;
            probe.orders=new KitchenOrders(probe.counts,probe.chopped,4);
            Check(probe.Level==10 && !probe.Master && !probe.ChapterReady,"未备菜提前通关");
            probe.counts[4]=probe.counts[27]=probe.counts[56]=1;
            Check(probe.ChapterReady,"三道菜齐备仍不能开席");
            story.open=true;
            Check(!probe.ChapterReady,"餐厅营业中不可开席");
            story.open=false;story.chapters=6;story.accepted=false;
            Check(probe.Master && !probe.ChapterReady && probe.Level==10,"结局可被重复领取");
            probe.life=null;Array.Clear(probe.counts,0,probe.counts.Length);
            var pier=new Vector3(-12.83f,.325f,2.59f);
            var woods=new Vector3(1,0,-27);
            var deep=new Vector3(-2,2,-42);
            var leafShader=Resources.Load<Shader>("CabbageLeaf");
            Check(leafShader && leafShader.isSupported && !UnityEditor.ShaderUtil.ShaderHasError(leafShader),"卷心菜材质无法加载");
            for(int shape=0;shape<5;shape++)
            {
                Mesh plant=GardenCabbage.Build(shape);
                try
                {
                    var extent=plant.bounds.size;
                    Check(plant.vertexCount>600 && plant.colors32.Length==plant.vertexCount && plant.uv.Length==plant.vertexCount,"菜叶网格不完整");
                    if(shape>=2)Check(extent.x>=.46f && extent.x<.8f && extent.z<.8f && extent.y>.3f && extent.y<.52f,"菜叶超出菜畦");
                }
                finally{DestroyImmediate(plant);}
            }
            probe.life=story;
            for(int x=0;x<4;x++)for(int z=0;z<3;z++)
            {
                story.boxX=x;story.boxZ=z;
                for(int step=0;step<5 && (story.boxX!=3 || story.boxZ!=0);step++)
                {
                    var direction=probe.BoxStep;
                    story.boxX+=direction.x;story.boxZ+=direction.y;
                }
                Check(story.boxX==3 && story.boxZ==0,"木箱指引不能到达花丛");
            }
            probe.life=null;
            var passage=new Vector3(12.1f,.2f,-3.3f);
            var coop=new Vector3(14.6f,0,-3.2f);
            Check(Allowed(passage,1)==passage && Allowed(coop,1)!=coop && Allowed(coop,2)==coop,"井边通道与鸡舍边界不符");
            Check(Allowed(pier,1)!=pier && Allowed(pier,2)==pier,"栈桥等级限制错误");
            Check(Allowed(woods,2)!=woods && Allowed(woods,3)==woods,"南林等级限制错误");
            Check(Allowed(deep,3)!=deep && Allowed(deep,4)==deep,"深林等级限制错误");
            for(int level=1;level<=4;level++)
            {
                var outside=new Vector3(78,3,-111);
                var edge=Allowed(outside,level);
                Check(edge.x<=21 && edge.z>=-64 && edge.y==3 && Allowed(edge,level)==edge,"地图边界改变跳跃高度或允许越界");
            }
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

            probe.orders=new KitchenOrders(probe.counts,probe.chopped,0);
            Check(probe.AidItem<0 && probe.orders.Accept(KitchenOrders.StirFry) && probe.AidItem==0,
                "紧急食材应由当前委托决定");
            probe.counts[5]=3;probe.counts[6]=2;
            probe.EnsureTools();probe.EnsureTools();
            Check(probe.coins==185 && probe.counts[5]==1 && probe.counts[6]==0 && probe.UsedSlots()==0 && !CanDiscard(5,-1) && !CanDiscard(6,-1),"工具退款或保护错误");
            foreach(var stock in new[]{GeneralStock,PantryStock,SeedStock})
                Check(Array.IndexOf(stock,6)<0,"旧铁锅仍在出售");
            probe.counts[5]=probe.counts[6]=probe.coins=0;
            probe.counts[0]=2;
            Check(probe.AidItem==KitchenOrders.Salt,"缺盐无法恢复任务");
            probe.counts[2]=1;
            Check(probe.AidItem<0,"不应重复发放物资");
            probe.chopped[0,3]=1;
            probe.LoadBelt(false);
            int root=Key(0),salt=Key(2),slices=Key(0,3);
            probe.Swap(root,salt);
            Check(probe.sorted[0]==salt && probe.sorted.Contains(slices),"背包物品顺序或品质丢失");
            probe.Swap(-2,-4);
            probe.Reconcile();
            Check(probe.belt[0]==salt && probe.belt[2]==root && probe.UsedSlots()==3,"快捷栏交换改变库存");
            probe.counts[2]=probe.chopped[0,3]=0;
            probe.Reconcile();
            Check(System.Array.IndexOf(probe.belt,salt)<0 && !probe.sorted.Contains(slices),"已耗尽物品仍在快捷栏");

            probe.counts[0]=6;
            probe.washed[0]=5;
            probe.pristine[0]=3;
            probe.Reconcile();
            int beforeSplit=probe.UsedSlots();
            Check(!probe.SplitStock(root,6) && !probe.SplitStock(root,0) &&
                probe.SplitStock(root,2) && !probe.SplitStock(root,1),"拆分越界或同组重复拆分");
            Check(probe.PartCount(root)==4 && probe.PartCount(root+Portion)==2 &&
                probe.CleanInPart(root)==4 && probe.CleanInPart(root+Portion)==1 &&
                probe.UsedSlots()==beforeSplit,"拆分改变了总量、洗净数或容量");
            probe.Swap(-2,root+Portion);
            Check(probe.belt[0]==root && Array.IndexOf(probe.belt,root+Portion)<0,"快捷栏重复绑定拆分数量");
            Check(probe.ConsumePart(root,1) && probe.PartCount(root)==3 && probe.washed[0]==4 &&
                probe.ConsumePart(root+Portion,1) && probe.PartCount(root+Portion)==1 && probe.washed[0]==4 &&
                !probe.ConsumePart(root+Portion,2),"选中分组时误扣另一组数量或清洗状态");
            probe.counts[0]=6;probe.washed[0]=5;
            probe.split[root]=0;
            probe.Reconcile();
            Check(!probe.sorted.Contains(root+Portion) && probe.PartCount(root)==6,"合并后残留分组");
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
        var keys=new FarmControls();
        Check(!keys.Assign((int)FarmKey.Interact,KeyCode.B,out _) &&
            !keys.Assign((int)FarmKey.Jump,KeyCode.RightShift,out _) &&
            !keys.Assign((int)FarmKey.Jump,KeyCode.Escape,out _) &&
            keys[FarmKey.Interact]==KeyCode.E,"改键冲突覆盖了旧设置");
        Check(keys.Assign((int)FarmKey.Interact,KeyCode.Q,out _) &&
            keys.Caption("E 交谈  Menu")=="Q 交谈  Menu","互动提示未同步");
        keys.Defaults();
        Check(keys[FarmKey.Interact]==KeyCode.E && keys.smart && !keys.toggleRun,"恢复默认设置失败");
        for(int mask=0;mask<64;mask++)
        {
            bool Can(int bit)=>(mask & (1<<bit))!=0;
            bool interact=FarmControls.CanUseJump(Can(0),Can(1),Can(2),Can(3),Can(4)?1.1f:0,Can(5));
            Check(interact==(mask==7),"智能跳跃的提示、朝向、速度或空中限制错误");
        }
        Debug.Log("背包分组、清洗、图标、改键冲突与智能互动检查通过。");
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
            builder.ChooseSave();
            builder.BuildHudLayout();
            layout.Hud=builder.hud;
            builder.balance.text="60 金币"; builder.order.text="今日委托"; builder.experience.text="1 级厨师";
            builder.BuildModuleLayout("模块标题");
            layout.Module=builder.modal;
            layout.Module.name="模块通用外框";
            layout.Hud.gameObject.SetActive(false);
            layout.Module.gameObject.SetActive(false);
            layout.ShowBesideFarm();
        }
        finally { DestroyImmediate(builder.gameObject); }
    }
#endif
}

