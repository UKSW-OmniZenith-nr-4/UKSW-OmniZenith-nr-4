using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class PanelWeryfikacji : MonoBehaviour
{
    [Header("Weryfikacja")]
    [Min(1)]
    public int wierszeNaStronie = 10;

    [Header("Wygląd")]
    public int rozmiarCzcionki = 22;

    public Color kolorPanelu = new Color(0.05f, 0.07f, 0.12f, 0.96f);

    public Color kolorAkcentu = new Color(1f, 0.82f, 0.35f);

    private static readonly Color kolorWiersza = new Color(0.17f, 0.21f, 0.30f, 1f);

    private static readonly Color kolorDanych = new Color(0.08f, 0.11f, 0.17f, 1f);

    private static readonly Color kolorOK = new Color(0.45f, 0.85f, 0.55f);

    private static readonly Color kolorBledu = new Color(1f, 0.35f, 0.35f);

    private static readonly CultureInfo K = new CultureInfo("pl-PL");

    private Canvas canvas;
    private GameObject panel;
    private Font czcionka;

    private Text tekstLicznik;
    private Text tekstPodsumowanie;
    private Text tekstStrona;

    private Button przyciskPoprzednia;
    private Button przyciskNastepna;

    private GameObject[] wiersze;
    private Text[,] komorki;

    private int strona;
    private int liczbaWierszy;

    private List<WynikWeryfikacji> wyniki = new List<WynikWeryfikacji>();

    private List<WynikWeryfikacji> wynikiFiltrowane = new List<WynikWeryfikacji>();

    private Dropdown filtrMiasta;
    private Dropdown filtrDaty;
    private Dropdown filtrObiektu;

    private bool aktualizacjaFiltrow;

    private readonly string[] naglowki =
    {
        "Miasto",
        "Czas UTC",
        "Obiekt",
        "Alt Stellarium",
        "Az Stellarium",
        "Alt aplikacji",
        "Az aplikacji",
        "Różnica",
        "Status"
    };

    private readonly float[] szerokosci =
    {
        145f, 230f, 150f,
        175f, 175f, 175f,
        175f, 150f, 117f
    };

    private void Awake()
    {
        czcionka = UiFont.Get();

        liczbaWierszy = Mathf.Clamp(wierszeNaStronie, 1, 12);

        UtworzCanvas();
        UtworzPanel();
        UtworzNaglowek();
        UtworzPodsumowanie();
        UtworzFiltry();
        UtworzTabele();
        UtworzStronicowanie();

        panel.SetActive(false);
    }

    // Budowanie panelu 

    private void UtworzCanvas()
    {
        var obiekt = new GameObject("CanvasWeryfikacji", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));

        obiekt.transform.SetParent(transform, false);

        canvas = obiekt.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = obiekt.GetComponent<CanvasScaler>();

        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;

        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
    }

    private void UtworzPanel()
    {
        var tlo = NowyObraz("PanelWeryfikacji", canvas.transform, kolorPanelu);

        panel = tlo.gameObject;

        RectTransform rect = tlo.rectTransform;

        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);

        rect.anchoredPosition = new Vector2(0f, 25f);

        rect.sizeDelta = new Vector2(1590f, 330f + liczbaWierszy * 46f);
    }

    private void UtworzNaglowek()
    {
        var tytul = NowyTekst("Tytul", panel.transform, "Weryfikacja ze Stellarium", 34, TextAnchor.MiddleLeft, kolorAkcentu);

        tytul.fontStyle = FontStyle.Bold;

        Ustaw(tytul.rectTransform, 24, 14, 800, 44);

        tekstLicznik = NowyTekst(
            "Licznik",
            panel.transform,
            "",
            20,
            TextAnchor.MiddleRight,
            new Color(0.7f, 0.77f, 0.9f));

        Ustaw(tekstLicznik.rectTransform, 850, 14, 570, 44);

        var zamknij = NowyPrzycisk("Zamknij", panel.transform, "Zamknij", Zamknij);

        Ustaw((RectTransform)zamknij.transform, 1440, 14, 126, 44);
    }

    private void UtworzPodsumowanie()
    {
        var tlo = NowyObraz("Podsumowanie", panel.transform, kolorDanych);

        Ustaw(tlo.rectTransform, 24, 68, 1542, 64);

        tekstPodsumowanie = NowyTekst(
            "TekstPodsumowania",
            tlo.transform,
            "",
            24,
            TextAnchor.MiddleCenter,
            Color.white);

        Rozciagnij(tekstPodsumowanie.rectTransform);
    }

    // Filtry 

    private void UtworzFiltry()
    {
        var etykietaMiasta = NowyTekst("EtykietaMiasta", panel.transform, "Miasto:", 22, TextAnchor.MiddleLeft, kolorAkcentu);
        Ustaw(etykietaMiasta.rectTransform, 24, 138, 350, 28);

        var etykietaDaty = NowyTekst("EtykietaDaty", panel.transform, "Czas UTC:", 22, TextAnchor.MiddleLeft, kolorAkcentu);
        Ustaw(etykietaDaty.rectTransform, 394, 138, 440, 28);

        var etykietaObiektu = NowyTekst("EtykietaObiektu", panel.transform, "Obiekt:", 22, TextAnchor.MiddleLeft, kolorAkcentu);
        Ustaw(etykietaObiektu.rectTransform, 854, 138, 350, 28);

        filtrMiasta = NowaListaRozwijana("FiltrMiasta", 24, 170, 350, 44);
        filtrDaty = NowaListaRozwijana("FiltrDaty", 394, 170, 440, 44);
        filtrObiektu = NowaListaRozwijana("FiltrObiektu", 854, 170, 350, 44);

        var wyczysc = NowyPrzycisk("WyczyscFiltry", panel.transform, "Wyczyść filtry", WyczyscFiltry);
        Ustaw((RectTransform)wyczysc.transform, 1224, 170, 342, 44);
    }

    private Dropdown NowaListaRozwijana(string nazwa, float x, float y, float szerokosc, float wysokosc)
    {
        var tlo = NowyObraz(nazwa, panel.transform, kolorWiersza);
        Ustaw(tlo.rectTransform, x, y, szerokosc, wysokosc);

        var lista = tlo.gameObject.AddComponent<Dropdown>();
        lista.targetGraphic = tlo;

        // Aktualnie wybrana wartość

        var napis = NowyTekst("Label", tlo.transform, "Wszystkie", 22, TextAnchor.MiddleLeft, Color.white);
        Ustaw(napis.rectTransform, 12, 0, szerokosc - 50, wysokosc);

        lista.captionText = napis;

        // Strzałka rozwijania

        var strzalka = NowyTekst("Arrow", tlo.transform, "v", 22, TextAnchor.MiddleCenter, Color.white);
        Ustaw(strzalka.rectTransform, szerokosc - 38, 0, 30, wysokosc);

        // Szablon rozwijanej listy

        var szablon = NowyObraz("Template", tlo.transform, kolorDanych);

        RectTransform rect = szablon.rectTransform;
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(0f, 264f);

        var scroll = szablon.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;

        // Widoczny obszar listy

        var viewport = NowyObraz("Viewport", szablon.transform, Color.white);
        Rozciagnij(viewport.rectTransform);
        viewport.color = new Color(1f, 1f, 1f, 0f);
        viewport.gameObject.AddComponent<RectMask2D>();

        // Zawartość listy

        var content = new GameObject("Content", typeof(RectTransform));
        content.transform.SetParent(viewport.transform, false);

        RectTransform contentRect = content.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = new Vector2(0f, 44f);

        scroll.viewport = viewport.rectTransform;
        scroll.content = contentRect;

        // Pojedynczy element listy

        var element = NowyObraz("Item", content.transform, kolorWiersza);

        element.rectTransform.anchorMin = Vector2.zero;
        element.rectTransform.anchorMax = Vector2.one;
        element.rectTransform.offsetMin = Vector2.zero;
        element.rectTransform.offsetMax = Vector2.zero;

        var toggle = element.gameObject.AddComponent<Toggle>();
        toggle.targetGraphic = element;

        var tekstElementu = NowyTekst("Item Label", element.transform, "", 22, TextAnchor.MiddleLeft, Color.white);
        Rozciagnij(tekstElementu.rectTransform);
        tekstElementu.rectTransform.offsetMin = new Vector2(12f, 0f);
        tekstElementu.rectTransform.offsetMax = new Vector2(-12f, 0f);

        lista.template = szablon.rectTransform;
        lista.itemText = tekstElementu;

        lista.AddOptions(new List<string> { "Wszystkie" });
        lista.onValueChanged.AddListener(_ => ZastosujFiltry());

        szablon.gameObject.SetActive(false);

        return lista;
    }

    private void UzupelnijFiltry()
    {
        aktualizacjaFiltrow = true;

        var miasta = wyniki.Select(w => w.Referencja.Miasto).Distinct().OrderBy(m => m).ToList();

        var daty = wyniki.Select(w => w.Referencja.UTC).Distinct().OrderBy(d => d).Select(d => d.ToString("dd.MM.yyyy HH:mm", K)).ToList();

        var obiekty = wyniki.Select(w => w.Referencja.Obiekt).Distinct().OrderBy(o => o).ToList();

        miasta.Insert(0, "Wszystkie");
        daty.Insert(0, "Wszystkie");
        obiekty.Insert(0, "Wszystkie");

        filtrMiasta.ClearOptions();
        filtrMiasta.AddOptions(miasta);
        filtrMiasta.SetValueWithoutNotify(0);
        filtrMiasta.RefreshShownValue();

        filtrDaty.ClearOptions();
        filtrDaty.AddOptions(daty);
        filtrDaty.SetValueWithoutNotify(0);
        filtrDaty.RefreshShownValue();

        filtrObiektu.ClearOptions();
        filtrObiektu.AddOptions(obiekty);
        filtrObiektu.SetValueWithoutNotify(0);
        filtrObiektu.RefreshShownValue();

        aktualizacjaFiltrow = false;
    }

    private void ZastosujFiltry()
    {
        if (aktualizacjaFiltrow)
            return;

        string miasto = filtrMiasta.options[filtrMiasta.value].text;
        string data = filtrDaty.options[filtrDaty.value].text;
        string obiekt = filtrObiektu.options[filtrObiektu.value].text;

        wynikiFiltrowane = wyniki.Where(w =>
        {
            bool zgodneMiasto = filtrMiasta.value == 0 || w.Referencja.Miasto == miasto;
            bool zgodnaData = filtrDaty.value == 0 || w.Referencja.UTC.ToString("dd.MM.yyyy HH:mm", K) == data;
            bool zgodnyObiekt = filtrObiektu.value == 0 || w.Referencja.Obiekt == obiekt;

            return zgodneMiasto && zgodnaData && zgodnyObiekt;
        }).ToList();

        strona = 0;

        OdswiezTabele();
    }

    private void WyczyscFiltry()
    {
        filtrMiasta.SetValueWithoutNotify(0);
        filtrDaty.SetValueWithoutNotify(0);
        filtrObiektu.SetValueWithoutNotify(0);

        ZastosujFiltry();
    }

    // Tabela

    private void UtworzTabele()
    {
        var naglowek = NowyObraz("NaglowekTabeli", panel.transform, kolorDanych);

        Ustaw(naglowek.rectTransform, 24, 226, 1542, 44);

        float x = 0f;

        for (int j = 0; j < naglowki.Length; j++)
        {
            var tekst = NowyTekst(
                "Naglowek" + j,
                naglowek.transform,
                naglowki[j],
                20,
                TextAnchor.MiddleCenter,
                kolorAkcentu);

            tekst.fontStyle = FontStyle.Bold;

            Ustaw(tekst.rectTransform, x, 0, szerokosci[j], 44);

            x += szerokosci[j];
        }

        wiersze = new GameObject[liczbaWierszy];

        komorki = new Text[liczbaWierszy, naglowki.Length];

        for (int i = 0; i < liczbaWierszy; i++)
        {
            var wiersz = NowyObraz("Wiersz" + i, panel.transform, kolorWiersza);

            Ustaw(wiersz.rectTransform, 24, 272 + i * 46, 1542, 44);

            wiersze[i] = wiersz.gameObject;

            x = 0f;

            for (int j = 0; j < naglowki.Length; j++)
            {
                komorki[i, j] = NowyTekst(
                    "Komorka" + j,
                    wiersz.transform,
                    "",
                    rozmiarCzcionki,
                    TextAnchor.MiddleCenter,
                    Color.white);

                Ustaw(komorki[i, j].rectTransform, x, 0, szerokosci[j], 44);

                x += szerokosci[j];
            }
        }
    }

    // Stronicowanie 

    private void UtworzStronicowanie()
    {
        float y = 272 + liczbaWierszy * 46 + 8;

        float szerokoscPanelu = 1590f;
        float szerokoscGrupy = 500f;

        float x = (szerokoscPanelu - szerokoscGrupy) / 2f;

        przyciskPoprzednia = NowyPrzycisk(
            "Poprzednia",
            panel.transform,
            "<",
            () => ZmienStrone(-1));

        Ustaw((RectTransform)przyciskPoprzednia.transform, x, y, 120, 44);

        tekstStrona = NowyTekst(
            "Strona",
            panel.transform,
            "",
            20,
            TextAnchor.MiddleCenter,
            Color.white);

        Ustaw(tekstStrona.rectTransform, x + 130, y, 240, 44);

        przyciskNastepna = NowyPrzycisk(
            "Nastepna",
            panel.transform,
            ">",
            () => ZmienStrone(1));

        Ustaw((RectTransform)przyciskNastepna.transform, x + 380, y, 120, 44);
    }

    private void ZmienStrone(int zmiana)
    {
        strona += zmiana;
        OdswiezTabele();
    }

    private void OdswiezTabele()
    {
        int liczbaStron = Mathf.Max(1, Mathf.CeilToInt(wynikiFiltrowane.Count / (float)liczbaWierszy));

        strona = Mathf.Clamp(strona, 0, liczbaStron - 1);

        for (int i = 0; i < liczbaWierszy; i++)
        {
            int indeks = strona * liczbaWierszy + i;

            bool istnieje = indeks < wynikiFiltrowane.Count;

            wiersze[i].SetActive(istnieje);

            if (!istnieje)
                continue;

            var wynik = wynikiFiltrowane[indeks];
            var r = wynik.Referencja;

            komorki[i, 0].text = r.Miasto;
            komorki[i, 1].text = r.UTC.ToString("dd.MM.yyyy HH:mm", K);
            komorki[i, 2].text = r.Obiekt;
            komorki[i, 3].text = FormatujKat(r.Alt);
            komorki[i, 4].text = FormatujKat(r.Az);
            komorki[i, 5].text = FormatujKat(wynik.AltAplikacji);
            komorki[i, 6].text = FormatujKat(wynik.AzAplikacji);
            komorki[i, 7].text = FormatujKat(wynik.RoznicaKatowa);
            komorki[i, 8].text = wynik.CzyPoprawny ? "OK" : "BŁĄD";

            komorki[i, 8].color = wynik.CzyPoprawny ? kolorOK : kolorBledu;
        }

        tekstStrona.text = $"Strona {strona + 1} / {liczbaStron}";

        tekstLicznik.text = $"Wyświetlane wyniki: {wynikiFiltrowane.Count} / {wyniki.Count}";

        przyciskPoprzednia.interactable = strona > 0;
        przyciskNastepna.interactable = strona < liczbaStron - 1;
    }

    private static string FormatujKat(double wartosc)
    {
        return wartosc.ToString("F4", K) + "°";
    }

    // Weryfikacja 

    private void WczytajWyniki()
    {
        wyniki.Clear();
        strona = 0;

        try
        {
            var dbManager = FindAnyObjectByType<DbManager>();

            wyniki = WeryfikacjaPozycji.Wykonaj(dbManager);

            int poprawne = wyniki.Count(w => w.CzyPoprawny);

            double maksymalna = wyniki.Count > 0 ? wyniki.Max(w => w.RoznicaKatowa) : 0.0;

            tekstPodsumowanie.text =
                $"Poprawne wyniki: {poprawne}/{wyniki.Count}" +
                $"     |     Maks. różnica: {FormatujKat(maksymalna)}" +
                $"     |     Tolerancja: {PorownaniePozycji.TolerancjaStopnie}°";

            tekstPodsumowanie.color =
                wyniki.Count > 0 && poprawne == wyniki.Count ? kolorAkcentu : kolorBledu;
        }
        catch (Exception ex)
        {
            tekstPodsumowanie.text = "Błąd weryfikacji: " + ex.Message;

            tekstPodsumowanie.color = kolorBledu;

            Debug.LogError("PanelWeryfikacji: " + ex.Message);
        }

        UzupelnijFiltry();
        ZastosujFiltry();
    }

    // Otwieranie i zamykanie

    public bool CzyOtwarty => panel != null && panel.activeSelf;

    public void Otworz()
    {
        if (panel == null)
            return;

        panel.SetActive(true);
        WczytajWyniki();
    }

    public void Zamknij()
    {
        if (panel != null)
            panel.SetActive(false);
    }

    public void Przelacz()
    {
        if (CzyOtwarty)
            Zamknij();
        else
            Otworz();
    }

    // Pomocnicze elementy UI

    private Image NowyObraz(string nazwa, Transform rodzic, Color kolor)
    {
        var obiekt = new GameObject(nazwa, typeof(RectTransform), typeof(Image));

        obiekt.transform.SetParent(rodzic, false);

        var obraz = obiekt.GetComponent<Image>();
        obraz.color = kolor;

        return obraz;
    }

    private Text NowyTekst(
        string nazwa,
        Transform rodzic,
        string tresc,
        int rozmiar,
        TextAnchor wyrownanie,
        Color kolor)
    {
        var obiekt = new GameObject(nazwa, typeof(RectTransform), typeof(Text));

        obiekt.transform.SetParent(rodzic, false);

        var tekst = obiekt.GetComponent<Text>();

        tekst.font = czcionka;
        tekst.text = tresc;
        tekst.fontSize = rozmiar;
        tekst.alignment = wyrownanie;
        tekst.color = kolor;
        tekst.raycastTarget = false;

        tekst.horizontalOverflow = HorizontalWrapMode.Wrap;

        tekst.verticalOverflow = VerticalWrapMode.Truncate;

        return tekst;
    }

    private Button NowyPrzycisk(
        string nazwa,
        Transform rodzic,
        string napis,
        UnityEngine.Events.UnityAction akcja)
    {
        var obraz = NowyObraz(nazwa, rodzic, kolorWiersza);

        var przycisk = obraz.gameObject.AddComponent<Button>();

        przycisk.targetGraphic = obraz;

        var kolory = przycisk.colors;

        kolory.normalColor = new Color(0.85f, 0.85f, 0.85f, 1f);

        kolory.highlightedColor = Color.white;

        kolory.pressedColor = new Color(0.65f, 0.65f, 0.65f, 1f);

        kolory.selectedColor = new Color(0.85f, 0.85f, 0.85f, 1f);

        przycisk.colors = kolory;

        przycisk.onClick.AddListener(akcja);

        var tekst = NowyTekst(
            "Napis",
            obraz.transform,
            napis,
            rozmiarCzcionki,
            TextAnchor.MiddleCenter,
            Color.white);

        Rozciagnij(tekst.rectTransform);

        return przycisk;
    }

    private static void Ustaw(
        RectTransform rect,
        float x,
        float y,
        float szerokosc,
        float wysokosc)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);

        rect.pivot = new Vector2(0f, 1f);

        rect.anchoredPosition = new Vector2(x, -y);

        rect.sizeDelta = new Vector2(szerokosc, wysokosc);
    }

    private static void Rozciagnij(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}