using UnityEngine;
using UnityEngine.UI;

public sealed partial class FarmInterface
{
    internal const int HarvestCost = 3;
    internal const int CastCost = 6;
    internal int GatherCost=>Improved(1)?1:HarvestCost;
    int stamina, staminaLimit;
    Text staminaLabel;
    RectTransform staminaFill, staminaTrack;
    [SerializeField] Transform restBench;

    int Experience => (orders?.Experience ?? 0) + choppingExperience + trailXP + (life?.chefXP??0);
    internal int Level => Mathf.Min(10,1+(orders?.Completed??0)+(orders!=null && orders.Chef?(life?.chapters??0):0));
    int MaxStamina => 60 + (Level - 1) * 10;

    void LoadStamina(bool resume)
    {
        staminaLimit = MaxStamina;
        stamina = resume ? Mathf.Clamp(PlayerPrefs.GetInt(Save+"Stamina", staminaLimit), 0, staminaLimit) : staminaLimit;
    }

    void SaveStamina()
    {
        // A level-up grants the extra capacity without erasing previous fatigue.
        stamina += MaxStamina - staminaLimit;
        staminaLimit = MaxStamina;
        PlayerPrefs.SetInt(Save+"Stamina", stamina);
    }

    void BindStamina()
    {
        staminaTrack = FarmSceneUi.Find<RectTransform>(hud, "Stamina bar");
        staminaLabel = FarmSceneUi.Find<Text>(hud, "体力 60 / 60");
        staminaTrack.GetComponent<Image>().color = new Color32(80,91,80,255);
        staminaFill = Plate(staminaTrack, "当前体力", new Vector2(0,.5f), 0, 0, 0, staminaTrack.rect.height, new Color32(151,205,145,255));
        staminaFill.pivot = new Vector2(0,.5f);
    }

    void RefreshStamina()
    {
        if (!staminaFill) return;
        staminaLabel.text = $"体力 {stamina} / {staminaLimit}";
        staminaFill.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, staminaTrack.rect.width * stamina / staminaLimit);
    }

    void InstallBench()
    {
        var model = Resources.Load<GameObject>("OrchardBench");
        if (!model || !kitchen) return;
        var seat = Instantiate(model);
        seat.name = "厨房休息长凳";
        restBench = seat.transform;
        restBench.SetParent(transform, false);
        restBench.position = new Vector3(3.58f, .50f, 1.66f);
        var boundary = new GameObject("长凳碰撞").AddComponent<BoxCollider>();
        boundary.transform.SetParent(restBench, true);
        boundary.transform.position = restBench.position;
        boundary.center = new Vector3(0, .265f, 0);
        boundary.size = new Vector3(1.53f, .53f, .49f);
    }

    bool NearBench()
    {
        if (!At(restBench)) return false;
        var delta = restBench.position - player.transform.position;
        return delta.z < 0 && Vector3.Dot(player.transform.forward, delta.normalized) > .25f;
    }

    bool HasStamina(int amount)
    {
        if (stamina >= amount) return true;
        Notice("体力不足，按 B 进食或到厨房长凳按 E 休息");
        return false;
    }

    internal bool TryCast()
    {
        if (!HasStamina(CastCost)) return false;
        stamina -= CastCost;
        Persist();
        return true;
    }

    internal bool TryPickCrop(int item)
    {
        if (!CanGather() || !HasStamina(GatherCost)) return false;
        if (!TryAddItem(item))
        {
            Notice("背包已满");
            return false;
        }
        Practice(1);stamina -= GatherCost;
        return true;
    }

    static int FoodEnergy(int item) => KitchenOrders.IsDish(item) ? 30 : item == 1 ? 15 : 10;
}
