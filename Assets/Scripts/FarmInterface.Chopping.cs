using System;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class FarmInterface
{
    readonly int[,] chopped = new int[items.Length,4];
    int choppingExperience;
    RectTransform choppingPanel, stationHint, marker;
    Text choppingClock, choppingFeedback, hintText;
    public bool ChoppingActive { get; set; }
    public bool CanApproachBoard => playing && !modal && !ChoppingActive && player.IsWalking;
    public int IngredientCount(int index) => counts[index];

    void LoadChopping(bool resume)
    {
        LoadWashing(resume);
        choppingExperience=resume?PlayerPrefs.GetInt(Save+"ChopXp"):0;
        for(int i=0;i<counts.Length;i++)
        for(int q=0;q<4;q++)
            chopped[i,q]=resume?PlayerPrefs.GetInt(Save+$"Chop{i}.{q}"):0;
    }

    void SaveChopping()
    {
        SaveWashing();
        PlayerPrefs.SetInt(Save+"ChopXp",choppingExperience);
        for(int i=0;i<counts.Length;i++)
        for(int q=0;q<4;q++)
            PlayerPrefs.SetInt(Save+$"Chop{i}.{q}",chopped[i,q]);
    }

    int ChoppedSlots()
    {
        int slots=0;
        foreach(int count in chopped) slots+=(count+4)/5;
        return slots;
    }

    public bool CanFitChopping(int index,int quantity)
    {
        if(quantity<1 || WashedCount(index)<quantity) return false;
        int currentSlots=UsedSlots();
        int rawSlots=(counts[index]+4)/5;
        for(int q=0;q<4;q++)
        {
            var quality=(ChopQuality)q;
            Output(quantity,quality,out int spent,out int added);
            int used=currentSlots-rawSlots+(counts[index]-spent+4)/5
                -(chopped[index,q]+4)/5+(chopped[index,q]+added+4)/5;
            if(used>capacity) return false;
        }
        return true;
    }

    public static void Output(int quantity, ChopQuality quality, out int spent, out int added)
    {
        spent=quality==ChopQuality.Failed?1:quantity;
        added=quality==ChopQuality.Failed?(quantity==1?1:0):
            quality==ChopQuality.Normal?Mathf.Max(1,quantity-1):quantity;
    }

    public string SettleChopping(CuttingIngredient ingredient,int quantity,ChopQuality quality)
    {
        int index=ingredient.inventoryIndex;
        if(!CanFitChopping(index,quantity)) return "背包或食材已改变，本轮未扣除";
        Output(quantity,quality,out int spent,out int added);
        ConsumeWashed(index,spent);
        counts[index]-=spent;
        chopped[index,(int)quality]+=added;
        int xp=quality==ChopQuality.Failed?0:ingredient.experience+(int)quality-1;
        choppingExperience+=xp;
        Persist();
        if(quality==ChopQuality.Failed)
            return quantity==1?$"失败 · {ingredient.displayName} ×1（受损）":$"失败 · 损耗 {ingredient.displayName} ×1，返还 ×{quantity-1}";
        return $"{QualityName(quality)} · {ingredient.displayName} ×{added}  +{xp}经验";
    }

    static string QualityName(ChopQuality quality)
    {
        switch(quality)
        {
            case ChopQuality.Perfect: return "完美";
            case ChopQuality.Good: return "良好";
            case ChopQuality.Normal: return "普通";
            default: return "受损";
        }
    }

    int ShowChoppedInventory(RectTransform grid)
    {
        int shown=0;
        for(int i=0;i<counts.Length;i++)
        for(int q=0;q<4;q++)
        {
            if(chopped[i,q]==0) continue;
            var tile=Frame(grid,"切配食材",new Vector2(.5f,.5f),0,0,132,74);
            Label(tile,$"{items[i]} · {QualityName((ChopQuality)q)}\n×{chopped[i,q]}",16,Ink,0,0,125,62);
            shown++;
        }
        return shown;
    }

    Component hintOwner;
    public void HintAtBoard(string text,Component owner)
    {
        if(string.IsNullOrEmpty(text))
        {
            if(stationHint && hintOwner==owner) stationHint.gameObject.SetActive(false);
            return;
        }
        if(!stationHint)
        {
            stationHint=Frame(canvas,"砧板交互提示",new Vector2(.5f,.5f),0,-130,460,74);
            hintText=Label(stationHint,text,20,Ink,0,0,440,64);
        }
        hintOwner=owner;
        hintText.text=text;
        stationHint.gameObject.SetActive(true);
    }

    public void ShowChopping(CuttingIngredient ingredient,int batch,string controls)
    {
        Remove(ref choppingPanel);
        choppingPanel=Frame(canvas,"切菜",new Vector2(1,.5f),-145,0,250,450);
        Label(choppingPanel,$"{ingredient.displayName} ×{batch}",25,Ink,0,190,230,40);
        choppingClock=Label(choppingPanel,"",21,Ink,0,151,220,34);
        Plate(choppingPanel,"Timing rail",new Vector2(.5f,.5f),0,-8,46,262,Wood);
        const float height=248, center=-8;
        void Band(string name,Vector2 range,Color color,float width)
        {
            float y=center+((range.x+range.y)*.5f-.5f)*height;
            Plate(choppingPanel,name,new Vector2(.5f,.5f),0,y,width,(range.y-range.x)*height,color);
        }
        Band("失败区",new Vector2(0,1),new Color32(177,63,42,255),34);
        Band("普通区",ingredient.yellow,new Color32(224,168,44,255),34);
        Band("良好区",ingredient.green,Green,34);
        Band("完美区",ingredient.perfect,new Color32(120,160,69,255),34);
        marker=Plate(choppingPanel,"自动移动标记",new Vector2(.5f,.5f),0,-132,65,7,Ink);
        choppingFeedback=Label(choppingPanel,controls,18,Ink,0,-171,235,66);
        choppingFeedback.horizontalOverflow=HorizontalWrapMode.Wrap;
    }

    public void UpdateChopping(float remaining,float position)
    {
        choppingClock.text=$"剩余 {remaining:0.0} 秒";
        marker.anchoredPosition=new Vector2(0,-132+248*Mathf.Clamp01(position));
    }

    public void ChoppingResult(string result,Action again,Action exit) => KitchenResult("切菜结果",result,"继续切菜",again,exit);

    public void KitchenResult(string title,string result,string repeat,Action again,Action exit)
    {
        Remove(ref choppingPanel);
        choppingPanel=Frame(canvas,title,new Vector2(1,.5f),-186,0,326,235);
        Label(choppingPanel,title,27,Ink,0,79,290,36);
        Label(choppingPanel,result,19,Ink,0,19,283,69);
        if(again!=null) Action(choppingPanel,repeat,0,-41,232,42,again,Green);
        Action(choppingPanel,"退出",0,-88,232,38,exit);
    }
    public void CloseChopping() => Remove(ref choppingPanel);
}


