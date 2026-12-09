using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Globalization;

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
            await UstawLokalizacje("Warsaw", 52.229770660400391, 21.01177978515625);

            await PobierzPozycjeObiektu("Sun");

            await UstawLokalizacje("Sydney", -33.867851257324219, 151.20732116699219);

            await PobierzPozycjeObiektu("Sun");

            await UstawLokalizacje("Quito", -0.22984999418258667, -78.524948120117188);

            await PobierzPozycjeObiektu("Sun");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Błąd: {ex.Message}");
            Environment.ExitCode = 1;
        }
    }

    private static async Task PobierzPozycjeObiektu(string nazwa)
    {
        string adres = $"api/objects/info?name={Uri.EscapeDataString(nazwa)}&format=json";

        string odpowiedz = await klient.GetStringAsync(adres);

        using JsonDocument dokument = JsonDocument.Parse(odpowiedz);

        JsonElement dane = dokument.RootElement;

        if (!dane.GetProperty("found").GetBoolean())
        {
            throw new Exception($"Nie znaleziono obiektu: {nazwa}");
        }

        double wysokosc = dane
            .GetProperty("altitude-geometric").GetDouble();

        double azymut = dane
            .GetProperty("azimuth-geometric").GetDouble();

        Console.WriteLine($"Obiekt: {nazwa}");
        Console.WriteLine($"Wysokość: {wysokosc:F6}°");
        Console.WriteLine($"Azymut: {azymut:F6}°");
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
}