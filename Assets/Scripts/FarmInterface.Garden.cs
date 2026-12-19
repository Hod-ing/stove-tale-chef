using UnityEngine;

public sealed partial class FarmInterface
{
    const int FirstSeed = 12;
    static readonly int[] GeneralStock = {2,7,0,1,8,9,3,KitchenOrders.Feed};
    static readonly int[] SeedStock = {12,13,14,15};
    GardenPlots garden;
    bool seedShop,pantryShop;
    static readonly int[] PantryStock={38,39,41,42,43,44,52,53,10,11};

    void InstallGarden()
    {
        var beds = GameObject.Find("Raised vegetable beds");
        if (!beds) return;
        garden = beds.AddComponent<GardenPlots>();
        garden.Initialize(this, player);
    }

    void SelectShopTab(bool seeds)
    {
        pantryShop=false;
        seedShop = seeds;
        selected = (seeds ? SeedStock : GeneralStock)[0];
        Open("商店");
    }

    internal string CropName(int item) => items[item];
    internal bool HasSeed(int crop) => counts[FirstSeed + crop] > 0;
    internal bool TryUseSeed(int crop) => TryRemoveItem(FirstSeed + crop, 1);
    internal void SaveGardenProgress() => Persist();
    internal void GardenNotice(string text) => Notice(text);
}
