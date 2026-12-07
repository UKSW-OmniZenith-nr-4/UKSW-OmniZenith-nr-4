using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;


public static class City
{
    public static string Nazwa { get; private set; } = "";
    public static float Lat { get; private set; }
    public static float Lon { get; private set; }
    public static string Strefa { get; private set; } = "";
    public static bool Ustawiona { get; private set; }

    public static event Action Zmieniona;

    public static void Ustaw(string nazwa, float lat, float lon, string strefa = "")
    {
        Nazwa = nazwa;
        Lat = lat;
        Lon = lon;
        Strefa = strefa ?? "";
        Ustawiona = true;
        if (Zmieniona != null) Zmieniona.Invoke();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Zeruj()
    {
        Zmieniona = null;
        Ustawiona = false;
        Strefa = "";
    }
}

public class Cities : MonoBehaviour
{
    [Header("Wygl¹d")]
    public int rozmiarCzcionki = 22;
    public Color kolorAkcentu = new Color(1f, 0.82f, 0.35f);
    public Color kolorPanelu = new Color(0.05f, 0.07f, 0.12f, 0.97f);

    [Header("Lokalizacja startowa (gdy nie ma zapisanego wyboru)")]
    public string domyslneMiasto = "Warsaw";

    const string KluczPrefs = "lokalizacja_geonameid";

    static readonly CultureInfo K = PobierzKulture();
    static readonly Color kolorWiersza = new Color(0.17f, 0.21f, 0.30f, 1f);
    static readonly Color kolorWybranego = new Color(0.50f, 0.40f, 0.12f, 1f);

    static readonly string[] Kontynenty =
    {
        "Europa", "Azja", "Afryka", "Ameryka Pó³nocna", "Ameryka Po³udniowa", "Australia i Oceania"
    };

    class Miejsce
    {
        public string nazwa, kraj;
        public string strefa;
        public float lat, lon;
        public int geonameId, kontynent;
    }

    List<Miejsce> miejsca = new List<Miejsce>();
    Miejsce biezaca;
    Button[] przyciski;
    Text tekstPrzycisku;
    GameObject okno;
    Font czcionka;



    void Start()
    {
        czcionka = UiFont.Get();

        var dbManager = FindAnyObjectByType<DbManager>();
        if (dbManager == null || dbManager.Db == null)
        {
            Debug.LogWarning("Cities: nie znaleziono DbManager w scenie");
            return;
        }

        WczytajMiasta(dbManager);
        if (miejsca.Count == 0)
        {
            Debug.LogWarning("Cities: ¿adne z miast nie zosta³o znalezione w bazie");
            return;
        }

        ZapewnijEventSystem();
        ZbudujOkno();
        ZbudujPrzycisk();
        UstawDomyslna();
        okno.SetActive(false);
    }

    void WczytajMiasta(DbManager dbm)
    {
        miejsca.Clear();

        var miastaZBazy = dbm.Db.Table<Miasto>()
            .Where(m => m.MaWspolrzedne)
            .ToList();

        var wybraneMiasta = WyborMiast.WybierzMiasta(miastaZBazy);

        foreach (var miasto in wybraneMiasta)
        {
            int indeksKontynentu = Array.IndexOf(Kontynenty, miasto.Kontynent);

            if (indeksKontynentu < 0)
            {
                continue;
            }

            miejsca.Add(new Miejsce
            {
                nazwa = miasto.Nazwa,
                kraj = miasto.Kraj,
                strefa = miasto.Strefa,
                lat = miasto.Lat,
                lon = miasto.Lon,
                geonameId = miasto.GeonameId,
                kontynent = indeksKontynentu
            });
        }

        miejsca = miejsca
            .OrderBy(x => x.kontynent)
            .ThenByDescending(x => x.lat)
            .ToList();

        int liczbaKontynentow = miejsca
            .Select(x => x.kontynent)
            .Distinct()
            .Count();

        bool polnoc = miejsca.Any(x => x.lat > 0);
        bool poludnie = miejsca.Any(x => x.lat < 0);

        Debug.Log("Cities: miasta na liœcie: " + miejsca.Count + " (kontynentów: " + liczbaKontynentow + ")" + ", pó³kula pó³nocna: " + polnoc + ", pó³kula po³udniowa: " + poludnie);

        if (miejsca.Count < 20 || liczbaKontynentow < 5 || !polnoc || !poludnie)
        {
            Debug.LogWarning(
                "Cities: lista nie spe³nia wymagañ KA-03.");
        }
    }

