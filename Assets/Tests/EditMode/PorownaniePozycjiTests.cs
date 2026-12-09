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
}