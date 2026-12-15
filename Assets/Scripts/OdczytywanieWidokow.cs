using System;
using System.Collections.Generic;
using UnityEngine;
using System.IO;

public class OdczytywanieWidokow : MonoBehaviour
{
    private DbManager dbManager;

    void Awake()
    {
        dbManager = FindAnyObjectByType<DbManager>();
    }

    public List<ZapisanyWidok> PobierzZapisaneWidoki()
    {
        if (dbManager == null || dbManager.Db == null || !dbManager.KatalogGotowy)
            throw new InvalidOperationException("Baza danych nie jest gotowa.");

        return dbManager.Db.Table<ZapisanyWidok>().OrderByDescending(w => w.Id).ToList();
    }

    public Texture2D WczytajObraz(ZapisanyWidok widok)
    {
        if (widok == null || string.IsNullOrWhiteSpace(widok.SciezkaPng))
            return null;
        Texture2D obraz = null;

        try
        {
            string sciezkaPelna = Path.Combine(Application.persistentDataPath, widok.SciezkaPng);

            if (!File.Exists(sciezkaPelna))
            {
                Debug.LogWarning($"Nie znaleziono obrazu: {sciezkaPelna}");
                return null;
            }

            byte[] danePng = File.ReadAllBytes(sciezkaPelna);

            obraz = new Texture2D(2, 2, TextureFormat.RGBA32, false);

            if (!obraz.LoadImage(danePng))
            {
                Destroy(obraz);
                Debug.LogWarning($"Nie udało się odczytać obrazu: {sciezkaPelna}");
                return null;
            }

            return obraz;
        }
        catch (Exception ex)
        {
            if (obraz != null)
                Destroy(obraz);
            Debug.LogWarning($"Błąd odczytu obrazu: {ex.Message}");
            return null;
        }
    }

    [ContextMenu("Test odczytu widoków")]
    private void TestOdczytuWidokow()
    {
        try
        {
            List<ZapisanyWidok> widoki = PobierzZapisaneWidoki();
            Debug.Log($"Liczba zapisanych widoków: {widoki.Count}");
            foreach (ZapisanyWidok widok in widoki)
            {
                Debug.Log($"Id: {widok.Id}, MiastoId: {widok.MiastoId?.ToString() ?? "NULL"}, Lat: {widok.Lat}, Lon: {widok.Lon}, Czas UTC: {widok.CzasUtc}, PNG: {widok.SciezkaPng}");
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"Wystąpił błąd podczas odczytywania widoków: {ex.Message}");
        }
    }

    [ContextMenu("Test odczytu obrazów PNG")]
    private void TestOdczytuObrazow()
    {
        List<ZapisanyWidok> widoki = PobierzZapisaneWidoki();
        int liczbaPoprawnych = 0;

        foreach(ZapisanyWidok widok in widoki)
        {
            Texture2D obraz = WczytajObraz(widok);
            if (obraz!= null)
            {
                Debug.Log($"Odczytano obraz Id: {widok.Id}, rozdzielczość: {obraz.width} x {obraz.height}");
                liczbaPoprawnych++;
                Destroy(obraz);
            }
        }
        Debug.Log($"Poprawnie odczytano {liczbaPoprawnych}/{widoki.Count} obrazów.");
    }
}