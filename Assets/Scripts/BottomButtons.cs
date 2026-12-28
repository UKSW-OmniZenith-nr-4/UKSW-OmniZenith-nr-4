using UnityEngine;
using UnityEngine.UI;
using System.Collections;

// Bottom bar buttons (centre): trees ON/OFF, constellations ON/OFF, star catalogue (KatalogGwiazd).
// Sits on the existing Clock bar (Clock.PasekTransform). The old OnGUI buttons of
// TreesToggle / ConstellationLines are switched off (the components are only disabled).
public class BottomButtons : MonoBehaviour
{
    public int size = 64;
    public float spacing = 12f;
    public float offsetY = 0f;   // > 0 raises the buttons
    public Color colorOn = new Color(1f, 0.82f, 0.35f, 1f);
    public Color colorOff = new Color(0.22f, 0.25f, 0.32f, 1f);
    
    [Header("Ikony (kwadratowe PNG; puste = zwykly przycisk z tekstem)")]
    public Sprite treesOn;
    public Sprite treesOff;
    public Sprite linesOn;
    public Sprite linesOff;
    public Sprite namesOn;
    public Sprite namesOff;
    public Sprite catalogOn;
    public Sprite catalogOff;
    public Sprite daySkyOn;
    public Sprite daySkyOff;
    public Sprite verificationIcon;
    public Sprite saveViewIcon;
    public Sprite galleryIcon;
    public Sprite dateTimeIcon;

    [Header("Tla (puste = bez zmian)")]
    public Sprite citySprite;                          // tlo przycisku miasta
    public Sprite clockSprite;                         // tlo bloku czas + data
    public Vector2 clockSize = new Vector2(560f, 64f);
    public float clockOffsetX = -10f;                  // odstep od prawej krawedzi
    public float clockOffsetY = 0f;

    bool cityDone, clockDone;

    Font font;
    GameObject trees;
    ConstellationLines cl;

    Image daySkyBg;
    Text daySkyTxt;
    Image treesBg, linesBg, namesBg, starsBg, verificationBg, saveViewBg, galleryBg;
    Text treesTxt, linesTxt, namesTxt, starsTxt, verificationTxt, saveViewTxt, galleryTxt;
    KatalogGwiazd catalog;
    GameObject oldCatalogButton;
    System.Reflection.FieldInfo panelField;
    PanelWeryfikacji verification;
    ZapisywanieWidokow zapisywanieWidokow;
    GaleriaWidokow galeriaWidokow;
    GameObject saveMessagePanel;
    Text saveMessageText;
    Coroutine saveMessageCoroutine;
    TimePanel timePanel;
    Image timeBg;
    Text timeTxt;

    void Start()
    {
        font = UiFont.Get();
        zapisywanieWidokow = FindAnyObjectByType<ZapisywanieWidokow>();
        galeriaWidokow = FindAnyObjectByType<GaleriaWidokow>();

        verification = FindFirstObjectByType<PanelWeryfikacji>();

        timePanel = FindFirstObjectByType<TimePanel>();
        if (timePanel == null)
            timePanel = new GameObject("PanelCzasu").AddComponent<TimePanel>();

        ObservationTime.Zmienione += Refresh;

        if (verification == null)
        {
            var obiekt = new GameObject("Weryfikacja");
            verification = obiekt.AddComponent<PanelWeryfikacji>();
        }

        trees = GameObject.Find("Trees");
        var tt = FindFirstObjectByType<TreesToggle>();
        if (tt != null) tt.enabled = false;               // hide old OnGUI button

        cl = FindFirstObjectByType<ConstellationLines>();
        if (cl != null)
        {
            cl.enabled = false;                            // hide old OnGUI button
        }

        catalog = FindFirstObjectByType<KatalogGwiazd>();
        if (catalog != null)
            panelField = typeof(KatalogGwiazd).GetField("panel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        Transform parent = Clock.PasekTransform;
        if (parent == null)
        {
            var o = new GameObject("BottomButtonsCanvas");
            var c = o.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            var sc = o.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080);
            sc.matchWidthOrHeight = 0.5f;
            parent = o.transform;
        }
        var canvasRoot = parent.GetComponentInParent<Canvas>();
        if (canvasRoot.GetComponent<GraphicRaycaster>() == null)
            canvasRoot.gameObject.AddComponent<GraphicRaycaster>();

        float step = size + spacing;
        treesBg = MakeButton("BtnTrees", parent, -4f * step, out treesTxt, ToggleTrees);
        linesBg = MakeButton("BtnLines", parent, -3f * step, out linesTxt, ToggleLines);
        namesBg = MakeButton("BtnNames", parent, -2f * step, out namesTxt, ToggleNames);
        daySkyBg = MakeButton("BtnDaySky", parent, -1f * step, out daySkyTxt, ToggleDaySky);
        starsBg = MakeButton("BtnStars", parent, 0f, out starsTxt, ToggleCatalog);
        verificationBg = MakeButton("BtnVerification", parent, 1f * step, out verificationTxt, ToggleVerification);
        saveViewBg = MakeButton("BtnSaveView", parent, 2f * step, out saveViewTxt, SaveView);
        galleryBg = MakeButton("BtnGallery", parent, 3f * step, out galleryTxt, ToggleGallery);
        timeBg = MakeButton("BtnCzas", parent, 4f * step, out timeTxt, () => timePanel.Przelacz()); CreateSaveMessage(parent);

        Refresh();
    }

