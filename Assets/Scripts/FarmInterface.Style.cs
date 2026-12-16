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
        float width=key.Length>1?44:29;
        var badge=Surface(parent,key,Middle,x,y,width,27,new Color32(245,237,207,30),6,0,1,Hairline);
        Heading(badge,key,16,Gold,0,0,width,26);
        Label(parent,caption,16,Cream,x+width*.5f+36,y,58,25,TextAnchor.MiddleLeft);
    }

    void BuildMenuLayout()
    {
        menu=Full("主菜单",Color.clear);
        Fade(menu,new Color(.03f,.08f,.06f,.03f),new Color(.018f,.06f,.046f,.5f));
        var panel=Surface(menu,"农舍招牌",new Vector2(.215f,.50f),0,0,398,554,Pine,31,21,1.5f);
        ItemIcon(panel,4,0,200,84);
        foreach(int sign in new[]{-1,1})
        {
            Plate(panel,"麦穗",Middle,sign*98,200,82,2,Hairline);
            Diamond(panel,sign*58,200,6,Gold);
        }
        Heading(panel,"灶台物语",64,Cream,0,118,372,94);
        Label(panel,"从厨房小白到大厨",21,Gold,0,58,320,36);
        Action(panel,"开始游戏",0,-24,300,62,RequestNewGame,Gold);
        Action(panel,"继续游戏",0,-100,300,56,()=>StartGame(true),Green).interactable=PlayerPrefs.HasKey(Save+"Game");
        Plate(panel,"分隔线",Middle,0,-162,298,1,Hairline);
        Action(panel,"设  置",-79,-209,138,46,()=>Open("设置"),Pine);
        Action(panel,"退出游戏",79,-209,138,46,()=>Confirm("确定退出游戏吗？",Quit),Pine);
    }

    void BuildHudLayout()
    {
        hud=Full("游戏 HUD",Color.clear);
        var status=Surface(hud,"等级与状态",new Vector2(0,1),172,-76,294,100,Pine,22,9,1);
        var seal=Surface(status,"厨师徽章",Middle,-98,0,70,70,Cream,35,0,3,Gold);
        ItemIcon(seal,6,0,0,55);
        experience=Heading(status,"",18,Cream,33,27,176,30,TextAnchor.MiddleLeft);
        experience.name="经验文字";
        var track=Surface(status,"Experience track",Middle,33,9,176,5,new Color32(80,91,80,255),2);
        experienceFill=Plate(track,"Experience fill",new Vector2(0,.5f),0,0,0,5,Gold).GetComponent<Image>();
        experienceFill.rectTransform.pivot=new Vector2(0,.5f);
        Label(status,"体力 60 / 60",17,Sage,33,-10,176,25,TextAnchor.MiddleLeft);
        Plate(status,"Stamina bar",Middle,33,-29,176,7,Green);

        var ticket=Surface(hud,"今日订单",new Vector2(1,1),-278,-76,232,100,Pine,21,9,1);
        Diamond(ticket,-91,20,8,Gold);
        balance=Label(ticket,"",18,Gold,11,20,180,27,TextAnchor.MiddleLeft);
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

        var belt=Surface(hud,"随身物品",new Vector2(.5f,0),0,79,572,118,Pine,23,10,1);
        for(int i=0;i<beltItems.Length;i++)
        {
            float x=(i-2.5f)*91;
            var slot=Surface(belt,"物品",Middle,x,17,82,54,Cream,13);
            ItemIcon(slot,beltItems[i],-12,0,44);
            beltCounts[i]=Heading(slot,"",16,Ink,23,-9,38,28);
            beltCounts[i].name="数量 "+(i+1);
        }
        string[] keys={"B","R","J","M","Esc"};
        for(int i=0;i<keys.Length;i++) Hotkey(belt,keys[i],i==4?"暂停":modules[i],-231+i*104,-29);
    }

    RectTransform BuildModuleLayout(string name)
    {
        modal=Full(name,new Color(.025f,.071f,.052f,.57f));
        var card=Frame(modal,"模块面板",Middle,0,0,740,578);
        var title=Heading(card,name,34,Pine,-4,238,550,55);
        title.name="模块标题";
        foreach(int sign in new[]{-1,1})
        {
            Diamond(card,sign*99,237,7,Amber);
            Plate(card,"标题线",Middle,sign*182,237,134,1,new Color32(190,159,111,157));
        }
        Action(card,"×",318,238,47,47,Back);
        return card;
    }
}
