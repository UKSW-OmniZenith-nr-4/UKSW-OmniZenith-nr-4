using System;
using TimeZoneConverter;

public static class StrefyCzasowe
{
    public static bool SprobujPobrac(string identyfikator, out TimeZoneInfo strefa)
    {
        strefa = null;

        if (string.IsNullOrWhiteSpace(identyfikator))
            return false;

        try
        {
            strefa = TZConvert.GetTimeZoneInfo(identyfikator.Trim());
            return true;
        }
        catch (TimeZoneNotFoundException)
        {
            return false;
        }
        catch (InvalidTimeZoneException)
        {
            return false;
        }
    }
}