    // ---------- actions ----------

    void ToggleTrees()
    {
        if (trees == null) trees = GameObject.Find("Trees");
        if (trees != null) trees.SetActive(!trees.activeSelf);
        Refresh();
    }

    void ToggleLines()
    {
        if (cl != null) cl.ToggleLines();
        Refresh();
    }

    void ToggleNames()
    {
        if (cl != null) cl.ToggleNames();
        Refresh();
    }

    void ToggleDaySky()
    {
        DaySky.Przelacz();
        Refresh();
    }

    void ToggleCatalog()
    {
        if (catalog != null) catalog.Przelacz();
        Refresh();
    }

    void ToggleVerification()
    {
        if (verification != null)
            verification.Przelacz();

        Refresh();
    }

    void SaveView()
    {
        try
        {
            if(zapisywanieWidokow == null)
                throw new System.InvalidOperationException("Nie znaleziono komponentu ZapisywanieWidokow.");
            ZapisanyWidok widok = zapisywanieWidokow.ZapiszWidok();
            ShowSaveMessage("Widok nieba zosta³ zapisany.", true);
            Debug.Log($"Zapisano widok nieba. Id: {widok.Id}");
        }
        catch(System.Exception ex)
        {
            ShowSaveMessage("Nie uda³o siê zapisaæ widoku.", false);
            Debug.LogError($"Wyst¹pi³ b³¹d podczas zapisywania widoku: {ex.Message}");
        }
        if (galeriaWidokow != null && galeriaWidokow.CzyOtwarta)
            galeriaWidokow.OdswiezGalerie();
    }

    void ToggleGallery()
    {
        if (galeriaWidokow != null)
            galeriaWidokow.Przelacz();
    }

    bool CatalogOpen()
    {
        if (catalog == null || panelField == null) return false;
        var go = panelField.GetValue(catalog) as GameObject;
        return go != null && go.activeSelf;
    }

    // Hide the old wide catalogue button once it exists, keep icon state in sync
    void Update()
    {
        ApplyBackgrounds();
        if (oldCatalogButton == null)
        {
            oldCatalogButton = GameObject.Find("IkonaKatalog");
            if (oldCatalogButton != null) oldCatalogButton.SetActive(false);
        }
        if (starsBg != null)
        {
            bool p = CatalogOpen();
            if (p != lastCatalogOpen) { lastCatalogOpen = p; Refresh(); }
        }
    }
    bool lastCatalogOpen;

