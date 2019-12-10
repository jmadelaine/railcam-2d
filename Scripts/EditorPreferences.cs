using UnityEngine;

#if UNITY_EDITOR

using UnityEditor;

#endif

namespace Railcam2D
{
    public static class EditorPreferences
    {
        // TODO: can we move this file into the editor folder??
        public static string RailColorKey = "Rail";
        public static string RailColorValue = "#FC6477";

        public static string SnapKey = "Grid Snap";
        public static float SnapValue = 0.5f;

        // Get data from EditorPrefs
        public static Color GetColor(string key, Color32 defaultValue)
        {
            #if UNITY_EDITOR

            if(EditorPrefs.HasKey(key))
            {
                return GetColor(key);
            }

            return defaultValue;

            #else

            return GetColor32(key);

            #endif
        }

        public static Color GetColor(string key)
        {
            var defaultColor = new Color(1, 1, 1);

            #if UNITY_EDITOR

            var defaultColorString = "#ffffff";
            var val = EditorPrefs.GetString(key, defaultColorString);

            if (val.Length != 7 || val == defaultColorString)
            {
                return defaultColor;
            }

            if(ColorUtility.TryParseHtmlString(val, out Color color))
            {
                return color;
            }
            else
            {
                return defaultColor;
            }

            #else

            return defaultColor;

            #endif
        }

        // Set data in EditorPrefs
        public static void SetColor(string key, Color color)
        {
            #if UNITY_EDITOR

            EditorPrefs.SetString(key, ColorUtility.ToHtmlStringRGB(color));

            #endif
        }
    }
}
