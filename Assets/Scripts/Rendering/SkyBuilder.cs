using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[RequireComponent(typeof(StarField))]
public class SkyBuilder : MonoBehaviour
{
    public string miasto = "Warsaw";
    public double latitude = 52.23;
    public double longitude = 21.01;
    private DbManager dbManager;
    public DateTime? CzasObserwacjiUtc { get; private set; }

    [Header("Automatyczne od�wie�anie nieba")]
    [Min(1f)] // minimalna warto�� ustawiana w Inspektorze to 1s
    public float interwalOdswiezania = 10f; // co ile sekund bedzie przeliczane niebo
    private float czasDoOdswiezania; // czas pozosta�y do kolejnego przeliczenia nieba

    void Awake()
    {
        GetComponent<StarField>().useRandomTest = false;
        Wspolrzedne.Wczytaj();
    }

    void Start()
    {
        dbManager = FindAnyObjectByType<DbManager>();
        if (dbManager == null)
        {
            Debug.LogError("SkyBuilder: brak DbManager w scenie.");
            return;
        }

        // Oczekiwanie na gotowo�� katalogu gwiazd 
        if (dbManager.KatalogGotowy)
        {
            PrzeliczNiebo();
        }
        else
        {
            dbManager.KatalogWczytany += PrzeliczNiebo;
        }
        
    }

    void Update()
    {
        if (dbManager == null || dbManager.Db == null || !dbManager.KatalogGotowy)
        {
            return;
        }
        czasDoOdswiezania -= Time.unscaledDeltaTime;
        if(czasDoOdswiezania <= 0f)
        {
            PrzeliczNiebo();
        }
    }

    void OnEnable()
    {
        Wspolrzedne.Zmienione += PrzeliczNiebo;
        ObservationTime.Zmienione += PrzeliczNiebo;
    }

    void OnDisable()
    {
        Wspolrzedne.Zmienione -= PrzeliczNiebo;
        ObservationTime.Zmienione -= PrzeliczNiebo;
    }


    void OnDestroy()
    {
        if(dbManager != null)
        {
            dbManager.KatalogWczytany -= PrzeliczNiebo;
        }
    }

    public void PrzeliczNiebo()
    {
        PrzeliczNiebo(ObservationTime.Utc);
    }

    public void PrzeliczNiebo(DateTime now)
    {
        var dbm = FindAnyObjectByType<DbManager>();
        if (dbm == null || dbm.Db == null)
        {
            Debug.LogError("SkyBuilder: brak DbManager w scenie");
            return;
        }
        // Nie przeliczamy nieba przed zako�czeniem wczytywania katalogu 
        if (!dbm.KatalogGotowy)
        {
            return;
        }

        czasDoOdswiezania = Mathf.Max(1f, interwalOdswiezania);

        if (Wspolrzedne.Ustawione)
        {
            miasto = Wspolrzedne.Nazwa;
            latitude = Wspolrzedne.Szerokosc;
            longitude = Wspolrzedne.Dlugosc;
        }
        else
        {
            string nazwaMiasta = miasto;
            var m = dbm.Db.Table<Miasto>()
                .Where(x => x.Nazwa == nazwaMiasta && x.MaWspolrzedne)
                .FirstOrDefault();
            if (m != null)
            {
                latitude = m.Lat;
                longitude = m.Lon;
            }
        }

        Debug.Log($"SkyBuilder: {miasto} lat={latitude} lon={longitude}");

            float maks = dbm.maksJasnosc;
        var gwiazdy = dbm.Db.Table<Gwiazda>()
            .Where(g => g.Mag <= maks && g.Mag > -20f)
            .ToList();

        var widoczne = new List<StarVisual>(gwiazdy.Count);

        foreach (var g in gwiazdy)
        {
            PozycjeObiektow.ObliczPozycjeGwiazdy(g, now, latitude, longitude, out double alt, out double az);
            //if (g.Nazwa == "Sirius" || g.Nazwa == "Betelgeuse" || g.Nazwa == "Rigel" || g.Nazwa == "Vega" || g.Nazwa == "Capella") //DO SPRAWDZENIA <1 C
            //    Debug.Log($"{g.Nazwa}: alt={alt:F2} az={az:F2}");
            if (alt < 0) continue;

            double a = alt * Math.PI / 180.0, z = az * Math.PI / 180.0;
            widoczne.Add(new StarVisual
            {
                Direction = new Vector3(
                    (float)(Math.Cos(a) * Math.Sin(z)),
                    (float)Math.Sin(a),
                    (float)(Math.Cos(a) * Math.Cos(z))),
                Magnitude = g.Mag,
                BV = g.Ci ?? 0.6f
            });
        }
        SolarSystemObjects.AddBodies(widoczne, now, latitude, longitude);
        PozycjeObiektow.ObliczPozycjeSlonca(now, latitude, longitude, out double wysokoscSlonca, out double azymutSlonca);
        DaySky.UstawSlonce(wysokoscSlonca, azymutSlonca);
        Debug.Log($"SkyBuilder: gwiazd w bazie {gwiazdy.Count}, nad horyzontem {widoczne.Count}");
        GetComponent<StarField>().Build(widoczne.ToArray());
        var cl = FindFirstObjectByType<ConstellationLines>();
        if (cl != null) cl.Build(dbm, latitude, longitude, now);
        CzasObserwacjiUtc = now;
    }
}
