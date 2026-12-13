using System;
using UnityEngine;
using System.IO;

public class ZapisywanieWidokow : MonoBehaviour
{
    [Header("Kamera nieba")]
    [SerializeField] private Camera kamera;
    private const string KatalogWidokow = "ZapisaneWidoki";

    void Awake()
    {
        if (kamera == null)
            kamera = Camera.main;
    }

    public byte[] PrzechwycObraz()
    {
        if (kamera == null)
            throw new InvalidOperationException("Nie znaleziono kamery nieba.");

        int wysokosc = kamera.pixelHeight;
        int szerokosc = Mathf.RoundToInt(wysokosc * kamera.aspect);
        
        if (szerokosc <= 0 || wysokosc <= 0)
            throw new InvalidOperationException("Niepoprawna rozdzielczość obrazu.");

        RenderTexture poprzedniCel = kamera.targetTexture;
        RenderTexture poprzedniaAktywna = RenderTexture.active;

        RenderTexture renderTexture = null;
        Texture2D obraz = null;

        try
        {
            renderTexture = RenderTexture.GetTemporary(szerokosc, wysokosc, 24, RenderTextureFormat.ARGB32);

            kamera.targetTexture = renderTexture;
            kamera.Render();

            RenderTexture.active = renderTexture;

            obraz = new Texture2D(szerokosc, wysokosc, TextureFormat.RGB24, false);
            obraz.ReadPixels(new Rect(0, 0, szerokosc, wysokosc), 0, 0);
            obraz.Apply();

            return obraz.EncodeToPNG(); // konwersja do formatu PNG
        }
        finally
        {
            kamera.targetTexture = poprzedniCel;
            RenderTexture.active = poprzedniaAktywna;

            if (obraz != null)
                Destroy(obraz);

            if (renderTexture != null)
                RenderTexture.ReleaseTemporary(renderTexture);
        }
    }

    public string ZapiszObraz()
    {
        byte[] danePng = PrzechwycObraz();

        string katalog = Path.Combine(Application.persistentDataPath, KatalogWidokow);
        Directory.CreateDirectory(katalog);

        string nazwaPliku = $"Widok_{DateTime.UtcNow:yyMMdd_HHmmss}_{Guid.NewGuid():N}.png"; // unikalna nazwa 

        string sciezkaWzgledna = Path.Combine(KatalogWidokow, nazwaPliku);
        string sciezkaPelna = Path.Combine(Application.persistentDataPath, sciezkaWzgledna);

        File.WriteAllBytes(sciezkaPelna, danePng);

        return sciezkaWzgledna.Replace('\\', '/');
    }

    [ContextMenu("Test zapisu widoku")]
    private void TestZapisuWidoku()
    {
        try
        {
            string sciezka = ZapiszObraz();
            Debug.Log($"Zapisano widok: {sciezka}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"Wystąpił błąd podczas zapisywania widoku: {ex.Message}");
        }
    }
}