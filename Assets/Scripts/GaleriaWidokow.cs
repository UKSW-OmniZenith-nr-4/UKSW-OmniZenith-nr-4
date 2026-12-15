using UnityEngine;
using UnityEngine.UI;

public class GaleriaWidokow : MonoBehaviour
{
    private OdczytywanieWidokow odczytywanieWidokow;

    private GameObject canvasObj;
    private GameObject panel;
    private Font font;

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
    }

    public void Zamknij()
    {
        panel.SetActive(false);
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

        panel.SetActive(false);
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
        if (canvasObj != null) 
            Destroy(canvasObj);
    }

    [ContextMenu("Test otwierania galerii")]
    private void TestOtwieraniaGalerii()
    {
        Przelacz();
    }
}
