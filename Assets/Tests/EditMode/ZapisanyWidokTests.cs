using System;
using System.Linq;
using System.Reflection;
using System.Globalization;
using NUnit.Framework;

public class ZapisanyWidokTests
{
    private object baza;

    private Type typZapisanyWidok;
    private Type typBazy;

    [SetUp]
    public void PrzygotujBaze()
    {
        Type typDbManager = Type.GetType("DbManager, Assembly-CSharp");
        typZapisanyWidok = Type.GetType("ZapisanyWidok, Assembly-CSharp");

        Assert.IsNotNull(typDbManager);
        Assert.IsNotNull(typZapisanyWidok);

        typBazy = typDbManager.GetProperty("Db").PropertyType;

        // Utworzenie niezależnej bazy SQLite w pamięci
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

        UtworzTabele();
    }

    private void UtworzTabele()
    {
        var metoda = typBazy.GetMethods()
            .First(m =>
                m.Name == "CreateTable" && m.IsGenericMethodDefinition && m.GetGenericArguments().Length == 1 && m.GetParameters().All(p => p.IsOptional));

        object[] argumenty = metoda.GetParameters()
            .Select(p => p.DefaultValue)
            .ToArray();

        metoda.MakeGenericMethod(typZapisanyWidok).Invoke(baza, argumenty);
    }

    private int ZapiszWidokTestowy(int? miastoId, double lat, double lon, string czasUtc, string sciezkaPng)
    {
        object widok = Activator.CreateInstance(typZapisanyWidok);

        typZapisanyWidok.GetProperty("MiastoId").SetValue(widok, miastoId);
        typZapisanyWidok.GetProperty("Lat").SetValue(widok, lat);
        typZapisanyWidok.GetProperty("Lon").SetValue(widok, lon);
        typZapisanyWidok.GetProperty("CzasUtc").SetValue(widok, czasUtc);
        typZapisanyWidok.GetProperty("SciezkaPng").SetValue(widok, sciezkaPng);

        MethodInfo metoda = typBazy.GetMethod("Insert", new Type[] { typeof(object) });

        Assert.IsNotNull(metoda);

        int liczba = (int)metoda.Invoke(baza, new object[] { widok });

        Assert.AreEqual(1, liczba);

        return (int)typZapisanyWidok.GetProperty("Id").GetValue(widok);
    }

    private T PobierzWartosc<T>(string sql)
    {
        var metoda = typBazy.GetMethods()
            .First(m => m.Name == "ExecuteScalar" && m.IsGenericMethodDefinition && m.GetParameters().Length == 2);

        return (T)metoda.MakeGenericMethod(typeof(T)).Invoke(baza, new object[] { sql, new object[0] });
    }

    [TearDown]
    public void UsunBaze()
    {
        if (baza != null)
        {
            typBazy.GetMethod("Close", Type.EmptyTypes).Invoke(baza, null);
            baza = null;
        }
    }

    [Test]
    public void TabelaZapisanyWidokJestTworzona()
    {
        int liczba = PobierzWartosc<int>("SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'ZapisanyWidok'");

        Assert.AreEqual(1, liczba);
    }

    [Test]
    public void MetadaneWidokuDlaMiastaSaZapisywane()
    {
        string czasUtc = "2026-12-13T21:52:14.0000000Z";
        string sciezka = "ZapisaneWidoki/Test.png";

        ZapiszWidokTestowy(25021, 52.23, 21.01, czasUtc, sciezka);

        int miastoId = PobierzWartosc<int>("SELECT MiastoId FROM ZapisanyWidok");
        double lat = PobierzWartosc<double>("SELECT Lat FROM ZapisanyWidok");
        double lon = PobierzWartosc<double>("SELECT Lon FROM ZapisanyWidok");
        string zapisanyCzas = PobierzWartosc<string>("SELECT CzasUtc FROM ZapisanyWidok");
        string zapisanaSciezka = PobierzWartosc<string>("SELECT SciezkaPng FROM ZapisanyWidok");

        Assert.AreEqual(25021, miastoId);
        Assert.AreEqual(52.23, lat, 0.000001);
        Assert.AreEqual(21.01, lon, 0.000001);
        Assert.AreEqual(czasUtc, zapisanyCzas);
        Assert.AreEqual(sciezka, zapisanaSciezka);
    }

    [Test]
    public void WlasnaLokalizacjaNieWymagaIdMiasta()
    {
        ZapiszWidokTestowy(null, 43.0, 135.0, DateTime.UtcNow.ToString("O"), "ZapisaneWidoki/Test.png");

        int liczba = PobierzWartosc<int>("SELECT COUNT(*) FROM ZapisanyWidok WHERE MiastoId IS NULL");

        double lat = PobierzWartosc<double>("SELECT Lat FROM ZapisanyWidok");
        double lon = PobierzWartosc<double>("SELECT Lon FROM ZapisanyWidok");

        Assert.AreEqual(1, liczba);
        Assert.AreEqual(43.0, lat, 0.000001);
        Assert.AreEqual(135.0, lon, 0.000001);
    }

    [Test]
    public void KazdyWidokOtrzymujeUnikalnyId()
    {
        string czasUtc = DateTime.UtcNow.ToString("O");

        int id1 = ZapiszWidokTestowy(25021, 52.23, 21.01, czasUtc, "ZapisaneWidoki/Test1.png");
        int id2 = ZapiszWidokTestowy(25021, 52.23, 21.01, czasUtc, "ZapisaneWidoki/Test2.png");

        Assert.Greater(id1, 0);
        Assert.Greater(id2, 0);
        Assert.AreNotEqual(id1, id2);
    }

    [Test]
    public void PonownyZapisNieNadpisujePoprzedniegoWidoku()
    {
        string czasUtc = DateTime.UtcNow.ToString("O");

        ZapiszWidokTestowy(null, 43.0, 135.0, czasUtc, "ZapisaneWidoki/Test1.png");
        ZapiszWidokTestowy(null, 43.0, 135.0, czasUtc, "ZapisaneWidoki/Test2.png");

        int liczba = PobierzWartosc<int>("SELECT COUNT(*) FROM ZapisanyWidok");

        int liczbaPierwszego = PobierzWartosc<int>("SELECT COUNT(*) FROM ZapisanyWidok WHERE SciezkaPng = 'ZapisaneWidoki/Test1.png'");

        int liczbaDrugiego = PobierzWartosc<int>("SELECT COUNT(*) FROM ZapisanyWidok WHERE SciezkaPng = 'ZapisaneWidoki/Test2.png'");

        Assert.AreEqual(2, liczba);
        Assert.AreEqual(1, liczbaPierwszego);
        Assert.AreEqual(1, liczbaDrugiego);
    }

    [Test]
    public void CzasUtcMoznaPoprawnieOdczytac()
    {
        DateTime czas = new DateTime(2026, 12, 13, 21, 52, 14, DateTimeKind.Utc);

        ZapiszWidokTestowy(25021, 52.23, 21.01, czas.ToString("O"), "ZapisaneWidoki/Test.png");

        string zapisanyCzas = PobierzWartosc<string>("SELECT CzasUtc FROM ZapisanyWidok");

        bool poprawny = DateTime.TryParseExact(zapisanyCzas, "O", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime odczytanyCzas);

        Assert.IsTrue(poprawny);
        Assert.AreEqual(DateTimeKind.Utc, odczytanyCzas.Kind);
        Assert.AreEqual(czas, odczytanyCzas);
    }
}
