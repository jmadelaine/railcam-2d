using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

namespace Railcam2D
{
    public class Railcam2DSettings : ScriptableObject
    {
        public const string railcam2DSettingsPath = "Assets/railcam-2d-package/Editor/Railcam2DSettings.asset";

        [SerializeField]
        private CurveType defaultCurveType;
        [SerializeField]
        private TrackingAxis defaultTrackingAxis;
        [SerializeField]
        private float gridSnapSize;
        [SerializeField]
        private float railWidth;
        [SerializeField]
        private Color railColor;
        [SerializeField]
        private Color controlPointColor;
        [SerializeField]
        private float controlPointHandleWidth;

        // TODO: can we hook into the inbuilt unity grid snap??

        internal static Railcam2DSettings GetOrCreateSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<Railcam2DSettings>(railcam2DSettingsPath);

            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<Railcam2DSettings>();
                settings.defaultTrackingAxis = TrackingAxis.XY;
                settings.defaultCurveType = CurveType.Linear;
                settings.railColor = new Color(0.8f, 0.3f, 0.1f);
                settings.controlPointColor = new Color(0.8f, 0.3f, 0.1f);
                settings.gridSnapSize = 10f;
                settings.railWidth = 10f;
                settings.controlPointHandleWidth = 10f;
                AssetDatabase.CreateAsset(settings, railcam2DSettingsPath);
                AssetDatabase.SaveAssets();
            }

            return settings;
        }

        internal static SerializedObject GetSerializedSettings()
        {
            return new SerializedObject(GetOrCreateSettings());
        }
    }

    static class Railcam2DSettingsIMGUIRegister
    {
        [SettingsProvider]
        public static SettingsProvider CreateRailcam2DSettingsProvider()
        {
            var provider = new SettingsProvider("Project/Railcam2D", SettingsScope.Project)
            {
                label = "Railcam 2D",

                guiHandler = (searchContext) =>
                {
                    var headingStyle = new GUIStyle("Label")
                    {
                        fontSize = 12,
                        fontStyle = FontStyle.Bold
                    };

                    var settings = Railcam2DSettings.GetSerializedSettings();

                    EditorGUILayout.LabelField("Rail", headingStyle);
                    EditorGUILayout.PropertyField(settings.FindProperty("defaultTrackingAxis"), new GUIContent("Default tracking axis"));
                    EditorGUILayout.PropertyField(settings.FindProperty("defaultCurveType"), new GUIContent("Default curve type"));
                    EditorGUILayout.Space();
                    EditorGUILayout.PropertyField(settings.FindProperty("gridSnapSize"), new GUIContent("Grid snap size"));
                    EditorGUILayout.PropertyField(settings.FindProperty("railColor"), new GUIContent("Rail color"));
                    EditorGUILayout.PropertyField(settings.FindProperty("railWidth"), new GUIContent("Rail width"));
                    EditorGUILayout.PropertyField(settings.FindProperty("controlPointColor"), new GUIContent("Control point handle color"));
                    EditorGUILayout.PropertyField(settings.FindProperty("controlPointHandleWidth"), new GUIContent("Control point handle width"));

                    settings.ApplyModifiedProperties();
                },

                // Populate the search keywords to enable smart search filtering and label highlighting:
                keywords = new HashSet<string>(new[] { "rail", "railcam", "color" })
            };

            return provider;
        }
    }
}
