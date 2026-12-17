using System.Collections.Generic;
using UnityEngine;

// Shared leaf meshes in metres, with a root at soil level. A single renderer
// per plant keeps the leaf count independent of the number of draw calls.
internal sealed class GardenCabbage
{
    readonly Mesh[] shapes = new Mesh[5];
    readonly Material leaves;

    public GardenCabbage()
    {
        var shader = Resources.Load<Shader>("CabbageLeaf");
        leaves = new Material(shader) { name = "卷心菜叶", enableInstancing = true };
    }

    public void Plant(Transform root, int stage)
    {
        var p = root.position;
        int seed = Mathf.Abs(Mathf.RoundToInt(p.x * 379 + p.z * 181));
        int shape = stage < 2 ? stage : 2 + seed % 3;
        if (!shapes[shape]) shapes[shape] = Build(shape);
        root.name = stage == 2 ? "结球卷心菜" : "卷心菜苗";
        root.rotation = Quaternion.Euler(0, seed * 137.51f % 360, 0);
        float scale = .94f + (seed % 13) * .008f;
        root.localScale = new Vector3(scale, scale * (.95f + seed % 5 * .023f), scale);
        root.gameObject.AddComponent<MeshFilter>().sharedMesh = shapes[shape];
        root.gameObject.AddComponent<MeshRenderer>().sharedMaterial = leaves;
    }

    public void Dispose()
    {
        foreach (var shape in shapes) if (shape) Object.Destroy(shape);
        if (leaves) Object.Destroy(leaves);
    }

    internal static Mesh Build(int shape)
    {
        var vertices = new List<Vector3>();
        var colors = new List<Color32>();
        var uv = new List<Vector2>();
        var triangles = new List<int>();
        var rng = new System.Random(571 + shape);
        float Random(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
        const int cols = 16, rows = 15;
        bool mature = shape >= 2;
        int count = mature ? 19 : shape == 0 ? 3 : 7;
        for (int i = 0; i < count; i++)
        {
            // Broad outer leaves spread across the soil. Younger leaves fold
            // back over the crown in an overlapping spiral.
            bool wrapped = mature && i >= 7;
            float age = mature ? i / 18f : (float)i / count;
            float yaw = i * 2.39996f + Random(-.14f, .14f);
            float radius = .225f - .0054f * (i - 7) + Random(-.004f, .004f);
            float reach = i < 12 ? Random(.8f, 1.32f) : Random(1.68f, 1.99f);
            float spread = Random(.76f, 1.01f);
            float twist = Random(.34f, .74f);
            float rim = Random(.14f, .235f);
            float length = Random(.29f, .328f);
            float phase = Random(0, 6.28f);
            var dark = new Color(.13f, .34f, .16f);
            var jade = new Color(.36f, .60f, .24f);
            var pale = new Color(.77f, .86f, .46f);
            Color pigment = age < .47f ? Color.Lerp(dark, jade, age / .47f) :
                Color.Lerp(jade, pale, (age - .47f) / .53f);
            pigment *= Random(.93f, 1.045f);
            int first = vertices.Count;
            for (int row = 0; row <= rows; row++)
            {
                float t = row / (float)rows;
                float fan = Mathf.Pow(Mathf.Max(.015f, Mathf.Sin(Mathf.PI * t)), .48f);
                for (int col = 0; col <= cols; col++)
                {
                    float s = col * 2f / cols - 1, side = Mathf.Abs(s);
                    float edge = Mathf.Max(side * side, Mathf.Pow(t, 6));
                    float frill = Mathf.Sin(t * 31 + s * 9 + phase) + .52f * Mathf.Sin(t * 45 - s * 18);
                    float folds = Mathf.Sin(s * 12 + 3 * t + phase) * .007f + .004f * frill * edge;
                    float rib = (1 - side) * (1 - side) * (1 - t);
                    float x, z, y;
                    if (wrapped)
                    {
                        float angle = Mathf.Lerp(-1.32f, reach, t) - .42f * side * side * t;
                        float polar = s * spread * (.29f + .88f * fan) + twist * t;
                        float r = radius + folds * (.48f + .53f * edge) + .009f * rib + .009f * s * fan;
                        float radial = Mathf.Cos(angle) * r;
                        x = radial * Mathf.Sin(polar);
                        z = radial * Mathf.Cos(polar);
                        y = .206f + .91f * r * Mathf.Sin(angle) + .004f * edge * frill * t;
                    }
                    else
                    {
                        x = s * (.012f + .131f * fan) * spread;
                        z = .017f + length * t - .043f * side * side * t;
                        y = -.006f + rim * t + edge * .067f * fan + folds * 1.7f + .016f * rib;
                        if (!mature)
                        {
                            y += (.14f + .11f * age) * t;
                            z *= 1 - .6f * age;
                            float size = shape == 0 ? .25f : .52f;
                            x *= size; z *= size; y *= size;
                        }
                    }
                    vertices.Add(new Vector3(Mathf.Cos(yaw) * x + Mathf.Sin(yaw) * z, y,
                        Mathf.Cos(yaw) * z - Mathf.Sin(yaw) * x));
                    uv.Add(new Vector2(s, t));
                    float shade = .62f + .36f * t + .12f * edge + folds * 4;
                    Color color = pigment * shade;
                    color.a = age;
                    colors.Add(color);
                    if (row == 0 || col == 0) continue;
                    int v = first + row * (cols + 1) + col;
                    triangles.Add(v - cols - 2); triangles.Add(v - 1); triangles.Add(v);
                    triangles.Add(v - cols - 2); triangles.Add(v); triangles.Add(v - cols - 1);
                }
            }
        }
        var mesh = new Mesh { name = "卷心菜叶丛 " + shape };
        mesh.SetVertices(vertices); mesh.SetColors(colors); mesh.SetUVs(0, uv);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        return mesh;
    }
}
