using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class SkyCameraControllerTests
{
    GameObject obiekt;
    Component kontroler;
    Type typ;

    [SetUp]
    public void Przygotowanie()
    {
        typ = Type.GetType("SkyCameraController, Assembly-CSharp");

        Assert.IsNotNull(typ);

        obiekt = new GameObject("TestCamera");
        obiekt.SetActive(false);
        obiekt.AddComponent<Camera>();

        kontroler = obiekt.AddComponent(typ);

        typ.GetField("keyboardSpeed")
            .SetValue(kontroler, 45f);

        typ.GetField("maxFov")
            .SetValue(kontroler, 90f);
    }

    [TearDown]
    public void Sprzatanie()
    {
        if (obiekt != null)
            UnityEngine.Object.DestroyImmediate(obiekt);
    }

    void ObrocKamere(float yaw, float pitch)
    {
        typ.GetMethod("ObrocKamere", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(kontroler, new object[] { yaw, pitch });
    }

    float PobierzPole(string nazwa)
    {
        return (float)typ.GetField(nazwa, BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(kontroler);
    }

    [Test]
    public void PoprawnyObrotPoziomy()
    {
        ObrocKamere(30f, 0f);

        Assert.AreEqual(30f, PobierzPole("yaw"), 0.001f);
    }

    [Test]
    public void PoprawnyObrotPionowy()
    {
        ObrocKamere(0f, 45f);

        Assert.AreEqual(45f, PobierzPole("pitch"), 0.001f);
    }

    [Test]

    public void OgraniczenieNachyleniaWDol()
    {
        ObrocKamere(0f, 120f);

        Assert.AreEqual(90f, PobierzPole("pitch"), 0.001f);
    }

    [Test]
    public void BrakPrzechyleniaKamery()
    {
        ObrocKamere(30f, 45f);

        Quaternion oczekiwany = Quaternion.Euler(45f, 30f, 0f);

        Assert.Less(Quaternion.Angle(obiekt.transform.rotation, oczekiwany), 0.01f);
    }

    [TestCase(90f, 45f)]
    [TestCase(10f, 5f)]
    [TestCase(45f, 22.5f)]

    public void PredkoscZaleznaOdFov(float fov, float oczekiwanaPredkosc)
    {
        float predkosc = (float)typ.GetMethod("ObliczPredkoscObrotu", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(kontroler, new object[] { fov });

        Assert.AreEqual(oczekiwanaPredkosc, predkosc, 0.001f);
    }
}

