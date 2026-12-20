using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DefaultExecutionOrder(-180)]
public sealed partial class FarmInterface : MonoBehaviour
{
    const string Preferences="KitchenStory.UI.";
    int slot;
    internal string Save=>SlotKey(slot);
    static string SlotKey(int i)=>i==0?Preferences:Preferences+"Slot"+i+".";
    static readonly Color Ink = new Color32(46,51,42,255);
    static readonly Color Wood = new Color32(91,79,60,255);
    static readonly Color Edge = new Color32(157,78,43,255);
    static readonly Color Paper = new Color32(246,239,219,255);
    static readonly Color Light = new Color32(255,252,242,255);
    static readonly Color Green = new Color32(48,108,79,255);
    static readonly Color Amber = new Color32(179,80,36,255);

    static readonly string[] items = {"萝卜","苹果","盐","湖鱼","盐炒萝卜  普通","钓竿","旧版工具","背包扩容","番茄","土豆","卷心菜","南瓜","萝卜种子","番茄种子","卷心菜种子","南瓜种子",
        "盐炒萝卜  良好","盐炒萝卜  完美","清汤鱼  普通","清汤鱼  良好","清汤鱼  完美",
        "鸡蛋","牛奶","牧场饲料","田园煎蛋  普通","田园煎蛋  良好","田园煎蛋  完美",
        "鲜奶蒸蛋  普通","鲜奶蒸蛋  良好","鲜奶蒸蛋  完美","奶香南瓜羹  普通","奶香南瓜羹  良好","奶香南瓜羹  完美",
        "林地蘑菇","野猪肉","山菌炖肉  普通","山菌炖肉  良好","山菌炖肉  完美",
        "面粉","蜂蜜","羊毛","黑松露","鸭蛋","野莓",
        "香草","黑暗料理","鲫鱼","鲤鱼","鲈鱼","鲶鱼",
        "彩虹鳟","黄金锦鲤","河虾","河蟹","破靴子","漂流瓶",
        "番茄炒蛋  普通","番茄炒蛋  良好","番茄炒蛋  完美","香煎湖鱼  普通","香煎湖鱼  良好","香煎湖鱼  完美",
        "奶油蘑菇汤  普通","奶油蘑菇汤  良好","奶油蘑菇汤  完美","土豆炖肉  普通","土豆炖肉  良好","土豆炖肉  完美",
        "苹果奶昔  普通","苹果奶昔  良好","苹果奶昔  完美","苹果派  普通","苹果派  良好","苹果派  完美",
        "蜂蜜松饼  普通","蜂蜜松饼  良好","蜂蜜松饼  完美","南瓜饼  普通","南瓜饼  良好","南瓜饼  完美",
        "番茄鱼汤  普通","番茄鱼汤  良好","番茄鱼汤  完美","香草烤鱼  普通","香草烤鱼  良好","香草烤鱼  完美",
        "烤蘑菇串  普通","烤蘑菇串  良好","烤蘑菇串  完美","牛奶面包  普通","牛奶面包  良好","牛奶面包  完美",
        "田园沙拉  普通","田园沙拉  良好","田园沙拉  完美","绵绵土豆泥  普通","绵绵土豆泥  良好","绵绵土豆泥  完美",
        "蜂蜜牛奶  普通","蜂蜜牛奶  良好","蜂蜜牛奶  完美","松露煎蛋  普通","松露煎蛋  良好","松露煎蛋  完美",
        "香草炒虾  普通","香草炒虾  良好","香草炒虾  完美","清蒸河蟹  普通","清蒸河蟹  良好","清蒸河蟹  完美",
        "野莓冰沙  普通","野莓冰沙  良好","野莓冰沙  完美","茶香鸭蛋  普通","茶香鸭蛋  良好","茶香鸭蛋  完美"};
    readonly int[] counts = new int[items.Length];
    readonly int[] prices = MakePrices();
    static int[] MakePrices()
    {
        int[] basePrices={8,10,5,20,0,55,75,45,9,10,12,16,4,5,5,6,0,0,0,0,0,0,0,3,0,0,0,0,0,0,0,0,0,0,0,0,0,0,12,16,12,35,9,9,6,0,10,12,14,17,24,60,12,16,1,3};
        Array.Resize(ref basePrices,KitchenOrders.ItemCount);
        return basePrices;
    }
    readonly string[] modules = {"背包","菜谱","任务","商店"};
    // Stable inventory IDs also index the save. Dishes share art only across quality grades.
    static readonly string[] iconNames = {
        "Root","RedApple","SaltJar","LakeFish","StirFry","FishingPole","Skillet","Satchel",
        "Tomato","Potato","Cabbage","Pumpkin","CarrotSeed","TomatoSeed","CabbageSeed","PumpkinSeed",
        "StirFry","StirFry","FishSoup","FishSoup","FishSoup",
        "FarmEgg","MilkBottle","GrainBag","FriedEgg","FriedEgg","FriedEgg",
        "Custard","Custard","Custard","PumpkinSoup","PumpkinSoup","PumpkinSoup",
        "Porcini","BoarCut","Stew","Stew","Stew",
        "Flour","Honey","Wool","Truffle","DuckEgg","Berry",
        "Herbs","Burnt","Crucian","Carp","Bass","Catfish",
        "Trout","Koi","Shrimp","Crab","OldBoot","BottleNote",
        "TomatoEgg","TomatoEgg","TomatoEgg","FryFish","FryFish","FryFish",
        "MushroomSoup","MushroomSoup","MushroomSoup","PotatoStew","PotatoStew","PotatoStew",
        "AppleMilk","AppleMilk","AppleMilk","ApplePie","ApplePie","ApplePie",
        "Pancake","Pancake","Pancake","PumpkinCake","PumpkinCake","PumpkinCake",
        "RedSoup","RedSoup","RedSoup","GrilledFish","GrilledFish","GrilledFish",
        "MushroomGrill","MushroomGrill","MushroomGrill","Bread","Bread","Bread",
        "GardenSalad","GardenSalad","GardenSalad","Mash","Mash","Mash",
        "HoneyMilk","HoneyMilk","HoneyMilk","TruffleEgg","TruffleEgg","TruffleEgg",
        "GarlicShrimp","GarlicShrimp","GarlicShrimp","SteamedCrab","SteamedCrab","SteamedCrab",
        "BerryShake","BerryShake","BerryShake","TeaEgg","TeaEgg","TeaEgg"
    };
    readonly Dictionary<string,Sprite> skin = new Dictionary<string,Sprite>();
    FarmhouseWalkthrough player;
    Font font;
    AudioSource feedback;
    RectTransform canvas, menu, hud, modal;
    Text balance, order, experience, message;
    Image experienceFill;
    readonly Text[] beltCounts = new Text[6];
    readonly int[] beltItems = {0,1,2,KitchenOrders.Feed,5,4};
    RectTransform mapMarker;
    CanvasGroup toast;
    float toastUntil, soundVolume;
    int coins, capacity, selected, category;
    bool playing;
    string screen;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "HarvestFarm") return;
        var walkthrough = FindObjectOfType<FarmhouseWalkthrough>();
        if (!walkthrough) return;
        var ui=FindObjectOfType<FarmInterface>();
        if(!ui) ui=new GameObject("Kitchen Story  Interface").AddComponent<FarmInterface>();
        if(ui.player)return;
        ui.Initialize(walkthrough);
    }

    void Initialize(FarmhouseWalkthrough walkthrough)
    {
        player = walkthrough;
        Controls.Load();
        LoadStyle();
        var layout=FindObjectOfType<FarmSceneUi>(true);
        if(layout) canvas=layout.StartRuntime();
        else canvas=CreateCanvas(transform);
        if (!FindObjectOfType<EventSystem>()) new GameObject("UI Event System",typeof(EventSystem),typeof(StandaloneInputModule));
        // This game dispatches Submit itself so Unity cannot submit a focused
        // button with the very Space press used by a minigame.
        if(EventSystem.current)EventSystem.current.sendNavigationEvents=false;
        AudioListener.volume = PlayerPrefs.GetFloat(Preferences+"Audio",.8f);
        soundVolume = PlayerPrefs.GetFloat(Preferences+"Effects",.8f);
        feedback=gameObject.AddComponent<AudioSource>();
        feedback.playOnAwake=false;
        var samples=new float[1600];
        for(int i=0;i<samples.Length;i++)
            samples[i]=Mathf.Sin(i*.31f)*Mathf.Pow(1-i/(float)samples.Length,3)*.19f;
        feedback.clip=AudioClip.Create("UI button tap",samples.Length,1,22050,false);
        feedback.clip.SetData(samples,0);
        InstallSoundtrack();
        InstallVoice();
        InstallFishing();
        InstallGarden();
        LocateKitchen();
        InstallVillagers();
        if(!restBench) InstallBench();
        InstallTrail();
        if(!sign) BuildTerrace();
        else tables[3].gameObject.SetActive(false);
        ShowMenu();
    }

    #if UNITY_EDITOR
    public void PrepareSceneProps()
    {
        land=FindObjectOfType<Terrain>();
        kitchen=GameObject.Find("Farmhouse interior")?.transform;
        BuildTerrace();
        tables[3].gameObject.SetActive(true);
        InstallBench();
        player=FindObjectOfType<FarmhouseWalkthrough>();
        InstallVillagers();
    }
