using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class MetadaneKataloguTests
{
    private GameObject obiektTestowy;
    private object dbManager;
    private object baza;

    private Type typDbManager;
    private Type typGwiazda;
    private Type typMetadane;
    private Type typBazy;

    private const float LimitMag = 6.2f;
    private const int WersjaSchematu = 4;

    [SetUp]
    public void PrzygotujBaze()
    {
        typDbManager = Type.GetType("DbManager, Assembly-CSharp");

        typGwiazda = Type.GetType("Gwiazda, Assembly-CSharp");

        typMetadane = Type.GetType("MetadaneKatalogGwiazd, Assembly-CSharp");

        Assert.IsNotNull(typDbManager);
        Assert.IsNotNull(typGwiazda);
        Assert.IsNotNull(typMetadane);

        // Tymczasowy komponent DbManager
        obiektTestowy = new GameObject("TestDbManager");
        obiektTestowy.SetActive(false);

        dbManager = obiektTestowy.AddComponent(typDbManager);

        // Utworzenie niezale¿nej bazy SQLite w pamiêci
        PropertyInfo poleDb = typDbManager.GetProperty("Db");
        typBazy = poleDb.PropertyType;

        var konstruktor = typBazy.GetConstructors()
            .First(k =>
            {
                var p = k.GetParameters();

                return p.Length > 0 && p[0].ParameterType == typeof(string) && p.Skip(1).All(x => x.IsOptional);
            });

        var parametry = konstruktor.GetParameters();
        object[] argumenty = new object[parametry.Length];

        argumenty[0] = ":memory:";

        for (int i = 1; i < parametry.Length; i++)
        {
            argumenty[i] = parametry[i].DefaultValue;
        }

        baza = konstruktor.Invoke(argumenty);

        // Przypisanie testowej bazy do DbManager
        poleDb.GetSetMethod(true).Invoke(
            dbManager, new object[] { baza });

        UtworzTabele(typGwiazda);
        UtworzTabele(typMetadane);

        UstawLimit(LimitMag);
    }

    private void UtworzTabele(Type typ)
    {
        var metoda = typBazy.GetMethods()
            .First(m =>
                m.Name == "CreateTable"
                && m.IsGenericMethodDefinition
                && m.GetGenericArguments().Length == 1
                && m.GetParameters().All(p => p.IsOptional));

        object[] argumenty = metoda.GetParameters()
            .Select(p => p.DefaultValue)
            .ToArray();

        metoda.MakeGenericMethod(typ)
            .Invoke(baza, argumenty);
    }

    private void UstawLimit(float limit)
    {
        typDbManager.GetField("maksJasnosc")
            .SetValue(dbManager, limit);
    }

    private void ZapiszKatalogTestowy()
    {
        Type typListy = typeof(List<>)
            .MakeGenericType(typGwiazda);

        IList lista = (IList)Activator.CreateInstance(typListy);

        // Przygotowanie trzech przyk³adowych gwiazd
        for (int i = 1; i <= 3; i++)
        {
            object gwiazda = Activator.CreateInstance(typGwiazda);

            typGwiazda.GetProperty("Hip")
                .SetValue(gwiazda, i);

            typGwiazda.GetProperty("Mag")
                .SetValue(gwiazda, 2.0f);

            typGwiazda.GetProperty("Ra")
                .SetValue(gwiazda, 10.0f);

            typGwiazda.GetProperty("Dec")
                .SetValue(gwiazda, 20.0f);

            lista.Add(gwiazda);
        }

        MethodInfo metoda = typDbManager.GetMethod(
            "ZapiszKatalogGwiazd",
            BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.IsNotNull(metoda);

        metoda.Invoke(dbManager,
            new object[] { lista, LimitMag });
    }

    private bool CzyWymagaReimportu()
    {
        MethodInfo metoda = typDbManager.GetMethod("CzyWymagaReimportu", BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.IsNotNull(metoda);

        return (bool)metoda.Invoke(dbManager, null);
    }

    private void WykonajSQL(string sql)
    {
        MethodInfo metoda = typBazy.GetMethod("Execute", new Type[] { typeof(string), typeof(object[]) });

        metoda.Invoke(baza, new object[] { sql, new object[0] });
    }

    private T PobierzWartosc<T>(string sql)
    {
        var metoda = typBazy.GetMethods()
            .First(m =>
                m.Name == "ExecuteScalar"
                && m.IsGenericMethodDefinition
                && m.GetParameters().Length == 2);

        return (T)metoda.MakeGenericMethod(typeof(T))
            .Invoke(baza,
                new object[] { sql, new object[0] });
    }

    [TearDown]
    public void UsunBaze()
    {
        if (baza != null)
        {
            typBazy.GetMethod("Close", Type.EmptyTypes)
                .Invoke(baza, null);

            if (dbManager != null)
            {
                typDbManager.GetProperty("Db")
                    .GetSetMethod(true)
                    .Invoke(dbManager, new object[] { null });
            }

            baza = null;
        }

        if (obiektTestowy != null)
        {
            UnityEngine.Object.DestroyImmediate(obiektTestowy);
        }
    }

    [Test]
    public void MetadaneSaZapisywanePodczasImportu()
    {
        ZapiszKatalogTestowy();

        int liczba = PobierzWartosc<int>(
            "SELECT COUNT(*) FROM MetadaneKatalogGwiazd WHERE Id = 1");

        int wersja = PobierzWartosc<int>(
            "SELECT WersjaSchematu FROM MetadaneKatalogGwiazd WHERE Id = 1");

        float limit = PobierzWartosc<float>(
            "SELECT LimitMag FROM MetadaneKatalogGwiazd WHERE Id = 1");

        Assert.AreEqual(1, liczba);
        Assert.AreEqual(WersjaSchematu, wersja);
        Assert.AreEqual(LimitMag, limit, 0.0001f);
    }

    [Test]
    public void LiczbaRekordowJestZgodnaZMetadanymi()
    {
        ZapiszKatalogTestowy();

        int liczbaGwiazd = PobierzWartosc<int>(
            "SELECT COUNT(*) FROM Gwiazda");

        int liczbaMetadane = PobierzWartosc<int>(
            "SELECT LiczbaRekordow FROM MetadaneKatalogGwiazd WHERE Id = 1");

        Assert.AreEqual(3, liczbaGwiazd);
        Assert.AreEqual(liczbaGwiazd, liczbaMetadane);
    }

    [Test]
    public void AktualnyKatalogNieWymagaReimportu()
    {
        ZapiszKatalogTestowy();

        Assert.IsFalse(CzyWymagaReimportu());
    }

    [Test]
    public void ZmianaLimituWymagaReimportu()
    {
        ZapiszKatalogTestowy();

        UstawLimit(6.1f);

        Assert.IsTrue(CzyWymagaReimportu());
    }

    [Test]
    public void BrakMetadanychWymagaReimportu()
    {
        ZapiszKatalogTestowy();

        WykonajSQL("DELETE FROM MetadaneKatalogGwiazd");

        Assert.IsTrue(CzyWymagaReimportu());
    }

    [Test]
    public void NiezgodnaLiczbaRekordowWymagaReimportu()
    {
        ZapiszKatalogTestowy();

        WykonajSQL(
            "UPDATE MetadaneKatalogGwiazd SET LiczbaRekordow = 10");

        Assert.IsTrue(CzyWymagaReimportu());
    }

    [Test]
    public void NieaktualnaWersjaSchematuWymagaReimportu()
    {
        ZapiszKatalogTestowy();

        WykonajSQL(
            "UPDATE MetadaneKatalogGwiazd SET WersjaSchematu = 1");

        Assert.IsTrue(CzyWymagaReimportu());
    }

    [Test]
    public void PustyKatalogWymagaReimportu()
    {
        ZapiszKatalogTestowy();

        WykonajSQL("DELETE FROM Gwiazda");

        WykonajSQL(
            "UPDATE MetadaneKatalogGwiazd SET LiczbaRekordow = 0");

        Assert.IsTrue(CzyWymagaReimportu());
    }
}