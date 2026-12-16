using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed partial class FarmInterface : MonoBehaviour
{
    const string Save = "KitchenStory.UI.";
    static readonly Color Ink = new Color32(46,51,42,255);
    static readonly Color Wood = new Color32(91,79,60,255);
    static readonly Color Edge = new Color32(157,78,43,255);
    static readonly Color Paper = new Color32(246,239,219,255);
    static readonly Color Light = new Color32(255,252,242,255);
    static readonly Color Green = new Color32(48,108,79,255);
    static readonly Color Amber = new Color32(179,80,36,255);

    static readonly string[] items = {"萝卜","苹果","盐","湖鱼","炒萝卜·普通","钓竿","铁锅","背包扩容","番茄","土豆","卷心菜","南瓜","萝卜种子","番茄种子","卷心菜种子","南瓜种子",
        "炒萝卜·良好","炒萝卜·完美","清汤鱼·普通","清汤鱼·良好","清汤鱼·完美"};
    readonly int[] counts = new int[items.Length];
    readonly int[] prices = {8,10,5,20,0,55,75,45,9,10,12,16,4,5,5,6,0,0,0,0,0};
    readonly string[] modules = {"背包","菜谱","任务","商店"};
    readonly string[] iconNames = {"Carrot","Apple","Salt","Fish","Dish","Rod","Pan","Bag","Apple","Carrot","Apple","Carrot","","","","","Dish","Dish","Dish","Dish","Dish"};
    readonly Dictionary<string,Sprite> skin = new Dictionary<string,Sprite>();
    FarmhouseWalkthrough player;
    Font font;
    AudioSource feedback;
    RectTransform canvas, menu, hud, modal;
    Text balance, order, experience, message;
    Image experienceFill;
    readonly Text[] beltCounts = new Text[6];
    readonly int[] beltItems = {6,5,0,1,2,4};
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
        if (!walkthrough || FindObjectOfType<FarmInterface>()) return;
        var ui = new GameObject("Kitchen Story • Interface").AddComponent<FarmInterface>();
        ui.Initialize(walkthrough);
    }

    void Initialize(FarmhouseWalkthrough walkthrough)
    {
        player = walkthrough;
        LoadStyle();
        var layout=FindObjectOfType<FarmSceneUi>(true);
        if(layout) canvas=layout.StartRuntime();
        else canvas=CreateCanvas(transform);
        if (!FindObjectOfType<EventSystem>()) new GameObject("UI Event System",typeof(EventSystem),typeof(StandaloneInputModule));
        AudioListener.volume = PlayerPrefs.GetFloat(Save+"Audio",.8f);
        soundVolume = PlayerPrefs.GetFloat(Save+"Effects",.8f);
        feedback=gameObject.AddComponent<AudioSource>();
        feedback.playOnAwake=false;
        var samples=new float[1600];
        for(int i=0;i<samples.Length;i++)
            samples[i]=Mathf.Sin(i*.31f)*Mathf.Pow(1-i/(float)samples.Length,3)*.19f;
        feedback.clip=AudioClip.Create("UI button tap",samples.Length,1,22050,false);
        feedback.clip.SetData(samples,0);
        InstallFishing();
        InstallGarden();
        LocateKitchen();
        InstallVillagers();
        InstallBench();
        ShowMenu();
    }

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
        var overlay = new GameObject("Canvas • Screen Space Overlay",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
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
        if (ChoppingActive) return;
        if (stoveRound != null)
        {
            UpdateCooking();
            return;
        }
        if (playing && Input.GetKeyDown(KeyCode.Escape))
        {
            if (modal) Back();
            else Open("游戏暂停");
        }
        if (playing && !modal)
        {
            if (Input.GetKeyDown(KeyCode.B)) Open("背包");
            else if (Input.GetKeyDown(KeyCode.R)) Open("菜谱");
            else if (Input.GetKeyDown(KeyCode.J)) Open("任务");
            else if (Input.GetKeyDown(KeyCode.M)) Open("商店");
        }
        UpdateKitchenHint();
        if (toast && toast.gameObject.activeSelf && Time.unscaledTime >= toastUntil) toast.gameObject.SetActive(false);
        if (mapMarker && playing)
        {
            Vector3 p = player.transform.position;
            mapMarker.anchoredPosition = Vector2.ClampMagnitude(new Vector2(p.x * 2,p.z * 2-6),44);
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
        bool tile = width < 170;
        return Surface(parent, name, anchor, x, y, width, height, tile ? Light : Paper,
            tile ? 12 : Mathf.Min(height*.28f, 25), tile ? 1 : 12, 1.3f, new Color32(194,168,118,210));
    }

    bool ApplySkin(RectTransform rect,string key)
    {
        if (!skin.TryGetValue(key,out var sprite)) return false;
        var image=rect.GetComponent<Image>();
        image.sprite=sprite;
        image.type=sprite.border.sqrMagnitude>0?Image.Type.Sliced:Image.Type.Simple;
        image.preserveAspect=image.type==Image.Type.Simple;
        image.color=Color.white;
        return true;
    }

    void ItemIcon(Transform parent,int item,float x,float y,float size)
    {
        string key=iconNames[item];
        if (!skin.ContainsKey(key)) return;
        ApplySkin(Plate(parent,key,new Vector2(.5f,.5f),x,y,size,size,Color.white),key);
    }

    Button Action(Transform parent,string caption,float x,float y,float width,float height,Action click,Color? color=null)
    {
        Color fill = color ?? new Color32(232,222,196,255);
        bool pale = !color.HasValue || fill==Gold || fill==Paper;
        var rect = Surface(parent,caption,Middle,x,y,width,height,fill,Mathf.Min(14,height*.35f),
            fill == Green || fill == Gold ? 3 : 0,1,fill == Pine ? Hairline : new Color32(81,67,36,32));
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
        playing = false;
        screen = null;
        Time.timeScale = 1;
        player.MenusOpen = true;
        player.SetWalking(false);
        Remove(ref hud);
        Remove(ref modal);
        Remove(ref menu);
        var layout=canvas.GetComponent<FarmSceneUi>();
        if(layout && layout.StyleVersion >= 2)
        {
            menu=layout.Copy(layout.MainMenu,font);
            Bind(menu,"开始游戏",RequestNewGame);
            Bind(menu,"继续游戏",()=>StartGame(true)).interactable=PlayerPrefs.HasKey(Save+"Game");
            Bind(menu,"设置",()=>Open("设置"));
            Bind(menu,"退出游戏",()=>Confirm("确定退出游戏吗？",Quit));
            return;
        }
        BuildMenuLayout();
    }

    void RequestNewGame()
    {
        if(PlayerPrefs.HasKey(Save+"Game")) Confirm("开始新游戏会覆盖现有进度。",()=>StartGame(false));
        else StartGame(false);
    }

    void StartGame(bool resume)
    {
        coins=resume?PlayerPrefs.GetInt(Save+"Coins"):60;
        capacity=resume?PlayerPrefs.GetInt(Save+"Capacity",8):8;
        for(int i=0;i<counts.Length;i++)
            counts[i]=resume?Mathf.Max(0,PlayerPrefs.GetInt(Save+"Item"+i)):i==0?4:i==1?2:i==2?2:i==6?1:0;
        inventorySelection=-1;
        LoadChopping(resume);
        int previous = PlayerPrefs.GetInt(Save+"Delivered") == 1 ? 1 : 0;
        orders = new KitchenOrders(counts, chopped, resume ? PlayerPrefs.GetInt(Save+"Orders", previous) : 0);
        saltClaimed = resume && PlayerPrefs.GetInt(Save+"MerchantSalt") == 1;
        selectedRecipe = orders.Current ?? KitchenOrders.StirFry;
        LoadStamina(resume);
        if (garden) garden.Load(resume);
        playing=true;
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
        player.MenusOpen=false;
        player.SetWalking(true);
        BuildHud();
        Persist();
    }

    void BuildHud()
    {
        var layout=canvas.GetComponent<FarmSceneUi>();
        if(layout && layout.StyleVersion >= 2)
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
        BindStamina();
        RefreshHud();
    }

    void RefreshHud()
    {
        if (!hud) return;
        balance.text=$"金币  {coins}";
        order.text=orders == null ? "追踪 · 盐炒萝卜 × 1" : OrderHint();
        RefreshStamina();
        int xp=Experience;
        int level=Level;
        int next=xp>=220?370:xp>=100?220:100;
        experience.text=$"等级 {level}     {xp} / {next}";
        experienceFill.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 176 * Mathf.Clamp01((float)xp/next));
        for(int i=0;i<beltItems.Length;i++)
        {
            int count = beltItems[i] == 4 && orders != null
                ? orders.Dishes(KitchenOrders.StirFry) + orders.Dishes(KitchenOrders.Soup)
                : counts[beltItems[i]];
            beltCounts[i].text="×"+count;
        }
    }

    void Persist()
    {
        if (!playing) return;
        PlayerPrefs.SetInt(Save+"Game",1);
        PlayerPrefs.SetInt(Save+"Coins",coins);
        PlayerPrefs.SetInt(Save+"Delivered",orders.Completed > 0 ? 1 : 0);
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
        if (garden) garden.Save();
        PlayerPrefs.Save();
        RefreshHud();
    }

    void Open(string name)
    {
        LeaveConversation();
        Remove(ref modal);
        screen=name;
        player.MenusOpen=true;
        player.SetCursor();
        if(playing) Time.timeScale=0;
        if (hud) hud.gameObject.SetActive(false);
        var layout=canvas.GetComponent<FarmSceneUi>();
        RectTransform card;
        if(layout && layout.StyleVersion >= 2)
        {
            modal=layout.Copy(layout.Module,font);
            card=FarmSceneUi.Find<RectTransform>(modal,"模块面板");
            FarmSceneUi.Find<Text>(card,"模块标题").text=name;
            Bind(card,"×",Back);
        }
        else card=BuildModuleLayout(name);
        PopulateModule(name,card);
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
                    Action(card,tab,i%2==0?-114:114,63-i/2*62,205,50,()=>SwitchModule(tab));
                }
                Action(card,"设置",0,-73,265,48,()=>Open("设置"));
                Action(card,"返回主菜单",0,-149,265,50,()=>Confirm("确定返回主菜单吗？",()=>{Persist();ShowMenu();}));
                break;
            case "设置": Settings(card); break;
            case "背包": Inventory(card); break;
            case "菜谱": Recipe(card); break;
            case "任务": Tasks(card); break;
            case "商店": Shop(card); break;
        }
    }

    void Back()
    {
        LeaveConversation();
        Remove(ref modal);
        screen=null;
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
        Remove(ref modal);
        modal=Full("确认",new Color(.14f,.08f,.03f,.54f));
        var card=Frame(modal,"确认",new Vector2(.5f,.5f),0,0,530,210);
        Label(card,prompt,24,Ink,0,40,470,74);
        Action(card,"取消",-107,-44,145,44,()=>{if(previous!=null) Open(previous); else Back();});
        Action(card,"确定",107,-44,145,44,accept,Green);
    }

    void Settings(RectTransform card)
    {
        SliderRow(card,"全局音量",130,AudioListener.volume,value =>
        {
            AudioListener.volume=value;
            PlayerPrefs.SetFloat(Save+"Audio",value);
        });
        SliderRow(card,"提示音音量",63,soundVolume,value =>
        {
            soundVolume=value;
            PlayerPrefs.SetFloat(Save+"Effects",value);
        });
        Action(card,"画面质量  "+QualitySettings.names[QualitySettings.GetQualityLevel()],0,-13,352,48,() =>
        {
            QualitySettings.SetQualityLevel((QualitySettings.GetQualityLevel()+1)%QualitySettings.names.Length,true);
            Open("设置");
        });
        Action(card,"垂直同步  "+(QualitySettings.vSyncCount>0?"开启":"关闭"),0,-77,352,48,() =>
        {
            QualitySettings.vSyncCount=QualitySettings.vSyncCount>0?0:1;
            Open("设置");
        });
        Action(card,"显示  "+(Screen.fullScreen?"全屏":"窗口"),0,-141,352,48,() =>
        {
            Screen.fullScreen=!Screen.fullScreen;
            Open("设置");
        });
        Action(card,"返回",0,-211,155,43,()=>{PlayerPrefs.Save(); if(playing) Open("游戏暂停"); else Back();},Green);
    }

    void SliderRow(RectTransform card,string title,float y,float start,Action<float> changed)
    {
        Label(card,title,22,Ink,-200,y,170,44);
        var track=Plate(card,title+"滑轨",new Vector2(.5f,.5f),89,y,340,18,Edge);
        var knob=Plate(track,"Handle",new Vector2(.5f,.5f),0,0,22,35,Amber);
        knob.GetComponent<Image>().raycastTarget=true;
        var bounds=Rect(track,"Slider range",new Vector2(.5f,.5f),0,0,327,40);
        knob.SetParent(bounds,false);
        var slider=track.gameObject.AddComponent<Slider>();
        slider.handleRect=knob;
        slider.targetGraphic=knob.GetComponent<Image>();
        track.GetComponent<Image>().raycastTarget=true;
        slider.value=start;
        slider.onValueChanged.AddListener(value=>changed(value));
    }

    int UsedSlots() => KitchenOrders.UsedSlots(counts, chopped);

    void Inventory(RectTransform card)
    {
        Action(card,"全部",-252,134,130,47,()=>{category=0;Open("背包");},category==0?Amber:(Color?)null);
        Action(card,"食材",-252,75,130,47,()=>{category=1;Open("背包");},category==1?Amber:(Color?)null);
        Action(card,"工具",-252,16,130,47,()=>{category=2;Open("背包");},category==2?Amber:(Color?)null);
        var viewport=Rect(card,"Inventory viewport",new Vector2(.5f,.5f),47,26,444,305);
        viewport.gameObject.AddComponent<Image>().color=Color.clear;
        viewport.gameObject.AddComponent<RectMask2D>();
        var slots=Rect(viewport,"Inventory grid",new Vector2(.5f,1),0,0,430,305);
        slots.pivot=new Vector2(.5f,1);
        var scroll=viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport=viewport;
        scroll.content=slots;
        scroll.horizontal=false;
        scroll.movementType=ScrollRect.MovementType.Clamped;
        var grid=slots.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize=new Vector2(132,74);
        grid.spacing=new Vector2(10,9);
        grid.constraint=GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount=3;
        var use=Action(card,"选择可食用物品",63,-194,181,49,EatInventoryFood,Green);
        UpdateUseButton(use);
        int slot=0;
        for(int k=0;k<items.Length;k++)
        {
            int i=reverseInventory?items.Length-1-k:k;
            bool tool = i==5 || i==6;
            bool seed = i>=FirstSeed && i<FirstSeed+SeedStock.Length;
            if(i==7 || counts[i]==0 || category==1 && (tool || seed) || category==2 && !tool) continue;
            var tile=Frame(slots,"背包格",new Vector2(.5f,.5f),0,0,132,74);
            ItemIcon(tile,i,-39,1,43);
            bool hasIcon=skin.ContainsKey(iconNames[i]);
            Label(tile,items[i]+"\n×"+counts[i]+WashedLabel(i),KitchenOrders.IsDish(i)?14:16,Ink,hasIcon?17:0,0,hasIcon?92:124,67);
            BindInventoryFood(tile,i,use);
            slot++;
        }
        if(garden && category!=1)
        {
            Action(slots,garden.HasCan?"收起浇水壶":"拿起浇水壶",0,0,132,74,()=>
            {
                garden.ToggleCan();
                Open("背包");
            });
            slot++;
        }
        if(category!=2) slot+=ShowChoppedInventory(slots);
        slots.sizeDelta=new Vector2(430,Mathf.Max(305,Mathf.CeilToInt(slot/3f)*83));
        if(slot==0) Label(card,"这个分类还是空的",22,Ink,48,66,420,48);
        Label(card,$"容量  {UsedSlots()} / {capacity}",22,Ink,-184,-194,215,44);
        Action(card,reverseInventory?"默认顺序":"反向排序",234,-194,138,49,()=>{reverseInventory=!reverseInventory;Open("背包");},Green);
    }

    void Shop(RectTransform card)
    {
        Action(card,"杂货",-244,170,146,42,()=>SelectShopTab(false),seedShop?Paper:Amber);
        Action(card,"种子",-87,170,146,42,()=>SelectShopTab(true),seedShop?Amber:Paper);
        int[] stock=seedShop?SeedStock:GeneralStock;
        if (System.Array.IndexOf(stock,selected)<0) selected=stock[0];
        for(int slot=0;slot<stock.Length;slot++)
        {
            int index=stock[slot];
            var product=Action(card,items[index],-244+slot%2*157,110-slot/2*69,146,61,() =>
            {
                selected=index;
                Open("商店");
            },index==selected?Amber:(Color?)null);
            bool hasIcon=index<8 && skin.ContainsKey(iconNames[index]);
            if (hasIcon) ItemIcon(product.transform,index,-48,0,34);
            var title=product.GetComponentInChildren<Text>().rectTransform;
            title.anchoredPosition=new Vector2(hasIcon?17:0,12);
            title.sizeDelta=new Vector2(hasIcon?98:130,26);
            Label(product.transform,prices[index]+" 金币",15,index==selected?Cream:Wood,
                hasIcon?17:0,-13,98,22);
        }
        var sheet=Surface(card,"Purchase details",Middle,171,5,302,374,Light,18);
        Label(sheet,"持有金币   "+coins,19,Wood,0,146,278,38);
        if(selected<8) ItemIcon(sheet,selected,0,90,68);
        Heading(sheet,items[selected],30,Ink,0,33,274,46);
        Label(sheet,selected==7?"增加 4 格背包容量":"购买后放入背包",21,Ink,0,6,300,48);
        Label(sheet,prices[selected]+" 金币",25,Ink,0,-55,275,41);
        Action(sheet,"购买",0,-128,218,53,() =>
        {
            int cost=prices[selected];
            if(coins<cost){Notice("金币不足");return;}
            if(selected==7) capacity+=4;
            else if(!TryAddItem(selected)){Notice("背包空间不足");return;}
            coins-=cost;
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
        message.text=value;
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
        if (contactShade) Destroy(contactShade);
        Time.timeScale=1;
    }
}
