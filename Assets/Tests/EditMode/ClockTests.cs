using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class ClockTests
{
    private GameObject obiekt;
    private Component zegar;
    private Type typ;

    [SetUp]
    public void Przygotuj()
    {
        typ = Type.GetType("Clock, Assembly-CSharp");
        Assert.IsNotNull(typ);

        obiekt = new GameObject("TestClock");
        obiekt.SetActive(false);

        zegar = obiekt.AddComponent(typ);
    }

    [TearDown]
    public void Posprzataj()
    {
        if (obiekt != null)
            UnityEngine.Object.DestroyImmediate(obiekt);
    }

    [TestCase(60, "UTC+1")]
    [TestCase(-300, "UTC-5")]
    [TestCase(330, "UTC+5:30")]
    [TestCase(-210, "UTC-3:30")]
    [TestCase(0, "UTC+0")]
    [TestCase(780, "UTC+13")]
    public void PoprawneFormatowanieUTC(
        int minuty, string oczekiwany)
    {
        MethodInfo metoda = typ.GetMethod(
            "FormatujPrzesuniecieUTC",
            BindingFlags.NonPublic | BindingFlags.Instance);

        Assert.IsNotNull(metoda);

        string wynik = (string)metoda.Invoke(
            zegar,
            new object[] { TimeSpan.FromMinutes(minuty) });

        Assert.AreEqual(oczekiwany, wynik);
    }

    [Test]
    public void PoprawnaZmianaDatyPoPolnocy()
    {
        FieldInfo pole = typ.GetField(
            "strefaMiasta",
            BindingFlags.NonPublic | BindingFlags.Instance);

        Assert.IsNotNull(pole);

        TimeZoneInfo strefa = TimeZoneInfo.CreateCustomTimeZone(
            "TestUTC11",
            TimeSpan.FromHours(11),
            "TestUTC11",
            "TestUTC11");

        pole.SetValue(zegar, strefa);

        MethodInfo metoda = typ.GetMethod(
            "PobierzCzasLokalny",
            BindingFlags.NonPublic | BindingFlags.Instance);

        Assert.IsNotNull(metoda);

        DateTime utc = new DateTime(
            2026, 12, 6, 18, 0, 0, DateTimeKind.Utc);

        DateTime wynik = (DateTime)metoda.Invoke(
            zegar, new object[] { utc });

        Assert.AreEqual(
            new DateTime(2026, 12, 7, 5, 0, 0),
            wynik);
    }

    [Test]
    public void BrakStrefyZwracaCzasSystemowy()
    {
        FieldInfo pole = typ.GetField(
            "strefaMiasta",
            BindingFlags.NonPublic | BindingFlags.Instance);

        Assert.IsNotNull(pole);
        pole.SetValue(zegar, null);

        MethodInfo metoda = typ.GetMethod(
            "PobierzCzasLokalny",
            BindingFlags.NonPublic | BindingFlags.Instance);

        Assert.IsNotNull(metoda);

        DateTime utc = new DateTime(
            2026, 12, 6, 12, 0, 0, DateTimeKind.Utc);

        DateTime wynik = (DateTime)metoda.Invoke(
            zegar, new object[] { utc });

        Assert.AreEqual(utc.ToLocalTime(), wynik);
    }

    [TestCase(13, 2026, 12, 9, 1)]
    [TestCase(8, 2026, 12, 8, 20)]
    [TestCase(-5, 2026, 12, 8, 7)]
    [TestCase(-10, 2026, 12, 8, 2)]
    public void PoprawnyCzasLokalnyRoznychStref(int przesuniecie, int rok, int miesiac, int dzien, int godzina)
    {
        FieldInfo pole = typ.GetField("strefaMiasta", BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.IsNotNull(pole);

        TimeZoneInfo strefa = TimeZoneInfo.CreateCustomTimeZone("TestStrefa", TimeSpan.FromHours(przesuniecie), "TestStrefa", "TestStrefa");

        pole.SetValue(zegar, strefa);

        MethodInfo metoda = typ.GetMethod("PobierzCzasLokalny", BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.IsNotNull(metoda);

        DateTime utc = new DateTime(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc);

        DateTime wynik = (DateTime)metoda.Invoke(zegar, new object[] { utc });

        Assert.AreEqual(new DateTime(rok, miesiac, dzien, godzina, 0, 0), wynik);
    }

    [Test] 
    public void PoprawnaZmianaDatyNaPoprzedniDzien()
    {
        FieldInfo pole = typ.GetField("strefaMiasta", BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.IsNotNull(pole);

        TimeZoneInfo strefa = TimeZoneInfo.CreateCustomTimeZone("TestUTCMinus5", TimeSpan.FromHours(-5), "TestUTCMinus5", "TestUTCMinus5");
        pole.SetValue(zegar, strefa);

        MethodInfo metoda = typ.GetMethod("PobierzCzasLokalny", BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.IsNotNull(metoda);

        DateTime utc = new DateTime(2026, 12, 8, 2, 0, 0, DateTimeKind.Utc);

        DateTime wynik = (DateTime)metoda.Invoke(zegar, new object[] { utc });

        Assert.AreEqual(new DateTime(2026, 12, 7, 21, 0, 0), wynik);
    }
}