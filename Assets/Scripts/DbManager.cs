using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection.Metadata.Ecma335;
using System.Text;
using Newtonsoft.Json.Linq;
using SQLite;
using UnityEditor;
using UnityEngine;
using System.Threading;
using System.Threading.Tasks;

public class DbManager : MonoBehaviour
{
    // Maksymalna jasnoœæ obserwowana (mag) importowanych gwiazd
    // Zmiana limitu powoduje automatyczny re-import przy uruchamieniu 
    public float maksJasnosc = 6.2f;

    public SQLiteConnection Db { get; private set; }
    // Informacja o gotowoœci katalogu gwiazd 
    public bool KatalogGotowy { get; private set; } = false;

    // Zdarzenie informuj¹ce o zakoñczeniu przygotowania katalogu 
    public event Action KatalogWczytany;
    // Mechanizm anulowania importu katalogu
    private CancellationTokenSource anulowanieImportu;
    // Informacja o niepowodzeniu wczytywania
    public bool BladWczytywania { get; private set; }
    // Aktualny postêp wczytywania katalogu (od 0 do 1)
    public float PostepWczytywania { get; private set; } = 0f;

    // Informacja o aktualnym etapie wczytywania
    public string EtapWczytywania { get; private set; } = "Przygotowanie katalogu";

    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private const int WersjaBazy = 1; // aktualna wersja bazy danych
    private const int WersjaSchematuKatalogu = 4; // aktualna wersja schematu katalogu gwiazd
    int PobierzWersjeBazy()
    {
        return Db.ExecuteScalar<int>("PRAGMA user_version");
    }

    void UstawWersjeBazy(int wersja)
    {
        Db.Execute("PRAGMA user_version = " + wersja);
    }

    // Aktualizuje bazê danych do wymaganej wersji
    void AktualizujBaze()
    {
        int aktualnaWersja = PobierzWersjeBazy();
        // Baza posiada ju¿ wymagan¹ wersjê  
        if (aktualnaWersja >= WersjaBazy)
        {
            return;
        }
        Debug.Log("Rozpoczêcie aktualizacji bazy danych");

        // Migracja, walidacja i zmiana wersji w jednej transakcji 
        Db.RunInTransaction(() =>
        {
            MigracjaMiast();

            if (!WalidujMiasta())
            {
                throw new InvalidOperationException("Walidacja danych miast nie powiod³a siê");
            }

            UstawWersjeBazy(WersjaBazy);
        });

        Debug.Log("Baza danych zosta³a zaktualizowana do wersji " + WersjaBazy);
    }

    // Sprawdza, czy katalog gwiazd wymaga ponownego importu
    bool CzyWymagaReimportu()
    {
        var metadane = Db.Table<MetadaneKatalogGwiazd>()
            .Where(m => m.Id == 1)
            .FirstOrDefault();

        int liczbaGwiazd = Db.Table<Gwiazda>().Count();

        return metadane == null || liczbaGwiazd == 0 || metadane.WersjaSchematu != WersjaSchematuKatalogu || Mathf.Abs(metadane.LimitMag - maksJasnosc) > 0.0001f || metadane.LiczbaRekordow != liczbaGwiazd;
    }

    // Aktualizuje postêp i opis etapu wczytywania katalogu 
    void AktualizujPostep(float postep, string etap)
    {
        PostepWczytywania = Mathf.Clamp01(postep); // wartoœæ postêpu od 0% do 100% 
        EtapWczytywania = etap;
    }

