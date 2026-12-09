using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

public static class DaneReferencyjne
{
    private const string NazwaPliku = "DaneReferencyjne.csv";

    private const string Naglowek = "GeonameId,Miasto,Lat,Lon,UTC,Obiekt,Alt,Az";

    public static List<PozycjaReferencyjna> Wczytaj()
    {
        string sciezka = Path.Combine(Application.streamingAssetsPath, NazwaPliku);

        if (!File.Exists(sciezka))
        {
            throw new FileNotFoundException("Nie znaleziono pliku danych referencyjnych.", sciezka);
        }

        string[] wiersze = File.ReadAllLines(sciezka);

        if (wiersze.Length < 2)
        {
            throw new FormatException("Plik danych referencyjnych jest pusty.");
        }

        if (wiersze[0].Trim() != Naglowek)
        {
            throw new FormatException("Niepoprawny nag³ówek pliku CSV.");
        }

        var pozycje = new List<PozycjaReferencyjna>();

        var klucze = new HashSet<(int, DateTime, string)>();

        for (int i = 1; i < wiersze.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(wiersze[i]))
                continue;

            PozycjaReferencyjna pozycja = ParsujWiersz(wiersze[i], i + 1);

            var klucz = (pozycja.GeonameId, pozycja.UTC, pozycja.Obiekt.ToUpperInvariant()
            );

            if (!klucze.Add(klucz))
            {
                throw new FormatException($"Duplikat rekordu w wierszu {i + 1}.");
            }
            pozycje.Add(pozycja);
        }

        if (pozycje.Count == 0)
        {
            throw new FormatException("Brak danych referencyjnych.");
        }

        return pozycje;
    }

    private static PozycjaReferencyjna ParsujWiersz(string wiersz, int numerWiersza)
    {
        string[] pola = wiersz.Split(',');

        if (pola.Length != 8)
        {
            throw new FormatException($"Niepoprawna liczba kolumn w wierszu {numerWiersza}.");
        }

        var kultura = CultureInfo.InvariantCulture;

        if (!int.TryParse(pola[0], NumberStyles.Integer,
                kultura, out int geonameId) ||
            !double.TryParse(pola[2], NumberStyles.Float,
                kultura, out double lat) ||
            !double.TryParse(pola[3], NumberStyles.Float,
                kultura, out double lon) ||
            !DateTime.TryParseExact(
                pola[4],
                "yyyy-MM-dd'T'HH:mm:ss'Z'",
                kultura,
                DateTimeStyles.AssumeUniversal |
                DateTimeStyles.AdjustToUniversal,
                out DateTime utc) ||
            !double.TryParse(pola[6], NumberStyles.Float,
                kultura, out double alt) ||
            !double.TryParse(pola[7], NumberStyles.Float,
                kultura, out double az))
        {
            throw new FormatException($"Niepoprawny format danych w wierszu {numerWiersza}.");
        }

        if (geonameId <= 0 ||
            string.IsNullOrWhiteSpace(pola[1]) ||
            string.IsNullOrWhiteSpace(pola[5]) ||
            !PoprawnaLiczba(lat) ||
            !PoprawnaLiczba(lon) ||
            !PoprawnaLiczba(alt) ||
            !PoprawnaLiczba(az) ||
            lat < -90 || lat > 90 ||
            lon < -180 || lon > 180 ||
            alt < -90 || alt > 90 ||
            az < 0 || az >= 360)
        {
            throw new FormatException($"Niepoprawne wartoœci w wierszu {numerWiersza}.");
        }

        return new PozycjaReferencyjna
        {
            GeonameId = geonameId,
            Miasto = pola[1].Trim(),
            Lat = lat,
            Lon = lon,
            UTC = utc,
            Obiekt = pola[5].Trim(),
            Alt = alt,
            Az = az
        };
    }

    private static bool PoprawnaLiczba(double wartosc)
    {
        return !double.IsNaN(wartosc) && !double.IsInfinity(wartosc);
    }
}