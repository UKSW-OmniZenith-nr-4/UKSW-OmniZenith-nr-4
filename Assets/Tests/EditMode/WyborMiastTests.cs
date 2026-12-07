using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

public class WyborMiastTests
{
    Type typMiasta;
    Type typWyboruMiast;
    IList miasta;

    [SetUp]
    public void Przygotuj()
    {
        typMiasta = Type.GetType("Miasto, Assembly-CSharp");
        typWyboruMiast = Type.GetType("WyborMiast, Assembly-CSharp");

        Assert.IsNotNull(typMiasta);
        Assert.IsNotNull(typWyboruMiast);

        miasta = (IList)Activator.CreateInstance(
            typeof(List<>).MakeGenericType(typMiasta));
    }

    object DodajMiasto(
        int id,
        string nazwa,
        string kraj,
        string kontynent,
        float lat,
        long ludnosc,
        bool maWspolrzedne = true,
        float lon = 20f)
    {
        object miasto = Activator.CreateInstance(typMiasta);

        typMiasta.GetProperty("GeonameId").SetValue(miasto, id);
        typMiasta.GetProperty("Nazwa").SetValue(miasto, nazwa);
        typMiasta.GetProperty("Kraj").SetValue(miasto, kraj);
        typMiasta.GetProperty("Kontynent").SetValue(miasto, kontynent);
        typMiasta.GetProperty("Lat").SetValue(miasto, lat);
        typMiasta.GetProperty("Lon").SetValue(miasto, lon);
        typMiasta.GetProperty("LiczbaLudnosci").SetValue(miasto, ludnosc);
        typMiasta.GetProperty("MaWspolrzedne").SetValue(miasto, maWspolrzedne);

        miasta.Add(miasto);

        return miasto;
    }

    T Pobierz<T>(object miasto, string pole)
    {
        return (T)typMiasta.GetProperty(pole).GetValue(miasto);
    }

    List<object> Wybierz()
    {
        MethodInfo metoda = typWyboruMiast.GetMethod("WybierzMiasta");

        Assert.IsNotNull(metoda);

        var wynik = (IEnumerable)metoda.Invoke(null, new object[] { miasta });

        return wynik.Cast<object>().ToList();
    }

    void PrzygotujRoznorodneMiasta()
    {
        string[] kontynenty =
        {
            "Europa",
            "Azja",
            "Afryka",
            "Ameryka Północna",
            "Ameryka Południowa",
            "Australia i Oceania"
        };

        float[] szerokosci = { 40f, 20f, 0f, -20f, -40f };

        int id = 1;

        foreach (string kontynent in kontynenty)
        {
            for (int i = 0; i < 5; i++)
            {
                DodajMiasto(
                    id,
                    "Miasto " + id,
                    "Kraj testowy",
                    kontynent,
                    szerokosci[i],
                    1000000 - i * 100000);

                id++;
            }
        }
    }

    [Test]
    public void WybieraCoNajmniej20Miast()
    {
        PrzygotujRoznorodneMiasta();

        Assert.GreaterOrEqual(Wybierz().Count, 20);
    }

    [Test]
    public void ReprezentujeCoNajmniej5Kontynentow()
    {
        PrzygotujRoznorodneMiasta();

        int liczba = Wybierz()
            .Select(m => Pobierz<string>(m, "Kontynent"))
            .Distinct()
            .Count();

        Assert.GreaterOrEqual(liczba, 5);
    }

    [Test]
    public void ZawieraMiastaZPolkuliPolnocnej()
    {
        PrzygotujRoznorodneMiasta();

        Assert.IsTrue(Wybierz()
            .Any(m => Pobierz<float>(m, "Lat") > 0));
    }

    [Test]
    public void ZawieraMiastaZPolkuliPoludniowej()
    {
        PrzygotujRoznorodneMiasta();

        Assert.IsTrue(Wybierz()
            .Any(m => Pobierz<float>(m, "Lat") < 0));
    }

    [Test]
    public void PreferujeRozneSzerokosciGeograficzne()
    {
        DodajMiasto(1, "A", "Kraj", "Europa", 10f, 1000000);
        DodajMiasto(2, "B", "Kraj", "Europa", 11f, 900000);
        DodajMiasto(3, "C", "Kraj", "Europa", 20f, 800000);
        DodajMiasto(4, "D", "Kraj", "Europa", 30f, 700000);
        DodajMiasto(5, "E", "Kraj", "Europa", 40f, 600000);
        DodajMiasto(6, "F", "Kraj", "Europa", 50f, 500000);

        var wynik = Wybierz();

        Assert.AreEqual(5, wynik.Count);

        Assert.IsFalse(wynik.Any(
            m => Pobierz<int>(m, "GeonameId") == 2));

        Assert.IsTrue(wynik.Any(
            m => Pobierz<int>(m, "GeonameId") == 6));
    }

    [Test]
    public void PreferujeMiastaZWiekszaLiczbaLudnosci()
    {
        for (int i = 1; i <= 6; i++)
        {
            DodajMiasto(i, "Miasto " + i, "Kraj",
                "Europa", 40f, i * 100000);
        }

        var wynik = Wybierz();

        Assert.AreEqual(5, wynik.Count);

        Assert.IsFalse(wynik.Any(
            m => Pobierz<int>(m, "GeonameId") == 1));

        Assert.IsTrue(wynik.Any(
            m => Pobierz<int>(m, "GeonameId") == 6));
    }

    [Test]
    public void NieZwracaDuplikatowGeonameId()
    {
        DodajMiasto(1, "Miasto A", "Kraj", "Europa", 40f, 100000);
        DodajMiasto(1, "Miasto A", "Kraj", "Europa", 40f, 100000);

        Assert.AreEqual(1, Wybierz().Count);
    }

    [Test]
    public void OdrzucaNiepoprawneWspolrzedne()
    {
        DodajMiasto(1, "A", "Kraj", "Europa", 100f, 100000);
        DodajMiasto(2, "B", "Kraj", "Europa", -100f, 100000);
        DodajMiasto(3, "C", "Kraj", "Europa", 40f, 100000, true, 200f);
        DodajMiasto(4, "D", "Kraj", "Europa", 40f, 100000, false);
        DodajMiasto(5, "E", "Kraj", "Europa", 40f, 100000);

        var wynik = Wybierz();

        Assert.AreEqual(1, wynik.Count);
        Assert.AreEqual(5, Pobierz<int>(wynik[0], "GeonameId"));
    }

    [Test]
    public void OdrzucaNiekompletneRekordy()
    {
        DodajMiasto(0, "A", "Kraj", "Europa", 40f, 100000);
        DodajMiasto(2, "", "Kraj", "Europa", 40f, 100000);
        DodajMiasto(3, "C", "", "Europa", 40f, 100000);
        DodajMiasto(4, "D", "Kraj", "", 40f, 100000);
        DodajMiasto(5, "E", "Kraj", "Europa", 40f, 0);

        Assert.IsEmpty(Wybierz());
    }

    [Test]
    public void PomijaAntarktyde()
    {
        DodajMiasto(1, "Stacja", "Kraj", "Antarktyda", -75f, 1000);

        Assert.IsEmpty(Wybierz());
    }

    [Test]
    public void ObslugujePustaListe()
    {
        Assert.IsEmpty(Wybierz());
    }

    [Test]
    public void WybieraMaksymalnie5MiastNaKontynent()
    {
        for (int i = 1; i <= 10; i++)
        {
            DodajMiasto(i, "Miasto " + i, "Kraj",
                "Europa", 40f, i * 100000);
        }

        Assert.AreEqual(5, Wybierz().Count);
    }
}
