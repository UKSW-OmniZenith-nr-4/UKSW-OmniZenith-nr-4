using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

// Wyœwietla aktualny czas systemowy i czas lokalny
// wybrangeo miasta z uwzglêdnieniem jego strefy czasowej
// w pasku na dole ekranu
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

    private TimeZoneInfo strefaMiasta;

    public static Transform PasekTransform { get; private set; }
    void Awake()
    {
        try { kultura = new CultureInfo("pl-PL"); }
        catch (Exception) { kultura = CultureInfo.InvariantCulture; }

        ZbudujInterfejs();
    }

    void OnEnable()
    {
        City.Zmieniona += AktualizujStrefeCzasowa;
        AktualizujStrefeCzasowa();
    }

    void OnDisable()
    {
        City.Zmieniona -= AktualizujStrefeCzasowa;
    }

    void AktualizujStrefeCzasowa()
    {
        strefaMiasta = null;
        ostatniaSekunda = -1;

        if (!City.Ustawiona)
            return;

        if(!StrefyCzasowe.SprobujPobrac(City.Strefa, out strefaMiasta))
        {
            Debug.LogWarning("Clock: nie uda³o siê odczytaæ strefy czasowej: " + City.Strefa);
        }
    }

    DateTime PobierzCzasLokalny(DateTime utc)
    {
        if (strefaMiasta == null)
            return utc.ToLocalTime();

        return TimeZoneInfo.ConvertTimeFromUtc(utc, strefaMiasta);
    }

    string FormatujPrzesuniecieUTC(TimeSpan przesuniecie)
    {
        string znak = przesuniecie < TimeSpan.Zero ? "-" : "+";

        TimeSpan wartosc = przesuniecie.Duration();

        if (wartosc.Minutes == 0)
            return $"UTC{znak}{wartosc.Hours}";

        return $"UTC{znak}{wartosc.Hours}:{wartosc.Minutes:00}";
    }

    void Update()
    {
        if (tekstGodzina == null || tekstData == null)
        {
            ZbudujInterfejs();
            ostatniaSekunda = -1;
        }

        DateTime utc = DateTime.UtcNow;
        DateTime czasSystemowy = utc.ToLocalTime();
        DateTime czasMiasta = PobierzCzasLokalny(utc);

        if (utc.Second == ostatniaSekunda) return;
        ostatniaSekunda = utc.Second;

        string godzinaSystemowa = czasSystemowy.ToString("HH:mm:ss", kultura);
        string dataSystemowa = czasSystemowy.ToString("dd.MM.yyyy", kultura);

        tekstGodzina.text = $"Czas systemowy: {godzinaSystemowa}    {dataSystemowa}";

        if (City.Ustawiona && strefaMiasta != null)
        {
            string godzinaMiasta = czasMiasta.ToString("HH:mm:ss", kultura);
            string dataMiasta = czasMiasta.ToString("dd.MM.yyyy", kultura);
            TimeSpan przesuniecie = strefaMiasta.GetUtcOffset(utc);
            string utcTekst = FormatujPrzesuniecieUTC(przesuniecie);
            tekstData.text = $"{City.Nazwa} ({utcTekst}): {godzinaMiasta}   {dataMiasta}";
        }
        else
        {
            tekstData.text = $"Czas lokalny miasta: niedostêpny";
        }
    }

    GameObject canvasObj;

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

        tekstGodzina = StworzTekst("Godzina", pasek.transform, TextAnchor.MiddleRight);

        tekstData = StworzTekst("Data", pasek.transform, TextAnchor.MiddleRight);

        tekstGodzina.fontSize = 24;
        tekstData.fontSize = 24;

        var rtSystemowy = tekstGodzina.rectTransform;
        rtSystemowy.anchorMin = new Vector2(0.5f, 0f);
        rtSystemowy.anchorMax = new Vector2(1f, 0.5f);
        rtSystemowy.offsetMin = new Vector2(0f, 0f);
        rtSystemowy.offsetMax = new Vector2(-20f, 0f);

        var rtMiasta = tekstData.rectTransform;
        rtMiasta.anchorMin = new Vector2(0.5f, 0.5f);
        rtMiasta.anchorMax = new Vector2(1f, 1f);
        rtMiasta.offsetMin = new Vector2(0f, 0f);
        rtMiasta.offsetMax = new Vector2(-20f, 0f);
    }

    Text StworzTekst(string nazwa, Transform rodzic, TextAnchor wyrownanie)
    {
        var obj = new GameObject(nazwa, typeof(RectTransform), typeof(Text));
        obj.transform.SetParent(rodzic, false);

        var rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(20f, 0f);
        rt.offsetMax = new Vector2(-20f, 0f);

        var t = obj.GetComponent<Text>();
        t.font = UiFont.Get();
        t.fontSize = rozmiarCzcionki;
        t.color = kolorTekstu;
        t.alignment = wyrownanie;
        t.raycastTarget = false;
        return t;
    }
}