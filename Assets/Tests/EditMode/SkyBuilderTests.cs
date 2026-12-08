using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class SkyBuilderTests
{
    private GameObject obiekt;
    private Component skyBuilder;
    private Type typ;

    [SetUp]
    public void Przygotuj()
    {
        typ = Type.GetType("SkyBuilder, Assembly-CSharp");
        Assert.IsNotNull(typ);

        obiekt = new GameObject("TestSkyBuilder");
        obiekt.SetActive(false);

        skyBuilder = obiekt.AddComponent(typ);
    }

    [TearDown]
    public void Posprzataj()
    {
        if (obiekt != null)
            UnityEngine.Object.DestroyImmediate(obiekt);
    }

    [Test]
    public void DomyslnyInterwalWynosi10Sekund()
    {
        FieldInfo pole = typ.GetField("interwalOdswiezania");

        Assert.IsNotNull(pole);

        float wynik = (float)pole.GetValue(skyBuilder);

        Assert.AreEqual(10f, wynik);
    }

    [Test]
    public void InterwalMoznaZmienic()
    {
        FieldInfo pole = typ.GetField("interwalOdswiezania");

        Assert.IsNotNull(pole);

        pole.SetValue(skyBuilder, 2f);

        Assert.AreEqual(2f, (float)pole.GetValue(skyBuilder));
    }

    [Test]
    public void IstniejeMetodaPrzeliczaniaBezParametrow()
    {
        MethodInfo metoda = typ.GetMethod("PrzeliczNiebo", Type.EmptyTypes);

        Assert.IsNotNull(metoda);
    }

    [Test]
    public void IstniejeMetodaPrzeliczaniaDlaWybranegoCzasu()
    {
        MethodInfo metoda = typ.GetMethod("PrzeliczNiebo", new Type[] { typeof(DateTime) });

        Assert.IsNotNull(metoda);
    }
}