using System;
using System.Collections.Generic;
using System.Linq;

public static class WeryfikacjaPozycji
{
    public static List<WynikWeryfikacji> Wykonaj(DbManager dbManager)
    {
        if (dbManager == null || dbManager.Db == null)
        {
            throw new InvalidOperationException("Brak połączenia z bazą danych.");
        }

        if (!dbManager.KatalogGotowy)
        {
            throw new InvalidOperationException("Katalog gwiazd nie jest jeszcze gotowy.");
        }

        var dane = DaneReferencyjne.Wczytaj();
        var wyniki = new List<WynikWeryfikacji>();

        foreach(var referencja in dane)
        {
            ObliczPozycje(dbManager, referencja, out double alt, out double az);
            WynikWeryfikacji wynik = PorownaniePozycji.Porownaj(referencja, alt, az);
            wyniki.Add(wynik);
        }
        return wyniki;
    }

    private static void ObliczPozycje(DbManager dbManager, PozycjaReferencyjna referencja, out double alt, out double az)
    {
        int geonameId = referencja.GeonameId;

        var miasto = dbManager.Db.Table<Miasto>()
            .Where(m => m.GeonameId == geonameId && m.MaWspolrzedne)
            .FirstOrDefault();

        if (miasto == null)
        {
            throw new InvalidOperationException($"Nie znaleziono miasta: {referencja.Miasto}");
        }

        double lat = miasto.Lat;
        double lon = miasto.Lon;

        if (Math.Abs(lat - referencja.Lat) > 0.0001 || Math.Abs(lon - referencja.Lon) > 0.0001)
        {
            throw new InvalidOperationException($"Niezgodne współrzędne miasta: {referencja.Miasto}");
        }

        DateTime utc = referencja.UTC;
        string nazwa = referencja.Obiekt;

        if (IdentyfikacjaObiektow.CzySlonce(nazwa))
        {
            PozycjeObiektow.ObliczPozycjeSlonca(utc, lat, lon, out alt, out az);
            return;
        }

        if (IdentyfikacjaObiektow.CzyKsiezyc(nazwa))
        {
            PozycjeObiektow.ObliczPozycjeKsiezyca(utc, lat, lon, out alt, out az, out _);
            return;
        }

        if (IdentyfikacjaObiektow.SprobujPobracPlanete(nazwa, out Body planeta))
        {
            PozycjeObiektow.ObliczPozycjePlanety(planeta, utc, lat, lon, out alt, out az);
            return;
        }

        if (IdentyfikacjaObiektow.SprobujPobracHip(nazwa, out int hip))
        {
            var gwiazda = dbManager.Db.Table<Gwiazda>()
                .Where(g => g.Hip == hip)
                .FirstOrDefault();

            if (gwiazda == null)
            {
                throw new InvalidOperationException($"Nie znaleziono gwiazdy: {nazwa}, HIP={hip}");
            }

            PozycjeObiektow.ObliczPozycjeGwiazdy(gwiazda, utc, lat, lon, out alt, out az);
            return;
        }

        throw new InvalidOperationException($"Nieobsługiwany obiekt astronomiczny: {nazwa}");
    }
}