#endif

    void LoadStyle()
    {
        foreach (var sprite in Resources.LoadAll<Sprite>("FarmUiSkin"))
            skin.Add(sprite.name,sprite);
        if(Application.isPlaying)
            font = Font.CreateDynamicFontFromOSFont(new[] {"PingFang SC","Hiragino Sans GB","Microsoft YaHei UI","Microsoft YaHei","Heiti SC","Noto Sans CJK SC","Arial"},32);
        if (!font) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    static RectTransform CreateCanvas(Transform parent)
    {
        var overlay = new GameObject("Canvas  Screen Space Overlay",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        if(parent) overlay.transform.SetParent(parent,false);
        var layer = overlay.GetComponent<Canvas>();
        layer.renderMode = RenderMode.ScreenSpaceOverlay;
        layer.sortingOrder = 100;
        var scaler = overlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1440,900);
        scaler.matchWidthOrHeight = .5f;
        return (RectTransform)overlay.transform;
    }

    void Update()
    {
        if(playing && life!=null)TickRecovery(Time.deltaTime);
        if(crossing)return;
        if(EventSystem.current && EventSystem.current.sendNavigationEvents)EventSystem.current.sendNavigationEvents=false;
        if(toast && toast.gameObject.activeSelf && Time.unscaledTime>=toastUntil)toast.gameObject.SetActive(false);
        UpdateVoice();
        UpdateSound();
        if(feast){if(Input.GetKeyDown(KeyCode.Escape))EndFeast();return;}
        EventTimer();
        if(lesson!=null) { UpdateLesson(); return; }
        if(playing && !modal && !restPanel && care==null && !ChoppingActive) TickVillage();
        if (restPanel) { TickRest(Time.unscaledDeltaTime); return; }
        if (ChoppingActive)
        {
            // Only the active kitchen or fishing overlay receives submit.
            var active=fishingPanel?fishingPanel:choppingPanel;
            if(!InputBlocked && active)Navigate(active);
            if (toast) toast.gameObject.SetActive(false);
            return;
        }
        if (care!=null) { TickPasture(); return; }
        if (playing && !modal) TickPasture();
        if (stoveRound != null)
        {
            UpdateCooking();
            return;
        }
        if(modal || !playing){MenuControls();return;}
        if(InputBlocked || Shortcut())return;
        if (CanApproachBoard)
        {
            UpdateBelt();
            TickTrail();
            if (!valley && CanApproachBoard) UpdateKitchenHint();
        }
        if (mapMarker && playing)
        {
            Vector3 p = player.transform.position;
            PositionChart(p);
            mapMarker.localRotation = Quaternion.Euler(0,0,-player.transform.eulerAngles.y);
        }
    }

    RectTransform Rect(Transform parent,string name,Vector2 anchor,float x,float y,float width,float height)
    {
        var rect = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent,false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.sizeDelta = new Vector2(width,height);
        rect.anchoredPosition = new Vector2(x,y);
        return rect;
    }

    RectTransform Plate(Transform parent,string name,Vector2 anchor,float x,float y,float width,float height,Color color)
    {
        var rect = Rect(parent,name,anchor,x,y,width,height);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    Text Label(Transform parent,string value,int size,Color color,float x,float y,float width,float height,TextAnchor align=TextAnchor.MiddleCenter)
    {
        var rect = Rect(parent,value,new Vector2(.5f,.5f),x,y,width,height);
        var label = rect.gameObject.AddComponent<Text>();
        label.font = font;
        label.fontSize = size;
        label.color = color;
        label.alignment = align;
        label.text = value;
        label.raycastTarget = false;
        return label;
    }

    RectTransform Frame(Transform parent,string name,Vector2 anchor,float x,float y,float width,float height)
    {
        var rect = Plate(parent,name,anchor,x,y,width,height,Color.white);
        var image = rect.GetComponent<Image>();
        image.sprite = skin["OrchardFrame"];
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = Mathf.Clamp(860f / width,1,3.6f);
        return rect;
    }

    void Icon(Transform parent,string key,float x,float y,float size,float height=0)
    {
        var image=Plate(parent,key,Middle,x,y,size,height>0?height:size,Color.white).GetComponent<Image>();
        image.sprite=skin[key];
        image.preserveAspect=true;
    }

    void ItemIcon(Transform parent,int item,float x,float y,float size)
        => Icon(parent,iconNames[item],x,y,size);

    Button Action(Transform parent,string caption,float x,float y,float width,float height,Action click,Color? color=null)
    {
        Color fill = color ?? new Color32(244,222,176,255);
        bool pale = fill==Cream || fill==Light || !color.HasValue || fill==Gold || fill==Paper;
        var rect = Surface(parent,caption,Middle,x,y,width,height,fill,Mathf.Min(14,height*.35f),
            fill == Green || fill == Gold ? 4 : 1,1.4f,fill == Pine ? Hairline : new Color32(134,80,27,94));
        var image = rect.GetComponent<Image>();
        image.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.highlightedColor = new Color(.94f,.92f,.81f);
        colors.pressedColor = new Color(.73f,.78f,.69f);
        button.colors = colors;
        int size = caption=="×" ? 30 : width<150 ? 18 : height>=54 ? 22 : 20;
        var text=Heading(rect,caption,size,pale ? Ink : Cream,0,1,width-10,height-4);
        text.resizeTextForBestFit=true;
        text.resizeTextMinSize=Mathf.Min(15,size);
        text.resizeTextMaxSize=size;
        button.onClick.AddListener(() =>
        {
            if(Application.isPlaying) feedback.PlayOneShot(feedback.clip,soundVolume);
            click();
        });
        return button;
    }

    void Remove(ref RectTransform rect)
    {
        if (!rect) return;
        rect.gameObject.SetActive(false);
        Destroy(rect.gameObject);
        rect = null;
    }

    RectTransform Full(string name,Color shade)
    {
        var rect = Plate(canvas,name,new Vector2(.5f,.5f),0,0,0,0,shade);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.GetComponent<Image>().raycastTarget = shade.a > 0;
        return rect;
    }

    void ShowMenu()
    {
        if(slot==DemoSlot)slot=playerSlot;
        if(stationHint)stationHint.gameObject.SetActive(false);
        if(toast) toast.gameObject.SetActive(false);
        LeaveConversation();
        ResetMenus();
        Shader.SetGlobalFloat("_VillageSeason",0);
        HideGuests();
        playing = false;
        screen = null;
        Time.timeScale = 1;
        player.MenusOpen = true;
        player.SetWalking(false);
        Remove(ref hud);
        Remove(ref modal);
        Remove(ref menu);
        var layout=canvas.GetComponent<FarmSceneUi>();
        if(layout && layout.StyleVersion >= 3)
        {
            menu=layout.Copy(layout.MainMenu,font);
            ChooseSave();
            Bind(menu,"开始游戏",RequestNewGame);
            Bind(menu,"继续游戏",()=>StartGame(true)).interactable=PlayerPrefs.HasKey(Save+"Game");
            Bind(menu,"设置",()=>Open("设置"));
            Bind(menu,"退出游戏",()=>Confirm("确定退出游戏吗？",Quit));
            return;
        }
        BuildMenuLayout();
        ChooseSave();
    }

    void RequestNewGame()
    {
        Open("回到小屋");
    }

    void StartGame(bool resume)
    {
        ResetMenus();
        coins=resume?PlayerPrefs.GetInt(Save+"Coins"):60;
        capacity=resume?PlayerPrefs.GetInt(Save+"Capacity",8):8;
        for(int i=0;i<counts.Length;i++)
            counts[i]=resume?Mathf.Max(0,PlayerPrefs.GetInt(Save+"Item"+i)):i==0?4:i==1?2:i==2?2:0;
        inventorySelection=-1;
        inventoryQuality=-1;
        category=0;
        LoadChopping(resume);
        int previous = PlayerPrefs.GetInt(Save+"Delivered") == 1 ? 1 : 0;
        orders = new KitchenOrders(counts, chopped, resume ? PlayerPrefs.GetInt(Save+"Orders", previous) : 0,
            resume && PlayerPrefs.GetInt(Save+"Accepted")==1);
        LoadLife(resume);
        EnsureTools();
        LoadTrail(resume);LoadVillage();
        saltClaimed = resume && PlayerPrefs.GetInt(Save+"MerchantSalt") == 1;
        selectedRecipe = orders.Current ?? KitchenOrders.StirFry;
        LoadStamina(resume);
        LoadPasture(resume);
        if (garden) garden.Load(resume);
        LoadBelt(resume);
        if (garden && ActiveStock==WaterCan) garden.ToggleCan();
        playing=true;screen=null;
        Remove(ref modal);
        Remove(ref menu);
        if(resume && PlayerPrefs.HasKey(Save+"X"))
        {
            player.walker.enabled=false;
            player.transform.position=new Vector3(PlayerPrefs.GetFloat(Save+"X"),PlayerPrefs.GetFloat(Save+"Y"),PlayerPrefs.GetFloat(Save+"Z"));
            player.walker.enabled=true;
        }
        else
        {
            player.walker.enabled=false;
            player.transform.SetPositionAndRotation(new Vector3(5.88f,.01f,-1.65f),Quaternion.identity);
            player.walker.enabled=true;
        }
        bool resumeForest=resume && PlayerPrefs.GetInt(Save+"Valley")==1;
        var savedPoint=player.transform.position;
        if(resumeForest || savedPoint.z< -25.6f || savedPoint.y>100)
            player.Relocate(FarmArrival,Quaternion.identity);
        CheckSpawn();
        player.MenusOpen=false;
        player.SetWalking(true);
        BuildHud();
        if(resumeForest && ForestUnlocked){Travel(true,restore:savedPoint);return;}
        if(resumeForest)Notice(ForestRequirement);
        Persist();
        if(!resume && slot!=DemoSlot)Notice("到厨房门口找萝卜婶，按 "+Controls.Name(FarmKey.Interact)+" 交谈");
    }

    void BuildHud()
    {
        var layout=canvas.GetComponent<FarmSceneUi>();
        if(layout && layout.StyleVersion >= 3)
        {
            hud=layout.Copy(layout.Hud,font);
            experience=FarmSceneUi.Find<Text>(hud,"经验文字");
            experienceFill=FarmSceneUi.Find<Image>(hud,"Experience fill");
            balance=FarmSceneUi.Find<Text>(hud,"金币文字");
            order=FarmSceneUi.Find<Text>(hud,"订单文字");
            mapMarker=FarmSceneUi.Find<RectTransform>(hud,"Player");
            for(int i=0;i<beltCounts.Length;i++) beltCounts[i]=FarmSceneUi.Find<Text>(hud,"数量 "+(i+1));
        }
        else BuildHudLayout();
        LocalChart();
        runLabel=null;Array.Clear(beltShortcuts,0,beltShortcuts.Length);
        InitBelt();
        RefreshKeyHints();
        ServiceHud();
        if(slot==DemoSlot)
        {
            var marker=Surface(hud,"演示",new Vector2(0,1),105,-325,160,39,Gold,14);
            Heading(marker,"课堂演示",18,Ink,0,0,145,33);
        }
        BindStamina();
        RefreshHud();
    }

    void RefreshHud()
    {
        if (!hud) return;
        balance.text=$"{coins} 金币"+(PendingLevels>0?"    "+Controls.Name(FarmKey.Task)+" 领奖":"");
        order.text=Controls.Caption(OrderHint());
        RefreshStamina();
        int xp=Experience;
        int level=Level;
        experience.text=Master ? $"大厨    {xp} 积分" : $"{level} 级厨师    {xp} 积分";
        experienceFill.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,17.6f*(orders.Completed+life.chapters));
        DrawBelt();
    }

    void Persist()
    {
        if (!playing) return;
        EnsureTools();
        PlayerPrefs.SetInt(Save+"Game",1);
        PlayerPrefs.SetInt(Save+"Valley",valley?1:0);
        PlayerPrefs.SetInt(Save+"Coins",coins);
        PlayerPrefs.SetInt(Save+"Delivered",orders.Completed > 0 ? 1 : 0);
        PlayerPrefs.SetString(Save+"Summary",$"第 {life.day} 天  {Level} 级  {coins} 金币  {life.restaurant}");
        PlayerPrefs.SetInt(Save+"Orders",orders.Completed);
        PlayerPrefs.SetInt(Save+"MerchantSalt", saltClaimed ? 1 : 0);
        PlayerPrefs.SetInt(Save+"Capacity",capacity);
        for(int i=0;i<counts.Length;i++) PlayerPrefs.SetInt(Save+"Item"+i,counts[i]);
        Vector3 p=player.transform.position;
        PlayerPrefs.SetFloat(Save+"X",p.x);
        PlayerPrefs.SetFloat(Save+"Y",p.y);
        PlayerPrefs.SetFloat(Save+"Z",p.z);
        SaveChopping();
        SaveStamina();
        SavePasture();
        PlayerPrefs.SetInt(Save+"Accepted",orders.Accepted?1:0);
        SaveTrail();
        SaveLife();
        SaveBelt();
        if (garden) garden.Save();
        PlayerPrefs.Save();
        RefreshHud();
    }

    void Open(string name)
    {
        RememberPage(name);
        if(stationHint)stationHint.gameObject.SetActive(false);
        if(name!="商店" && name!="升级工坊")trading=false;
        EndAim();
        LeaveConversation();
        if(menu) menu.gameObject.SetActive(false);
        Remove(ref modal);
        if(name!="菜谱") cookPage=0;
        if(name!="背包") { binMode=false; swapSource=-1; }
        screen=name;
        player.MenusOpen=true;
        player.SetCursor();
        if(playing) Time.timeScale=0;
        if (hud) hud.gameObject.SetActive(false);
        var layout=canvas.GetComponent<FarmSceneUi>();
        RectTransform card;
        if(layout && layout.StyleVersion >= 3)
        {
            modal=layout.Copy(layout.Module,font);
            card=FarmSceneUi.Find<RectTransform>(modal,"模块面板");
            Bind(card,"×",CloseModule);
        }
        else card=BuildModuleLayout(name);
        FarmSceneUi.Find<Text>(card,"模块标题").text=name=="任务"?"我的委托":name;
        DecorateTitle(card,name);
        PopulateModule(name,card);
        if(card.gameObject.activeSelf && (history.Count>0 || !playing || name=="村庄庆典" || name=="设置" || name=="任务" || name=="背包" || name=="村庄手册" || name=="林中手记"))
            Action(card,"返回",-308,245,108,42,ReturnLayer,Green);
    }

    void PopulateModule(string name,RectTransform card)
    {
        switch(name)
        {
            case "游戏暂停":
                Action(card,"继续游戏",0,141,265,52,Back,Green);
                for(int i=0;i<modules.Length;i++)
                {
                    string tab=modules[i];
                    var shortcut=Action(card,tab,i%2==0?-114:114,63-i/2*62,205,50,()=>SwitchModule(tab));
                    Icon(shortcut.transform,ModuleIcon(tab),-57,0,38);
                }
                Action(card,"操作说明",0,-214,265,40,()=>Open("操作说明"));
                Action(card,"设置",0,-73,265,48,()=>Open("设置"));
                Action(card,"返回主菜单",0,-149,265,50,()=>Confirm("确定返回主菜单吗？",()=>{if(valley)Travel(false,menuReturn:true);else {Persist();ShowMenu();}}));
                break;
            case "课堂演示": DemoPage(card);break;
            case "回到小屋": Homecoming(card);break;
            case "选择存档": Slots(card); break;
            case "操作设置": ControlPage(card);break;
            case "操作说明": HelpPage(card);break;
            case "相关菜谱": RelatedPage(card);break;
            case "设置": Settings(card); break;
            default: VillagePanel(name,card); break;
            case "背包": Inventory(card); break;
            case "大厨授勋": Ceremony(card); break;
            case "菜谱": Recipe(card); break;
            case "等级奖励": Rewards(card);break;
            case "任务": Tasks(card); break;
            case "商店": Shop(card); break;
        }
    }

    // The corner cross dismisses the whole modal stack. Back/Esc pop one page.
    void CloseModule()
    {
        if(screen=="设置")PlayerPrefs.Save();
        Back();
    }

    void Back()
    {
        ResetMenus();trading=false;
        RestoreLayout();
        LeaveConversation();
        cookPage=0;
        if(binMode) category=0;
        binMode=false;
        swapSource=-1;
        Remove(ref modal);
        screen=null;
        if(menu) menu.gameObject.SetActive(true);
        Time.timeScale=1;
        if (playing && hud) hud.gameObject.SetActive(true);
        player.MenusOpen=!playing;
        player.SetCursor();
    }

    void SwitchModule(string name)
    {
        selected=0;
        category=0;
        Open(name);
    }

    void Confirm(string prompt,Action accept)
    {
        string previous=screen;
        BlockFrame();
        Remove(ref modal);
        modal=Full("确认",new Color(.14f,.08f,.03f,.54f));
        var card=Frame(modal,"确认",new Vector2(.5f,.5f),0,0,530,210);
        Label(card,prompt,24,Ink,0,40,470,74);
        confirmationCancel=()=>{if(previous!=null) Open(previous); else Back();};
        Action(card,"取消",-107,-44,145,44,confirmationCancel);
        Action(card,"确定",107,-44,145,44,accept,Green);
    }

    void Settings(RectTransform card)
    {
        SliderRow(card,"全局音量",182,AudioListener.volume,value =>
        {
            AudioListener.volume=value;
            PlayerPrefs.SetFloat(Preferences+"Audio",value);
        });
        SliderRow(card,"人物语音",132,voiceLevel,v=>{
            voice.volume=voiceLevel=v;
            PlayerPrefs.SetFloat(Preferences+"Voice",v);
        });
        SliderRow(card,"提示音音量",82,soundVolume,value =>
        {
            soundVolume=value;
            PlayerPrefs.SetFloat(Preferences+"Effects",value);
        });
        SliderRow(card,"背景音乐",32,musicLevel,v=>{musicLevel=v;PlayerPrefs.SetFloat(Preferences+"Music",v);});
        SliderRow(card,"鼠标灵敏度",-18,look,v=>{look=v;PlayerPrefs.SetFloat(Preferences+"Look",v);});
        Action(card,"画面质量  "+QualitySettings.names[QualitySettings.GetQualityLevel()],-161,-78,300,48,() =>
        {
            QualitySettings.SetQualityLevel((QualitySettings.GetQualityLevel()+1)%QualitySettings.names.Length,true);
            Open("设置");
        });
        Action(card,"垂直同步  "+(QualitySettings.vSyncCount>0?"开启":"关闭"),161,-78,300,48,() =>
        {
            QualitySettings.vSyncCount=QualitySettings.vSyncCount>0?0:1;
            Open("设置");
        });
        Action(card,"显示  "+(Screen.fullScreen?"全屏":"窗口"),-161,-149,300,48,() =>
        {
            Screen.fullScreen=!Screen.fullScreen;
            Open("设置");
        });
        Action(card,"操作设置",161,-149,300,48,()=>{controlPage=0;Open("操作设置");},Green);
        Action(card,"完成",0,-215,183,39,()=>{PlayerPrefs.Save();ReturnLayer();},Green);
    }

    void SliderRow(RectTransform card,string title,float y,float start,Action<float> changed)
    {
        var row=Plate(card,title,Middle,36,y,358,46,Color.clear);
        row.GetComponent<Image>().raycastTarget=true;
        Label(row,title,21,Ink,-247,0,150,42);
        var percent=Heading(row,"",18,Wood,216,0,68,40);
        var rail=Surface(row,"音量轨道",Middle,0,0,330,12,new Color32(204,177,131,255),6);
        var fill=Surface(rail,"音量",Middle,0,0,0,0,Green,6);
        // Slider stretches its handle vertically to fill the range. Keep the range
        // at thumb height and give the entire row a separate, larger hit target.
        var range=Rect(row,"滑动范围",Middle,0,0,330,28);
        var knob=Surface(range,"音量滑块",Middle,0,0,28,0,Gold,14,3,3,Edge);
        Surface(knob,"铜钉",Middle,0,0,8,8,Edge,4);
        var slider=row.gameObject.AddComponent<Slider>();
        slider.fillRect=fill;
        slider.handleRect=knob;
        slider.targetGraphic=knob.GetComponent<Image>();
        knob.GetComponent<Image>().raycastTarget=true;
        slider.SetValueWithoutNotify(start);
        percent.text=Mathf.RoundToInt(slider.value*100)+"%";
        slider.onValueChanged.AddListener(value=>
        {
            percent.text=Mathf.RoundToInt(value*100)+"%";
            changed(value);
        });
    }

    int UsedSlots() => KitchenOrders.UsedSlots(counts, chopped);

    void Shop(RectTransform card)
    {
        Action(card,"杂货",-328,175,92,46,()=>SelectShopTab(false),seedShop || pantryShop?Paper:Green);
        Action(card,"种子",-231,175,92,46,()=>SelectShopTab(true),seedShop?Green:Paper);
        Action(card,"食材",-134,175,92,46,()=>{pantryShop=true;seedShop=false;Open("商店");},pantryShop?Green:Paper);
        Action(card,"工坊",-37,175,92,46,()=>Open("升级工坊"),Gold);
        int[] stock=pantryShop?PantryStock:seedShop?SeedStock:GeneralStock;
        if (Array.IndexOf(stock,selected)<0) selected=stock[0];
        for(int slot=0;slot<stock.Length;slot++)
        {
            int index=stock[slot];
            var product=Action(card,items[index],-278+slot%2*199,108-slot/2*73,185,65,() =>
            {
                selected=index;
                Open("商店");
            },index==selected?Amber:(Color?)null);
            ItemIcon(product.transform,index,-56,0,52);
            var title=product.GetComponentInChildren<Text>().rectTransform;
            title.anchoredPosition=new Vector2(23,13);
            title.sizeDelta=new Vector2(119,28);
            Label(product.transform,ShopCost(index)+" 金币",16,index==selected?Cream:Wood,23,-13,120,22);
        }
        var sheet=Surface(card,"购买详情",Middle,212,-5,320,410,Light,20,3,1,Gold);
        Icon(sheet,"Coins",-65,165,34);
        Heading(sheet,"持有  "+coins+" 金币",18,Wood,26,165,166,36);
        ItemIcon(sheet,selected,0,77,118);
        Heading(sheet,items[selected],28,Ink,0,-11,274,46);
        Label(sheet,selected==7?"背包容量增加 4 格":seedShop?Controls.Caption("到空菜地按 E 播种"):"背包已有  "+counts[selected]+" 件",18,Wood,0,-52,300,34);
        Heading(sheet,ShopCost(selected)+(Trusted(2)?" 金币  熟客价":" 金币"),22,Edge,0,-94,275,38);
        bool buy=trading && Near(Trader,2.6f);
        Action(sheet,buy?"购买":"去找铜扣",0,-151,232,52,() =>
        {
            if(!buy || !Near(Trader,2.6f)){waypoint=Trader;waypointName="铜扣";Back();return;}
            if(selected==5 || selected==6)return;
            int cost=ShopCost(selected);
            if(coins<cost){Notice("金币不足");return;}
            if(selected==7) capacity+=4;
            else if(!TryAddItem(selected)){Notice("背包空间不足");return;}
            coins-=cost;
            if(life.open) life.expenses+=cost;
            Persist();
            Open("商店");
            Notice("已购买  "+items[selected]);
        },Green);
    }

    void Notice(string value)
    {
        if (!toast)
        {
            var panel=Surface(canvas,"通知",new Vector2(.5f,1),0,-57,455,60,Pine,19,6,1);
            toast=panel.gameObject.AddComponent<CanvasGroup>();
            toast.blocksRaycasts=false;
            message=Label(panel,value,20,Cream,0,0,426,52);
        }
        message.text=Controls.Caption(value);
        toast.transform.SetAsLastSibling();
        toast.gameObject.SetActive(true);
        toastUntil=Time.unscaledTime+2.8f;
    }

    void OnApplicationQuit() => Persist();

    void Quit()
    {
        Persist();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit();
#endif
    }

    void OnDestroy()
    {
        if (bell) Destroy(bell);
        
        foreach(var texture in modelsUI.Values)if(texture){texture.Release();Destroy(texture);}
        if (contactShade && Application.isPlaying) Destroy(contactShade);
        if(Application.isPlaying) Time.timeScale=1;
    }
}


