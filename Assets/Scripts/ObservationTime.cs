using System;
using System.Globalization;
using UnityEngine;

public static class ObservationTime
{
    static DateTime? wybranyUtc;

    public static event Action Zmienione;

    public static DateTime Utc => wybranyUtc ?? DateTime.UtcNow;

    public static DateTime Lokalny => TimeZoneInfo.ConvertTimeFromUtc(Utc, Strefa);

    public static bool CzyBiezacy => wybranyUtc == null;

    public static TimeZoneInfo Strefa
    {
        get
        {
            if (!City.Ustawiona) return TimeZoneInfo.Local;
            return StrefyCzasowe.SprobujPobrac(City.Strefa, out var strefa) ? strefa : TimeZoneInfo.Utc;
        }
    }

    public static string OpisStrefy
    {
        get
        {
            TimeSpan p = Strefa.GetUtcOffset(Utc);
            if (p == TimeSpan.Zero) return "UTC";
            TimeSpan w = p.Duration();
            string minuty = w.Minutes == 0 ? "" : $":{w.Minutes:00}";
            return $"UTC{(p < TimeSpan.Zero ? "-" : "+")}{w.Hours}{minuty}";
        }
    }

    public static bool Ustaw(string data, string godzina, out string blad)
    {
        string tekst = $"{data?.Trim()} {godzina?.Trim()}";

        if (!DateTime.TryParseExact(tekst, new[] { "d.M.yyyy H:mm", "d.M.yyyy H:mm:ss" },
                CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime wpisany))
        {
            blad = "Podaj datê jako DD.MM.RRRR i godzinê jako GG:MM.";
            return false;
        }

        if (wpisany.Year < 2 || wpisany.Year > 9998)
        {
            blad = "Rok musi byæ z zakresu 0002-9998.";
            return false;
        }

        TimeZoneInfo strefa = Strefa;

        if (strefa.IsInvalidTime(wpisany))
        {
            blad = "Ta godzina nie istnieje w tej strefie (zmiana czasu).";
            return false;
        }

        wybranyUtc = TimeZoneInfo.ConvertTimeToUtc(wpisany, strefa);
        blad = null;
        Zmienione?.Invoke();
        return true;
    }

    public static void UstawBiezacy()
    {
        wybranyUtc = null;
        Zmienione?.Invoke();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Zeruj()
    {
        Zmienione = null;
        wybranyUtc = null;
    }
}