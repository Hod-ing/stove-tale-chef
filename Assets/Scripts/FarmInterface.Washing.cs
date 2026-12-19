using UnityEngine;
using UnityEngine.UI;

public sealed partial class FarmInterface
{
    readonly int[] washed = new int[items.Length];
    readonly int[] pristine = new int[items.Length];
    Image washFill;
    Text washProgress;

    public int BoardCount(int index) => VillageLife.Prep(index)==VillageLife.Preparation.Trim?
        counts[index]:VillageLife.NeedsCut(index)?WashedCount(index):0;

    public int UnwashedCount(int index) => Mathf.Max(0,counts[index]-washed[index]);
    public int WashedCount(int index) => Mathf.Min(counts[index],washed[index]);
    public string MarkWashed(CuttingIngredient item,bool excellent)
    {
        int i=item.inventoryIndex;
        if(UnwashedCount(i)==0) return "背包里的未洗食材已用完";
        washed[i]++;
        SelectStock(i);
        if(excellent) pristine[i]++;
        Persist();
        string next=VillageLife.NeedsCut(i)?"去砧板按 E 切配":"可以去灶台做菜了";
        return $"{(excellent?"清透":"洁净")}  {item.displayName} ×1\n已洗 {washed[i]} 份  {next}";
    }

    void LoadWashing(bool resume)
    {
        for(int i=0;i<counts.Length;i++)
        {
            washed[i]=resume?Mathf.Clamp(PlayerPrefs.GetInt(Save+"Washed"+i),0,counts[i]):0;
            pristine[i]=resume?Mathf.Clamp(PlayerPrefs.GetInt(Save+"Pristine"+i),0,washed[i]):0;
        }
    }

    void SaveWashing()
    {
        for(int i=0;i<counts.Length;i++)
        {
            PlayerPrefs.SetInt(Save+"Washed"+i,washed[i]);
            PlayerPrefs.SetInt(Save+"Pristine"+i,pristine[i]);
        }
    }

    void ConsumeWashed(int index,int quantity)
    {
        int remove=Mathf.Min(quantity,washed[index]);
        washed[index]-=remove;
        pristine[index]=Mathf.Min(pristine[index],washed[index]);
    }

    string WashedLabel(int index)
        => washed[index]==0?"":pristine[index]==0?$"\n已洗 {washed[index]}":$"\n洁净 {washed[index]-pristine[index]} / 清透 {pristine[index]}";

    public void ShowWashing(CuttingIngredient item)
    {
        CloseChopping();
        choppingPanel=Frame(canvas,"洗菜",new Vector2(1,.5f),-171,0,302,215);
        ItemIcon(choppingPanel,item.inventoryIndex,-99,64,39);
        Label(choppingPanel,"清洗  "+item.displayName,23,Ink,21,64,202,38);
        var track=Plate(choppingPanel,"清洁度底槽",new Vector2(.5f,.5f),0,16,246,28,Wood);
        washFill=Plate(track,"清洁度",new Vector2(0,.5f),0,0,0,20,new Color32(75,153,139,255)).GetComponent<Image>();
        washFill.rectTransform.pivot=new Vector2(0,.5f);
        washProgress=Label(choppingPanel,"",18,Ink,0,-19,260,28);
        Label(choppingPanel,"按住左键，轻轻左右拖动\nEsc 取消",18,Ink,0,-65,267,54);
        UpdateWashing(0);
    }

    public void UpdateWashing(float progress)
    {
        washFill.rectTransform.sizeDelta=new Vector2(246*Mathf.Clamp01(progress),20);
        washProgress.text=$"清洁度 {Mathf.RoundToInt(progress*100)}%";
    }
}
