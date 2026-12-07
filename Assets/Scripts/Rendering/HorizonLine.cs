using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class HorizonLine : MonoBehaviour
{
    public float radius = 80f;
    public int segments = 360;
    public float lineWidth = 0.2f;
    public Color lineColor = Color.white;
    public Material material;

    [Header("Skala azymutu")]
    public int azimuthStep = 10;
    public int majorStep = 30;
    public float tickHeight = 0.6f;
    public float majorTickHeight = 1.2f;
    public float tickWidth = 0.2f;
    public float majorTickWidth = 0.3f;

    void Start()
    {
        GenerujLinieHoryzontu();
        GenerujSkaleAzymutu();
    }

    void GenerujLinieHoryzontu()
    {
        LineRenderer line = GetComponent<LineRenderer>();

        line.useWorldSpace = false;
        line.loop = true;
        line.positionCount = segments;

        line.startWidth = lineWidth;
        line.endWidth = lineWidth;

        line.startColor = lineColor;
        line.endColor = lineColor;

        if (material != null)
        {
            line.sharedMaterial = material;
        }

        for (int i=0; i<segments; i++)
        {
            float az = (360f * i / segments) * Mathf.Deg2Rad;
            float x = Mathf.Sin(az) * radius;
            float z = Mathf.Cos(az) * radius;
            line.SetPosition(i, new Vector3(x, 0f, z));
        }
    }

    void GenerujSkaleAzymutu()
    {
        int krok = Mathf.Clamp(azimuthStep, 1, 360);
        int glownyKrok = Mathf.Clamp(majorStep, 1, 360);

        for (int azymut = 0; azymut < 360; azymut += krok)
        {
            float az = azymut * Mathf.Deg2Rad;
            float x = Mathf.Sin(az) * radius;
            float z = Mathf.Cos(az) * radius;

            bool glownaKreska = azymut % glownyKrok == 0;

            float wysokosc = glownaKreska ? majorTickHeight : tickHeight;
            float grubosc = glownaKreska ? majorTickWidth : tickWidth;

            GameObject kreska = new GameObject("Azimuth_" + azymut);
            kreska.transform.SetParent(transform, false);
            LineRenderer line = kreska.AddComponent<LineRenderer>();

            line.useWorldSpace = false;
            line.positionCount = 2;

            line.startWidth = grubosc;
            line.endWidth = grubosc;

            line.startColor = lineColor;
            line.endColor = lineColor;

            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            line.receiveShadows = false;

            if (material != null)
            {
                line.sharedMaterial = material;
            }

            line.SetPosition(0, new Vector3(x, 0f, z));
            line.SetPosition(1, new Vector3(x, wysokosc, z));
        }
    }
}
