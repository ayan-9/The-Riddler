using UnityEngine;

namespace Riddler.Util
{
    /// <summary>
    /// Fonts for the legacy UGUI Text component. Windows system fonts are used when present
    /// (Bahnschrift, Georgia, Consolas ship with Windows 10/11); otherwise Unity's built-in font.
    /// </summary>
    public static class Fonts
    {
        static Font ui, title, mono, legacy;

        public static Font Legacy => legacy ? legacy : (legacy = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
        public static Font UI => ui ? ui : (ui = Os(new[] { "Bahnschrift", "Segoe UI", "Arial" }));
        public static Font Title => title ? title : (title = Os(new[] { "Georgia", "Times New Roman", "Arial" }));
        public static Font Mono => mono ? mono : (mono = Os(new[] { "Consolas", "Lucida Console", "Courier New" }));

        static Font Os(string[] names)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return Legacy;   // browsers expose no OS fonts; an "OS font" there has broken metrics (overlapping lines)
#else
            try
            {
                var f = Font.CreateDynamicFontFromOSFont(names, 32);
                if (f != null) return f;
            }
            catch (System.Exception e) { Debug.LogWarning($"[Fonts] OS font unavailable: {e.Message}"); }
            return Legacy;
#endif
        }
    }
}
