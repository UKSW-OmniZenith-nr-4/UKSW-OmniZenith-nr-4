using System;
using System.Collections.Generic;

public static class IdentyfikacjaObiektow
{
    private static readonly Dictionary<string, int> Gwiazdy = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
    {
        { "Sirius", 32349 },
        { "Betelgeuse", 27989 },
        { "Rigel", 24436 },
        { "Vega", 91262 },
       { "Capella", 24608 }
    };

    private static readonly Dictionary<string, Body> Planety = new Dictionary<string, Body>(StringComparer.OrdinalIgnoreCase)
    {
        { "Mercury", Body.Mercury },
        { "Venus", Body.Venus },
        { "Mars", Body.Mars },
        { "Jupiter", Body.Jupiter },
        { "Saturn", Body.Saturn }
    };

    public static bool CzySlonce(string nazwa)
    {
        return string.Equals(nazwa?.Trim(), "Sun", StringComparison.OrdinalIgnoreCase);
    }

    public static bool CzyKsiezyc(string nazwa)
    {
        return string.Equals(nazwa?.Trim(), "Moon", StringComparison.OrdinalIgnoreCase);
    }

    public static bool SprobujPobracPlanete(string nazwa, out Body planeta)
    {
        planeta = default;
        return !string.IsNullOrWhiteSpace(nazwa) && Planety.TryGetValue(nazwa.Trim(), out planeta);
    }

    public static bool SprobujPobracHip(string nazwa, out int hip)
    {
        hip = 0;
        return !string.IsNullOrWhiteSpace(nazwa) && Gwiazdy.TryGetValue(nazwa.Trim(), out hip);
    }
}