using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class WyborMiast
{
    public static List<Miasto> WybierzMiasta (IEnumerable<Miasto> miasta)
    {
        var wynik = new List<Miasto>();

        var poprawne = miasta
           .Where(m => m.MaWspolrzedne
               && m.GeonameId > 0
               && !string.IsNullOrWhiteSpace(m.Nazwa)
               && !string.IsNullOrWhiteSpace(m.Kraj)
               && !string.IsNullOrWhiteSpace(m.Kontynent)
               && m.Lat >= -90f && m.Lat <= 90f
               && m.Lon >= -180f && m.Lon <= 180f
               && m.LiczbaLudnosci > 0
               && m.Kontynent != "Antarktyda")
           .OrderByDescending(m => m.LiczbaLudnosci)
           .ThenBy(m => m.GeonameId)
           .GroupBy(m => m.GeonameId)
           .Select(g => g.First())
           .ToList();

        foreach (var grupa in poprawne.GroupBy (m => m.Kontynent))
        {
            var wybrane = new List<Miasto>();

            foreach (var miasto in grupa)
            {
                if ((miasto.Nazwa == "Warsaw" && miasto.Kraj == "Poland")
                    || (miasto.Nazwa == "Sydney" && miasto.Kraj == "Australia")
                    || (miasto.Nazwa == "Quito" && miasto.Kraj == "Ecuador"))
                {
                    wybrane.Add(miasto);
                }
            }

            // Największe miasta z różnych szerokości geograficznych 
            foreach (var miasto in grupa)
            {
                if (wybrane.Count >= 5)
                    break;

                if (wybrane.Any(m => m.GeonameId == miasto.GeonameId))
                    continue;

                if (wybrane.All(m => Mathf.Abs(m.Lat - miasto.Lat) >= 10f))
                    wybrane.Add(miasto);
            }

            // Uzupełnienie listy największymi pozostałymi miastami
            foreach (var miasto in grupa)
            {
                if (wybrane.Count >= 5)
                    break;

                if (!wybrane.Any(m => m.GeonameId == miasto.GeonameId))
                    wybrane.Add(miasto);
            }

            wynik.AddRange(wybrane);
        }

        return wynik; 
    }
}