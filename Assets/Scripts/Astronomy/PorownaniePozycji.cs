using System;

public static class PorownaniePozycji
{
    public const double TolerancjaStopnie = 1.0;
    private const double StopnieNaRadiany = Math.PI / 180.0;
    private const double RadianyNaStopnie = 180.0 / Math.PI;

    public static double ObliczRozniceWysokosci(double alt1, double alt2)
    {
        return Math.Abs(alt1 - alt2);
    }

    public static double ObliczRozniceAzymutu(double az1, double az2)
    {
        double roznica = Math.Abs(az1 - az2) % 360.0;
        return Math.Min(roznica, 360.0 - roznica);
    }

    public static double ObliczRozniceKatowa(double alt1, double az1, double alt2, double az2)
    {
        double h1 = alt1 * StopnieNaRadiany;
        double h2 = alt2 * StopnieNaRadiany;

        double roznicaAz = ObliczRozniceAzymutu(az1, az2) * StopnieNaRadiany;

        double cosKat = Math.Sin(h1) * Math.Sin(h2) + Math.Cos(h1) * Math.Cos(h2) * Math.Cos(roznicaAz);

        // Zabezpieczenie przed błędami zaokrągleń
        cosKat = Math.Max(-1.0, Math.Min(1.0, cosKat));

        return Math.Acos(cosKat) * RadianyNaStopnie;
    }

    public static WynikWeryfikacji Porownaj(PozycjaReferencyjna referencja, double altAplikacji, double azAplikacji)
    {
        if (referencja == null)
        {
            throw new ArgumentNullException(nameof(referencja));
        }

        if (double.IsNaN(altAplikacji) || double.IsInfinity(altAplikacji) ||
            double.IsNaN(azAplikacji) || double.IsInfinity(azAplikacji) ||
            altAplikacji < -90.0 || altAplikacji > 90.0 ||
            azAplikacji < 0.0 || azAplikacji >= 360.0)
        {
            throw new ArgumentException("Niepoprawna pozycja obliczona przez aplikację.");
        }

        double roznicaAlt = ObliczRozniceWysokosci(referencja.Alt, altAplikacji);

        double roznicaAz = ObliczRozniceAzymutu(referencja.Az, azAplikacji);

        double roznicaKatowa = ObliczRozniceKatowa(referencja.Alt, referencja.Az, altAplikacji, azAplikacji);

        return new WynikWeryfikacji
        {
            Referencja = referencja,
            AltAplikacji = altAplikacji,
            AzAplikacji = azAplikacji,
            RoznicaAlt = roznicaAlt,
            RoznicaAz = roznicaAz,
            RoznicaKatowa = roznicaKatowa,
            CzyPoprawny = roznicaKatowa <= TolerancjaStopnie + 1e-9
        };
    }
}
