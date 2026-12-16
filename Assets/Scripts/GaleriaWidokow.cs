using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class GaleriaWidokow : MonoBehaviour
{
    private OdczytywanieWidokow odczytywanieWidokow;

    private GameObject canvasObj;
    private GameObject panel;
    private Font font;
    private ScrollRect scrollRect;
    private RectTransform zawartosc;
    private GridLayoutGroup siatka;
    private List<Texture2D> wczytaneObrazy = new List<Texture2D>();
    private Text licznikWidokow;
    private Text komunikatGalerii;

    public bool CzyOtwarta => panel != null && panel.activeSelf;

    void Awake()
    {
        odczytywanieWidokow = FindAnyObjectByType<OdczytywanieWidokow>();
        font = UiFont.Get();

        ZbudujInterfejs();
    }

    public void Przelacz()
    {
        if (CzyOtwarta)
            Zamknij();
        else
            Otworz();
    }

    public void Otworz()
    {
        panel.SetActive(true);
        OdswiezGalerie();
    }

    public void Zamknij()
    {
        panel.SetActive(false);
        WyczyscGalerie();
    }

    private void ZbudujInterfejs()
    {
        // Canvas galerii
        canvasObj = new GameObject("GaleriaWidokowCanvas");

        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;

        var scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();

        // Panel galerii
        panel = new GameObject("PanelGalerii", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvasObj.transform, false);

        var rt = panel.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.15f, 0.15f);
        rt.anchorMax = new Vector2(0.85f, 0.85f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        panel.GetComponent<Image>().color = new Color(0.08f, 0.08f, 0.12f, 0.96f);

        // Tytuł galerii
        Text tytul = StworzTekst("Tytul", panel.transform, "Galeria zapisanych widoków", 32, TextAnchor.MiddleCenter);

        var rtTytul = tytul.rectTransform;
        rtTytul.anchorMin = new Vector2(0f, 1f);
        rtTytul.anchorMax = new Vector2(1f, 1f);
        rtTytul.offsetMin = new Vector2(70f, -70f);
        rtTytul.offsetMax = new Vector2(-70f, 0f);

        // Przycisk zamykania
        GameObject przycisk = new GameObject("PrzyciskZamknij", typeof(RectTransform), typeof(Image), typeof(Button));
        przycisk.transform.SetParent(panel.transform, false);

        var rtPrzycisk = przycisk.GetComponent<RectTransform>();
        rtPrzycisk.anchorMin = rtPrzycisk.anchorMax = rtPrzycisk.pivot = new Vector2(1f, 1f);
        rtPrzycisk.anchoredPosition = new Vector2(-15f, -15f);
        rtPrzycisk.sizeDelta = new Vector2(45f, 45f);

        przycisk.GetComponent<Image>().color = new Color(0.22f, 0.25f, 0.32f, 1f);

        var button = przycisk.GetComponent<Button>();
        button.targetGraphic = przycisk.GetComponent<Image>();
        button.onClick.AddListener(Zamknij);

        Text tekstPrzycisku = StworzTekst("Tekst", przycisk.transform, "X", 26, TextAnchor.MiddleCenter);

        tekstPrzycisku.rectTransform.anchorMin = Vector2.zero;
        tekstPrzycisku.rectTransform.anchorMax = Vector2.one;
        tekstPrzycisku.rectTransform.offsetMin = Vector2.zero;
        tekstPrzycisku.rectTransform.offsetMax = Vector2.zero;

        ZbudujObszarGalerii();
        ZbudujStopke();
        ZbudujKomunikatGalerii();
        panel.SetActive(false);
    }

    private void ZbudujObszarGalerii()
    {
        // Przewijany obraz galerii 
        GameObject obszar = new GameObject("ObszarGalerii", typeof(RectTransform), typeof(ScrollRect));
        obszar.transform.SetParent(panel.transform, false);

        var rtObszar = obszar.GetComponent<RectTransform>();
        rtObszar.anchorMin = Vector2.zero;
        rtObszar.anchorMax = Vector2.one;
        rtObszar.offsetMin = new Vector2(25f, 60f);
        rtObszar.offsetMax = new Vector2(-25f, -80f);

        scrollRect = obszar.GetComponent<ScrollRect>();

        // Widoczna część galerii
        GameObject viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
        viewport.transform.SetParent(obszar.transform, false);

        var rtViewport = viewport.GetComponent<RectTransform>();
        rtViewport.anchorMin = Vector2.zero;
        rtViewport.anchorMax = Vector2.one;
        rtViewport.offsetMin = Vector2.zero;
        rtViewport.offsetMax = new Vector2(-22f, 0f);

        viewport.GetComponent<Image>().color = Color.clear;

        // Zawartość galerii 
        GameObject content = new GameObject("Zawartosc", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
        content.transform.SetParent(viewport.transform, false);

        zawartosc = content.GetComponent<RectTransform>();
        zawartosc.anchorMin = new Vector2(0f, 1f);
        zawartosc.anchorMax = new Vector2(1f, 1f);
        zawartosc.pivot = new Vector2(0.5f, 1f);
        zawartosc.anchoredPosition = Vector2.zero;
        zawartosc.sizeDelta = Vector2.zero;

        // Rozmieszczanie miniatur 
        siatka = content.GetComponent<GridLayoutGroup>();
        siatka.cellSize = new Vector2(240f, 230f);
        siatka.spacing = new Vector2(15f, 15f);
        siatka.padding = new RectOffset(10, 10, 10, 10);
        siatka.childAlignment = TextAnchor.UpperCenter;
        siatka.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        siatka.constraintCount = 5;

        // Automatyczne dopasowanie wysokości zawartości 
        var fitter = content.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Konfiguracja przewijania 
        scrollRect.viewport = rtViewport;
        scrollRect.content = zawartosc;
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = 35f;
        ZbudujPasekPrzewijania(obszar.transform);
    }

    private void ZbudujPasekPrzewijania(Transform rodzic)
    {
        // Tło paska przewijania
        GameObject pasek = new GameObject("PasekPrzewijania", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
        pasek.transform.SetParent(rodzic, false);

        var rtPasek = pasek.GetComponent<RectTransform>();
        rtPasek.anchorMin = new Vector2(1f, 0f);
        rtPasek.anchorMax = Vector2.one;
        rtPasek.pivot = new Vector2(1f, 0.5f);
        rtPasek.sizeDelta = new Vector2(12f, 0f);
        rtPasek.anchoredPosition = Vector2.zero;

        pasek.GetComponent<Image>().color = new Color(0.16f, 0.18f, 0.23f, 1f);

        // Obszar przesuwania uchwytu
        GameObject obszar = new GameObject("ObszarUchwytu", typeof(RectTransform));
        obszar.transform.SetParent(pasek.transform, false);

        var rtObszar = obszar.GetComponent<RectTransform>();
        rtObszar.anchorMin = Vector2.zero;
        rtObszar.anchorMax = Vector2.one;
        rtObszar.offsetMin = new Vector2(2f, 2f);
        rtObszar.offsetMax = new Vector2(-2f, -2f);

        // Uchwyt paska
        GameObject uchwyt = new GameObject("Uchwyt", typeof(RectTransform), typeof(Image));
        uchwyt.transform.SetParent(obszar.transform, false);

        var rtUchwyt = uchwyt.GetComponent<RectTransform>();
        rtUchwyt.anchorMin = Vector2.zero;
        rtUchwyt.anchorMax = Vector2.one;
        rtUchwyt.offsetMin = Vector2.zero;
        rtUchwyt.offsetMax = Vector2.zero;

        uchwyt.GetComponent<Image>().color = new Color(0.42f, 0.46f, 0.54f, 1f);

        // Konfiguracja paska
        var scrollbar = pasek.GetComponent<Scrollbar>();
        scrollbar.handleRect = rtUchwyt;
        scrollbar.targetGraphic = uchwyt.GetComponent<Image>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.value = 1f;

        scrollRect.verticalScrollbar = scrollbar;
        scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
    }

    private Texture2D StworzMiniature(Texture2D obraz)
    {
        const int maksSzerokosc = 480;

        if (obraz.width <= maksSzerokosc)
            return obraz;

        int szerokosc = maksSzerokosc;
        int wysokosc = Mathf.Max(1, Mathf.RoundToInt((float)obraz.height / obraz.width * szerokosc));

        RenderTexture rt = RenderTexture.GetTemporary(szerokosc, wysokosc, 0, RenderTextureFormat.ARGB32);
        RenderTexture poprzedni = RenderTexture.active;

        Texture2D miniatura = null;

        try
        {
            Graphics.Blit(obraz, rt);
            RenderTexture.active = rt;

            miniatura = new Texture2D(szerokosc, wysokosc, TextureFormat.RGBA32, false);
            miniatura.ReadPixels(new Rect(0, 0, szerokosc, wysokosc), 0, 0);
            miniatura.Apply(false, true);

            return miniatura;
        }
        catch
        {
            if (miniatura != null)
                Destroy(miniatura);

            throw;
        }
        finally
        {
            RenderTexture.active = poprzedni;
            RenderTexture.ReleaseTemporary(rt);
        }
    }


    private void StworzElementGalerii(ZapisanyWidok widok, Texture2D obraz)
    {
        // Tło elementu
        GameObject element = new GameObject($"Widok_{widok.Id}", typeof(RectTransform), typeof(Image));
        element.transform.SetParent(zawartosc, false);
        element.GetComponent<Image>().color = new Color(0.22f, 0.25f, 0.32f, 1f);

        // Obszar miniatury
        GameObject obszarObrazu = new GameObject("ObszarObrazu", typeof(RectTransform));
        obszarObrazu.transform.SetParent(element.transform, false);

        var rtObszar = obszarObrazu.GetComponent<RectTransform>();
        rtObszar.anchorMin = new Vector2(0f, 0.40f);
        rtObszar.anchorMax = Vector2.one;
        rtObszar.offsetMin = new Vector2(6f, 0f);
        rtObszar.offsetMax = new Vector2(-6f, -6f);

        // Obraz zapisanego widoku
        GameObject obiektObrazu = new GameObject("Miniatura", typeof(RectTransform), typeof(RawImage));
        obiektObrazu.transform.SetParent(obszarObrazu.transform, false);

        var miniatura = obiektObrazu.GetComponent<RawImage>();
        miniatura.texture = obraz;
        miniatura.raycastTarget = false;

        // Zachowanie proporcji obrazu
        var proporcje = obiektObrazu.AddComponent<AspectRatioFitter>();
        proporcje.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        proporcje.aspectRatio = (float)obraz.width / obraz.height;

        // Lokalizacja obserwacji
        Text lokalizacja = StworzTekst("Lokalizacja", element.transform, odczytywanieWidokow.FormatujLokalizacje(widok), 20, TextAnchor.MiddleCenter);
        lokalizacja.rectTransform.anchorMin = new Vector2(0f, 0.25f);
        lokalizacja.rectTransform.anchorMax = new Vector2(1f, 0.40f);
        lokalizacja.rectTransform.offsetMin = new Vector2(5f, 0f);
        lokalizacja.rectTransform.offsetMax = new Vector2(-5f, 0f);

        // Data i godzina obserwacji
        string sformatowanyCzas = odczytywanieWidokow.FormatujCzasObserwacji(widok);

        int indeksSpacji = sformatowanyCzas.IndexOf(' ');

        if (indeksSpacji == 10)
            sformatowanyCzas = sformatowanyCzas.Remove(indeksSpacji, 1).Insert(indeksSpacji, "\n");

        Text czas = StworzTekst("CzasObserwacji", element.transform, sformatowanyCzas, 18, TextAnchor.MiddleCenter);

        czas.rectTransform.anchorMin = Vector2.zero;
        czas.rectTransform.anchorMax = new Vector2(1f, 0.25f);
        czas.rectTransform.offsetMin = new Vector2(5f, 3f);
        czas.rectTransform.offsetMax = new Vector2(-5f, 0f);

        czas.color = new Color(0.85f, 0.85f, 0.85f, 1f);
    }

    private Text StworzTekst(string nazwa, Transform rodzic, string tresc, int rozmiar, TextAnchor wyrownanie)
    {
        var obiekt = new GameObject(nazwa, typeof(RectTransform), typeof(Text));
        obiekt.transform.SetParent(rodzic, false);

        var tekst = obiekt.GetComponent<Text>();
        tekst.font = font;
        tekst.text = tresc;
        tekst.fontSize = rozmiar;
        tekst.alignment = wyrownanie;
        tekst.color = Color.white;
        tekst.raycastTarget = false;

        return tekst;
    }

    void OnDestroy()
    {
        WyczyscGalerie();
        if (canvasObj != null) 
            Destroy(canvasObj);
    }


    public void OdswiezGalerie()
    {
        WyczyscGalerie();

        komunikatGalerii.gameObject.SetActive(false);
        licznikWidokow.text = "Zapisane widoki: 0";

        try
        {
            if (odczytywanieWidokow == null)
                throw new System.InvalidOperationException("Nie znaleziono komponentu OdczytywanieWidokow.");

            List<ZapisanyWidok> widoki = odczytywanieWidokow.PobierzZapisaneWidoki();
            

            // Brak zapisanych widoków
            if (widoki.Count == 0)
            {
                komunikatGalerii.text = "Brak zapisanych widoków nieba.\nZapisz widok nieba, aby pojawił się w galerii.";
                komunikatGalerii.gameObject.SetActive(true);
                return;
            }

            // Wczytywanie obrazów
            foreach (ZapisanyWidok widok in widoki)
            {
                Texture2D obraz = odczytywanieWidokow.WczytajObraz(widok);

                if (obraz == null)
                    continue;

                Texture2D miniatura = null;

                try
                {
                    miniatura = StworzMiniature(obraz);
                }
                finally
                {
                    if (miniatura != obraz)
                        Destroy(obraz);
                }

                wczytaneObrazy.Add(miniatura);
                StworzElementGalerii(widok, miniatura);
            }

            // Aktualizacja licznika
            licznikWidokow.text = $"Zapisane widoki: {wczytaneObrazy.Count}";

            if (wczytaneObrazy.Count < widoki.Count)
                licznikWidokow.text = $"Wyświetlono: {wczytaneObrazy.Count}/{widoki.Count}";

            // Nie udało się odczytać żadnego obrazu
            if (wczytaneObrazy.Count == 0)
            {
                komunikatGalerii.text = "Nie udało się odczytać zapisanych obrazów.";
                komunikatGalerii.gameObject.SetActive(true);
            }

            Canvas.ForceUpdateCanvases();
            DopasujRozmiarMiniatur();
            LayoutRebuilder.ForceRebuildLayoutImmediate(zawartosc);
            Canvas.ForceUpdateCanvases();

            scrollRect.StopMovement();
            scrollRect.verticalNormalizedPosition = 1f;

            Debug.Log($"Galeria: wyświetlono {wczytaneObrazy.Count}/{widoki.Count} zapisanych widoków.");
        }
        catch (System.Exception ex)
        {
            WyczyscGalerie();

            licznikWidokow.text = "Zapisane widoki: —";
            komunikatGalerii.text = "Nie udało się wczytać galerii.";
            komunikatGalerii.gameObject.SetActive(true);

            Debug.LogError($"Błąd podczas wczytywania galerii: {ex.Message}");
        }
    }

    private void DopasujRozmiarMiniatur()
    {
        if (siatka == null || scrollRect == null || scrollRect.viewport == null) return;

        int liczbaKolumn = siatka.constraintCount;

        float dostepnaSzerokosc = scrollRect.viewport.rect.width;
        float odstepy = siatka.spacing.x * (liczbaKolumn - 1);
        float marginesy = siatka.padding.left + siatka.padding.right;

        float szerokosc = (dostepnaSzerokosc - odstepy - marginesy) / liczbaKolumn;

        if (szerokosc <= 0f) return;

        siatka.cellSize = new Vector2(szerokosc, szerokosc * 230f / 240f);
    }

    void LateUpdate()
    {
        if (CzyOtwarta)
            DopasujRozmiarMiniatur();
    }

    private void ZbudujStopke()
    {
        // Linia oddzielająca stopkę
        GameObject linia = new GameObject("LiniaStopki", typeof(RectTransform), typeof(Image));
        linia.transform.SetParent(panel.transform, false);

        var rtLinia = linia.GetComponent<RectTransform>();
        rtLinia.anchorMin = new Vector2(0f, 0f);
        rtLinia.anchorMax = new Vector2(1f, 0f);
        rtLinia.offsetMin = new Vector2(25f, 45f);
        rtLinia.offsetMax = new Vector2(-25f, 46f);

        linia.GetComponent<Image>().color = new Color(0.35f, 0.38f, 0.45f, 1f);
        linia.GetComponent<Image>().raycastTarget = false;

        // Licznik zapisanych widoków
        licznikWidokow = StworzTekst("LicznikWidokow", panel.transform, "Zapisane widoki: 0", 22, TextAnchor.MiddleLeft);

        licznikWidokow.rectTransform.anchorMin = Vector2.zero;
        licznikWidokow.rectTransform.anchorMax = new Vector2(0.4f, 0f);
        licznikWidokow.rectTransform.offsetMin = new Vector2(25f, 5f);
        licznikWidokow.rectTransform.offsetMax = new Vector2(0f, 40f);

        // Informacja o strefach czasowych
        Text informacja = StworzTekst("InformacjaOCzasie", panel.transform, "Godziny w czasie lokalnym, o ile nie oznaczono UTC.", 20, TextAnchor.MiddleRight);

        informacja.rectTransform.anchorMin = new Vector2(0.4f, 0f);
        informacja.rectTransform.anchorMax = new Vector2(1f, 0f);
        informacja.rectTransform.offsetMin = new Vector2(0f, 5f);
        informacja.rectTransform.offsetMax = new Vector2(-25f, 40f);

        informacja.color = new Color(0.75f, 0.75f, 0.75f, 1f);
    }

    private void ZbudujKomunikatGalerii()
    {
        komunikatGalerii = StworzTekst("KomunikatGalerii", panel.transform, "", 26, TextAnchor.MiddleCenter);

        komunikatGalerii.rectTransform.anchorMin = Vector2.zero;
        komunikatGalerii.rectTransform.anchorMax = Vector2.one;
        komunikatGalerii.rectTransform.offsetMin = new Vector2(25f, 60f);
        komunikatGalerii.rectTransform.offsetMax = new Vector2(-25f, -80f);

        komunikatGalerii.color = new Color(0.85f, 0.85f, 0.85f, 1f);
        komunikatGalerii.gameObject.SetActive(false);
    }

    [ContextMenu("Test otwierania galerii")]
    private void TestOtwieraniaGalerii()
    {
        Przelacz();
    }

    private void WyczyscGalerie()
    {
        if (zawartosc != null)
        {
            foreach (Transform element in zawartosc)
            {
                element.gameObject.SetActive(false);
                Destroy(element.gameObject);
            }
        }

        foreach (Texture2D obraz in wczytaneObrazy)
        {
            if (obraz != null)
                Destroy(obraz);
        }

        wczytaneObrazy.Clear();
    }
}
