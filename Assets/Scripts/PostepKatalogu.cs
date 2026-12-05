using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PostepKatalogu : MonoBehaviour
{
    [SerializeField] private DbManager dbManager;
    [SerializeField] private GameObject panel;
    [SerializeField] private Slider pasekPostepu;
    [SerializeField] private TMP_Text tekstPostepu;
    [SerializeField] private TMP_Text tekstEtapu;

    void Start()
    {
        if(dbManager == null)
        {
            dbManager = FindAnyObjectByType<DbManager>();
        }
        if(dbManager == null || panel == null || pasekPostepu == null || tekstPostepu == null || tekstEtapu == null)
        {
            Debug.LogError("PostepKatalogu: brak wymaganych komponentów.");
            enabled = false;
            return;
        }

        pasekPostepu.minValue = 0f;
        pasekPostepu.maxValue = 1f;
        pasekPostepu.interactable = false;

        OdswiezPostep();
    }

    void Update()
    {
        OdswiezPostep();
    }

    // Aktualizuje wskaźnik postępu na podstawie danych z DbManagera
    void OdswiezPostep()
    {
        if (dbManager == null)
            return;

        // Ukrycie panelu po zakończeniu wczytywania
        if (dbManager.KatalogGotowy)
        {
            panel.SetActive(false);
            enabled = false;
            return;
        }
        panel.SetActive(true);

        // Aktualizacja paska i wartości procentowej
        pasekPostepu.value = dbManager.PostepWczytywania;

        tekstPostepu.text =
            $"{dbManager.PostepWczytywania:P0}";

        tekstEtapu.text = dbManager.EtapWczytywania;

        // Informacja o ewentualnym błędzie importu
        if (dbManager.BladWczytywania)
        {
            tekstEtapu.text = "Błąd wczytywania katalogu gwiazd";
        }
    }
}