    static string Normalizuj(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        string d = s.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (char ch in d)
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                sb.Append(ch);
        return sb.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant().Trim();
    }


    void UstawDomyslna()
    {
        Miejsce start = null;

        int zapisane = PlayerPrefs.GetInt(KluczPrefs, 0);
        if (zapisane != 0) start = miejsca.Find(x => x.geonameId == zapisane);

        if (start == null)
        {
            string domyslne = Normalizuj(domyslneMiasto);
            start = miejsca.Find(x => Normalizuj(x.nazwa) == domyslne);
        }
        if (start == null) start = miejsca[0];

        UstawLokalizacje(start);
    }

    void UstawLokalizacje(Miejsce m)
    {
        biezaca = m;
        City.Ustaw(m.nazwa, m.lat, m.lon, m.strefa);

        PlayerPrefs.SetInt(KluczPrefs, m.geonameId);
        PlayerPrefs.Save();

        tekstPrzycisku.text = "Miasto: " + m.nazwa;
        for (int i = 0; i < przyciski.Length; i++)
            przyciski[i].GetComponent<Image>().color = (miejsca[i] == biezaca) ? kolorWybranego : kolorWiersza;

        Debug.Log("Wybrano lokalizacjê: " + m.nazwa + ", " + m.kraj + " (" + FormatWsp(m.lat, m.lon) + ")" + ", strefa czasowa: " + City.Strefa);
    } 

    void Wybierz(Miejsce m)
    {
        UstawLokalizacje(m);
        okno.SetActive(false);
    }

    public void Przelacz()
    {
        if (okno != null) okno.SetActive(!okno.activeSelf);
    }

    void Zamknij()
    {
        if (okno != null) okno.SetActive(false);
    }

    static string FormatWsp(float lat, float lon)
    {
        return Mathf.Abs(lat).ToString("0.0", K) + "° " + (lat >= 0f ? "N" : "S") + "  " +
               Mathf.Abs(lon).ToString("0.0", K) + "° " + (lon >= 0f ? "E" : "W");
    }



