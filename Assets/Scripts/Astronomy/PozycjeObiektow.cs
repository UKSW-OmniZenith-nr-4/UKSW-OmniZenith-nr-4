using System;
// Wspólny mechanizm obliczania pozycji obiektów wykorzystywany przez scenę 3D i tryb weryfikacji 
public static class PozycjeObiektow
{
    // Obliczanie pozycji gwiazdy
    public static void ObliczPozycjeGwiazdy(Gwiazda gwiazda, DateTime utc, double latitude, double longitude, out double alt, out double az)
    {
        CoordinateConverter.RaDecToAltAz(gwiazda.Ra, gwiazda.Dec, latitude, longitude, utc, out alt, out az);
    }

    // Obliczanie pozycji Słońca
    public static void ObliczPozycjeSlonca(DateTime utc, double latitude, double longitude, out double alt, out double az)
    {
        double jdTT = Ephemeris.JulianDateTT(utc);
        Ephemeris.SunJ2000(jdTT, out double ra, out double dec);
        CoordinateConverter.RaDecToAltAz(ra, dec, latitude, longitude, utc, out alt, out az);
    }

    // Obliczanie pozycji Księżyca 
    public static void ObliczPozycjeKsiezyca(DateTime utc, double latitude, double longitude, out double alt, out double az, out double dist)
    {
        double jdTT = Ephemeris.JulianDateTT(utc);

        Ephemeris.MoonOfDate(jdTT, out double ra, out double dec, out dist);

        CoordinateConverter.EquatorialOfDateToAltAz(ra, dec, latitude, longitude, utc, out alt, out az);

        // Poprawka paralaksy Księżyca
        alt -= Math.Asin(1.0 / dist) * 180.0 / Math.PI * Math.Cos(alt * Math.PI / 180.0);
    }

    // Obliczanie pozycji planety
    public static void ObliczPozycjePlanety(Body planeta, DateTime utc, double latitude, double longitude, out double alt, out double az)
    {
        if (planeta != Body.Mercury && planeta != Body.Venus && planeta != Body.Mars && planeta != Body.Jupiter && planeta != Body.Saturn)
        {
            throw new ArgumentOutOfRangeException(nameof(planeta));
        }

        double jdTT = Ephemeris.JulianDateTT(utc);

        Ephemeris.PlanetJ2000(planeta, jdTT, out double ra, out double dec);

        CoordinateConverter.RaDecToAltAz(ra, dec, latitude, longitude, utc, out alt, out az);
    }
}