    // Informuje pozosta³e komponenty o gotowoœci katalogu 
    void ZakonczWczytywanieKatalogu()
    {
        AktualizujPostep(1f, "Katalog gwiazd gotowy");
        KatalogGotowy = true;
        Debug.Log("Katalog gwiazd jest gotowy do u¿ycia.");
        KatalogWczytany?.Invoke();
    }
    async void Awake()
    {
        anulowanieImportu = new CancellationTokenSource();
        CancellationToken token = anulowanieImportu.Token;
        string sciezkaDb = Path.Combine(Application.persistentDataPath, "dane.db");
        Debug.Log("Baza danych: " + sciezkaDb);
        Db = new SQLiteConnection(sciezkaDb);
        int aktualnaWersja = PobierzWersjeBazy();
        Debug.Log("Aktualna wersja bazy danych: " + aktualnaWersja);

        Db.CreateTable<Miasto>();
        Db.CreateTable<Gwiazda>();
        Db.CreateTable<Konstelacja>();
        Db.CreateTable<LiniaKonstelacji>();
        Db.CreateTable<OpisKultury>();
        Db.CreateTable<MetadaneKatalogGwiazd>();
        Db.CreateTable<ZapisanyWidok>();

        // Import danych i aktualizacja katalogu gwiazd
        string sa = Application.streamingAssetsPath;
        if (Db.Table<Miasto>().Count() == 0)
            ImportMiast(Path.Combine(sa, "cities.csv"));
        AktualizujBaze(); // aktualizacja bazy danych do wymaganej wersji 
        #if UNITY_EDITOR
            TestujMiasta(); // test
#endif
        
        try
        {
            if (CzyWymagaReimportu()){
                Debug.Log("Rozpoczêcie importu katalogu gwiazd.");
                await ImportHyg(Path.Combine(sa, "hyg.csv"), token);
                token.ThrowIfCancellationRequested();
            }
            else
            {
                Debug.Log("Katalog gwiazd jest aktualny.");
            }
        }
        catch(OperationCanceledException){
            AktualizujPostep(PostepWczytywania, "Anulowano import katalogu.");
            Debug.Log("Anulowano import katalogu gwiazd.");
            return;
        }
        catch (Exception ex)
        {
            BladWczytywania = true;
            AktualizujPostep(PostepWczytywania, "B³¹d wczytywania katalogu");
            Debug.LogError("B³¹d importu katalogu gwiazd: " + ex.Message);
            return;
        }

        if (Db.Table<Konstelacja>().Count() == 0)
            ImportStellarium(Path.Combine(sa, "stellarium"));

        Debug.Log("Miasta: " + Db.Table<Miasto>().Count() +
                  ", gwiazdy: " + Db.Table<Gwiazda>().Count() +
                  ", konstelacje: " + Db.Table<Konstelacja>().Count() +
                  ", odcinki: " + Db.Table<LiniaKonstelacji>().Count());

        // Szybki test zapytania: Syriusz ma numer HIP 32349
        var syriusz = Db.Table<Gwiazda>().Where(g => g.Hip == 32349).FirstOrDefault();
        Debug.Log(syriusz != null
            ? "Test: znaleziono Syriusza, jasnoœæ " + syriusz.Mag
            : "Test: nie znaleziono Syriusza (sprawdŸ import HYG)");

        var syriusz2 = Db.Table<Gwiazda>().Where(g => g.Hip == 32349).FirstOrDefault();
        Debug.Log("Syriusz B-V: " + (syriusz2 != null && syriusz2.Ci.HasValue ? syriusz2.Ci.Value.ToString("0.000") : "brak") +
                  ", gwiazd z B-V: " + Db.Table<Gwiazda>().Where(g => g.Ci != null).Count());
        ZakonczWczytywanieKatalogu();
    }

    void OnDestroy()
    {
        if (anulowanieImportu != null)
        {
            anulowanieImportu.Cancel();
            anulowanieImportu.Dispose();
            anulowanieImportu = null;
        }
        if (Db != null)
        {
            Db.Close();
            Db = null;
        }
    }

    private class DaneGeoNames
    {
        public float Lat;
        public float Lon;
        public string Strefa;
        public string KodKraju;
        public long LiczbaLudnosci;
    }

    Dictionary<string, string> WczytajKontynenty()
    {
        var kontynenty = new Dictionary<string, string>();

        string sciezka = Path.Combine(Application.streamingAssetsPath, "countryInfo.txt");

        if (!File.Exists(sciezka))
        {
            Debug.LogError("Brak pliku countryInfo.txt");
            return kontynenty;
        }

        foreach (string linia in File.ReadLines(sciezka))
        {
            if(string.IsNullOrWhiteSpace(linia) || linia.StartsWith("#"))
            {
                continue;
            }

            string[] p = linia.Split('\t'); // podzia³ linii na kolumny oddzielone tabulatorem

            if(p.Length < 9) // rekordy z niewystarczajac¹ liczb¹ kolumn zostan¹ pominiête
            {
                continue;
            }

            kontynenty[p[0]] = p[8]; // przypisanie kontynentu (p[8]) do kodu kraju (p[0])
        }

        Debug.Log("Wczytano kontynenty dla krajów: " + kontynenty.Count);

        return kontynenty;
    }

