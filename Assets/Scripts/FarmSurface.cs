using UnityEngine;
using UnityEngine.UI;

// One UI mesh for each panel, including its edge and soft shadow. No scaled bitmaps.
public sealed class FarmSurface : Image
{
    public float radius, stroke, elevation;
    public Color edge;
    public Color topTint = Color.white;
    public Color bottomTint = Color.white;
    const int Steps = 9;
    const int Count = (Steps + 1) * 4;

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect bounds = GetPixelAdjustedRect();
        if (bounds.width <= 0 || bounds.height <= 0) return;
        float r = Mathf.Min(radius, Mathf.Min(bounds.width, bounds.height) * .5f);
        void Ring(float inset, float yOffset, Color tint, bool gradient = false)
        {
            Vector2 half = bounds.size * .5f - Vector2.one * r;
            for (int q = 0; q < 4; q++)
            {
                var corner = bounds.center + new Vector2(q == 0 || q == 3 ? half.x : -half.x,
                    (q < 2 ? half.y : -half.y) + yOffset);
                for (int i = 0; i <= Steps; i++)
                {
                    float a = (q + i / (float)Steps) * Mathf.PI * .5f;
                    var p = corner + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Mathf.Max(0,r-inset);
                    float t = Mathf.InverseLerp(bounds.yMin, bounds.yMax, p.y);
                    vh.AddVert(p, gradient ? tint * Color.Lerp(bottomTint, topTint, t) : tint, Vector2.zero);
                }
            }
        }
        void Connect()
        {
            int start = vh.currentVertCount - 2 * Count;
            for (int i = 0; i < Count; i++)
            {
                int a = start + i, b = start + (i+1) % Count;
                vh.AddTriangle(a, a+Count, b);
                vh.AddTriangle(b, a+Count, b+Count);
            }
        }
        void Fill()
        {
            int start = vh.currentVertCount - Count;
            vh.AddVert(bounds.center, color * Color.Lerp(bottomTint, topTint, .5f), Vector2.zero);
            for(int i=0; i<Count; i++)
                vh.AddTriangle(start+Count, start+(i+1)%Count, start+i);
        }
        if (elevation > 0)
        {
            Ring(-elevation * 1.45f, -elevation * .47f, Color.clear);
            Ring(-elevation * .34f, -elevation * .37f, new Color(.035f,.038f,.02f,.14f)); Connect();
            Ring(.9f, 0, new Color(.035f,.038f,.02f,.28f)); Connect();
        }
        if (r > 1)
        {
            Ring(-.7f, 0, Color.clear);
            if (stroke > 0)
            {
                Ring(.3f, 0, edge); Connect();
                Ring(stroke, 0, edge); Connect();
            }
            Ring(stroke+.4f, 0, color, true); Connect();
        }
        else Ring(0, 0, color, true);
        Fill();
    }
}
