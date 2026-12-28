using UnityEngine;

// KA-4.04: day sky ON/OFF.
//  OFF: night sky at any time of day, every object above the horizon fully visible.
//  ON : in the daytime a real blue sky is drawn (gradient, glow around the Sun, orange
//       sunrise/sunset) and stars, Moon and planets stay visible as semi-transparent points.
// The object creates itself when the scene loads (nothing to add in the scene).
public class DaySky : MonoBehaviour
{
    public static bool Wlaczone { get; private set; }

    // 0 = night .. 1 = full day (depends on the Sun altitude)
    public static float Dzien { get; private set; }
    static float wysokoscSlonca = -90f;
    static Vector3 kierunekSlonca = Vector3.up;

    [Header("Day sky")]
    public bool startEnabled = false;
    [Range(0f, 1f)] public float dayOpacity = 0.35f;   // stars/Moon/planets in the daytime
    public float domeRadius = 149f;                    // just inside the night SkyDome (150), behind stars (100)

    [Header("Colours")]
    public Color zenith = new Color(0.16f, 0.36f, 0.78f, 1f);
    public Color horizon = new Color(0.62f, 0.78f, 0.96f, 1f);
    public Color dusk = new Color(1f, 0.52f, 0.22f, 1f);

    [Header("Twilight (Sun altitude, degrees)")]
    public float nightBelow = -12f;   // below: full night
    public float dayAbove = 0f;       // above: full day

    static DaySky instance;
    Material domeMat;
    GameObject dome;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Utworz()
    {
        if (instance != null) return;
        instance = new GameObject("DaySky").AddComponent<DaySky>();
    }

    void Awake()
    {
        instance = this;
        Wlaczone = startEnabled;
        BudujKopule();
    }

    public static void Przelacz()
    {
        Wlaczone = !Wlaczone;
    }

    public static void UstawSlonce(double altDeg, double azDeg)
    {
        wysokoscSlonca = (float)altDeg;
        kierunekSlonca = StarField.AltAzToDirection((float)altDeg, (float)azDeg);
        float lo = instance != null ? instance.nightBelow : -12f;
        float hi = instance != null ? instance.dayAbove : 0f;
        Dzien = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(lo, hi, wysokoscSlonca));
    }

    void BudujKopule()
    {
        var shader = Shader.Find("OmniZenith/DaySky");
        if (shader == null)
        {
            Debug.LogError("DaySky: brak shadera OmniZenith/DaySky (plik Assets/Shaders/DaySky.shader).");
            return;
        }

        dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        dome.name = "DaySkyDome";
        Destroy(dome.GetComponent<Collider>());
        dome.transform.SetParent(transform, false);
        dome.transform.localScale = Vector3.one * domeRadius * 2f;   // primitive sphere has radius 0.5

        domeMat = new Material(shader);
        var mr = dome.GetComponent<MeshRenderer>();
        mr.sharedMaterial = domeMat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        dome.SetActive(false);
    }

    void LateUpdate()
    {
        float f = Wlaczone ? Dzien : 0f;

        if (dome != null)
        {
            dome.SetActive(f > 0.001f);
            if (f > 0.001f)
            {
                // dusk is strongest when the Sun is near the horizon
                float zmierzch = Mathf.Clamp01(1f - Mathf.Abs(wysokoscSlonca - 2f) / 14f);
                domeMat.SetColor("_Zenith", zenith);
                domeMat.SetColor("_Horizon", horizon);
                domeMat.SetColor("_DuskColor", dusk);
                domeMat.SetFloat("_Alpha", f);
                domeMat.SetFloat("_Dusk", zmierzch);
                domeMat.SetVector("_SunDir", kierunekSlonca);
            }
        }

        float opacity = Mathf.Lerp(1f, dayOpacity, f);
        if (StarField.Instance != null) StarField.Instance.UstawPrzezroczystosc(opacity);
        BodySprites.UstawPrzezroczystosc(opacity);
    }
}
