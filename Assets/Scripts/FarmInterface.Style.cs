using UnityEngine;
using UnityEngine.UI;

public sealed partial class FarmInterface
{
    static readonly Vector2 Middle = new Vector2(.5f,.5f);
    static readonly Color Pine = new Color32(25,45,40,243);
    static readonly Color Gold = new Color32(250,199,113,255);
    static readonly Color Sage = new Color32(188,205,189,255);
    static readonly Color Hairline = new Color32(245,224,171,85);
    static readonly Color Cream = new Color32(255,249,229,255);

    RectTransform Surface(Transform parent, string name, Vector2 anchor, float x, float y,
        float w, float h, Color fill, float radius, float shadow=0, float stroke=0, Color? edge=null)
    {
        var rect=Rect(parent,name,anchor,x,y,w,h);
        var panel=rect.gameObject.AddComponent<FarmSurface>();
        panel.color=fill;
        panel.raycastTarget=false;
        panel.radius=radius;
        panel.elevation=shadow;
        panel.stroke=stroke;
        panel.edge=edge ?? Hairline;
        panel.bottomTint=new Color(.965f,.96f,.94f);
        return rect;
    }

    void Fade(RectTransform parent, Color top, Color bottom)
    {
        var rect=Surface(parent,"渐变遮罩",Middle,0,0,0,0,Color.white,0);
        rect.anchorMin=Vector2.zero;
        rect.anchorMax=Vector2.one;
        var layer=rect.GetComponent<FarmSurface>();
        layer.topTint=top;
        layer.bottomTint=bottom;
    }

    Text Heading(Transform parent, string text, int size, Color color, float x, float y,
        float width, float height, TextAnchor alignment=TextAnchor.MiddleCenter)
    {
        var label=Label(parent,text,size,color,x,y,width,height,alignment);
        label.fontStyle=FontStyle.Bold;
        return label;
    }

    void Diamond(Transform parent, float x, float y, float size, Color color)
    {
        Plate(parent,"菱花",Middle,x,y,size,size,color).localRotation=Quaternion.Euler(0,0,45);
    }

    void Hotkey(Transform parent,string key,string caption,float x,float y)
    {
        float width=key.Length>3?58:key.Length>1?44:29;
        var badge=Surface(parent,key,Middle,x,y,width,27,new Color32(245,237,207,30),6,0,1,Hairline);
        Heading(badge,key,16,Gold,0,0,width,26);
        Label(parent,caption,16,Cream,x+width*.5f+36,y,58,25,TextAnchor.MiddleLeft);
    }

    void BuildMenuLayout()
    {
        menu=Full("主菜单",Color.clear);
        Fade(menu,new Color(.03f,.08f,.06f,.03f),new Color(.018f,.06f,.046f,.5f));
        var panel=Frame(menu,"果园厨房",new Vector2(.22f,.5f),0,-36,448,546);
        Icon(panel,"OrchardCottage",0,235,374,190);
        Heading(panel,"灶台物语",65,new Color32(106,57,29,255),0,98,382,91);
        Label(panel,"从厨房小白到大厨",20,Edge,0,42,300,38);
        foreach (int side in new[]{-1,1}) Diamond(panel,side*109,41,6,Amber);
        Action(panel,"开始游戏",0,-26,324,62,RequestNewGame,Green);
        Action(panel,"继续游戏",0,-101,324,58,()=>StartGame(true),Gold).interactable=PlayerPrefs.HasKey(Save+"Game");
        Action(panel,"设置",-85,-179,150,48,()=>Open("设置"));
        Action(panel,"退出游戏",85,-179,150,48,()=>Confirm("确定退出游戏吗？",Quit));
    }

