using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class HorizonLineTests
{
    GameObject obiekt;
    Component skrypt;
    Type typ;

    const float tolerancja = 0.001f;

    [SetUp]
    public void Przygotowanie()
    {
        typ = Type.GetType("HorizonLine, Assembly-CSharp");
        Assert.IsNotNull(typ);

        obiekt = new GameObject("TestHorizonLine");
        obiekt.SetActive(false);

        skrypt = obiekt.AddComponent(typ);
    }

    [TearDown]
    public void Sprzatanie()
    {
        if (obiekt != null)
            UnityEngine.Object.DestroyImmediate(obiekt);
    }

    T PobierzPole<T>(string nazwa)
    {
        return (T)typ.GetField(nazwa).GetValue(skrypt);
    }

    void WywolajMetode(string nazwa)
    {
        typ.GetMethod(nazwa, BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(skrypt, null);
    }

    Vector3 ObliczPozycje(float azymut, float wysokosc = 0f)
    {
        return (Vector3)typ.GetMethod("ObliczPozycje", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(skrypt, new object[] { azymut, wysokosc });
    }

    [TestCase(0f, 0f, 1f)]
    [TestCase(90f, 1f, 0f)]
    [TestCase(180f, 0f, -1f)]
    [TestCase(270f, -1f, 0f)]
    public void KierunkiSwiataSaPoprawne(float azymut, float x, float z)
    {
        float radius = PobierzPole<float>("radius");
        Vector3 pozycja = ObliczPozycje(azymut);

        Assert.AreEqual(x * radius, pozycja.x, tolerancja);
        Assert.AreEqual(0f, pozycja.y, tolerancja);
        Assert.AreEqual(z * radius, pozycja.z, tolerancja);
    }

    [Test]
    public void LiniaLezyNaWysokosciZero()
    {
        WywolajMetode("GenerujLinieHoryzontu");

        LineRenderer line = obiekt.GetComponent<LineRenderer>();

        for (int i = 0; i < line.positionCount; i++)
        {
            Assert.AreEqual(0f, line.GetPosition(i).y, tolerancja);
        }
    }

    [Test]
    public void LiniaZachowujePromien()
    {
        WywolajMetode("GenerujLinieHoryzontu");

        float radius = PobierzPole<float>("radius");
        LineRenderer line = obiekt.GetComponent<LineRenderer>();

        for (int i = 0; i < line.positionCount; i++)
        {
            Assert.AreEqual(radius, line.GetPosition(i).magnitude, tolerancja);
        }
    }

    [Test]
    public void LiniaJestZamknietymOkregiem()
    {
        WywolajMetode("GenerujLinieHoryzontu");

        LineRenderer line = obiekt.GetComponent<LineRenderer>();

        Assert.IsTrue(line.loop);
        Assert.AreEqual(360, line.positionCount);
    }

    [Test]
    public void SkalaZawiera36Kresek()
    {
        WywolajMetode("GenerujSkaleAzymutu");

        Assert.AreEqual(36, obiekt.transform.childCount);
    }

    [Test]
    public void SkalaZawiera12GlownychKresek()
    {
        WywolajMetode("GenerujSkaleAzymutu");

        float wysokosc = PobierzPole<float>("majorTickHeight");
        int liczba = 0;

        foreach (Transform dziecko in obiekt.transform)
        {
            LineRenderer line = dziecko.GetComponent<LineRenderer>();

            if (Mathf.Abs(line.GetPosition(1).y - wysokosc) < tolerancja)
            {
                liczba++;
            }
        }

        Assert.AreEqual(12, liczba);
    }

    [Test]
    public void KreskiMajaPoprawnaWysokoscIGrubosc()
    {
        WywolajMetode("GenerujSkaleAzymutu");

        for (int azymut = 0; azymut < 360; azymut += 10)
        {
            Transform kreska = obiekt.transform.Find("Azimuth_" + azymut);

            Assert.IsNotNull(kreska);

            LineRenderer line = kreska.GetComponent<LineRenderer>();

            bool glowna = azymut % 30 == 0;

            float wysokosc = glowna ? PobierzPole<float>("majorTickHeight") : PobierzPole<float>("tickHeight");

            float grubosc = glowna ? PobierzPole<float>("majorTickWidth") : PobierzPole<float>("tickWidth");

            Assert.AreEqual(wysokosc, line.GetPosition(1).y, tolerancja);

            Assert.AreEqual(grubosc, line.startWidth, tolerancja);

            Assert.AreEqual(grubosc, line.endWidth, tolerancja);
        }
    }

    [Test]
    public void KreskiPrzylegajaDoLiniiHoryzontu()
    {
        WywolajMetode("GenerujSkaleAzymutu");

        float radius = PobierzPole<float>("radius");

        for (int azymut = 0; azymut < 360; azymut += 10)
        {
            Transform kreska = obiekt.transform.Find("Azimuth_" + azymut);

            Assert.IsNotNull(kreska);

            LineRenderer line = kreska.GetComponent<LineRenderer>();

            Vector3 poczatek = line.GetPosition(0);
            Vector3 koniec = line.GetPosition(1);

            float kat = azymut * Mathf.Deg2Rad;

            Assert.AreEqual(0f, poczatek.y, tolerancja);
            Assert.AreEqual(radius * Mathf.Sin(kat), poczatek.x, tolerancja);
            Assert.AreEqual(radius * Mathf.Cos(kat), poczatek.z, tolerancja);

            Assert.AreEqual(poczatek.x, koniec.x, tolerancja);
            Assert.AreEqual(poczatek.z, koniec.z, tolerancja);
        }
    }
}