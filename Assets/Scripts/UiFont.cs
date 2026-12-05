using UnityEngine;

// One font for the whole UI, loaded by file name.
// Put the font file (e.g. Realika.ttf) in Assets/Resources/Fonts/ (or directly in Assets/Resources/).
// If it is not found, the built-in Unity font is used.
public static class UiFont
{
    public const string FontName = "Realika";   // file name without extension

    static Font cached;

    public static Font Get()
    {
        if (cached == null)
        {
            cached = Resources.Load<Font>("Fonts/" + FontName);
            if (cached == null) cached = Resources.Load<Font>(FontName);
            if (cached == null)
            {
                Debug.LogWarning("UiFont: nie znaleziono czcionki '" + FontName + "' w Resources, uzywam domyslnej");
                cached = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
        }
        return cached;
    }
}
