using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Railcam2D {
    public class Railcam2DSettings : ScriptableObject {
        public const string railcam2DSettingsPath = "Assets/railcam-2d/Editor/Railcam2dSettings.asset";

        [SerializeField]
        private float rail_width;
        [SerializeField]
        private float rail_waypoint_handle_size;
        [SerializeField]
        private float rail_waypoint_create_button_size;
        [SerializeField]
        private float control_point_line_width;
        [SerializeField]
        private float control_point_handle_size;
        [SerializeField]
        private Color rail_waypoint_follow_xy_color;
        [SerializeField]
        private Color rail_waypoint_follow_x_color;
        [SerializeField]
        private Color rail_waypoint_follow_y_color;
        [SerializeField]
        private Color rail_inactive_color;
        [SerializeField]
        private Color rail_waypoint_create_button_color;
        [SerializeField]
        private Color rail_waypoint_handle_color;
        [SerializeField]
        private Color rail_waypoint_delete_button_color;
        [SerializeField]
        private Color control_point_handle_color;
        [SerializeField]
        private Color control_point_line_1_color;
        [SerializeField]
        private Color control_point_line_2_color;
        [SerializeField]
        private Color rail_name_text_color;
        [SerializeField]
        private int rail_name_text_size;
        [SerializeField]
        private Color rail_name_text_background_color;
        [SerializeField]
        private Color rail_waypoint_index_text_color;
        [SerializeField]
        private int rail_waypoint_index_text_size;
        [SerializeField]
        private Color rail_waypoint_index_text_background_color;
        [SerializeField]
        private Vector2 grid_snap_size;
        [SerializeField]
        private CurveType rail_waypoint_default_curve_type;
        [SerializeField]
        private FollowAxis rail_waypoint_default_follow_axis;
        [SerializeField]
        private bool on_create_rail_waypoint_inherit_curve_type;
        [SerializeField]
        private bool on_create_rail_waypoint_inherit_follow_axis;
        [SerializeField]
        private bool is_antialiasing_enabled;
        [SerializeField]
        private Color rail_effect_target_point_color;

        internal static Railcam2DSettings GetOrCreateSettings() {
            var settings = AssetDatabase.LoadAssetAtPath<Railcam2DSettings>(railcam2DSettingsPath);

            if (settings == null) {
                settings = ScriptableObject.CreateInstance<Railcam2DSettings>();

                settings.rail_width = 6;
                settings.rail_waypoint_handle_size = 0.5f;
                settings.rail_waypoint_create_button_size = 0.25f;
                settings.control_point_line_width = 3;
                settings.control_point_handle_size = 0.5f;
                settings.rail_waypoint_follow_xy_color = new Color(1, 0.8235294f, 0.1176471f);
                settings.rail_waypoint_follow_x_color = new Color(1, 0.2470588f, 0.5215687f);
                settings.rail_waypoint_follow_y_color = new Color(0.1176471f, 0.7333333f, 1);
                settings.rail_waypoint_handle_color = new Color(1, 1, 1);
                settings.rail_waypoint_create_button_color = new Color(1, 1, 1);
                settings.rail_waypoint_delete_button_color = new Color(1, 0, 0);
                settings.control_point_handle_color = new Color(1, 1, 1);
                settings.control_point_line_1_color = new Color(1, 1, 1, 0.75f);
                settings.control_point_line_2_color = new Color(1, 1, 1, 0.75f);
                settings.rail_name_text_color = new Color(1, 1, 1);
                settings.rail_name_text_size = 11;
                settings.rail_name_text_background_color = new Color(0, 0, 0, 0.5f);
                settings.rail_waypoint_index_text_color = new Color(1, 1, 1);
                settings.rail_waypoint_index_text_size = 11;
                settings.rail_waypoint_index_text_background_color = new Color(0, 0, 0, 0);
                settings.grid_snap_size = new Vector2(1, 1);
                settings.rail_waypoint_default_curve_type = CurveType.Linear;
                settings.rail_waypoint_default_follow_axis = FollowAxis.XY;
                settings.on_create_rail_waypoint_inherit_curve_type = true;
                settings.on_create_rail_waypoint_inherit_follow_axis = true;
                settings.is_antialiasing_enabled = true;
                settings.rail_effect_target_point_color = new Color(1, 1, 1);
                settings.rail_inactive_color = new Color(0.5f, 0.5f, 0.5f);

                AssetDatabase.CreateAsset(settings, railcam2DSettingsPath);
                AssetDatabase.SaveAssets();
            }

            return settings;
        }

        internal static SerializedObject GetSerializedSettings() {
            return new SerializedObject(GetOrCreateSettings());
        }
    }

    static class Railcam2DSettingsIMGUIRegister {
        [SettingsProvider]
        public static SettingsProvider cam2DSettingsProvider() {
            var provider = new SettingsProvider("Project/Railcam2D", SettingsScope.Project) {
                label = "Railcam 2D",

                    guiHandler = (searchContext) => {
                        var settings = Railcam2DSettings.GetSerializedSettings();

                        var headingStyle = new GUIStyle("Label") {
                            fontSize = 12,
                            fontStyle = FontStyle.Bold
                        };
                        var subheadingStyle = new GUIStyle("Label") {
                            fontSize = 11,
                            fontStyle = FontStyle.Bold
                        };

                        EditorGUILayout.BeginHorizontal();
                        EditorGUILayout.Space();
                        EditorGUILayout.BeginVertical();
                        EditorGUILayout.LabelField("Rail", headingStyle);
                        EditorGUILayout.Space();
                        EditorGUILayout.LabelField("General", subheadingStyle);
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_waypoint_default_curve_type"), new GUIContent("Waypoint default curve type"));
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_waypoint_default_follow_axis"), new GUIContent("Waypoint default follow axis"));
                        EditorGUILayout.PropertyField(settings.FindProperty("on_create_rail_waypoint_inherit_curve_type"), new GUIContent("Inherit curve type"));
                        EditorGUILayout.PropertyField(settings.FindProperty("on_create_rail_waypoint_inherit_follow_axis"), new GUIContent("Inherit follow axis"));
                        EditorGUILayout.Space();
                        EditorGUILayout.LabelField("Size", subheadingStyle);
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_width"), new GUIContent("Rail"));
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_waypoint_handle_size"), new GUIContent("Waypoint handle"));
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_waypoint_create_button_size"), new GUIContent("Waypoint create button"));
                        EditorGUILayout.PropertyField(settings.FindProperty("control_point_line_width"), new GUIContent("Control point line"));
                        EditorGUILayout.PropertyField(settings.FindProperty("control_point_handle_size"), new GUIContent("Control point handle"));
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_name_text_size"), new GUIContent("Name text"));
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_waypoint_index_text_size"), new GUIContent("Waypoint index text"));
                        EditorGUILayout.PropertyField(settings.FindProperty("grid_snap_size"), new GUIContent("Grid snap"));
                        EditorGUILayout.Space();
                        EditorGUILayout.LabelField("Color", subheadingStyle);
                        EditorGUILayout.PropertyField(settings.FindProperty("is_antialiasing_enabled"), new GUIContent("Antialiasing"));
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_waypoint_follow_xy_color"), new GUIContent("Follow XY"));
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_waypoint_follow_x_color"), new GUIContent("Follow X"));
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_waypoint_follow_y_color"), new GUIContent("Follow Y"));
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_inactive_color"), new GUIContent("Inactive"));
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_waypoint_handle_color"), new GUIContent("Waypoint handle"));
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_waypoint_create_button_color"), new GUIContent("Waypoint create button"));
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_waypoint_delete_button_color"), new GUIContent("Waypoint delete button"));
                        EditorGUILayout.PropertyField(settings.FindProperty("control_point_handle_color"), new GUIContent("Control point handle"));
                        EditorGUILayout.PropertyField(settings.FindProperty("control_point_line_1_color"), new GUIContent("Control point line 1"));
                        EditorGUILayout.PropertyField(settings.FindProperty("control_point_line_2_color"), new GUIContent("Control point line 2"));
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_name_text_color"), new GUIContent("Name text"));
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_name_text_background_color"), new GUIContent("Name background"));
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_waypoint_index_text_color"), new GUIContent("Waypoint index text"));
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_waypoint_index_text_background_color"), new GUIContent("Waypoint index background"));
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_effect_target_point_color"), new GUIContent("Effect target point color"));
                        EditorGUILayout.Space();
                        EditorGUILayout.Space();
                        EditorGUILayout.EndVertical();
                        EditorGUILayout.EndHorizontal();

                        settings.ApplyModifiedProperties();
                    },

                    // Populate the search keywords to enable smart search filtering and label highlighting:
                    keywords = new HashSet<string>(new [] { "rail", "railcam", "color" })
            };

            return provider;
        }
    }
}
