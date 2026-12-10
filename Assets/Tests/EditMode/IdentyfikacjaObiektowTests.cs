using System;
using System.Reflection;
using NUnit.Framework;

public class IdentyfikacjaObiektowTests
{
    private Type typ;
    private MethodInfo metodaSlonce;
    private MethodInfo metodaKsiezyc;
    private MethodInfo metodaPlaneta;
    private MethodInfo metodaHip;

    [SetUp]
    public void Przygotuj()
    {
        typ = Type.GetType("IdentyfikacjaObiektow, Assembly-CSharp");
        Assert.IsNotNull(typ);

        metodaSlonce = typ.GetMethod("CzySlonce");
        metodaKsiezyc = typ.GetMethod("CzyKsiezyc");
        metodaPlaneta = typ.GetMethod("SprobujPobracPlanete");
        metodaHip = typ.GetMethod("SprobujPobracHip");

        Assert.IsNotNull(metodaSlonce);
        Assert.IsNotNull(metodaKsiezyc);
        Assert.IsNotNull(metodaPlaneta);
        Assert.IsNotNull(metodaHip);
    }

    [TestCase("Sun", true)]
    [TestCase("sun", true)]
    [TestCase(" SUN ", true)]
    [TestCase("Moon", false)]
    [TestCase("", false)]
    [TestCase(null, false)]
    public void CzySlonce_PoprawnieRozpoznajeObiekt(string nazwa, bool oczekiwany)
    {
        bool wynik = (bool)metodaSlonce.Invoke(null, new object[] { nazwa });

        Assert.AreEqual(oczekiwany, wynik);
    }

    [TestCase("Moon", true)]
    [TestCase("moon", true)]
    [TestCase(" MOON ", true)]
    [TestCase("Sun", false)]
    [TestCase("", false)]
    [TestCase(null, false)]
    public void CzyKsiezyc_PoprawnieRozpoznajeObiekt(string nazwa, bool oczekiwany)
    {
        bool wynik = (bool)metodaKsiezyc.Invoke(null, new object[] { nazwa });

        Assert.AreEqual(oczekiwany, wynik);
    }

    [TestCase("Mercury", "Mercury")]
    [TestCase("Venus", "Venus")]
    [TestCase("Mars", "Mars")]
    [TestCase("Jupiter", "Jupiter")]
    [TestCase("Saturn", "Saturn")]
    [TestCase("mars", "Mars")]
    [TestCase(" JUPITER ", "Jupiter")]
    public void SprobujPobracPlanete_PoprawnieRozpoznajePlanete(string nazwa, string oczekiwana)
    {
        object[] argumenty = { nazwa, null };

        bool wynik = (bool)metodaPlaneta.Invoke(null, argumenty);

        Assert.IsTrue(wynik);
        Assert.AreEqual(oczekiwana, argumenty[1].ToString());
    }

    [TestCase("Sun")]
    [TestCase("Moon")]
    [TestCase("Sirius")]
    [TestCase("Neptune")]
    [TestCase("Nieznany")]
    [TestCase("")]
    [TestCase(null)]
    public void SprobujPobracPlanete_OdrzucaNieobslugiwaneObiekty(string nazwa)
    {
        object[] argumenty = { nazwa, null };

        bool wynik = (bool)metodaPlaneta.Invoke(null, argumenty);

        Assert.IsFalse(wynik);
    }

    [TestCase("Sirius", 32349)]
    [TestCase("Betelgeuse", 27989)]
    [TestCase("Rigel", 24436)]
    [TestCase("Vega", 91262)]
    [TestCase("Capella", 24608)]
    [TestCase("sirius", 32349)]
    [TestCase(" VEGA ", 91262)]
    public void SprobujPobracHip_ZwracaPoprawnyIdentyfikator(string nazwa, int oczekiwanyHip)
    {
        object[] argumenty = { nazwa, 0 };

        bool wynik = (bool)metodaHip.Invoke(null, argumenty);

        Assert.IsTrue(wynik);
        Assert.AreEqual(oczekiwanyHip, argumenty[1]);
    }

    [TestCase("Sun")]
    [TestCase("Moon")]
    [TestCase("Mars")]
    [TestCase("NieznanaGwiazda")]
    [TestCase("")]
    [TestCase(null)]
    public void SprobujPobracHip_OdrzucaNieobslugiwaneObiekty(string nazwa)
    {
        object[] argumenty = { nazwa, 0 };

        bool wynik = (bool)metodaHip.Invoke(null, argumenty);

        Assert.IsFalse(wynik);
        Assert.AreEqual(0, argumenty[1]);
    }
}