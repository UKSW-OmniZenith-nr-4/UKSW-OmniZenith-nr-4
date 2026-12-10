using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

class Program
{
    private static readonly HttpClient klient = new HttpClient
    {
        BaseAddress = new Uri("http://localhost:8090/")
    };

    static async Task Main()
    {
        try
        {
            var miasta = new[]
            {
                (GeonameId: 756135, Nazwa: "Warsaw", Lat: 52.229770660400391, Lon: 21.01177978515625),

                (GeonameId: 2147714, Nazwa: "Sydney", Lat: -33.867851257324219, Lon: 151.20732116699219),

                (GeonameId: 3652462, Nazwa: "Quito", Lat: -0.22984999418258667, Lon: -78.524948120117188)
            };

            var daty = new[]
            {
                new DateTime(2026, 1, 15, 6, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 6, 15, 12, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 12, 15, 18, 0, 0, DateTimeKind.Utc)
            };

            var obiekty = new[]
            {
                // Słońce i Księżyc
                "Sun",
                "Moon",
                // Planety
                "Mercury",
                "Venus",
                "Mars",
                "Jupiter",
                "Saturn",
                // Jasne gwiazdy
                "Sirius",
                "Betelgeuse",
                "Rigel",
                "Vega",
                "Capella"
            };

            var rekordyCsv = new List<string>
            {
                "GeonameId,Miasto,Lat,Lon,UTC,Obiekt,Alt,Az"
            };

            int licznik = 0;
            int oczekiwanaLiczbaRekordow = miasta.Length * daty.Length * obiekty.Length;

            foreach (var miasto in miasta)
            {
                await UstawLokalizacje(miasto.Nazwa, miasto.Lat, miasto.Lon);

                foreach (var data in daty)
                {
                    await UstawCzas(data);
                    foreach (var obiekt in obiekty)
                    {
                        var pozycja = await PobierzPozycjeObiektu(obiekt);
                        string rekord = string.Join(",",
                            miasto.GeonameId.ToString(CultureInfo.InvariantCulture),
                            miasto.Nazwa,
                            miasto.Lat.ToString("R", CultureInfo.InvariantCulture),
                            miasto.Lon.ToString("R", CultureInfo.InvariantCulture),
                            data.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture),
                            obiekt,
                            pozycja.Wysokosc.ToString("F6", CultureInfo.InvariantCulture),
                            pozycja.Azymut.ToString("F6", CultureInfo.InvariantCulture)
                        );
                        rekordyCsv.Add(rekord);
                        licznik++;
                        Console.WriteLine($"Postęp: {licznik}/{oczekiwanaLiczbaRekordow}");
                    }
                }
            }
            if (licznik != oczekiwanaLiczbaRekordow)
            {
                throw new Exception("Nie pobrano wszystkich pozycji referencyjnych.");
            }

            if (rekordyCsv.Count != oczekiwanaLiczbaRekordow + 1)
            {
                throw new Exception("Niepoprawna liczba rekordów w pliku CSV.");
            }

            ZapiszCsv(rekordyCsv);

            Console.WriteLine("\nPodsumowanie: ");
            Console.WriteLine($"Liczba miast: {miasta.Length}");
            Console.WriteLine($"Liczba dat: {daty.Length}");
            Console.WriteLine($"Liczba obiektów: {obiekty.Length}");
            Console.WriteLine($"Liczba rekordów: {licznik}");
            Console.WriteLine("Pobieranie danych zakończone pomyślnie.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Błąd: {ex.Message}");
            Environment.ExitCode = 1;
        }
    }

    private static double ObliczDzienJulianski(DateTime utc)
    {
        DateTime epokaUnix = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        return 2440587.5 + (utc - epokaUnix).TotalDays;
    }

    private static async Task UstawCzas(DateTime utc)
    {
        if (utc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Czas musi być podany w UTC.");
        }

        double jd = ObliczDzienJulianski(utc);

        // Ustawienie daty przy działającej symulacji
        using var parametry = new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                { "time", jd.ToString("R", CultureInfo.InvariantCulture) },
                { "timerate", (1.0 / 86400.0).ToString("R", CultureInfo.InvariantCulture) }
            });

        using var odpowiedz = await klient.PostAsync("api/main/time", parametry);

        odpowiedz.EnsureSuccessStatusCode();

        await Task.Delay(1000);

        // Zatrzymanie czasu i ponowne ustawienie dokładnej daty
        using var parametryStop = new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                { "timerate", "0" },
                { "time", jd.ToString("R", CultureInfo.InvariantCulture) }
            });

        using var odpowiedzStop = await klient.PostAsync("api/main/time", parametryStop);

        odpowiedzStop.EnsureSuccessStatusCode();

        await Task.Delay(1000);

        string status = await klient.GetStringAsync("api/main/status");

        using JsonDocument dokument = JsonDocument.Parse(status);

        JsonElement czas = dokument.RootElement.GetProperty("time");

        double aktualnyJd = czas.GetProperty("jday").GetDouble();
        double predkoscCzasu = czas.GetProperty("timerate").GetDouble();

        double roznicaSekund = Math.Abs(aktualnyJd - jd) * 86400.0;

        if (roznicaSekund > 0.1 || predkoscCzasu != 0)
        {
            throw new Exception("Nie udało się poprawnie ustawić lub zatrzymać czasu.");
        }

        Console.WriteLine($"\nCzas UTC: {utc:yyyy-MM-dd HH:mm:ss}");
        Console.WriteLine($"Dzień juliański: {aktualnyJd:F6}");
        Console.WriteLine("Upływ czasu: zatrzymany");
    }

    private static async Task<(double Wysokosc, double Azymut)>PobierzPozycjeObiektu(string nazwa)
    {
        string adres = $"api/objects/info?name={Uri.EscapeDataString(nazwa)}&format=json";

        // Pierwszy odczyt
        string pierwszaOdpowiedz = await klient.GetStringAsync(adres);

        await Task.Delay(500);

        // Drugi odczyt
        string drugaOdpowiedz = await klient.GetStringAsync(adres);

        // Porównanie odpowiedzi
        using JsonDocument pierwszyDokument = JsonDocument.Parse(pierwszaOdpowiedz);

        using JsonDocument drugiDokument = JsonDocument.Parse(drugaOdpowiedz);

        JsonElement pierwszeDane = pierwszyDokument.RootElement;
        JsonElement drugieDane = drugiDokument.RootElement;

        if (!pierwszeDane.GetProperty("found").GetBoolean() || !drugieDane.GetProperty("found").GetBoolean())
        {
            throw new Exception($"Nie znaleziono obiektu: {nazwa}");
        }

        double pierwszaWysokosc = pierwszeDane
            .GetProperty("altitude-geometric").GetDouble();

        double pierwszyAzymut = pierwszeDane
            .GetProperty("azimuth-geometric").GetDouble();

        double wysokosc = drugieDane
            .GetProperty("altitude-geometric").GetDouble();

        double azymut = drugieDane
            .GetProperty("azimuth-geometric").GetDouble();

        if (!double.IsFinite(pierwszaWysokosc) || !double.IsFinite(pierwszyAzymut) || !double.IsFinite(wysokosc) || !double.IsFinite(azymut) || wysokosc < -90.0 || wysokosc > 90.0 || azymut < 0.0 || azymut >= 360.0)
        {
            throw new Exception($"Niepoprawne współrzędne obiektu: {nazwa}");
        }

        double roznicaWysokosci = Math.Abs(pierwszaWysokosc - wysokosc);

        double roznicaAzymutu = Math.Abs(pierwszyAzymut - azymut) % 360.0;

        roznicaAzymutu = Math.Min(roznicaAzymutu, 360.0 - roznicaAzymutu);

        const double tolerancja = 0.001;

        if (roznicaWysokosci > tolerancja || roznicaAzymutu > tolerancja)
        {
            throw new Exception($"Niestabilne dane pozycji obiektu: {nazwa}");
        }

        Console.WriteLine($"Obiekt: {nazwa}");
        Console.WriteLine($"Wysokość: {wysokosc:F6}°");
        Console.WriteLine($"Azymut: {azymut:F6}°");
        return (wysokosc, azymut);
    }

    private static async Task UstawLokalizacje(string nazwa, double lat, double lon)
    {
        using var parametry = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            { "name", nazwa },
            { "latitude", lat.ToString("R", CultureInfo.InvariantCulture) },
            { "longitude", lon.ToString("R", CultureInfo.InvariantCulture) },
            { "altitude", "0" },
            { "planet", "Earth" }
        });

        using var odpowiedz = await klient.PostAsync("api/location/setlocationfields", parametry);

        odpowiedz.EnsureSuccessStatusCode();

        // Oczekiwanie na aktualizację lokalizacji
        await Task.Delay(1000);

        string status = await klient.GetStringAsync("api/main/status");

        using JsonDocument dokument = JsonDocument.Parse(status);

        JsonElement lokalizacja = dokument.RootElement
            .GetProperty("location");

        double aktualnaLat = lokalizacja
            .GetProperty("latitude").GetDouble();

        double aktualnaLon = lokalizacja
            .GetProperty("longitude").GetDouble();

        if (Math.Abs(aktualnaLat - lat) > 0.0001 || Math.Abs(aktualnaLon - lon) > 0.0001)
        {
            throw new Exception($"Nie udało się ustawić lokalizacji: {nazwa}");
        }

        Console.WriteLine($"\nLokalizacja: {nazwa}");
        Console.WriteLine($"Szerokość: {aktualnaLat:F6}°");
        Console.WriteLine($"Długość: {aktualnaLon:F6}°");
    }

    private static void ZapiszCsv(List<string> rekordy)
    {
        string katalogProjektu = Directory.GetCurrentDirectory();

        string katalogAssets = Path.Combine(katalogProjektu, "Assets");

        if (!Directory.Exists(katalogAssets))
        {
            throw new Exception("Generator należy uruchomić z głównego katalogu projektu Unity.");
        }

        string katalogDocelowy = Path.Combine(katalogAssets, "StreamingAssets");

        Directory.CreateDirectory(katalogDocelowy);

        string sciezka = Path.Combine(katalogDocelowy, "DaneReferencyjne.csv");

        string sciezkaTymczasowa = sciezka + ".tmp";

        try
        {
            File.WriteAllLines(sciezkaTymczasowa, rekordy, new UTF8Encoding(false));

            File.Move(sciezkaTymczasowa, sciezka, true);
        }
        finally
        {
            if (File.Exists(sciezkaTymczasowa))
            {
                File.Delete(sciezkaTymczasowa);
            }
        }

        Console.WriteLine($"\nZapisano plik CSV: {sciezka}");
        Console.WriteLine($"Liczba zapisanych rekordów: {rekordy.Count - 1}");
    }
}