using UnityEngine;
using UnityEngine.UI;

public sealed partial class FarmInterface
{
    int inventorySelection = -1;
    bool reverseInventory;

    bool TryAddItem(int item)
    {
        counts[item]++;
        if (UsedSlots() <= capacity) return true;
        counts[item]--;
        return false;
    }

    bool TryRemoveItem(int item, int quantity)
    {
        if (counts[item] < quantity) return false;
        int washedToUse = Mathf.Max(0, quantity - UnwashedCount(item));
        ConsumeWashed(item, washedToUse);
        counts[item] -= quantity;
        return true;
    }

    static bool CanEat(int item) => item == 0 || item == 1 || KitchenOrders.IsDish(item) || item == 8 || item == 10;

    void BindInventoryFood(RectTransform tile, int item, Button use)
    {
        if (!CanEat(item)) return;
        var face = tile.GetComponent<Image>();
        face.raycastTarget = true;
        var button = tile.gameObject.AddComponent<Button>();
        button.targetGraphic = face;
        button.onClick.AddListener(() =>
        {
            inventorySelection = item;
            UpdateUseButton(use);
        });
    }

    void UpdateUseButton(Button use)
    {
        bool available = CanEat(inventorySelection) && counts[inventorySelection] > 0 && category != 2;
        use.interactable = available;
        var caption = use.GetComponentInChildren<Text>();
        caption.fontSize = available && KitchenOrders.IsDish(inventorySelection) ? 16 : 20;
        caption.text = available ? $"食用 {items[inventorySelection]} ×1" : "选择可食用物品";
    }

    void EatInventoryFood()
    {
        int item = inventorySelection;
        if (!CanEat(item)) return;
        int energy = Mathf.Min(staminaLimit - stamina, FoodEnergy(item));
        if (energy <= 0) { Notice("体力已满，食物留着稍后再吃吧"); return; }
        if (!TryRemoveItem(item, 1)) return;
        stamina += energy;
        Persist();
        Open("背包");
        Notice($"食用 {items[item]} ×1 · 体力 +{energy}");
    }
}
