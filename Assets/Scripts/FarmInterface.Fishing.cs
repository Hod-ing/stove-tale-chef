using UnityEngine;
using UnityEngine.UI;

public sealed partial class FarmInterface
{
    const int LakeFish = 3;
    RectTransform fishingPanel;
    Image fishingCharge;
    Text fishingStatus;

    void InstallFishing()
    {
        var pier = GameObject.Find("Lakeshore landing and fishing pier");
        var shore = GameObject.Find("Meadow and lakeshore");
        var lake = shore ? shore.transform.Find("Lake") : null;
        if (pier && lake && lake.TryGetComponent<Renderer>(out var water))
            pier.AddComponent<LakesideFishing>().Initialize(this, player, water.bounds);
    }

    internal bool TryStoreLakeFish()
    {
        // Check the resulting stack count. A partially filled fish stack can still accept one.
        counts[LakeFish]++;
        if (UsedSlots() > capacity)
        {
            counts[LakeFish]--;
            return false;
        }
        Persist();
        return true;
    }

    internal void ShowFishing()
    {
        CloseFishing();
        fishingPanel = Frame(canvas, "钓鱼", new Vector2(1, .5f), -170, 0, 300, 152);
        Label(fishingPanel, "湖畔钓鱼", 25, Ink, 0, 48, 260, 38);
        fishingStatus = Label(fishingPanel, "", 18, Ink, 0, 6, 280, 40);
        var bar = Plate(fishingPanel, "蓄力槽", new Vector2(.5f, .5f), 0, -44, 240, 16, Wood);
        fishingCharge = Plate(bar, "蓄力", new Vector2(.5f, .5f), 0, 0, 232, 10, Green).GetComponent<Image>();
        fishingCharge.type = Image.Type.Filled;
        fishingCharge.fillMethod = Image.FillMethod.Horizontal;
        fishingCharge.fillAmount = 0;
    }

    internal void SetFishingStatus(string status, float progress = 0)
    {
        if (fishingStatus.text != status) fishingStatus.text = status;
        fishingCharge.fillAmount = Mathf.Clamp01(progress);
    }

    internal void ShowFishRelease(System.Action release)
    {
        CloseFishing();
        fishingPanel = Frame(canvas, "背包已满", new Vector2(1, .5f), -174, 0, 314, 188);
        Label(fishingPanel, "背包已满", 25, Ink, 0, 58, 276, 38);
        Label(fishingPanel, "钓到湖鱼 ×1", 19, Ink, 0, 13, 276, 35);
        Action(fishingPanel, "放生", 0, -46, 220, 42, release, Green);
    }

    internal void CloseFishing() => Remove(ref fishingPanel);
    internal void FishingNotice(string result) => Notice(result);
}
