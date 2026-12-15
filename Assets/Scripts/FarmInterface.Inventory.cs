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

    bool TryCookCarrots()
    {
        const int carrot = 0, salt = 2, dish = 4;
        if (counts[carrot] < 2 || counts[salt] < 1)
        {
            Notice("食材不足");
            return false;
        }

        int washedCarrots = Mathf.Max(0, 2 - UnwashedCount(carrot));
        counts[carrot] -= 2;
        counts[salt]--;
        if (!TryAddItem(dish))
        {
            counts[carrot] += 2;
            counts[salt]++;
            Notice("背包空间不足");
            return false;
        }
        ConsumeWashed(carrot, washedCarrots);
        return true;
    }

    static bool CanEat(int item) => item == 0 || item == 1 || item == 4 || item == 8 || item == 10;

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
        use.GetComponentInChildren<Text>().text = available ? $"食用 {items[inventorySelection]} ×1" : "选择可食用物品";
    }

    void EatInventoryFood()
    {
        int item = inventorySelection;
        if (!CanEat(item) || !TryRemoveItem(item, 1)) return;
        Persist();
        Open("背包");
        Notice($"已食用 {items[item]} ×1");
    }
}
