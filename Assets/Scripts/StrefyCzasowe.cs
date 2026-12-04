using System;
using System.Collections.Generic;

public static class StrefyCzasowe
{
    private static readonly Dictionary<string, string> MapowanieWindows = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        // Europa 
        { "Atlantic/Reykjavik", "Greenwich Standard Time" },
        { "Europe/London", "GMT Standard Time" },
        { "Europe/Warsaw", "Central European Standard Time" },
        { "Europe/Athens", "GTB Standard Time" },

        // Azja 
        { "Asia/Tokyo", "Tokyo Standard Time" },
        { "Asia/Shanghai", "China Standard Time" },
        { "Asia/Kolkata", "India Standard Time" },
        { "Asia/Calcutta", "India Standard Time" },
        { "Asia/Dubai", "Arabian Standard Time" },
        { "Asia/Singapore", "Singapore Standard Time" },
        { "Asia/Jakarta", "SE Asia Standard Time" },

        // Afryka
        { "Africa/Cairo", "Egypt Standard Time" },
        { "Africa/Lagos", "W. Central Africa Standard Time" },
        { "Africa/Nairobi", "E. Africa Standard Time" },
        { "Africa/Johannesburg", "South Africa Standard Time" },

        // Ameryka Północna 
        { "America/Anchorage", "Alaskan Standard Time" },
        { "America/New_York", "Eastern Standard Time" },
        { "America/Los_Angeles", "Pacific Standard Time" },
        { "America/Mexico_City", "Central Standard Time (Mexico)" },

        // Ameryka Południowa
        { "America/Guayaquil", "SA Pacific Standard Time" },
        { "America/Bogota", "SA Pacific Standard Time" },
        { "America/Lima", "SA Pacific Standard Time" },
        { "America/Sao_Paulo", "E. South America Standard Time" },
        { "America/Argentina/Buenos_Aires", "Argentina Standard Time" },
        { "America/Buenos_Aires", "Argentina Standard Time" },
        { "America/Argentina/Ushuaia", "Argentina Standard Time" },

        // Australia i Oceania 
        { "Australia/Perth", "W. Australia Standard Time" },
        { "Australia/Sydney", "AUS Eastern Standard Time" },
        { "Pacific/Auckland", "New Zealand Standard Time" }
    };

    public static bool SprobujPobrac(string identyfikator, out TimeZoneInfo strefa)
    {
        strefa = null;

        if (string.IsNullOrWhiteSpace(identyfikator))
            return false;

        // Próba użycia oryginalnego identyfikatora IANA
        if (SprobujOdczytac(identyfikator, out strefa))
            return true;

        // Alternatywny identyfikator dla Windows 
        if(MapowanieWindows.TryGetValue(identyfikator, out string identyfikatorWindows))
        {
            return SprobujOdczytac(identyfikatorWindows, out strefa);
        }
        return false;
    }

    private static bool SprobujOdczytac(string identyfikator, out TimeZoneInfo strefa)
    {
        try
        {
            strefa = TimeZoneInfo.FindSystemTimeZoneById(identyfikator);
            return true;
        }
        catch (TimeZoneNotFoundException ex)
        {
            strefa = null;
            return false;
        }
        catch (InvalidTimeZoneException ex)
        {
            strefa = null;
            return false;
        }
    }
}