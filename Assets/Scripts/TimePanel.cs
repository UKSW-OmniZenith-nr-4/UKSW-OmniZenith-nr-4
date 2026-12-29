using UnityEngine;
using UnityEngine.UI;

// Okno wpisywania daty i godziny (budowane z kodu)
public class TimePanel : MonoBehaviour
{
    GameObject canvasObj, okno;
    InputField poleData, poleGodzina;
    Text opisStrefy, komunikat, epoka;
    bool pne;

    public bool CzyOtwarty => canvasObj != null && canvasObj.activeSelf;

    void OnDestroy()
    {
        if (canvasObj != null) Destroy(canvasObj);
    }

    // Wywo³ywane przyciskiem z BottomButtons
    public void Przelacz()
    {
        if (CzyOtwarty) canvasObj.SetActive(false);
        else Otworz();
    }

    void Otworz()
    {
        if (okno == null) ZbudujOkno();

        var czas = ObservationTime.Lokalny;
        poleData.text = ObservationTime.DataTekst;
        UstawEpoke(ObservationTime.CzyPne);
        poleGodzina.text = czas.ToString("HH:mm");
        opisStrefy.text = $"Czas w strefie {ObservationTime.OpisStrefy}";
        komunikat.text = "";
        canvasObj.SetActive(true);
    }

    void UstawEpoke(bool v)
    {
        pne = v;
        epoka.text = v ? "p.n.e." : "n.e.";
    }

    // Okno zostaje otwarte; zamyka je "Anuluj" lub przycisk na pasku
    void Zastosuj()
    {
        bool ok = ObservationTime.Ustaw(poleData.text, poleGodzina.text, pne, out string blad);
        komunikat.color = ok ? Color.green : new Color(1f, 0.5f, 0.5f);
        komunikat.text = ok ? "Ustawiono czas obserwacji." : blad;
        if (ok) opisStrefy.text = $"Czas w strefie {ObservationTime.OpisStrefy}";
    }

    void Teraz()
    {
        ObservationTime.UstawBiezacy();
        Otworz();
    }

    void ZbudujOkno()
    {
        canvasObj = new GameObject("CzasCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        okno = Element("Okno", canvasObj.transform, Vector2.zero, new Vector2(520f, 380f), typeof(Image));
        okno.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.9f);
        Transform t = okno.transform;

        Napis("Data (DD.MM.RRRR)", t, new Vector2(0f, 150f));
        poleData = Pole(t, new Vector2(0f, 110f));
        epoka = Przycisk("n.e.", t, new Vector2(200f, 110f), new Vector2(90f, 42f),
            () => UstawEpoke(!pne)).GetComponentInChildren<Text>();
        Napis("Godzina (GG:MM)", t, new Vector2(0f, 60f));
        poleGodzina = Pole(t, new Vector2(0f, 20f));
        opisStrefy = Napis("", t, new Vector2(0f, -35f));
        komunikat = Napis("", t, new Vector2(0f, -80f));
        komunikat.color = new Color(1f, 0.5f, 0.5f);
        komunikat.fontSize = 18;

        Przycisk("Zastosuj", t, new Vector2(-160f, -140f), new Vector2(140f, 45f), Zastosuj);
        Przycisk("Anuluj", t, new Vector2(160f, -140f), new Vector2(140f, 45f), () => canvasObj.SetActive(false));
    }

    static GameObject Element(string nazwa, Transform rodzic, Vector2 pozycja, Vector2 rozmiar, System.Type typ)
    {
        var obj = new GameObject(nazwa, typeof(RectTransform), typ);
        obj.transform.SetParent(rodzic, false);
        var rt = obj.GetComponent<RectTransform>();
        rt.anchoredPosition = pozycja;
        rt.sizeDelta = rozmiar;
        return obj;
    }

    static Text Napis(string tresc, Transform rodzic, Vector2 pozycja)
    {
        var t = Element("Napis", rodzic, pozycja, new Vector2(500f, 35f), typeof(Text)).GetComponent<Text>();
        t.font = UiFont.Get();
        t.fontSize = 22;
        t.color = Color.white;
        t.alignment = TextAnchor.MiddleCenter;
        t.text = tresc;
        t.raycastTarget = false;
        return t;
    }

    static InputField Pole(Transform rodzic, Vector2 pozycja)
    {
        var obj = Element("Pole", rodzic, pozycja, new Vector2(260f, 42f), typeof(Image));
        var tekst = Napis("", obj.transform, Vector2.zero);
        tekst.rectTransform.sizeDelta = new Vector2(240f, 36f);
        tekst.color = Color.black;
        tekst.supportRichText = false;
        var pole = obj.AddComponent<InputField>();
        pole.textComponent = tekst;
        return pole;
    }

    static GameObject Przycisk(string tresc, Transform rodzic, Vector2 pozycja, Vector2 rozmiar,
        UnityEngine.Events.UnityAction akcja)
    {
        var obj = Element(tresc, rodzic, pozycja, rozmiar, typeof(Image));
        obj.GetComponent<Image>().color = new Color(0.2f, 0.3f, 0.5f);
        obj.AddComponent<Button>().onClick.AddListener(akcja);
        Napis(tresc, obj.transform, Vector2.zero).rectTransform.sizeDelta = rozmiar;
        return obj;
    }
}