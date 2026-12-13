using System;
using UnityEngine;
using System.IO;

public class ZapisywanieWidokow : MonoBehaviour
{
    [Header("Kamera nieba")]
    [SerializeField] private Camera kamera;
    private DbManager dbManager;
    private SkyBuilder skyBuilder;
    private const string KatalogWidokow = "ZapisaneWidoki";

    void Awake()
    {
        if (kamera == null)
            kamera = Camera.main;

        dbManager = FindAnyObjectByType<DbManager>();
        skyBuilder = FindAnyObjectByType<SkyBuilder>();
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

    public ZapisanyWidok ZapiszWidok()
    {
        if (dbManager == null || dbManager.Db == null || !dbManager.KatalogGotowy)
            throw new InvalidOperationException("Baza danych nie jest gotowa.");

        if (skyBuilder == null)
            throw new InvalidOperationException("Nie znaleziono SkyBuilder.");

        if (!skyBuilder.CzasObserwacjiUtc.HasValue)
            throw new InvalidOperationException("Niebo nie zostało jeszcze przeliczone.");

        if (!City.Ustawiona || City.Lat != skyBuilder.latitude || City.Lon != skyBuilder.longitude)
            throw new InvalidOperationException("Lokalizacja obserwacji nie jest jeszcze gotowa.");

        // Przygotowanie metadanych aktualnego widoku
        var widok = new ZapisanyWidok
        {
            MiastoId = City.MiastoId,
            Lat = skyBuilder.latitude,
            Lon = skyBuilder.longitude,
            CzasUtc = skyBuilder.CzasObserwacjiUtc.Value.ToUniversalTime().ToString("O")
        };

        // Zapis obrazu PNG
        widok.SciezkaPng = ZapiszObraz();

        try
        {
            // Zapis metadanych w bazie SQLite
            if (dbManager.Db.Insert(widok) != 1)
                throw new InvalidOperationException("Nie udało się zapisać rekordu widoku.");
        }
        catch
        {
            // Usunięcie obrazu w przypadku nieudanego zapisu do bazy
            string sciezkaPelna = Path.Combine(Application.persistentDataPath, widok.SciezkaPng);

            try
            {
                if (File.Exists(sciezkaPelna))
                    File.Delete(sciezkaPelna);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Nie udało się usunąć obrazu: {ex.Message}");
            }

            throw;
        }

        return widok;
    }

    [ContextMenu("Test zapisu widoku")]
    private void TestZapisuWidoku()
    {
        try
        {
            ZapisanyWidok widok = ZapiszWidok();
            Debug.Log($"Zapisano widok:" +
             $"\nId: {widok.Id}" +
             $"\nMiastoId: {widok.MiastoId?.ToString() ?? "NULL"}" +
             $"\nLat: {widok.Lat}" +
             $"\nLon: {widok.Lon}" +
             $"\nCzas UTC: {widok.CzasUtc}" +
             $"\nŚcieżka PNG: {widok.SciezkaPng}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"Wystąpił błąd podczas zapisywania widoku: {ex.Message}");
        }
    }
}