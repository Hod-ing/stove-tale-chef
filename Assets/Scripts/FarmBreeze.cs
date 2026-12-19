using UnityEngine;

public sealed class FarmBreeze : MonoBehaviour
{
    public static float Gust=1;
    public Transform[] foliage;
    public Transform[] flowers;
    Quaternion[] restRotation;
    Vector3[] restPosition;

    void Awake()
    {
        restRotation = new Quaternion[foliage.Length];
        for (int i = 0; i < foliage.Length; i++) restRotation[i] = foliage[i].localRotation;
        restPosition = new Vector3[flowers.Length];
        for (int i = 0; i < flowers.Length; i++) restPosition[i] = flowers[i].localPosition;
    }

    void LateUpdate()
    {
        float time = Time.time;
        for (int i = 0; i < foliage.Length; i++)
        {
            var plant = foliage[i];
            if (!plant) continue;
            var p = plant.localPosition;
            float gust = Gust*Mathf.Sin(time * 1.55f + p.x * .48f + p.z * .33f);
            plant.localRotation = Quaternion.Euler(gust * 2.0f, 0, gust * 3.2f) * restRotation[i];
        }
        for (int i = 0; i < flowers.Length; i++)
        {
            var flower = flowers[i];
            if (!flower) continue;
            var p = restPosition[i];
            float gust = Gust*Mathf.Sin(time * 1.8f + p.x * .49f + p.z * .33f);
            flower.localPosition = p + new Vector3(gust * .024f, 0, gust * .012f);
        }
    }
}
