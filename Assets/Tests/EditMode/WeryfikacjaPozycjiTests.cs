using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using NUnit.Framework;
using UnityEngine;

public class WeryfikacjaPozycjiTests
{
    private GameObject obiekt;
    private object dbManager;
    private object baza;
    private Type typDbManager;

    private object Wywolaj(object instancja, string nazwa, params object[] argumenty)
    {
        MethodInfo metoda = instancja.GetType().GetMethod(nazwa, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.IsNotNull(metoda, $"Nie znaleziono metody: {nazwa}");

        return metoda.Invoke(instancja, argumenty);
    }

    private T PobierzWartosc<T>(object instancja, string nazwa)
    {
        var pole = instancja.GetType().GetField(nazwa);

        if (pole != null)
            return (T)pole.GetValue(instancja);

        var wlasciwosc = instancja.GetType().GetProperty(nazwa);
        Assert.IsNotNull(wlasciwosc);

        return (T)wlasciwosc.GetValue(instancja);
    }

    private void UtworzTabele(string nazwa)
    {
        Type typModelu = Type.GetType(nazwa + ", Assembly-CSharp");
        Assert.IsNotNull(typModelu);

        var metoda = baza.GetType().GetMethods().FirstOrDefault(m => m.Name == "CreateTable" && m.IsGenericMethodDefinition && m.GetGenericArguments().Length == 1);

        Assert.IsNotNull(metoda);

        var funkcja = metoda.MakeGenericMethod(typModelu);
        var argumenty = funkcja.GetParameters().Select(p => p.DefaultValue).ToArray();

        funkcja.Invoke(baza, argumenty);
    }

    [SetUp]
    public void PrzygotujBaze()
    {
        typDbManager = Type.GetType("DbManager, Assembly-CSharp");
        Assert.IsNotNull(typDbManager);

        obiekt = new GameObject("TestWeryfikacjiPozycji");
        obiekt.SetActive(false);

        dbManager = obiekt.AddComponent(typDbManager);

        var wlasciwoscDb = typDbManager.GetProperty("Db");
        Assert.IsNotNull(wlasciwoscDb);

        Type typBazy = wlasciwoscDb.PropertyType;

        var konstruktor = typBazy.GetConstructors().FirstOrDefault(k => k.GetParameters().Length > 0 && k.GetParameters()[0].ParameterType == typeof(string) && k.GetParameters().Skip(1).All(p => p.IsOptional));

        Assert.IsNotNull(konstruktor);

        var argumenty = konstruktor.GetParameters().Select((p, i) => i == 0 ? (object)":memory:" : p.DefaultValue).ToArray();

        baza = konstruktor.Invoke(argumenty);

        wlasciwoscDb.GetSetMethod(true).Invoke(dbManager, new object[] { baza });

        UtworzTabele("Miasto");
        UtworzTabele("Gwiazda");
        UtworzTabele("MetadaneKatalogGwiazd");

        string folder = Application.streamingAssetsPath;

        Wywolaj(dbManager, "ImportMiast", Path.Combine(folder, "cities.csv"));
        Wywolaj(dbManager, "AktualizujBaze");

        float limitMag = PobierzWartosc<float>(dbManager, "maksJasnosc");

        var gwiazdy = Wywolaj(dbManager, "PrzygotujKatalogGwiazd", Path.Combine(folder, "hyg.csv"), limitMag, CancellationToken.None, null);

        Wywolaj(dbManager, "ZapiszKatalogGwiazd", gwiazdy, limitMag);
        Wywolaj(dbManager, "ZakonczWczytywanieKatalogu");

        Assert.IsTrue(PobierzWartosc<bool>(dbManager, "KatalogGotowy"));
    }

    [Test]
    public void WszystkiePozycje_ZgodneZeStellarium()
    {
        Type typ = Type.GetType("WeryfikacjaPozycji, Assembly-CSharp");
        Assert.IsNotNull(typ);

        MethodInfo metoda = typ.GetMethod("Wykonaj");
        Assert.IsNotNull(metoda);

        var wyniki = (IList)metoda.Invoke(null, new object[] { dbManager });

        Assert.AreEqual(108, wyniki.Count);

        int poprawne = 0;
        double maksymalnaRoznica = 0.0;

        foreach (var wynik in wyniki)
        {
            var referencja = PobierzWartosc<object>(wynik, "Referencja");

            string miasto = PobierzWartosc<string>(referencja, "Miasto");
            string nazwa = PobierzWartosc<string>(referencja, "Obiekt");
            DateTime utc = PobierzWartosc<DateTime>(referencja, "UTC");

            double roznica = PobierzWartosc<double>(wynik, "RoznicaKatowa");
            bool czyPoprawny = PobierzWartosc<bool>(wynik, "CzyPoprawny");

            maksymalnaRoznica = Math.Max(maksymalnaRoznica, roznica);

            if (czyPoprawny)
                poprawne++;

            Assert.IsFalse(double.IsNaN(roznica) || double.IsInfinity(roznica));
            Assert.GreaterOrEqual(roznica, 0.0);
            Assert.LessOrEqual(roznica, 1.0 + 1e-9, $"{miasto}, {utc:yyyy-MM-dd HH:mm:ss}, {nazwa}: różnica {roznica:F6}°");
            Assert.IsTrue(czyPoprawny);
        }

        Assert.AreEqual(108, poprawne);

        Debug.Log($"Weryfikacja: {poprawne}/{wyniki.Count} poprawnych pozycji. Maksymalna różnica: {maksymalnaRoznica:F6}°.");
    }

    [TearDown]
    public void ZamknijBaze()
    {
        try
        {
            if (baza != null)
                Wywolaj(baza, "Close");
        }
        finally
        {
            if (dbManager != null)
                typDbManager.GetProperty("Db").GetSetMethod(true).Invoke(dbManager, new object[] { null });

            if (obiekt != null)
                UnityEngine.Object.DestroyImmediate(obiekt);

            baza = null;
            dbManager = null;
            obiekt = null;
        }
    }
}