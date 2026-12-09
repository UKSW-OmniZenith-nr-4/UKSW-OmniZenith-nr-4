using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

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
            await PobierzPozycjeObiektu("Sun");
            await PobierzPozycjeObiektu("Moon");
            await PobierzPozycjeObiektu("Mars");
            await PobierzPozycjeObiektu("Sirius");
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
}