    void ZapewnijEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null) return;

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
        es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
        es.AddComponent<StandaloneInputModule>();
#endif
    }

    Canvas NowyCanvas(string nazwa, int kolejnosc)
    {
        var o = new GameObject(nazwa);
        var canvas = o.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = kolejnosc;
        var scaler = o.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        o.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    void ZbudujOkno()
    {
        var canvas = NowyCanvas("CityCanvas", 21);

        var pojemnik = new GameObject("Okno", typeof(RectTransform));
        pojemnik.transform.SetParent(canvas.transform, false);
        Rozciagnij((RectTransform)pojemnik.transform, 0, 0, 0, 0);
        okno = pojemnik;

        var tlo = NowyObraz("Tlo", pojemnik.transform, new Color(0f, 0f, 0f, 0.45f));
        Rozciagnij(tlo.rectTransform, 0, 0, 0, 0);
        var przyciskTla = tlo.gameObject.AddComponent<Button>();
        przyciskTla.transition = Selectable.Transition.None;
        przyciskTla.onClick.AddListener(Zamknij);

        const int kolumny = 3;
        int wiersze = Mathf.CeilToInt(miejsca.Count / (float)kolumny);
        float wysokosc = 74f + wiersze * 58f + 14f;

        var panel = NowyObraz("Panel", pojemnik.transform, kolorPanelu);
        var prt = panel.rectTransform;
        prt.anchorMin = prt.anchorMax = prt.pivot = new Vector2(0.5f, 0.5f);
        prt.anchoredPosition = new Vector2(0f, 25f);
        prt.sizeDelta = new Vector2(1100f, wysokosc);

        var tytul = NowyTekst("Tytul", panel.transform, "Wybierz lokalizacjê", 34, TextAnchor.MiddleLeft, kolorAkcentu);
        tytul.fontStyle = FontStyle.Bold;
        Ustaw(tytul.rectTransform, 24, 14, 520, 44);

        int liczbaKontynentow = miejsca.Select(x => x.kontynent).Distinct().Count();
        var info = NowyTekst("Info", panel.transform,
            miejsca.Count + " miast, " + liczbaKontynentow + " kontynentów",
            20, TextAnchor.MiddleRight, new Color(0.7f, 0.77f, 0.9f));
        Ustaw(info.rectTransform, 560, 14, 370, 44);

        var zamknij = NowyPrzycisk("Zamknij", panel.transform, "Zamknij", Zamknij);
        Ustaw((RectTransform)zamknij.transform, 950, 14, 126, 44);

        przyciski = new Button[miejsca.Count];
        for (int i = 0; i < miejsca.Count; i++)
        {
            var m = miejsca[i];
            int kol = i / wiersze;
            int wie = i % wiersze;

            var b = NowyPrzycisk("Miasto" + i, panel.transform, null, () => Wybierz(m));
            Ustaw((RectTransform)b.transform, 24 + kol * 356, 74 + wie * 58, 336, 56);

            string nazwa = m.nazwa + (string.IsNullOrEmpty(m.kraj) ? "" : ", " + m.kraj);
            var t1 = NowyTekst("Nazwa", b.transform, nazwa, 22, TextAnchor.MiddleLeft, Color.white);
            t1.resizeTextForBestFit = true;
            t1.resizeTextMinSize = 13;
            t1.resizeTextMaxSize = 22;
            Ustaw(t1.rectTransform, 12, 3, 316, 28);

            var t2 = NowyTekst("Wspolrzedne", b.transform,
                Kontynenty[m.kontynent] + "  ·  " + FormatWsp(m.lat, m.lon),
                16, TextAnchor.MiddleLeft, new Color(0.75f, 0.82f, 0.95f));
            Ustaw(t2.rectTransform, 12, 31, 316, 22);

            przyciski[i] = b;
        }
    }

    void ZbudujPrzycisk()
    {
        Transform rodzic = Clock.PasekTransform;
        bool naPasku = rodzic != null;

        if (naPasku)
        {
            var canvasPaska = rodzic.GetComponentInParent<Canvas>();
            if (canvasPaska != null && canvasPaska.GetComponent<GraphicRaycaster>() == null)
                canvasPaska.gameObject.AddComponent<GraphicRaycaster>();
        }
        else
        {
            rodzic = NowyCanvas("CityPrzyciskCanvas", 10).transform;
        }

        var b = NowyPrzycisk("PrzyciskLokalizacji", rodzic, "City", Przelacz);
        var rt = (RectTransform)b.transform;
        Vector2 kotwica = naPasku ? new Vector2(0f, 0.5f) : new Vector2(0f, 0f);
        rt.anchorMin = rt.anchorMax = rt.pivot = kotwica;
        rt.anchoredPosition = new Vector2(20f, naPasku ? 0f : 5f);
        rt.sizeDelta = new Vector2(420f, 65f);

        tekstPrzycisku = b.GetComponentInChildren<Text>();
        tekstPrzycisku.resizeTextForBestFit = true;
        tekstPrzycisku.resizeTextMinSize = 12;
        tekstPrzycisku.resizeTextMaxSize = 30;
    }


    Image NowyObraz(string nazwa, Transform rodzic, Color kolor)
    {
        var o = new GameObject(nazwa, typeof(RectTransform), typeof(Image));
        o.transform.SetParent(rodzic, false);
        var img = o.GetComponent<Image>();
        img.color = kolor;
        return img;
    }

    Text NowyTekst(string nazwa, Transform rodzic, string tresc, int rozmiar, TextAnchor wyrownanie, Color kolor)
    {
        var o = new GameObject(nazwa, typeof(RectTransform), typeof(Text));
        o.transform.SetParent(rodzic, false);
        var t = o.GetComponent<Text>();
        t.font = czcionka;
        t.text = tresc;
        t.fontSize = rozmiar;
        t.alignment = wyrownanie;
        t.color = kolor;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        return t;
    }

    Button NowyPrzycisk(string nazwa, Transform rodzic, string napis, UnityEngine.Events.UnityAction akcja)
    {
        var img = NowyObraz(nazwa, rodzic, kolorWiersza);
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;

        var kolory = b.colors;
        kolory.normalColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        kolory.highlightedColor = Color.white;
        kolory.pressedColor = new Color(0.65f, 0.65f, 0.65f, 1f);
        kolory.selectedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        b.colors = kolory;

        b.onClick.AddListener(akcja);

        if (napis != null)
        {
            var t = NowyTekst("Napis", img.transform, napis, rozmiarCzcionki, TextAnchor.MiddleCenter, Color.white);
            Rozciagnij(t.rectTransform, 8, 0, 8, 0);
        }
        return b;
    }

    static void Ustaw(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
    }

    static void Rozciagnij(RectTransform rt, float lewo, float dol, float prawo, float gora)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(lewo, dol);
        rt.offsetMax = new Vector2(-prawo, -gora);
    }

    static CultureInfo PobierzKulture()
    {
        try { return new CultureInfo("pl-PL"); }
        catch (Exception) { return CultureInfo.InvariantCulture; }
    }
}