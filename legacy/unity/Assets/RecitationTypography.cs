using UnityEngine;

// Bundled display typeface; small functional text can retain the UI Gothic.
public static class RecitationTypography
{
    private static Font display;
    public static Font Display
    {
        get
        {
            if (display == null) display = Resources.Load<Font>("Fonts/KaiseiTokumin-Bold");
            return display;
        }
    }
    // The bundled face is already Bold; do not apply a synthetic bold outline.
    public static bool IsDisplay(Font font) => font != null && font == Display;
}
