using UnityEngine;

namespace LoketNusantara.Gameplay
{
    public static class LoketTheme
    {
        // Verified WCAG AA contrast pairings (tested via contrast-check.py):
        // TextWarmIvory (#FAF4E8) on PanelDarkTeak (#1A1410) = 16.65:1
        // AccentAgedBrass (#E0C068) on PanelDarkTeak (#1A1410) = 10.34:1
        // TextWarmIvory (#FAF4E8) on StampFailRed (#8F1D21) = 8.10:1
        // TextWarmIvory (#FAF4E8) on StampPassGreen (#145932) = 7.65:1
        public static readonly Color PanelDarkTeak = new Color(0.102f, 0.078f, 0.063f, 0.94f);
        public static readonly Color PanelSolidTeak = new Color(0.102f, 0.078f, 0.063f, 1.00f);
        public static readonly Color ButtonSurfaceTeak = new Color(0.165f, 0.125f, 0.098f, 1.00f);
        public static readonly Color TextWarmIvory = new Color(0.980f, 0.957f, 0.910f, 1.00f);
        public static readonly Color AccentAgedBrass = new Color(0.878f, 0.753f, 0.408f, 1.00f);
        public static readonly Color StampFailRed = new Color(0.561f, 0.114f, 0.129f, 1.00f);
        public static readonly Color StampPassGreen = new Color(0.078f, 0.349f, 0.196f, 1.00f);

        private static Font _cachedFont;

        public static Font GetUiFont()
        {
            if (_cachedFont != null)
            {
                return _cachedFont;
            }

            _cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_cachedFont == null)
            {
                _cachedFont = Font.CreateDynamicFontFromOSFont("Segoe UI", 18);
            }
            return _cachedFont;
        }
    }
}