    string NazwaKontynentu(string kod)
    {
        switch (kod)
        {
            case "AF": return "Afryka";
            case "AS": return "Azja";
            case "NA": return "Ameryka Pó³nocna";
            case "SA": return "Ameryka Po³udniowa";
            case "OC": return "Australia i Oceania";
            case "AN": return "Antarktyda";
            case "EU": return "Europa";
            default: return "";
        }
    }

    Dictionary<int, DaneGeoNames> WczytajDaneGeoNames()
    {
        // Wspó³rzêdne z GeoNames (cities15000.txt), ³¹czone po geonameid
        var daneGeo = new Dictionary<int, DaneGeoNames>();
        // Lista plików zawieraj¹cych dane miast
        string[] pliki = { "cities15000.txt", "cities_supplement.txt" };

        foreach (string plik in pliki)
        {
            string sciezka = Path.Combine(Application.streamingAssetsPath, plik);

            if (!File.Exists(sciezka))
            {
                Debug.LogError("Brak pliku: " + plik);
                continue;
            }
            foreach (string linia in File.ReadLines(sciezka))
            {
                string[] p = linia.Split('\t');
                if (p.Length < 19) continue;
                if (!int.TryParse(p[0], out int id)) continue;
                if (!float.TryParse(p[4], NumberStyles.Float, Inv, out float la)) continue;
                if (!float.TryParse(p[5], NumberStyles.Float, Inv, out float lo)) continue;
                if (!long.TryParse(p[14], out long ludnosc)) continue;
                if (daneGeo.ContainsKey(id)) continue;
                daneGeo[id] = new DaneGeoNames
                {
                    Lat = la,
                    Lon = lo,
                    KodKraju = p[8],
                    LiczbaLudnosci = ludnosc,
                    Strefa = p[17]
                };
            }
        }
        Debug.Log("Wczytano dane GeoNames: " + daneGeo.Count);

        return daneGeo;
    }

    // Test: Sprawdza poprawnoœæ danych Warszawy i Sydney
    void TestujMiasta()
    {
        bool testKompletnosci = WalidujMiasta();

        Debug.Assert(testKompletnosci,
            "Test kompletnoœci danych miast nie powiód³ siê");

        Debug.Log("Test kompletnoœci danych miast: " +
                  (testKompletnosci ? "OK" : "B£¥D"));

        var warszawa = Db.Table<Miasto>()
            .Where(m => m.GeonameId == 756135)
            .FirstOrDefault();

        var sydney = Db.Table<Miasto>()
            .Where(m => m.GeonameId == 2147714)
            .FirstOrDefault();

        bool testWarszawy = warszawa != null && warszawa.Strefa == "Europe/Warsaw" && warszawa.KodKraju == "PL" && warszawa.Kontynent == "Europa";

        bool testSydney = sydney != null && sydney.Strefa == "Australia/Sydney" && sydney.KodKraju == "AU" && sydney.Kontynent == "Australia i Oceania";

        Debug.Assert(testWarszawy, "Test Warszawy nie powiód³ siê");
        Debug.Assert(testSydney, "Test Sydney nie powiód³ siê");

        Debug.Log("Test Warszawy: " + (testWarszawy ? "OK" : "B£¥D"));
        Debug.Log("Test Sydney: " + (testSydney ? "OK" : "B£¥D"));
    }


