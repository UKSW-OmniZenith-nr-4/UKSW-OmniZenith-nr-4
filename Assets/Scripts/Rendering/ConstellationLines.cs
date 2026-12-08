using System;
using System.Collections.Generic;
using UnityEngine;

// Constellation lines (KA-4.05) and names (KA-4.06, KA-4.07).
// Segments (HIP A -> HIP B) and names come from the database (tables LiniaKonstelacji and
// Konstelacja, Stellarium "western" sky culture). Only the part of a line above the horizon
// is drawn, and a name is shown only for a constellation that has a visible part.
// Lines and names are switched separately (SetLines / SetNames).
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ConstellationLines : MonoBehaviour
{
    public float radius = 98f;                                   // behind trees (92), in front of stars (100)
    public Color lineColor = new Color(0.45f, 0.65f, 1f, 0.45f);
    public Color nameColor = new Color(0.65f, 0.8f, 1f, 0.9f);
    public float nameRadius = 97f;
    public int nameFontSize = 64;
    public float nameCharacterSize = 0.5f;                       // text size on the sky, tune in Inspector
    public float nameLiftDeg = 0f;                               // moves names up (+) or down (-) in degrees
    public Rect buttonRect = new Rect(10, 106, 190, 36);         // old OnGUI button (hidden by BottomButtons)
    public int fontSize = 18;

    public bool LinesVisible { get; private set; }
    public bool NamesVisible { get; private set; }

    Mesh mesh;
    Material mat;
    MeshRenderer mr;
    Transform namesRoot;

    void Awake()
    {
        mr = GetComponent<MeshRenderer>();
        var shader = Shader.Find("OmniZenith/Line");
        if (shader == null)
        {
            Debug.LogError("ConstellationLines: shader OmniZenith/Line not found");
            return;
        }
        mat = new Material(shader);
        mat.SetColor("_Color", lineColor);
        mr.sharedMaterial = mat;

        var root = new GameObject("ConstellationNames");
        root.transform.SetParent(transform, false);
        namesRoot = root.transform;

        SetLines(true);
        SetNames(true);
    }

    public void SetLines(bool v)
    {
        LinesVisible = v;
        if (mr != null) mr.enabled = v;
    }

    public void SetNames(bool v)
    {
        NamesVisible = v;
        if (namesRoot != null) namesRoot.gameObject.SetActive(v);
    }

    public void ToggleLines() { SetLines(!LinesVisible); }
    public void ToggleNames() { SetNames(!NamesVisible); }

    // Call after the sky is built (and again whenever the city or time changes)
    public void Build(DbManager dbm, double latDeg, double lonDeg, DateTime utc)
    {
        if (dbm == null || dbm.Db == null || mat == null) return;

        var segments = dbm.Db.Table<LiniaKonstelacji>().ToList();
        var needed = new HashSet<int>();
        foreach (var s in segments) { needed.Add(s.HipA); needed.Add(s.HipB); }

        // direction of every star used by the lines
        var dirs = new Dictionary<int, Vector3>();
        foreach (var g in dbm.Db.Table<Gwiazda>().ToList())
        {
            if (g.Hip <= 0 || !needed.Contains(g.Hip)) continue;
            CoordinateConverter.RaDecToAltAz(g.Ra, g.Dec, latDeg, lonDeg, utc, out double alt, out double az);
            dirs[g.Hip] = StarField.AltAzToDirection((float)alt, (float)az);
        }

        var verts = new List<Vector3>();
        var idx = new List<int>();
        var sums = new Dictionary<string, Vector3>();   // sum of visible segment midpoints per constellation
        int skipped = 0;

        foreach (var s in segments)
        {
            if (!dirs.TryGetValue(s.HipA, out Vector3 a) || !dirs.TryGetValue(s.HipB, out Vector3 b))
            {
                skipped++;
                continue;
            }
            if (!ClipToHorizon(ref a, ref b)) continue;

            idx.Add(verts.Count); verts.Add(a * radius);
            idx.Add(verts.Count); verts.Add(b * radius);

            Vector3 mid = (a + b) * 0.5f;
            sums.TryGetValue(s.KonstelacjaId, out Vector3 acc);
            sums[s.KonstelacjaId] = acc + mid;
        }

        if (mesh == null)
        {
            mesh = new Mesh { name = "ConstellationLines" };
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }
        mesh.Clear();
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(verts);
        mesh.SetIndices(idx, MeshTopology.Lines, 0);
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * radius * 3f);

        BuildNames(dbm, sums);

        Debug.Log($"ConstellationLines: segments in DB {segments.Count}, drawn {idx.Count / 2}, skipped (star missing) {skipped}, names {sums.Count}");
    }

    void BuildNames(DbManager dbm, Dictionary<string, Vector3> sums)
    {
        if (namesRoot == null) return;
        for (int i = namesRoot.childCount - 1; i >= 0; i--)
            Destroy(namesRoot.GetChild(i).gameObject);

        var names = new Dictionary<string, string>();
        foreach (var k in dbm.Db.Table<Konstelacja>().ToList())
            names[k.Id] = !string.IsNullOrEmpty(k.Nazwa) ? k.Nazwa : k.Skrot;

        Font f = UiFont.Get();
        foreach (var kv in sums)
        {
            if (!names.TryGetValue(kv.Key, out string text) || string.IsNullOrEmpty(text)) continue;
            Vector3 dir = kv.Value.normalized;
            if (dir.y < 0.02f) continue;                 // too close to the horizon

            if (Mathf.Abs(nameLiftDeg) > 0.001f)
            {
                Vector3 axis = Vector3.Cross(dir, Vector3.up);
                if (axis.sqrMagnitude > 1e-6f)
                    dir = (Quaternion.AngleAxis(nameLiftDeg, axis.normalized) * dir).normalized;
                if (dir.y < 0.02f) continue;
            }

            var go = new GameObject("Name_" + kv.Key);
            go.transform.SetParent(namesRoot, false);
            go.transform.position = dir * nameRadius;
            go.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);   // readable from the origin

            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontSize = nameFontSize;
            tm.characterSize = nameCharacterSize;
            tm.color = nameColor;
            tm.font = f;
            go.GetComponent<MeshRenderer>().sharedMaterial = f.material;
        }
    }

    // Keeps only the part of the segment with y >= 0 (above the horizon).
    static bool ClipToHorizon(ref Vector3 a, ref Vector3 b)
    {
        if (a.y < 0f && b.y < 0f) return false;
        if (a.y >= 0f && b.y >= 0f) return true;

        float t = a.y / (a.y - b.y);
        Vector3 p = Vector3.Lerp(a, b, t).normalized;
        p.y = 0f;
        if (a.y < 0f) a = p; else b = p;
        return true;
    }

    void OnGUI()
    {
        var style = new GUIStyle(GUI.skin.button) { fontSize = fontSize };
        if (GUI.Button(buttonRect, "Linie: " + (LinesVisible ? "ON" : "OFF"), style)) ToggleLines();
        var r2 = new Rect(buttonRect.x, buttonRect.y + buttonRect.height + 6f, buttonRect.width, buttonRect.height);
        if (GUI.Button(r2, "Nazwy: " + (NamesVisible ? "ON" : "OFF"), style)) ToggleNames();
    }
}
