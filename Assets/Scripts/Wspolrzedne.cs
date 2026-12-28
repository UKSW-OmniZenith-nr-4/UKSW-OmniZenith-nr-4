using System;
using System.Globalization;
using UnityEngine;

public static class Wspolrzedne
{
    public const float MinSzerokosc = -90f;
    public const float MaxSzerokosc = 90f;
    public const float MinDlugosc = -180f;
    public const float MaxDlugosc = 180f;

    const string KluczZapisane = "wsp_zapisane";
    const string KluczNazwa = "wsp_nazwa";
    const string KluczSzerokosc = "wsp_sz";
    const string KluczDlugosc = "wsp_dl";
    const string KluczStrefa = "wsp_strefa";

    public static string Nazwa { get; private set; } = "";
    public static float Szerokosc { get; private set; }
    public static float Dlugosc { get; private set; }
    public static bool Ustawione { get; private set; }
    public static string Strefa { get; private set; } = "";

    public static event Action Zmienione;

    public static bool Sprawdz(float sz, float dl, out string blad)
    {
        if (float.IsNaN(sz) || float.IsInfinity(sz) || sz < MinSzerokosc || sz > MaxSzerokosc)
        {
            blad = "Szerokość geograficzna musi mieścić się w zakresie od -90 do 90 stopni";
            return false;
        }
        if (float.IsNaN(dl) || float.IsInfinity(dl) || dl < MinDlugosc || dl > MaxDlugosc)
        {
            blad = "Długość geograficzna musi mieścić się w zakresie od -180 do 180 stopni";
            return false;
        }
        blad = null;
        return true;
    }

    public static bool CzyLiczba(string tekstSzerokosc, string tekstDlugosc, out float sz, out float dl, out string blad)
    {
        dl = 0f;
        if (!CzyPoprawnaLiczba(tekstSzerokosc, out sz))
        {
            blad = "Szerokość musi być liczbą, np. 52.23";
            return false;
        }
        if (!CzyPoprawnaLiczba(tekstDlugosc, out dl))
        {
            blad = "Długość musi być liczbą, np. 21.01";
            return false;
        }
        return Sprawdz(sz, dl, out blad);
    }

    static bool CzyPoprawnaLiczba(string tekst, out float wartosc)
    {
        wartosc = 0f;
        if (string.IsNullOrWhiteSpace(tekst)) return false;

        string s = tekst.Trim().Replace("°", "").Replace(',', '.').Trim();
        bool minus = false;
        if (s.Length > 0)
        {
            char ostatni = char.ToUpperInvariant(s[s.Length - 1]);
            if (ostatni == 'N' || ostatni == 'E') s = s.Substring(0, s.Length - 1).Trim();
            else if (ostatni == 'S' || ostatni == 'W') { minus = true; s = s.Substring(0, s.Length - 1).Trim(); }
        }

        if (!float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out wartosc)) return false;
        if (minus) wartosc = -wartosc;
        return true;
    }

    public static bool Ustaw(string nazwa, float sz, float dl, out string blad, string strefa = "")
    {
        if (!Sprawdz(sz, dl, out blad)) return false;

        Nazwa = string.IsNullOrWhiteSpace(nazwa) ? Format(sz, dl) : nazwa.Trim();
        Szerokosc = sz;
        Dlugosc = dl;
        Strefa = strefa ?? "";
        Ustawione = true;

        Zapisz();
        Zmienione?.Invoke();
        return true;
    }

    public static void Zapisz()
    {
        PlayerPrefs.SetInt(KluczZapisane, 1);
        PlayerPrefs.SetString(KluczNazwa, Nazwa);
        PlayerPrefs.SetFloat(KluczSzerokosc, Szerokosc);
        PlayerPrefs.SetFloat(KluczDlugosc, Dlugosc);
        PlayerPrefs.SetString(KluczStrefa, Strefa);
        PlayerPrefs.Save();
    }

    public static bool Wczytaj()
    {
        if (Ustawione) return true;
        if (PlayerPrefs.GetInt(KluczZapisane, 0) != 1) return false;

        float sz = PlayerPrefs.GetFloat(KluczSzerokosc, 0f);
        float dl = PlayerPrefs.GetFloat(KluczDlugosc, 0f);
        if (!Sprawdz(sz, dl, out _)) return false;

        Nazwa = PlayerPrefs.GetString(KluczNazwa, "");
        Strefa = PlayerPrefs.GetString(KluczStrefa, "");
        Szerokosc = sz;
        Dlugosc = dl;
        Ustawione = true;
        Zmienione?.Invoke();
        return true;
    }

    public static string Format(float sz, float dl)
    {
        return Mathf.Abs(sz).ToString("0.0", CultureInfo.InvariantCulture) + "° " + (sz >= 0f ? "N" : "S") + "  " +
               Mathf.Abs(dl).ToString("0.0", CultureInfo.InvariantCulture) + "° " + (dl >= 0f ? "E" : "W");
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Zeruj()
    {
        Zmienione = null;
        Ustawione = false;
        Nazwa = "";
        Strefa = "";
    }
}