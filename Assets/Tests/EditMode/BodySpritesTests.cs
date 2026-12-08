using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class BodySpritesTests
{
    private GameObject obiekt;
    private Component bodySprites;
    private Type typ;
    private Type typEntry;

    private FieldInfo poleInstance;
    private object poprzedniaInstancja;
    private Array entries;

    [SetUp]
    public void Przygotuj()
    {
        typ = Type.GetType("BodySprites, Assembly-CSharp");
        Assert.IsNotNull(typ);

        typEntry = typ.GetNestedType("Entry");
        Assert.IsNotNull(typEntry);

        obiekt = new GameObject("TestBodySprites");
        obiekt.SetActive(false);

        bodySprites = obiekt.AddComponent(typ);

        poleInstance = typ.GetField("instance", BindingFlags.Static | BindingFlags.NonPublic);

        Assert.IsNotNull(poleInstance);

        poprzedniaInstancja = poleInstance.GetValue(null);
        poleInstance.SetValue(null, bodySprites);

        entries = (Array)typ.GetField("entries")
            .GetValue(bodySprites);

        Assert.IsNotNull(entries);
    }

    [TearDown]
    public void Posprzataj()
    {
        if (poleInstance != null)
            poleInstance.SetValue(null, poprzedniaInstancja);

        if (obiekt != null)
            UnityEngine.Object.DestroyImmediate(obiekt);
    }

    [Test]
    public void CzyszczenieResetujePozycjeWszystkichObiektow()
    {
        FieldInfo polePlaced = typEntry.GetField("placed");

        foreach (object entry in entries)
        {
            polePlaced.SetValue(entry, true);
        }

        typ.GetMethod("WyczyscPozycje")
            .Invoke(null, null);

        foreach (object entry in entries)
        {
            Assert.IsFalse(
                (bool)polePlaced.GetValue(entry));
        }
    }

    [Test]
    public void CzyszczenieWylaczaMeshRenderer()
    {
        object entry = entries.GetValue(0);

        MeshRenderer renderer = obiekt.AddComponent<MeshRenderer>();

        renderer.enabled = true;

        typEntry.GetField("mr")
            .SetValue(entry, renderer);

        typEntry.GetField("placed")
            .SetValue(entry, true);

        typ.GetMethod("WyczyscPozycje")
            .Invoke(null, null);

        Assert.IsFalse(renderer.enabled);
    }

    [Test]
    public void WielokrotneCzyszczenieNiePowodujeBledu()
    {
        MethodInfo metoda = typ.GetMethod("WyczyscPozycje");

        Assert.DoesNotThrow(() =>
        {
            metoda.Invoke(null, null);
            metoda.Invoke(null, null);
            metoda.Invoke(null, null);
        });
    }

    [Test]
    public void MoznaPonownieUstawicPozycjeObiektu()
    {
        MethodInfo place = typ.GetMethod("Place");
        MethodInfo clear = typ.GetMethod("WyczyscPozycje");

        object slonce = entries.GetValue(0);

        place.Invoke(null, new object[]
        {
            "Sun", 30f, 90f, 0.533f,
            -26.7f, 0.65f, 0.35f
        });

        Vector3 pierwszaPozycja =
            (Vector3)typEntry.GetField("dir")
                .GetValue(slonce);

        clear.Invoke(null, null);

        place.Invoke(null, new object[]
        {
            "Sun", 60f, 180f, 0.533f,
            -26.7f, 0.65f, 0.35f
        });

        Vector3 drugaPozycja =
            (Vector3)typEntry.GetField("dir")
                .GetValue(slonce);

        Assert.IsTrue(
            (bool)typEntry.GetField("placed")
                .GetValue(slonce));

        Assert.AreEqual(
            60f,
            (float)typEntry.GetField("alt")
                .GetValue(slonce));

        Assert.Greater(
            Vector3.Distance(
                pierwszaPozycja, drugaPozycja),
            0.01f);
    }

    [Test]
    public void CzyszczenieBezInstancjiNiePowodujeBledu()
    {
        poleInstance.SetValue(null, null);

        Assert.DoesNotThrow(() =>
        {
            typ.GetMethod("WyczyscPozycje")
                .Invoke(null, null);
        });
    }
}