using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

public class Clock : MonoBehaviour
{
    [Header("Wygl¹d paska")]
    public int wysokoscPaska = 50;
    public int rozmiarCzcionki = 26;
    public Color kolorTla = new Color(0f, 0f, 0f, 0.6f);
    public Color kolorTekstu = Color.white;

    Text tekstGodzina;
    Text tekstData;
    CultureInfo kultura;
    int ostatniaSekunda = -1;
    GameObject canvasObj;

    public static Transform PasekTransform { get; private set; }

    void Awake()
    {
        try { kultura = new CultureInfo("pl-PL"); }
        catch (Exception) { kultura = CultureInfo.InvariantCulture; }

        ZbudujInterfejs();
    }

    void OnEnable()
    {
        Wspolrzedne.Zmienione += Odswiez;
        ObservationTime.Zmienione += Odswiez;
        Odswiez();
    }

    void OnDisable()
    {
        Wspolrzedne.Zmienione -= Odswiez;
        ObservationTime.Zmienione -= Odswiez;
    }

    void Odswiez() => ostatniaSekunda = -1;

    void Update()
    {
        if (tekstGodzina == null || tekstData == null)
        {
            ZbudujInterfejs();
            Odswiez();
        }

        DateTime teraz = DateTime.Now;
        if (teraz.Second == ostatniaSekunda) return;
        ostatniaSekunda = teraz.Second;

        tekstGodzina.text = $"Czas systemowy: {teraz.ToString("HH:mm:ss    dd.MM.yyyy", kultura)}";

        string miejsce = Wspolrzedne.Ustawione ? Wspolrzedne.Nazwa : "Czas obserwacji";
        string czas = $"{ObservationTime.Lokalny:HH:mm:ss}   {ObservationTime.DataTekst}" +
              (ObservationTime.CzyPne ? " p.n.e." : ""); 
        tekstData.text = $"{miejsce} ({ObservationTime.OpisStrefy}): {czas}";
    }

    void OnDestroy()
    {
        if (canvasObj != null) Destroy(canvasObj);
    }

    // ---------- Budowanie interfejsu ----------

    void ZbudujInterfejs()
    {
        canvasObj = new GameObject("ClockCanvas");
        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var pasek = new GameObject("Pasek", typeof(RectTransform), typeof(Image));
        pasek.transform.SetParent(canvasObj.transform, false);
        PasekTransform = pasek.transform;
        var rt = pasek.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(0f, wysokoscPaska);

        var tlo = pasek.GetComponent<Image>();
        tlo.color = kolorTla;
        tlo.raycastTarget = false;

        tekstGodzina = StworzTekst("Godzina", pasek.transform, 0f, 0.5f);
        tekstData = StworzTekst("Data", pasek.transform, 0.5f, 1f);

        foreach (Text zegar in new[] { tekstGodzina, tekstData })
        {
            zegar.raycastTarget = true;
            zegar.gameObject.AddComponent<Button>().onClick.AddListener(() =>
            {
                var panel = FindFirstObjectByType<TimePanel>();
                if (panel != null) panel.Przelacz();
            });
        }

        if (canvas.GetComponent<GraphicRaycaster>() == null)
            canvasObj.AddComponent<GraphicRaycaster>();
    }

    Text StworzTekst(string nazwa, Transform rodzic, float dol, float gora)
    {
        var obj = new GameObject(nazwa, typeof(RectTransform), typeof(Text));
        obj.transform.SetParent(rodzic, false);

        var rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, dol);
        rt.anchorMax = new Vector2(1f, gora);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = new Vector2(-20f, 0f);

        var t = obj.GetComponent<Text>();
        t.font = UiFont.Get();
        t.fontSize = 24;
        t.color = kolorTekstu;
        t.alignment = TextAnchor.MiddleRight;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }
}