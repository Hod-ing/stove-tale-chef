using UnityEngine;

public enum ChopQuality { Failed, Normal, Good, Perfect }

[CreateAssetMenu(menuName="Kitchen Story/Cutting ingredient")]
public sealed class CuttingIngredient : ScriptableObject
{
    public string displayName;
    public int inventoryIndex;
    public GameObject model;
    [Min(1)] public int batchSize=3;
    [Min(.1f)] public float seconds=8;
    [Min(.01f)] public float speed=.35f;
    public Vector2 yellow=new Vector2(.25f,.75f);
    public Vector2 green=new Vector2(.4f,.6f);
    public Vector2 perfect=new Vector2(.47f,.53f);
    [Min(0)] public int experience=8;

    public ChopQuality Judge(float position)
    {
        if(position>=green.x && position<=green.y)
            return position>=perfect.x && position<=perfect.y?ChopQuality.Perfect:ChopQuality.Good;
        return position>=yellow.x && position<=yellow.y?ChopQuality.Normal:ChopQuality.Failed;
    }
}
