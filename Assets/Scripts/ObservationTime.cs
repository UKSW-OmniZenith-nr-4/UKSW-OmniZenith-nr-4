using System;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;

// Jedno Ÿród³o czasu dla nieba i zegara. Wewnêtrznie czas jest w UTC.
// Lata p.n.e.: DateTime przechowuje rok zastêpczy przesuniêty o wielokrotnoœæ 400 lat.
public static class ObservationTime
{
    static DateTime? wybranyUtc;   // null = czas bie¿¹cy
    static int cykle;              // liczba cykli 400-letnich

    public static event Action Zmienione;

    public static DateTime Utc => wybranyUtc ?? DateTime.UtcNow;
    public static DateTime Lokalny => TimeZoneInfo.ConvertTimeFromUtc(Utc, Strefa);
    public static bool CzyBiezacy => wybranyUtc == null;
    public static int Cykle => wybranyUtc.HasValue ? cykle : 0;

    static int RokAstro => Lokalny.Year - 400 * Cykle;
    public static bool CzyPne => RokAstro <= 0;
    public static string DataTekst =>
        $"{Lokalny.Day:00}.{Lokalny.Month:00}.{(CzyPne ? 1 - RokAstro : RokAstro):0000}";

    // Pusta strefa (rêczne wspó³rzêdne) daje UTC
    public static TimeZoneInfo Strefa
    {
        get
        {
            if (!City.Ustawiona) return TimeZoneInfo.Local;
            return StrefyCzasowe.SprobujPobrac(City.Strefa, out var s) ? s : TimeZoneInfo.Utc;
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

    public static bool Ustaw(string data, string godzina, bool pne, out string blad)
    {
        var d = Regex.Match(data?.Trim() ?? "", @"^([0-9]{1,2})\.([0-9]{1,2})\.([0-9]+)$");
        if (!d.Success)
        {
            blad = "Niepoprawna data. U¿yj formatu DD.MM.RRRR.";
            return false;
        }

        string tekstRoku = d.Groups[3].Value.TrimStart('0');
        if (tekstRoku.Length > 4)
        {
            blad = "Rok nie mo¿e byæ wiêkszy ni¿ 9999.";
            return false;
        }

        int rok = tekstRoku.Length == 0 ? 0 : int.Parse(tekstRoku);
        int miesiac = int.Parse(d.Groups[2].Value);
        int dzien = int.Parse(d.Groups[1].Value);

        int k = 0, rokObl = rok;
        if (pne && rok > 0)
        {
            k = (2000 - (1 - rok) + 399) / 400;
            rokObl = 1 - rok + 400 * k;
        }

        if (rok < 1 || miesiac < 1 || miesiac > 12 ||
            dzien < 1 || dzien > DateTime.DaysInMonth(rokObl, miesiac))
        {
            blad = "Taka data nie istnieje.";
            return false;
        }

        if (!DateTime.TryParseExact(godzina?.Trim(), new[] { "H:mm", "H:mm:ss" },
                CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime g))
        {
            blad = "Niepoprawna godzina. Podaj od 00:00 do 23:59.";
            return false;
        }

        DateTime wpisany = new DateTime(rokObl, miesiac, dzien).Add(g.TimeOfDay);
        TimeZoneInfo strefa = Strefa;

        if (strefa.IsInvalidTime(wpisany))
        {
            blad = "Ta godzina nie istnieje w tej strefie (zmiana czasu).";
            return false;
        }

        cykle = k;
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

    public static string OpisDaty(DateTime czas, int liczbaCykli)
    {
        int rok = czas.Year - 400 * liczbaCykli;
        string era = rok <= 0 ? " p.n.e." : "";
        return $"{czas.Day:00}.{czas.Month:00}.{(rok <= 0 ? 1 - rok : rok):0000} " +
               $"{czas.Hour:00}:{czas.Minute:00}:{czas.Second:00}{era}";
    }
}
