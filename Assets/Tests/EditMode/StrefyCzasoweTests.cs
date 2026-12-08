using System;
using System.Reflection;
using NUnit.Framework;

public class StrefyCzasoweTests
{
    private TimeZoneInfo PobierzStrefe(string identyfikator)
    {
        Type typ = Type.GetType("StrefyCzasowe, Assembly-CSharp");

        Assert.IsNotNull(typ);

        MethodInfo metoda = typ.GetMethod("SprobujPobrac");

        Assert.IsNotNull(metoda);

        object[] argumenty = { identyfikator, null };

        bool wynik = (bool)metoda.Invoke(null, argumenty);

        Assert.IsTrue(wynik, "Nie znaleziono strefy: " + identyfikator);

        Assert.IsNotNull(argumenty[1]);

        return (TimeZoneInfo)argumenty[1];
    }

    [TestCase("Europe/Warsaw", 60, 120)]
    [TestCase("Australia/Sydney", 660, 600)]
    [TestCase("America/New_York", -300, -240)]
    [TestCase("Asia/Tokyo", 540, 540)]
    [TestCase("Asia/Kolkata", 330, 330)]
    [TestCase("Europe/Madrid", 60, 120)]
    [TestCase("Europe/Paris", 60, 120)]
    [TestCase("Europe/Berlin", 60, 120)]
    [TestCase("America/Toronto", -300, -240)]
    [TestCase("Asia/Kathmandu", 345, 345)]
    [TestCase("Australia/Adelaide", 630, 570)]
    [TestCase("Pacific/Chatham", 825, 765)]
    public void PoprawnePrzesuniecieUTC(string identyfikator, int oczekiwanyStyczen, int oczekiwanyLipiec)
    {
        TimeZoneInfo strefa = PobierzStrefe(identyfikator);

        DateTime styczen = new DateTime(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc);
        DateTime lipiec = new DateTime(2026, 7, 15, 12, 0, 0, DateTimeKind.Utc);

        Assert.AreEqual(oczekiwanyStyczen, strefa.GetUtcOffset(styczen).TotalMinutes);
        Assert.AreEqual(oczekiwanyLipiec, strefa.GetUtcOffset(lipiec).TotalMinutes);
    }

    [TestCase("")]
    [TestCase(null)]
    [TestCase("Niepoprawna/Strefa")]
    [TestCase("   ")]
    [TestCase("Europe/NieistniejaceMiasto")]
    public void NiepoprawnaStrefaJestOdrzucana(string identyfikator)
    {
        Type typ = Type.GetType("StrefyCzasowe, Assembly-CSharp");

        Assert.IsNotNull(typ);

        MethodInfo metoda = typ.GetMethod("SprobujPobrac");

        Assert.IsNotNull(metoda);

        object[] argumenty = { identyfikator, null };

        bool wynik = (bool)metoda.Invoke(null, argumenty);

        Assert.IsFalse(wynik);
        Assert.IsNull(argumenty[1]);
    }

    [Test]
    public void IdentyfikatorZeSpacjamiJestObslugiwany()
    {
        TimeZoneInfo strefa = PobierzStrefe("  Europe/Madrid  ");

        DateTime utc = new DateTime(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc);

        Assert.AreEqual(60, strefa.GetUtcOffset(utc).TotalMinutes);
    }
}