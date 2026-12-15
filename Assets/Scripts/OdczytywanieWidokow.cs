using System;
using System.Collections.Generic;
using UnityEngine;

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
}