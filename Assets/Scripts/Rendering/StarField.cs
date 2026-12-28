using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public struct StarVisual
{
    public Vector3 Direction;
    public float Magnitude;
    public float BV;
    public float SizeDeg;
}

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class StarField : MonoBehaviour
{
    public static StarField Instance;

    public float radius = 100f;
    public float minSizeDeg = 0.04f;
    public float maxSizeDeg = 0.30f;
    public float haloScale = 10f;
    public float faintMagnitude = 6.5f;
    public float brightMagnitude = -1.5f;
    public float colorSaturation = 3.5f;
    public bool useRandomTest = false;

    Mesh mesh;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (!useRandomTest) return;

        var list = new List<StarVisual>();
        for (int i = 0; i < 3000; i++)
        {
            list.Add(new StarVisual
            {
                Direction = Random.onUnitSphere,
                Magnitude = Random.Range(-1f, 6.5f),
                BV = Random.Range(-0.2f, 1.6f),
                SizeDeg = 0f
            });
        }
        Build(list);
    }

    public static Vector3 AltAzToDirection(float altDeg, float azDeg)
    {
        float alt = altDeg * Mathf.Deg2Rad;
        float az = azDeg * Mathf.Deg2Rad;
        return new Vector3(
            Mathf.Cos(alt) * Mathf.Sin(az),
            Mathf.Sin(alt),
            Mathf.Cos(alt) * Mathf.Cos(az));
    }

    // Core diameter (degrees) for a given magnitude. Objects brighter than
    // brightMagnitude (e.g. Venus) keep growing, up to 1.8x of the range.
    public float CoreSizeDeg(float mag)
    {
        float t = Mathf.Clamp((faintMagnitude - mag) / (faintMagnitude - brightMagnitude), 0f, 1.8f);
        return Mathf.LerpUnclamped(minSizeDeg, maxSizeDeg, Mathf.Pow(t, 0.8f));
    }

    // Colour and brightness of a point, same as for a star (used by BodySprites)
    public Color PointColor(float mag, float bv)
    {
        float t = Mathf.Clamp01(Mathf.InverseLerp(faintMagnitude, brightMagnitude, mag));
        float brightness = Mathf.Lerp(0.08f, 1f, Mathf.Pow(t, 1.3f));
        Color c = Saturate(BVToColor(bv), colorSaturation) * brightness;
        c.a = 1f;
        return c;
    }

    Material starMat;

    // 0..1; used by DaySky (stars are semi-transparent during the day)
    public void UstawPrzezroczystosc(float opacity)
    {
        if (starMat == null)
        {
            var mr = GetComponent<MeshRenderer>();
            if (mr == null) return;
            starMat = mr.material;
        }
        starMat.SetFloat("_Opacity", opacity);
    }

    public void Build(IList<StarVisual> stars)
    {
        int n = stars.Count;
        var verts = new Vector3[n * 4];
        var cols = new Color[n * 4];
        var uvs = new Vector2[n * 4];
        var idx = new int[n * 6];

        for (int i = 0; i < n; i++)
        {
            Vector3 dir = stars[i].Direction.normalized;

            float t = Mathf.InverseLerp(faintMagnitude, brightMagnitude, stars[i].Magnitude);
            float sizeDeg = stars[i].SizeDeg > 0f ? stars[i].SizeDeg : CoreSizeDeg(stars[i].Magnitude);
            float brightness = Mathf.Pow(t, 0.8f);

            float half = radius * Mathf.Tan(sizeDeg * haloScale * Mathf.Deg2Rad * 0.5f);

            Vector3 up = Mathf.Abs(dir.y) > 0.99f ? Vector3.forward : Vector3.up;
            Vector3 right = Vector3.Cross(up, dir).normalized;
            Vector3 realUp = Vector3.Cross(dir, right).normalized;

            Vector3 c = dir * radius;
            int v = i * 4;
            verts[v + 0] = c - right * half - realUp * half;
            verts[v + 1] = c + right * half - realUp * half;
            verts[v + 2] = c + right * half + realUp * half;
            verts[v + 3] = c - right * half + realUp * half;

            uvs[v + 0] = new Vector2(0, 0);
            uvs[v + 1] = new Vector2(1, 0);
            uvs[v + 2] = new Vector2(1, 1);
            uvs[v + 3] = new Vector2(0, 1);

            Color col = Saturate(BVToColor(stars[i].BV), colorSaturation);
            float m = Mathf.Max(col.r, Mathf.Max(col.g, col.b));
            if (m > 0.0001f) col /= m;
            col.a = brightness;
            cols[v + 0] = cols[v + 1] = cols[v + 2] = cols[v + 3] = col;

            int k = i * 6;
            idx[k + 0] = v; idx[k + 1] = v + 2; idx[k + 2] = v + 1;
            idx[k + 3] = v; idx[k + 4] = v + 3; idx[k + 5] = v + 2;
        }

        if (mesh == null)
        {
            mesh = new Mesh { name = "StarField" };
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        mesh.Clear();
        mesh.indexFormat = IndexFormat.UInt32;
        mesh.vertices = verts;
        mesh.colors = cols;
        mesh.uv = uvs;
        mesh.triangles = idx;
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * radius * 3f);
    }

    static Color Saturate(Color c, float amount)
    {
        float gray = (c.r + c.g + c.b) / 3f;
        return new Color(
            Mathf.Clamp01(gray + (c.r - gray) * amount),
            Mathf.Clamp01(gray + (c.g - gray) * amount),
            Mathf.Clamp01(gray + (c.b - gray) * amount), 1f);
    }

    static Color BVToColor(float bv)
    {
        bv = Mathf.Clamp(bv, -0.4f, 2.0f);
        float temp = 4600f * (1f / (0.92f * bv + 1.7f) + 1f / (0.92f * bv + 0.62f));
        float t = temp / 100f;
        float r, g, b;

        if (t <= 66f) r = 255f;
        else r = 329.698727446f * Mathf.Pow(t - 60f, -0.1332047592f);

        if (t <= 66f) g = 99.4708025861f * Mathf.Log(t) - 161.1195681661f;
        else g = 288.1221695283f * Mathf.Pow(t - 60f, -0.0755148492f);

        if (t >= 66f) b = 255f;
        else if (t <= 19f) b = 0f;
        else b = 138.5177312231f * Mathf.Log(t - 10f) - 305.0447927307f;

        return new Color(
            Mathf.Clamp01(r / 255f),
            Mathf.Clamp01(g / 255f),
            Mathf.Clamp01(b / 255f), 1f);
    }
}
