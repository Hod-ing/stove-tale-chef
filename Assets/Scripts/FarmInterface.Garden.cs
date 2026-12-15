using UnityEngine;

public sealed partial class FarmInterface
{
    const int FirstSeed = 12;
    static readonly int[] GeneralStock = {2,5,6,7,0,1,8,9,3};
    static readonly int[] SeedStock = {12,13,14,15};
    GardenPlots garden;
    bool seedShop;

    void InstallGarden()
    {
        var beds = GameObject.Find("Raised vegetable beds");
        if (!beds) return;
        garden = beds.AddComponent<GardenPlots>();
        garden.Initialize(this, player);
    }

    void SelectShopTab(bool seeds)
    {
        seedShop = seeds;
        selected = (seeds ? SeedStock : GeneralStock)[0];
        Open("商店");
    }

    internal string CropName(int item) => items[item];
    internal bool HasSeed(int crop) => counts[FirstSeed + crop] > 0;
    internal void UseSeed(int crop) => counts[FirstSeed + crop]--;
    internal void SaveGardenProgress() => Persist();
    internal void GardenNotice(string text) => Notice(text);

    internal bool TryPickCrop(int item)
    {
        counts[item]++;
        if (UsedSlots() <= capacity) return true;
        counts[item]--;
        return false;
    }
}
