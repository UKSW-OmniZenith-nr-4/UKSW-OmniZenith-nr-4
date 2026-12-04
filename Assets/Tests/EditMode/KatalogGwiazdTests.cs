using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading;
using NUnit.Framework;
using UnityEngine;

public class KatalogGwiazdTests
{
    private Type typGwiazda;
    private GameObject obiektTestowy;
    private IList gwiazdy;

    [OneTimeSetUp] // Przygotowuje katalog jeden raz przed wszystkimi testami 
    public void PrzygotujKatalog()
    {
        Type typDbManager = Type.GetType("DbManager, Assembly-CSharp");

        typGwiazda = Type.GetType("Gwiazda, Assembly-CSharp");

        Assert.IsNotNull(typDbManager);
        Assert.IsNotNull(typGwiazda);

        obiektTestowy = new GameObject("TestDbManager");
        obiektTestowy.SetActive(false);

        var dbManager = obiektTestowy.AddComponent(typDbManager);

        string sciezka = Path.Combine(Application.streamingAssetsPath, "hyg.csv");

        Assert.IsTrue(File.Exists(sciezka));

        MethodInfo metoda = typDbManager.GetMethod("PrzygotujKatalogGwiazd", BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.IsNotNull(metoda);

        gwiazdy = (IList)metoda.Invoke(
            dbManager,
            new object[]
            {
                sciezka,
                6.2f,
                CancellationToken.None,
                null
            });

        Assert.IsNotNull(gwiazdy);
    }

    [OneTimeTearDown] // Usuwa tymczasowy obiekt testowy 
    public void UsunObiektTestowy()
    {
        if (obiektTestowy != null)
        {
            UnityEngine.Object.DestroyImmediate(obiektTestowy);
        }
    }

    [Test]
    public void KatalogZawieraPoprawnaLiczbeGwiazd()
    {
        Assert.That(gwiazdy.Count, Is.InRange(5000, 6500));
    }

    [Test]
    public void GwiazdyNiePrzekraczajaLimituJasnosci()
    {
        foreach (var gwiazda in gwiazdy)
        {
            double mag = Convert.ToDouble(
                typGwiazda.GetProperty("Mag").GetValue(gwiazda));

            Assert.That(mag, Is.LessThanOrEqualTo((double)6.2f));
        }
    }

    [Test]
    public void GwiazdyMajaPoprawneWspolrzedne()
    {
        foreach (var gwiazda in gwiazdy)
        {
            double ra = Convert.ToDouble(
                typGwiazda.GetProperty("Ra").GetValue(gwiazda));

            double dec = Convert.ToDouble(
                typGwiazda.GetProperty("Dec").GetValue(gwiazda));

            Assert.That(ra, Is.GreaterThanOrEqualTo(0));
            Assert.That(ra, Is.LessThan(24));
            Assert.That(dec, Is.InRange(-90.0, 90.0));
        }
    }

    [Test]
    public void KatalogNieZawieraDuplikatowHIP()
    {
        var identyfikatory = new HashSet<int>();

        foreach (var gwiazda in gwiazdy)
        {
            int hip = Convert.ToInt32(
                typGwiazda.GetProperty("Hip").GetValue(gwiazda));

            if (hip > 0)
            {
                Assert.IsTrue(
                    identyfikatory.Add(hip),
                    $"Znaleziono duplikat HIP: {hip}");
            }
        }
    }
}