    // Sprawdzenie kompletnoœci i poprawnoœci danych maist w bazie 
    bool WalidujMiasta()
    {
        var miasta = Db.Table<Miasto>().ToList();

        int brakWspolrzednych = 0;
        int brakStrefy = 0;
        int brakKoduKraju = 0;
        int brakKontynentu = 0;
        int niepoprawnaLudnosc = 0;
        int brakNazwyLubKraju = 0;

        foreach(var m in miasta)
        {
            if(string.IsNullOrWhiteSpace(m.Nazwa) || string.IsNullOrWhiteSpace(m.Kraj))
            {
                brakNazwyLubKraju++;
            }

            if(!m.MaWspolrzedne || float.IsNaN(m.Lat) || float.IsNaN(m.Lon) || m.Lat < -90 || m.Lat > 90 || m.Lon < -180 || m.Lon > 180)
            {
                brakWspolrzednych++;
            }

            if (string.IsNullOrWhiteSpace(m.Strefa))
            {
                brakStrefy++;
            }

            if (string.IsNullOrWhiteSpace(m.KodKraju))
            {
                brakKoduKraju++;
            }

            if (string.IsNullOrWhiteSpace(m.Kontynent))
            {
                brakKontynentu++;
            }

            if(m.LiczbaLudnosci < 0)
            {
                niepoprawnaLudnosc++;
                Debug.LogWarning("Niepoprawna liczba ludnoœci: " + m.Nazwa + ", " + m.Kraj + ", GeonameId: " + m.GeonameId + ", Ludnoœæ: " + m.LiczbaLudnosci);
            }
        }

        // Raport danych
        Debug.Log("Raport walidacji miast:" + "\nLiczba miast: " + miasta.Count + "\nBrak nazwy lub kraju: " + brakNazwyLubKraju + "\nBrak poprawnych wspó³rzêdnych: " + brakWspolrzednych + "\nBrak strefy czasowej: " + brakStrefy + "\nBrak kodu kraju: " + brakKoduKraju + "\nBrak kontynentu: " + brakKontynentu + "\nNiepoprawna liczba ludnoœci: " + niepoprawnaLudnosc);

        // zwraca true, je¿eli qwszystkie wymagane dane s¹ kompletne i spe³niaj¹ warunki walidacji
        return miasta.Count > 0 && brakNazwyLubKraju == 0 && brakWspolrzednych == 0 && brakStrefy == 0 && brakKoduKraju == 0 && brakKontynentu == 0 && niepoprawnaLudnosc == 0;
    }

    // Uzupe³nia nowe pola istniej¹cych miast bez zmiany ich identyfikatorów
    void MigracjaMiast()
    {
        var daneGeo = WczytajDaneGeoNames();
        var kontynenty = WczytajKontynenty();

        if(daneGeo.Count == 0 || kontynenty.Count == 0)
        {
            throw new InvalidOperationException("Brak danych wymaganych do migracji miast");
        }

        var miasta = Db.Table<Miasto>().ToList();

        int zaktualizowane = 0;
        int brakDanych = 0;

        // Aktualizacja rekordów
        foreach (var m in miasta)
            {
            if (daneGeo.TryGetValue(m.GeonameId, out DaneGeoNames d))
            {
                // Aktualizacja wspó³rzêdnych geograficznych 
                m.MaWspolrzedne = true;
                m.Lat = d.Lat;
                m.Lon = d.Lon;
                // Uzupe³nienie nowych pól
                m.Strefa = d.Strefa;
                m.KodKraju = d.KodKraju;
                m.LiczbaLudnosci = d.LiczbaLudnosci;

                if (kontynenty.TryGetValue(d.KodKraju, out string kodKontynentu))
                {
                    m.Kontynent = NazwaKontynentu(kodKontynentu);
                }

                // Aktualizacja istniej¹cego rekordu 
                Db.Update(m);
                zaktualizowane++;
            }
            else
            {
                brakDanych++;

                Debug.LogWarning("Brak danych GeoNames dla miasta: " + m.Nazwa + ", " + m.Kraj + ", GeonameId: " + m.GeonameId);
            }
        }

        Debug.Log("Migracja miast: zaktualizowano " + zaktualizowane + ", brak dopasowania: " + brakDanych);
    }

