using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

public class DaneReferencyjneTests
{
    private Type typDanych;
    private MethodInfo metodaWczytaj;
    private MethodInfo metodaParsuj;

    private const string PoprawnyWiersz = "756135,Warsaw,52.229770660400391,21.01177978515625,2026-01-15T06:00:00Z,Sun,-5.839739,117.340068";

    [SetUp]
    public void Przygotuj()
    {
        typDanych = Type.GetType("DaneReferencyjne, Assembly-CSharp");
        Assert.IsNotNull(typDanych);

        metodaWczytaj = typDanych.GetMethod("Wczytaj", BindingFlags.Public | BindingFlags.Static);
        metodaParsuj = typDanych.GetMethod("ParsujWiersz", BindingFlags.NonPublic | BindingFlags.Static);

        Assert.IsNotNull(metodaWczytaj);
        Assert.IsNotNull(metodaParsuj);
    }

    private List<object> WczytajDane()
    {
        var dane = (IEnumerable)metodaWczytaj.Invoke(null, null);
        return dane.Cast<object>().ToList();
    }

    private T PobierzWartosc<T>(object rekord, string nazwa)
    {
        Type typ = rekord.GetType();

        var pole = typ.GetField(nazwa);

        if (pole != null)
            return (T)pole.GetValue(rekord);

        var wlasciwosc = typ.GetProperty(nazwa);

        Assert.IsNotNull(wlasciwosc, $"Nie znaleziono pola lub właściwości: {nazwa}");

        return (T)wlasciwosc.GetValue(rekord);
    }

    [Test]
    public void Wczytaj_Zawiera108Rekordow()
    {
        var dane = WczytajDane();

        Assert.AreEqual(108, dane.Count);
    }

    [Test]
    public void Wczytaj_ZawieraTrzyMiasta()
    {
        var dane = WczytajDane();

        var miasta = dane.Select(r => PobierzWartosc<string>(r, "Miasto")).Distinct().ToList();

        CollectionAssert.AreEquivalent(new[] { "Warsaw", "Sydney", "Quito" }, miasta);
    }

    [Test]
    public void Wczytaj_ZawieraTrzyDaty()
    {
        var dane = WczytajDane();

        var daty = dane.Select(r => PobierzWartosc<DateTime>(r, "UTC")).Distinct().ToList();

        var oczekiwane = new[]
        {
            new DateTime(2026, 1, 15, 6, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 6, 15, 12, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 15, 18, 0, 0, DateTimeKind.Utc)
        };

        CollectionAssert.AreEquivalent(oczekiwane, daty);
    }

    [Test]
    public void Wczytaj_ZawieraDwanascieObiektow()
    {
        var dane = WczytajDane();

        var obiekty = dane.Select(r => PobierzWartosc<string>(r, "Obiekt")).Distinct().ToList();

        var oczekiwane = new[] { "Sun", "Moon", "Mercury", "Venus", "Mars", "Jupiter", "Saturn", "Sirius", "Betelgeuse", "Rigel", "Vega", "Capella" };

        CollectionAssert.AreEquivalent(oczekiwane, obiekty);
    }

    [Test]
    public void Wczytaj_KazdeMiastoMa36Rekordow()
    {
        var dane = WczytajDane();

        var grupy = dane.GroupBy(r => PobierzWartosc<int>(r, "GeonameId"));

        foreach (var grupa in grupy)
        {
            Assert.AreEqual(36, grupa.Count());
        }
    }

    [Test]
    public void Wczytaj_KazdyObiektMa9Rekordow()
    {
        var dane = WczytajDane();

        var grupy = dane.GroupBy(r => PobierzWartosc<string>(r, "Obiekt"));

        foreach (var grupa in grupy)
        {
            Assert.AreEqual(9, grupa.Count());
        }
    }

    [Test]
    public void Wczytaj_NieZawieraDuplikatow()
    {
        var dane = WczytajDane();

        var klucze = dane.Select(r => (PobierzWartosc<int>(r, "GeonameId"), PobierzWartosc<DateTime>(r, "UTC"), PobierzWartosc<string>(r, "Obiekt").ToUpperInvariant())).ToList();

        Assert.AreEqual(klucze.Count, klucze.Distinct().Count());
    }

