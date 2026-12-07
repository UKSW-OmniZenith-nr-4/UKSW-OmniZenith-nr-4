using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class HorizonLine : MonoBehaviour
{
    public float radius = 80f;
    public int segments = 360;
    public float lineWidth = 0.2f;
    public Color lineColor = Color.white;
    public Material material;

    void Start()
    {
        GenerujLinieHoryzontu();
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
}
