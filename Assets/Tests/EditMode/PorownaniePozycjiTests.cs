using System;
using System.Reflection;
using NUnit.Framework;

public class PorownaniePozycjiTests
{
    private double Wywolaj(string metoda, params object[] argumenty)
    {
        Type typ = Type.GetType("PorownaniePozycji, Assembly-CSharp");
        Assert.IsNotNull(typ);
        MethodInfo funkcja = typ.GetMethod(metoda);
        Assert.IsNotNull(funkcja);
        return (double)funkcja.Invoke(null, argumenty);
    }

    [TestCase(30.0, 30.0, 0.0)]
    [TestCase(30.0, 31.0, 1.0)]
    [TestCase(-10.0, 10.0, 20.0)]
    public void RoznicaWysokosci(double alt1, double alt2, double oczekiwana)
    {
        double wynik = Wywolaj("ObliczRozniceWysokosci", alt1, alt2);
        Assert.AreEqual(oczekiwana, wynik, 0.000001);
    }

    [TestCase(120.0, 120.0, 0.0)]
    [TestCase(359.0, 1.0, 2.0)]
    [TestCase(1.0, 359.0, 2.0)]
    [TestCase(0.0, 180.0, 180.0)]
    [TestCase(350.0, 10.0, 20.0)]
    public void RoznicaAzymutu(double az1, double az2, double oczekiwana)
    {
        double wynik = Wywolaj("ObliczRozniceAzymutu", az1, az2);
        Assert.AreEqual(oczekiwana, wynik, 0.000001);
    }

    [TestCase(30.0, 120.0, 30.0, 120.0, 0.0)]
    [TestCase(0.0, 359.0, 0.0, 1.0, 2.0)]
    [TestCase(0.0, 0.0, 0.0, 90.0, 90.0)]
    [TestCase(0.0, 0.0, 0.0, 180.0, 180.0)]
    [TestCase(90.0, 0.0, 90.0, 180.0, 0.0)]
    [TestCase(30.0, 120.0, 31.0, 120.0, 1.0)]
    [TestCase(-30.0, 120.0, -31.0, 120.0, 1.0)]
    public void RoznicaKatowa(double alt1, double az1, double alt2, double az2, double oczekiwana)
    {
        double wynik = Wywolaj("ObliczRozniceKatowa", alt1, az1, alt2, az2);
        Assert.AreEqual(oczekiwana, wynik, 0.000001);
    }
    private object UtworzReferencje()
    {
        Type typ = Type.GetType("DaneReferencyjne, Assembly-CSharp");
        Assert.IsNotNull(typ);

        MethodInfo metoda = typ.GetMethod("ParsujWiersz", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.IsNotNull(metoda);

        string wiersz = "756135,Warsaw,52.23,21.01,2026-01-15T06:00:00Z,Sun,0,100";

        return metoda.Invoke(null, new object[] { wiersz, 2 });
    }

    private object Porownaj(object referencja, double alt, double az)
    {
        Type typ = Type.GetType("PorownaniePozycji, Assembly-CSharp");
        Assert.IsNotNull(typ);

        MethodInfo metoda = typ.GetMethod("Porownaj");
        Assert.IsNotNull(metoda);

        return metoda.Invoke(null, new object[] { referencja, alt, az });
    }

    private T PobierzWartosc<T>(object obiekt, string nazwa)
    {
        var pole = obiekt.GetType().GetField(nazwa);

        if (pole != null)
            return (T)pole.GetValue(obiekt);

        var wlasciwosc = obiekt.GetType().GetProperty(nazwa);
        Assert.IsNotNull(wlasciwosc);

        return (T)wlasciwosc.GetValue(obiekt);
    }

    [TestCase(0.0, true)]
    [TestCase(0.5, true)]
    [TestCase(0.999, true)]
    [TestCase(1.0, true)]
    [TestCase(1.001, false)]
    [TestCase(2.0, false)]
    public void Porownaj_PoprawnieUwzgledniaTolerancje(double alt, bool oczekiwany)
    {
        var referencja = UtworzReferencje();
        var wynik = Porownaj(referencja, alt, 100.0);

        Assert.AreEqual(oczekiwany, PobierzWartosc<bool>(wynik, "CzyPoprawny"));
        Assert.AreEqual(alt, PobierzWartosc<double>(wynik, "RoznicaKatowa"), 0.000001);
    }

    [Test]
    public void Porownaj_ZwracaPoprawneDane()
    {
        var referencja = UtworzReferencje();
        var wynik = Porownaj(referencja, 0.5, 100.3);

        Assert.AreSame(referencja, PobierzWartosc<object>(wynik, "Referencja"));
        Assert.AreEqual(0.5, PobierzWartosc<double>(wynik, "AltAplikacji"), 0.000001);
        Assert.AreEqual(100.3, PobierzWartosc<double>(wynik, "AzAplikacji"), 0.000001);
        Assert.AreEqual(0.5, PobierzWartosc<double>(wynik, "RoznicaAlt"), 0.000001);
        Assert.AreEqual(0.3, PobierzWartosc<double>(wynik, "RoznicaAz"), 0.000001);
        Assert.IsTrue(PobierzWartosc<bool>(wynik, "CzyPoprawny"));
    }

    [TestCase(91.0, 100.0)]
    [TestCase(-91.0, 100.0)]
    [TestCase(0.0, -1.0)]
    [TestCase(0.0, 360.0)]
    [TestCase(double.NaN, 100.0)]
    [TestCase(0.0, double.NaN)]
    [TestCase(double.PositiveInfinity, 100.0)]
    [TestCase(0.0, double.PositiveInfinity)]
    public void Porownaj_OdrzucaNiepoprawnePozycje(double alt, double az)
    {
        var referencja = UtworzReferencje();

        var wyjatek = Assert.Throws<TargetInvocationException>(() => Porownaj(referencja, alt, az));

        Assert.IsInstanceOf<ArgumentException>(wyjatek.InnerException);
    }

    [Test]
    public void Porownaj_OdrzucaBrakReferencji()
    {
        var wyjatek = Assert.Throws<TargetInvocationException>(() => Porownaj(null, 0.0, 100.0));

        Assert.IsInstanceOf<ArgumentNullException>(wyjatek.InnerException);
    }
}