    [Test]
    public void Wczytaj_WszystkieDatySaUTC()
    {
        var dane = WczytajDane();

        foreach (var rekord in dane)
        {
            Assert.AreEqual(DateTimeKind.Utc, PobierzWartosc<DateTime>(rekord, "UTC").Kind);
        }
    }

    [Test]
    public void Wczytaj_WszystkieWspolrzedneSaPoprawne()
    {
        var dane = WczytajDane();

        foreach (var rekord in dane)
        {
            double lat = PobierzWartosc<double>(rekord, "Lat");
            double lon = PobierzWartosc<double>(rekord, "Lon");
            double alt = PobierzWartosc<double>(rekord, "Alt");
            double az = PobierzWartosc<double>(rekord, "Az");

            Assert.That(lat, Is.InRange(-90.0, 90.0));
            Assert.That(lon, Is.InRange(-180.0, 180.0));
            Assert.That(alt, Is.InRange(-90.0, 90.0));
            Assert.That(az, Is.GreaterThanOrEqualTo(0.0).And.LessThan(360.0));
        }
    }

    [Test]
    public void ParsujWiersz_PoprawneDane()
    {
        var rekord = metodaParsuj.Invoke(null, new object[] { PoprawnyWiersz, 2 });

        Assert.AreEqual(756135, PobierzWartosc<int>(rekord, "GeonameId"));
        Assert.AreEqual("Warsaw", PobierzWartosc<string>(rekord, "Miasto"));
        Assert.AreEqual("Sun", PobierzWartosc<string>(rekord, "Obiekt"));
        Assert.AreEqual(-5.839739, PobierzWartosc<double>(rekord, "Alt"), 1e-9);
        Assert.AreEqual(117.340068, PobierzWartosc<double>(rekord, "Az"), 1e-9);
        Assert.AreEqual(new DateTime(2026, 1, 15, 6, 0, 0, DateTimeKind.Utc), PobierzWartosc<DateTime>(rekord, "UTC"));
    }

    [TestCase(0, "0")]
    [TestCase(0, "-1")]
    [TestCase(0, "abc")]
    [TestCase(1, "")]
    [TestCase(2, "91")]
    [TestCase(2, "-91")]
    [TestCase(2, "NaN")]
    [TestCase(3, "181")]
    [TestCase(3, "-181")]
    [TestCase(4, "2026-02-30T06:00:00Z")]
    [TestCase(4, "2026-01-15T06:00:00")]
    [TestCase(5, "")]
    [TestCase(6, "91")]
    [TestCase(6, "-91")]
    [TestCase(6, "NaN")]
    [TestCase(7, "-1")]
    [TestCase(7, "360")]
    [TestCase(7, "NaN")]
    [TestCase(7, "Infinity")]
    public void ParsujWiersz_OdrzucaNiepoprawneDane(int kolumna, string wartosc)
    {
        string[] pola = PoprawnyWiersz.Split(',');
        pola[kolumna] = wartosc;

        string wiersz = string.Join(",", pola);

        var wyjatek = Assert.Throws<TargetInvocationException>(() => metodaParsuj.Invoke(null, new object[] { wiersz, 2 }));

        Assert.IsInstanceOf<FormatException>(wyjatek.InnerException);
    }

    [TestCase("756135,Warsaw")]
    [TestCase("")]
    [TestCase(PoprawnyWiersz + ",DodatkowaKolumna")]
    public void ParsujWiersz_OdrzucaNiepoprawnaLiczbeKolumn(string wiersz)
    {
        var wyjatek = Assert.Throws<TargetInvocationException>(() => metodaParsuj.Invoke(null, new object[] { wiersz, 2 }));

        Assert.IsInstanceOf<FormatException>(wyjatek.InnerException);
    }

    [TestCase("-90", "-180", "-90", "0")]
    [TestCase("90", "180", "90", "359.999999")]
    public void ParsujWiersz_AkceptujeWartosciGraniczne(string lat, string lon, string alt, string az)
    {
        string wiersz = $"756135,Warsaw,{lat},{lon},2026-01-15T06:00:00Z,Sun,{alt},{az}";

        Assert.DoesNotThrow(() => metodaParsuj.Invoke(null, new object[] { wiersz, 2 }));
    }
}