    // ---------- Import ----------
    void ImportMiast(string sciezka)
    {
        var kontynenty = WczytajKontynenty();
        var daneGeo = WczytajDaneGeoNames();

        var lista = new List<Miasto>();
        int zWspolrzednymi = 0;
        foreach (var w in CzytajCsv(sciezka))
        {
            string nazwa = Pierwsze(w, "name", "city");
            if (string.IsNullOrEmpty(nazwa)) continue;

            int.TryParse(Pierwsze(w, "geonameid"), out int gid);

            var m = new Miasto
            {
                GeonameId = gid,
                Nazwa = nazwa,
                Kraj = Pierwsze(w, "country") ?? "",
                Region = Pierwsze(w, "subcountry") ?? ""
            };

            if (gid > 0 && daneGeo.TryGetValue(gid, out DaneGeoNames d))
            {
                m.MaWspolrzedne = true;
                m.Lat = d.Lat;
                m.Lon = d.Lon;
                m.Strefa = d.Strefa;
                m.KodKraju = d.KodKraju;
                m.LiczbaLudnosci = d.LiczbaLudnosci;
                if(kontynenty.TryGetValue(d.KodKraju, out string kodKontynentu))
                {
                    m.Kontynent = NazwaKontynentu(kodKontynentu);
                }
                zWspolrzednymi++;
            }
            lista.Add(m);
        }

        Db.InsertAll(lista);
        Debug.Log("Zaimportowano miasta: " + lista.Count + " (ze wspó³rzêdnymi: " + zWspolrzednymi + ")");
    }

    // Zwraca poprawn¹ skoñczon¹ liczbê lub null
    float? LiczbaLubNull(string tekst)
    {
        if (float.TryParse(tekst, NumberStyles.Float, Inv, out float v) && !float.IsNaN(v) && !float.IsInfinity(v))
        {
            return v;
        }
        return null;
    }

    List<Gwiazda> PrzygotujKatalogGwiazd(string sciezka, float limitMag, CancellationToken token, IProgress<float> postep)
    {
        var lista = new List<Gwiazda>();
        int niepoprawnaJasnosc = 0;
        int pozaLimitem = 0;
        int niepoprawneWspolrzedne = 0;
        int duplikatyHip = 0;
        int brakHip = 0;
        int niepoprawnyHip = 0;
        var wykorzystaneHip = new HashSet<int>();
        int brakOdleglosci = 0;
        int brakJasnosciAbsolutnej = 0;
        int brakWskaznikaBarwy = 0;

        foreach (var w in CzytajCsv(sciezka, postep))
        {
            // Przerwanie importu w przypadku anulowania operacji
            token.ThrowIfCancellationRequested();
            // Walidacja jasnoœci obserwowanej 
            if (!float.TryParse(Pierwsze(w, "mag"), NumberStyles.Float, Inv, out float mag) || float.IsNaN(mag) || float.IsInfinity(mag) || mag <= -20f)
            {
                niepoprawnaJasnosc++;
                continue;
            } 
            // Pominiêcie gwiazd ciemniejszych ni¿ ustalony limit
            if(mag > limitMag)
            {
                pozaLimitem++;
                continue;
            }

            // Walidacja wspó³rzêdnych astronomicznych
            if (!float.TryParse(Pierwsze(w, "ra"), NumberStyles.Float, Inv, out float ra)
                || !float.TryParse(Pierwsze(w, "dec"), NumberStyles.Float, Inv, out float dec)
                || float.IsNaN(ra)
                || float.IsInfinity(ra)
                || float.IsNaN(dec)
                || float.IsInfinity(dec)
                || ra < 0f
                || ra >= 24f
                || dec < -90f
                || dec > 90f)
            {
                niepoprawneWspolrzedne++;
                continue;
            }
            float.TryParse(Pierwsze(w, "x"), NumberStyles.Float, Inv, out float x);
            float.TryParse(Pierwsze(w, "y"), NumberStyles.Float, Inv, out float y);
            float.TryParse(Pierwsze(w, "z"), NumberStyles.Float, Inv, out float z);
            // Walidacja identyfikatora HIP 
            string tekstHip = Pierwsze(w, "hip");
            int hip = 0;
            if (!string.IsNullOrWhiteSpace(tekstHip))
            {
                if(!int.TryParse(tekstHip, out hip) || hip < 0)
                {
                    niepoprawnyHip++;
                    continue;
                }
            }

            // Wykrywanie powtarzaj¹cych siê identyfikatorów HIP
            if(hip > 0)
            {
                if (!wykorzystaneHip.Add(hip))
                {
                    duplikatyHip++;
                    continue;
                }
            }
            else
            {
                brakHip++;
            }

            // Odczyt i walidacja pól opcjonalnych
            float? ci = LiczbaLubNull(Pierwsze(w, "ci"));
            float? dist = LiczbaLubNull(Pierwsze(w, "dist"));
            float? absmag = LiczbaLubNull(Pierwsze(w, "absmag"));

           // Walidacja odleg³oœci i uwzglêdnienie braku paralaksy w HYG 
           if(!dist.HasValue || dist.Value <= 0f || dist.Value >= 99999f)
            {
                dist = null;
                absmag = null;
            }

            // Statystyki dostepnoœci pól opcjonalnych 
            if (!dist.HasValue)
                brakOdleglosci++;
            if (!absmag.HasValue)
                brakJasnosciAbsolutnej++;
            if (!ci.HasValue)
                brakWskaznikaBarwy++;

            lista.Add(new Gwiazda
            {
                Hip = hip,
                Nazwa = Pierwsze(w, "proper") ?? "",
                Bf = Pierwsze(w, "bf") ?? "",
                Con = Pierwsze(w, "con") ?? "",
                Spect = Pierwsze(w, "spect") ?? "",
                Ra = ra,
                Dec = dec,
                Mag = mag,
                AbsMag = absmag,
                Dist = dist,
                Ci = ci,
                X = x,
                Y = y,
                Z = z
            });
        }

        // Zabezpieczenie przed zast¹pieniem katalogu pust¹ list¹ 
        if(lista.Count == 0)
        {
            throw new InvalidOperationException("Import katalogu gwiazd nie zwróci³ ¿adnych rekordów.");
        }

        Debug.Log("Raport walidacji gwiazd:"
            + "\nRekordy przygotowane do importu: " + lista.Count
            + "\nNiepoprawna jasnoœæ: " + niepoprawnaJasnosc
            + "\nGwiazdy poza limitem: " + pozaLimitem
            + "\nNiepoprawne wspó³rzêdne: " + niepoprawneWspolrzedne
            + "\nNiepoprawne identyfikatory HIP: " + niepoprawnyHip
            + "\nDuplikaty HIP: " + duplikatyHip
            + "\nZaimportowane gwiazdy bez HIP: " + brakHip
            + "\nGwiazdy bez odleg³oœci: " + brakOdleglosci
            + "\nGwiazdy bez jasnoœci absolutnej: " + brakJasnosciAbsolutnej
            + "\nGwiazdy bez wskaŸnika barwy: " + brakWskaznikaBarwy
            + "\n£¹cznie pominiête rekordy: " + (niepoprawnaJasnosc + pozaLimitem + niepoprawneWspolrzedne + niepoprawnyHip + duplikatyHip));

        return lista;
    }

