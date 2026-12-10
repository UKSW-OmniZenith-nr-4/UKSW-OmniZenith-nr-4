using UnityEngine;
using UnityEngine.InputSystem;

public class ZamykanieAplikacji : MonoBehaviour
{
    [SerializeField] private GameObject panelPotwierdzenia;
    public static bool CzyOtwarte { get; private set; }

    private void Start()
    {
        AnulujZamykanie();
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            if (CzyOtwarte)
                AnulujZamykanie();
            else
                PokazPotwierdzenie();
    }

    public void PokazPotwierdzenie()
    {
        CzyOtwarte = true;
        panelPotwierdzenia.SetActive(true);
    }

    public void AnulujZamykanie()
    {
        CzyOtwarte = false;
        panelPotwierdzenia.SetActive(false);
    }

    private void OnDisable()
    {
        CzyOtwarte = false;
    }

    public void ZamknijAplikacje()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}