    void BuildHudLayout()
    {
        hud=Full("游戏 HUD",Color.clear);
        var status=Surface(hud,"等级与状态",new Vector2(0,1),172,-76,294,100,Pine,22,9,1);
        var seal=Surface(status,"厨师徽章",Middle,-98,0,70,70,Cream,35,0,3,Gold);
        Icon(seal,"Toque",0,0,57);
        experience=Heading(status,"",18,Cream,33,27,176,30,TextAnchor.MiddleLeft);
        experience.name="经验文字";
        var track=Surface(status,"Experience track",Middle,33,9,176,5,new Color32(80,91,80,255),2);
        experienceFill=Plate(track,"Experience fill",new Vector2(0,.5f),0,0,0,5,Gold).GetComponent<Image>();
        experienceFill.rectTransform.pivot=new Vector2(0,.5f);
        Label(status,"体力 60 / 60",17,Sage,33,-10,176,25,TextAnchor.MiddleLeft);
        Plate(status,"Stamina bar",Middle,33,-29,176,7,Green);

        var ticket=Surface(hud,"今日订单",new Vector2(1,1),-278,-76,232,100,Pine,21,9,1);
        Icon(ticket,"Coins",-91,20,32);
        balance=Label(ticket,"",18,Gold,22,20,162,27,TextAnchor.MiddleLeft);
        balance.name="金币文字";
        order=Heading(ticket,"",19,Cream,0,-16,202,37,TextAnchor.MiddleCenter);
        order.name="订单文字";
        var map=Surface(hud,"简图",new Vector2(1,1),-87,-87,126,126,Pine,63,9,1);
        var island=Surface(map,"田野",Middle,0,0,109,109,new Color32(135,158,110,255),55);
        island.gameObject.AddComponent<Mask>();
        Surface(island,"湖泊",Middle,-33,35,58,64,new Color32(110,171,176,255),30);
        Surface(island,"田埂",Middle,-18,-5,89,5,new Color32(224,198,150,255),2);
        Surface(island,"小径",Middle,14,-40,6,71,new Color32(224,198,150,255),2);
        Surface(island,"农舍",Middle,12,10,22,18,Edge,3,0,1,Cream);
        mapMarker=Rect(island,"Player",Middle,0,0,16,18);
        var arrow=Plate(mapMarker,"朝向",Middle,0,5,8,8,Cream);
        arrow.localRotation=Quaternion.Euler(0,0,45);
        Surface(mapMarker,"位置",Middle,0,0,14,14,Amber,7,2,2,Cream);
        Heading(map,"北",14,Cream,0,46,24,20);

        var runHint=Surface(hud,"跑步提示",new Vector2(0,0),101,51,150,48,Pine,18,4,1);
        Hotkey(runHint,"Shift","跑步",-30,0);
        var belt=Surface(hud,"随身物品",new Vector2(.5f,0),0,79,572,118,Pine,23,10,1);
        for(int i=0;i<beltItems.Length;i++)
        {
            float x=(i-2.5f)*91;
            var slot=Surface(belt,"物品",Middle,x,17,82,54,Cream,13);
            if (beltItems[i]==4) Icon(slot,"Cloche",-13,0,45);
            else ItemIcon(slot,beltItems[i],-13,0,45);
            beltCounts[i]=Heading(slot,"",16,Ink,23,-9,38,28);
            beltCounts[i].name="数量 "+(i+1);
        }
        string[] keys={"B","R","J","M","Esc"};
        for(int i=0;i<keys.Length;i++) Hotkey(belt,keys[i],i==4?"暂停":modules[i],-231+i*104,-29);
    }

    static string ModuleIcon(string name)
    {
        switch(name)
        {
            case "背包": return "Satchel";
            case "菜谱": return "Cookbook";
            case "任务": return "Order";
            case "商店": return "Market";
            case "操作设置":
            case "设置": return "Gear";
            case "鱼类图鉴": return "Koi";
            case "牧场手账": return "Wool";
            case "街坊来信": return "Order";
            case "村庄生活":
            case "村庄手册": return "Cookbook";
            case "成长手册":
            case "村庄庆典": return "MasterChef";
            case "灯火夜市": return "Market";
            default: return "Toque";
        }
    }

    void DecorateTitle(RectTransform card,string name)
    {
        var title=FarmSceneUi.Find<Text>(card,"模块标题");
        title.rectTransform.anchoredPosition=new Vector2(26,247);
        if(name=="任务")Icon(card,"Order",-80,247,49);
        else if(name=="旧矿洞")Model(card,"PitPick",-12-name.Length*17,247,57);
        else if(name=="等级奖励")Model(card,"CoinStack",-12-name.Length*17,247,56);
        else if(name=="今日菜单" || name=="庭院餐厅")Model(card,"Plate06",-12-name.Length*17,247,64);
        else Icon(card,ModuleIcon(name),-12-name.Length*17,247,48);
    }

    RectTransform BuildModuleLayout(string name)
    {
        modal=Full(name,new Color(.025f,.071f,.052f,.57f));
        var card=Frame(modal,"模块面板",Middle,0,0,876,628);
        var title=Heading(card,name,34,Ink,0,247,430,55);
        title.name="模块标题";
        foreach(int sign in new[]{-1,1})
        {
            Diamond(card,sign*122,247,7,Amber);
            Plate(card,"标题线",Middle,sign*211,247,149,1.5f,new Color32(174,109,50,154));
        }
        Action(card,"×",374,249,48,48,ReturnLayer,Amber);
        return card;
    }
}