    // Zapis zwalidowanego katalogu gwiazd do bazy danych 
    void ZapiszKatalogGwiazd(List<Gwiazda> lista, float limitMag)
    {
        Db.RunInTransaction(() =>
        {
            Db.DeleteAll<Gwiazda>();
            Db.InsertAll(lista, runInTransaction: false);

            Db.InsertOrReplace(new MetadaneKatalogGwiazd
            {
                Id = 1,
                WersjaSchematu = WersjaSchematuKatalogu,
                LimitMag = limitMag,
                LiczbaRekordow = lista.Count
            });
        });

        Debug.Log("Zaimportowano gwiazdy: " + lista.Count);
        Debug.Log("Zaktualizowano metadane katalogu gwiazd.");
    }

    // Asynchroniczne przygotowanie i zapis katalogu gwiazd
    async Task ImportHyg(string sciezka, CancellationToken token)
    {
        float limitMag = maksJasnosc;
        AktualizujPostep(0.05f, "Odczyt i walidacja katalogu");

        // Przekazywanie postêpu do g³ównego w¹tku Unity 
        IProgress<float> postep = new Progress<float>(wartosc =>
        {
            if (token.IsCancellationRequested || BladWczytywania || KatalogGotowy || PostepWczytywania >= 0.85f)
            {
                return;
            }

            float aktualnyPostep = 0.05f + Mathf.Clamp01(wartosc) * 0.8f;

            AktualizujPostep(Mathf.Max(PostepWczytywania, aktualnyPostep), "Odczyt i walidacja katalogu");
        });

        // Odczyt i walidacja danych w osobnym w¹tku
        var lista = await Task.Run(() => PrzygotujKatalogGwiazd(sciezka, limitMag, token, postep), token);

        token.ThrowIfCancellationRequested();
        AktualizujPostep(0.85f, "Zapis katalogu do bazy danych");

        // Umo¿liwienie odœwie¿enia interfejsu
        await Awaitable.NextFrameAsync(token);

        token.ThrowIfCancellationRequested();

        // Zapis danych w g³ownym watku Unity 
        ZapiszKatalogGwiazd(lista, limitMag);

        AktualizujPostep(0.95f, "Finalizacja wczytywania");

        // Umo¿liwienie odœwie¿enia interfejsu
        await Awaitable.NextFrameAsync(token);

        token.ThrowIfCancellationRequested();
    }

