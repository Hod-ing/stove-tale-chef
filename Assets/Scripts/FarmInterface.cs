using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed partial class FarmInterface : MonoBehaviour
{
    const string Save = "KitchenStory.UI.";
    static readonly Color Ink = new Color32(76,43,25,255);
    static readonly Color Wood = new Color32(119,70,34,255);
    static readonly Color Edge = new Color32(162,101,48,255);
    static readonly Color Paper = new Color32(255,226,173,255);
    static readonly Color Light = new Color32(255,240,204,255);
    static readonly Color Green = new Color32(99,132,44,255);
    static readonly Color Amber = new Color32(213,117,25,255);

    static readonly string[] items = {"萝卜","苹果","盐","湖鱼","炒萝卜","钓竿","铁锅","背包扩容","番茄","土豆","卷心菜","南瓜","萝卜种子","番茄种子","卷心菜种子","南瓜种子"};
    readonly int[] counts = new int[items.Length];
    readonly int[] prices = {8,10,5,20,0,55,75,45,9,10,12,16,4,5,5,6};
    readonly string[] modules = {"背包","菜谱","任务","商店"};
    readonly string[] iconNames = {"Carrot","Apple","Salt","Fish","Dish","Rod","Pan","Bag","Apple","Carrot","Apple","Carrot","","","",""};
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
    bool playing, delivered;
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
        ShowMenu();
    }

    void LoadStyle()
    {
        foreach (var sprite in Resources.LoadAll<Sprite>("FarmUiSkin"))
            skin.Add(sprite.name,sprite);
        if(Application.isPlaying)
            font = Font.CreateDynamicFontFromOSFont(new[] {"Microsoft YaHei UI","Microsoft YaHei","SimHei","Noto Sans CJK SC","Arial"},32);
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
        if (toast && toast.gameObject.activeSelf && Time.unscaledTime >= toastUntil) toast.gameObject.SetActive(false);
        if (mapMarker && playing)
        {
            Vector3 p = player.transform.position;
            mapMarker.anchoredPosition = new Vector2(Mathf.Clamp(p.x * 2,-62,62),Mathf.Clamp(p.z * 2-12,-53,48));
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
        var outer = Plate(parent,name,anchor,x,y,width,height,Wood);
        if (ApplySkin(outer,"Parchment")) return outer;
        Plate(outer,"Oak bevel",new Vector2(.5f,.5f),0,0,width-9,height-9,Edge);
        Plate(outer,"Parchment",new Vector2(.5f,.5f),0,0,width-25,height-25,Paper);
        foreach (int side in new[] {-1,1})
        foreach (int end in new[] {-1,1})
            Plate(outer,"Brass stud",new Vector2(.5f,.5f),side*(width/2-10),end*(height/2-10),7,7,new Color32(239,178,74,255));
        return outer;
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
        var rect = Plate(parent,caption,new Vector2(.5f,.5f),x,y,width,height,Wood);
        var face = Plate(rect,"Button face",new Vector2(.5f,.5f),0,2,width-5,height-6,color ?? Paper);
        if (ApplySkin(face,color==Green?"ButtonGreen":color==Amber?"ButtonAmber":color==Edge?"Heading":"ButtonPaper"))
            rect.GetComponent<Image>().color=Color.clear;
        var image = face.GetComponent<Image>();
        image.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.highlightedColor = new Color(1,.89f,.66f);
        colors.pressedColor = new Color(.77f,.66f,.46f);
        button.colors = colors;
        Label(rect,caption,height >= 50 ? 25 : 20,color.HasValue ? Light : Ink,0,1,width-10,height-4).fontStyle=FontStyle.Bold;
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
        if(layout)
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

    void BuildMenuLayout()
    {
        menu = Full("主菜单",new Color(.12f,.07f,.03f,.16f));
        var title = Frame(menu,"Title sign",new Vector2(.50f,.75f),0,0,560,174);
        ApplySkin(title,"Heading");
        Label(title,"灶台物语",72,Light,0,18,520,94).fontStyle=FontStyle.Bold;
        var ribbon = Plate(title,"Title ribbon",new Vector2(.5f,.5f),0,-63,400,46,new Color32(153,63,33,255));
        Label(ribbon,"从厨房小白到大厨",25,Light,0,0,384,42);
        var links = Rect(menu,"Main menu actions",new Vector2(.77f,.42f),0,0,260,300);
        Action(links,"开始游戏",0,102,240,62,RequestNewGame,Amber);
        Action(links,"继续游戏",0,32,240,56,() => StartGame(true)).interactable=PlayerPrefs.HasKey(Save+"Game");
        Action(links,"设置",0,-34,240,56,() => Open("设置"));
        Action(links,"退出游戏",0,-100,240,56,() => Confirm("确定退出游戏吗？",Quit));
    }

    void StartGame(bool resume)
    {
        coins=resume?PlayerPrefs.GetInt(Save+"Coins"):60;
        delivered=resume && PlayerPrefs.GetInt(Save+"Delivered")==1;
        capacity=resume?PlayerPrefs.GetInt(Save+"Capacity",8):8;
        for(int i=0;i<counts.Length;i++)
            counts[i]=resume?PlayerPrefs.GetInt(Save+"Item"+i):i==0?4:i==1?2:i==2?2:i==6?1:0;
        LoadChopping(resume);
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
        if(layout)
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
        RefreshHud();
    }

    void BuildHudLayout()
    {
        hud=Full("游戏 HUD",Color.clear);
        var status=Frame(hud,"等级与状态",new Vector2(0,1),190,-71,330,100);
        Plate(status,"Experience track",new Vector2(.5f,.5f),0,20,290,28,Light);
        experienceFill=Plate(status,"Experience fill",new Vector2(.5f,.5f),0,20,290,28,Amber).GetComponent<Image>();
        experienceFill.sprite=Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd");
        experienceFill.type=Image.Type.Filled;
        experienceFill.fillMethod=Image.FillMethod.Horizontal;
        experience=Label(status,"",19,Ink,0,20,275,29,TextAnchor.MiddleLeft);
        experience.name="经验文字";
        Plate(status,"Stamina bar",new Vector2(.5f,.5f),0,-18,290,25,Green);
        Label(status,"体力 60 / 60",17,Light,0,-18,250,27);
        var wallet=Frame(hud,"金币和订单",new Vector2(1,1),-378,-76,255,110);
        balance=Label(wallet,"",22,Ink,0,22,215,33);
        balance.name="金币文字";
        order=Label(wallet,"",18,Ink,0,-18,220,38);
        order.name="订单文字";
        var map=Frame(hud,"简图",new Vector2(1,1),-143,-108,175,165);
        Plate(map,"Fields",new Vector2(.5f,.5f),0,0,146,136,new Color32(136,155,76,255));
        Plate(map,"Lake",new Vector2(.5f,.5f),-37,31,62,46,new Color32(89,155,157,255));
        Plate(map,"Farmhouse",new Vector2(.5f,.5f),12,-7,21,16,Wood);
        mapMarker=Plate(map,"Player",new Vector2(.5f,.5f),0,0,8,13,Light);
        Label(map,"北",16,Light,0,53,40,21);
        var belt=Frame(hud,"快捷栏",new Vector2(.5f,0),0,62,700,76);
        for(int i=0;i<beltItems.Length;i++)
        {
            var slot=Plate(belt,"Quick slot",new Vector2(.5f,.5f),(i-2.5f)*110,0,103,60,Light);
            ApplySkin(slot,"ButtonPaper");
            ItemIcon(slot,beltItems[i],-16,1,40);
            Label(slot,(i+1).ToString(),13,Ink,-39,20,22,16);
            beltCounts[i]=Label(slot,"",17,Ink,24,-4,48,34);
            beltCounts[i].name="数量 "+(i+1);
        }
        Label(belt,"B 背包     R 菜谱     J 任务     M 商店     Esc 暂停",18,Light,0,62,730,30)
            .gameObject.AddComponent<Shadow>().effectColor=Ink;
    }

    void RefreshHud()
    {
        if (!hud) return;
        balance.text="金币   "+coins;
        order.text=delivered?"当前订单已交付":"追踪 · 炒萝卜 × 1";
        int xp=(delivered?100:0)+choppingExperience;
        int level=xp>=220?3:xp>=100?2:1;
        int next=xp>=220?370:xp>=100?220:100;
        experience.text=$"等级 {level}     经验 {xp} / {next}";
        experienceFill.fillAmount=Mathf.Clamp01((float)xp/next);
        for(int i=0;i<beltItems.Length;i++) beltCounts[i].text="×"+counts[beltItems[i]];
    }

    void Persist()
    {
        if (!playing) return;
        PlayerPrefs.SetInt(Save+"Game",1);
        PlayerPrefs.SetInt(Save+"Coins",coins);
        PlayerPrefs.SetInt(Save+"Delivered",delivered?1:0);
        PlayerPrefs.SetInt(Save+"Capacity",capacity);
        for(int i=0;i<counts.Length;i++) PlayerPrefs.SetInt(Save+"Item"+i,counts[i]);
        Vector3 p=player.transform.position;
        PlayerPrefs.SetFloat(Save+"X",p.x);
        PlayerPrefs.SetFloat(Save+"Y",p.y);
        PlayerPrefs.SetFloat(Save+"Z",p.z);
        SaveChopping();
        if (garden) garden.Save();
        PlayerPrefs.Save();
        RefreshHud();
    }

    void Open(string name)
    {
        Remove(ref modal);
        screen=name;
        player.MenusOpen=true;
        player.SetCursor();
        if(playing) Time.timeScale=0;
        var layout=canvas.GetComponent<FarmSceneUi>();
        RectTransform card;
        if(layout)
        {
            modal=layout.Copy(layout.Module,font);
            card=FarmSceneUi.Find<RectTransform>(modal,"模块面板");
            FarmSceneUi.Find<Text>(card,"模块标题").text=name;
            Bind(card,"×",Back);
        }
        else card=BuildModuleLayout(name);
        PopulateModule(name,card);
    }

    RectTransform BuildModuleLayout(string name)
    {
        modal=Full(name,new Color(.14f,.08f,.03f,.44f));
        var card=Frame(modal,"模块面板",new Vector2(.5f,.5f),0,0,730,540);
        var heading=Plate(card,"Wooden heading",new Vector2(.5f,.5f),0,249,285,55,Wood);
        ApplySkin(heading,"Heading");
        var title=Label(heading,name,32,Light,0,0,275,52);
        title.name="模块标题";
        title.fontStyle=FontStyle.Bold;
        Action(card,"×",329,235,42,42,Back,Edge);
        return card;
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
        Remove(ref modal);
        screen=null;
        Time.timeScale=1;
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

    int UsedSlots()
    {
        int used=0;
        foreach(int count in counts) used+=Mathf.CeilToInt(count/5f);
        return used+ChoppedSlots();
    }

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
        int slot=0;
        for(int k=0;k<items.Length;k++)
        {
            int i=selected==1?items.Length-1-k:k;
            if(i==7 || counts[i]==0 || category==1 && (i==5 || i==6 || i>=FirstSeed) || category==2 && i!=5 && i!=6) continue;
            var tile=Frame(slots,"背包格",new Vector2(.5f,.5f),0,0,132,74);
            ItemIcon(tile,i,-39,1,43);
            bool hasIcon=skin.ContainsKey(iconNames[i]);
            Label(tile,items[i]+"\n×"+counts[i]+WashedLabel(i),16,Ink,hasIcon?17:0,0,hasIcon?92:124,67);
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
        Label(card,$"容量  {UsedSlots()} / {capacity}",22,Ink,-118,-194,242,44);
        Action(card,selected==1?"按默认整理":"按类别整理",192,-194,161,49,()=>{selected=1-selected;Open("背包");},Green);
    }

    void Recipe(RectTransform card)
    {
        var recipeTab=Plate(card,"Selected recipe",new Vector2(.5f,.5f),-226,128,174,55,Amber);
        Label(recipeTab,"盐炒萝卜",24,Light,0,0,165,48);
        Label(card,"清汤鱼 · 未解锁\n\n菌菇炖肉 · 未解锁",21,Ink,-213,9,202,126,TextAnchor.UpperLeft);
        var sheet=Plate(card,"Recipe sheet",new Vector2(.5f,.5f),104,5,407,357,Light);
        ItemIcon(sheet,4,-109,116,67);
        Label(sheet,"盐炒萝卜",32,Ink,35,117,262,50).fontStyle=FontStyle.Bold;
        Label(sheet,$"所需食材\n萝卜  2 / 已有 {counts[0]}\n盐      1 / 已有 {counts[2]}",23,Ink,0,26,322,113,TextAnchor.MiddleLeft);
        Label(sheet,"切成薄片，热锅快炒，再撒一撮盐。",19,Ink,0,-60,366,48);
        Action(sheet,"烹饪一份",0,-123,208,51,() =>
        {
            if(counts[0]<2 || counts[2]<1){Notice("食材不足");return;}
            counts[0]-=2;
            counts[2]--;
            counts[4]++;
            if(UsedSlots()>capacity)
            {
                counts[0]+=2;
                counts[2]++;
                counts[4]--;
                Notice("背包空间不足");
                return;
            }
            ConsumeWashed(0,2);
            Persist();
            Open("菜谱");
            Notice("获得  盐炒萝卜 × 1");
        },Green);
    }

    void Tasks(RectTransform card)
    {
        var task=Plate(card,"Order",new Vector2(.5f,.5f),0,46,625,226,Light);
        Label(task,"村民的晚饭",31,Ink,-104,70,350,47,TextAnchor.MiddleLeft).fontStyle=FontStyle.Bold;
        Label(task,"萝卜婶要一份盐炒萝卜。\n奖励  30 金币    100 经验",23,Ink,-54,2,465,79,TextAnchor.MiddleLeft);
        Action(task,delivered?"已交付":"交付炒萝卜",189,-69,171,44,() =>
        {
            if(delivered)return;
            if(counts[4]==0){Notice("先去菜谱制作一份盐炒萝卜");return;}
            counts[4]--;
            delivered=true;
            coins+=30;
            Persist();
            Open("任务");
            Notice("订单完成  +30 金币  +100 经验");
        },Green).interactable=!delivered;
    }

    void Shop(RectTransform card)
    {
        Action(card,"杂货",-219,164,126,38,()=>SelectShopTab(false),seedShop?Paper:Amber);
        Action(card,"种子",-87,164,126,38,()=>SelectShopTab(true),seedShop?Amber:Paper);
        int[] stock=seedShop?SeedStock:GeneralStock;
        if (System.Array.IndexOf(stock,selected)<0) selected=stock[0];
        for(int slot=0;slot<stock.Length;slot++)
        {
            int index=stock[slot];
            var product=Action(card,items[index]+"  "+prices[index],-219+slot%2*132,111-slot/2*60,126,54,() =>
            {
                selected=index;
                Open("商店");
            },index==selected?Amber:(Color?)null);
            if(skin.ContainsKey(iconNames[index]))
            {
                ItemIcon(product.transform,index,-43,2,26);
                product.GetComponentInChildren<Text>().rectTransform.anchoredPosition=new Vector2(12,1);
            }
        }
        var sheet=Plate(card,"Purchase details",new Vector2(.5f,.5f),152,15,343,365,Light);
        Label(sheet,"金币   "+coins,21,Ink,0,133,290,38);
        Label(sheet,items[selected],34,Ink,0,65,290,55).fontStyle=FontStyle.Bold;
        Label(sheet,selected==7?"增加 4 格背包容量":"购买后放入背包",21,Ink,0,6,300,48);
        Label(sheet,prices[selected]+" 金币",25,Ink,0,-55,275,41);
        Action(sheet,"购买",0,-121,185,52,() =>
        {
            int cost=prices[selected];
            if(coins<cost){Notice("金币不足");return;}
            if(selected==7) capacity+=4;
            else
            {
                counts[selected]++;
                if(UsedSlots()>capacity){counts[selected]--;Notice("背包空间不足");return;}
            }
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
            var panel=Frame(canvas,"通知",new Vector2(.5f,1),0,-57,455,60);
            toast=panel.gameObject.AddComponent<CanvasGroup>();
            toast.blocksRaycasts=false;
            message=Label(panel,value,21,Ink,0,0,426,48);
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

    void OnDestroy() => Time.timeScale=1;
}