    // City button and clock/date block get their own sprite backgrounds
    void ApplyBackgrounds()
    {
        if (!cityDone && citySprite != null)
        {
            var go = GameObject.Find("PrzyciskLokalizacji");
            if (go != null)
            {
                var img = go.GetComponent<Image>();
                if (img != null) { img.sprite = citySprite; img.type = Image.Type.Simple; img.color = Color.white; cityDone = true; }
            }
        }

        if (!clockDone && clockSprite != null && Clock.PasekTransform != null)
        {
            var o = new GameObject("ClockBg", typeof(RectTransform), typeof(Image));
            o.transform.SetParent(Clock.PasekTransform, false);
            o.transform.SetAsFirstSibling();               // behind the time/date text
            var rt = (RectTransform)o.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0.5f);
            rt.anchoredPosition = new Vector2(clockOffsetX, clockOffsetY);
            rt.sizeDelta = clockSize;
            var img = o.GetComponent<Image>();
            img.sprite = clockSprite;
            img.raycastTarget = false;
            clockDone = true;
        }
    }

    void Refresh()
    {
        bool t = trees != null && trees.activeSelf;
        Apply(treesBg, treesTxt, t, treesOn, treesOff, "Drzewa\n" + (t ? "ON" : "OFF"));

        bool l = cl != null && cl.LinesVisible;
        Apply(linesBg, linesTxt, l, linesOn, linesOff, "Linie\n" + (l ? "ON" : "OFF"));

        bool n = cl != null && cl.NamesVisible;
        Apply(namesBg, namesTxt, n, namesOn, namesOff, "Nazwy\n" + (n ? "ON" : "OFF"));

        bool d = DaySky.Wlaczone;
        Apply(daySkyBg, daySkyTxt, d, daySkyOn, daySkyOff, "Dzien\n" + (d ? "ON" : "OFF"));

        bool p = CatalogOpen();
        Apply(starsBg, starsTxt, p, catalogOn, catalogOff, "Katalog");

        bool v = verification != null && verification.CzyOtwarty;
        Apply(verificationBg, verificationTxt, true, verificationIcon, verificationIcon, "Weryfikacja");

        Apply(saveViewBg, saveViewTxt, false, saveViewIcon, saveViewIcon, "Zapisz");
        
        Apply(galleryBg, galleryTxt, false, galleryIcon, galleryIcon, "Galeria");

        Apply(timeBg, timeTxt, !ObservationTime.CzyBiezacy, dateTimeIcon, dateTimeIcon, "Czas");
    }

    // With icons: show the sprite (no tint, no text). Without: coloured button with text.
    void Apply(Image bg, Text txt, bool on, Sprite spOn, Sprite spOff, string label)
    {
        Sprite sp = on ? spOn : spOff;
        if (sp == null) sp = spOn != null ? spOn : spOff;   // only one icon given
        if (sp != null)
        {
            bg.sprite = sp;
            bg.color = (spOn != null && spOff != null) || on ? Color.white : new Color(1f, 1f, 1f, 0.45f);
            txt.text = "";
        }
        else
        {
            bg.sprite = null;
            bg.color = on ? colorOn : colorOff;
            txt.text = label;
            txt.color = on ? Color.black : Color.white;
        }
    }

    void CreateSaveMessage(Transform parent)
    {
        saveMessagePanel = new GameObject("SaveMessage", typeof(RectTransform), typeof(Image));
        saveMessagePanel.transform.SetParent(parent, false);

        var rt = (RectTransform)saveMessagePanel.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, offsetY + size / 2f + 40f);
        rt.sizeDelta = new Vector2(460f, 50f);

        var bg = saveMessagePanel.GetComponent<Image>();
        bg.color = new Color(0.08f, 0.08f, 0.12f, 0.9f);
        bg.raycastTarget = false;

        saveMessageText = MakeText("MessageText", saveMessagePanel.transform, 24, TextAnchor.MiddleCenter, Color.white);
        Stretch((RectTransform)saveMessageText.transform, 10, 5, 10, 5);

        saveMessagePanel.SetActive(false);
    }

    void ShowSaveMessage(string message, bool success)
    {
        if (saveMessageCoroutine != null)
            StopCoroutine(saveMessageCoroutine);

        saveMessageText.text = message;
        saveMessageText.color = success ? new Color(0.65f, 0.9f, 0.7f) : new Color(1f, 0.45f, 0.45f);

        saveMessagePanel.SetActive(true);
        saveMessageCoroutine = StartCoroutine(HideSaveMessage());
    }

    IEnumerator HideSaveMessage()
    {
        yield return new WaitForSecondsRealtime(3f);

        saveMessagePanel.SetActive(false);
        saveMessageCoroutine = null;
    }

    // ---------- UI building ----------

    Image MakeButton(string name, Transform parent, float x, out Text label, UnityEngine.Events.UnityAction onClick)
    {
        var o = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        o.transform.SetParent(parent, false);
        var rt = (RectTransform)o.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, offsetY);
        rt.sizeDelta = new Vector2(size, size);

        var img = o.GetComponent<Image>();
        img.color = colorOff;
        var b = o.GetComponent<Button>();
        b.targetGraphic = img;
        b.onClick.AddListener(onClick);

        label = MakeText("Text", o.transform, 15, TextAnchor.MiddleCenter, Color.white);
        Stretch((RectTransform)label.transform, 2, 2, 2, 2);
        return img;
    }

    Text MakeText(string name, Transform parent, int fontSize, TextAnchor anchor, Color color)
    {
        var o = new GameObject(name, typeof(RectTransform), typeof(Text));
        o.transform.SetParent(parent, false);
        var t = o.GetComponent<Text>();
        t.font = font;
        t.fontSize = fontSize;
        t.alignment = anchor;
        t.color = color;
        t.raycastTarget = false;
        return t;
    }

    static void Stretch(RectTransform rt, float l, float b, float r, float t)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(l, b);
        rt.offsetMax = new Vector2(-r, -t);
    }

    void OnDestroy() => ObservationTime.Zmienione -= Refresh;
}