    void ImportStellarium(string folder)
    {
        Db.InsertOrReplace(new OpisKultury
        {
            Nazwa = "western",
            Tekst = File.ReadAllText(Path.Combine(folder, "description.md"))
        });

        JObject root = JObject.Parse(File.ReadAllText(Path.Combine(folder, "index.json")));
        JArray tab = root["constellations"] as JArray;
        if (tab == null)
        {
            Debug.LogWarning("index.json: brak tablicy 'constellations'");
            return;
        }

        var kons = new List<Konstelacja>();
        var odcinki = new List<LiniaKonstelacji>();

        foreach (JToken c in tab)
        {
            string id = (string)c["id"];
            string nazwa = c["common_name"] != null ? (string)c["common_name"]["english"] : null;

            kons.Add(new Konstelacja { Id = id, Skrot = (string)c["iau"], Nazwa = nazwa });

            JArray linie = c["lines"] as JArray;
            if (linie == null) continue;

            foreach (JToken polilinia in linie)
            {
                // Polilinia [a, b, c] -> odcinki a-b i b-c
                var hipy = new List<int>();
                foreach (JToken p in polilinia)
                    if (int.TryParse(p.ToString(), out int h)) hipy.Add(h);

                for (int i = 0; i < hipy.Count - 1; i++)
                    odcinki.Add(new LiniaKonstelacji
                    {
                        KonstelacjaId = id,
                        HipA = hipy[i],
                        HipB = hipy[i + 1]
                    });
            }
        }

        Db.InsertAll(kons);
        Db.InsertAll(odcinki);
    }

    // ---------- Pomocnicze (CSV) ----------

    // Zwraca pierwsz¹ niepust¹ wartoœæ spoœród podanych nazw kolumn
    string Pierwsze(Dictionary<string, string> w, params string[] klucze)
    {
        foreach (string k in klucze)
            if (w.TryGetValue(k, out string v) && !string.IsNullOrEmpty(v)) return v;
        return null;
    }

    // Czyta CSV strumieniowo; wiersz = s³ownik (nag³ówek -> wartoœæ), bez rozró¿niania wielkoœci liter
    IEnumerable<Dictionary<string, string>> CzytajCsv(string sciezka, IProgress<float> postep = null)
    {
        using (var sr = new StreamReader(sciezka))
        {
            long rozmiarPliku = sr.BaseStream.Length;
            int liczbaWierszy = 0;
            string[] naglowki = ParsujLinie(sr.ReadLine());
            string linia;
            while ((linia = sr.ReadLine()) != null)
            {
                liczbaWierszy++;
                // Raportowanie postêpu co 500 wierszy
                if (postep != null && rozmiarPliku > 0 && liczbaWierszy % 500 == 0)
                {
                    float wartosc = (float)sr.BaseStream.Position / rozmiarPliku;
                    postep.Report(wartosc);
                }
                if (string.IsNullOrWhiteSpace(linia)) continue;
                string[] pola = ParsujLinie(linia);
                var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < naglowki.Length && i < pola.Length; i++)
                    d[naglowki[i].Trim()] = pola[i];
                yield return d;
            }
            postep?.Report(1f);
        }
    }

    // Parser linii CSV z obs³ug¹ cudzys³owów (np. "Warszawa, Polska")
    string[] ParsujLinie(string linia)
    {
        var wynik = new List<string>();
        var sb = new StringBuilder();
        bool wCudzyslowie = false;
        foreach (char c in linia)
        {
            if (c == '"') wCudzyslowie = !wCudzyslowie;
            else if (c == ',' && !wCudzyslowie) { wynik.Add(sb.ToString()); sb.Clear(); }
            else sb.Append(c);
        }
        wynik.Add(sb.ToString());
        return wynik.ToArray();
    }
}