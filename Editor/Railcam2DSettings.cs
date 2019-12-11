using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Railcam2D {
    public class Railcam2DSettings : ScriptableObject {
        public const string railcam2DSettingsPath = "Assets/railcam-2d-package/Editor/Railcam2DSettings.asset";

        [SerializeField]
        private float rail_width;
        [SerializeField]
        private float rail_node_handle_size;
        [SerializeField]
        private float rail_node_create_button_size;
        [SerializeField]
        private float control_point_line_width;
        [SerializeField]
        private float control_point_handle_size;
        [SerializeField]
        private Color rail_node_tracking_xy_color;
        [SerializeField]
        private Color rail_node_tracking_x_color;
        [SerializeField]
        private Color rail_node_tracking_y_color;
        [SerializeField]
        private Color rail_node_create_button_color;
        [SerializeField]
        private Color rail_node_handle_color;
        [SerializeField]
        private Color rail_node_delete_button_color;
        [SerializeField]
        private Color quadratic_control_point_handle_color;
        [SerializeField]
        private Color cubic_control_point_1_handle_color;
        [SerializeField]
        private Color cubic_control_point_2_handle_color;
        [SerializeField]
        private Color control_point_1_line_color;
        [SerializeField]
        private Color control_point_2_line_color;
        [SerializeField]
        private Color rail_name_text_color;
        [SerializeField]
        private int rail_name_text_size;
        [SerializeField]
        private Color rail_name_text_background_color;
        [SerializeField]
        private Color rail_node_index_text_color;
        [SerializeField]
        private int rail_node_index_text_size;
        [SerializeField]
        private Color rail_node_index_text_background_color;
        [SerializeField]
        private Vector3 grid_snap_size;
        [SerializeField]
        private CurveType rail_node_default_curve_type;
        [SerializeField]
        private TrackingAxis rail_node_default_tracking_axis;
        [SerializeField]
        private bool on_create_rail_node_inherit_curve_type;
        [SerializeField]
        private bool on_create_rail_node_inherit_tracking_axis;

        [SerializeField]
        private bool is_antialiasing_enabled;

        internal static Railcam2DSettings GetOrCreateSettings() {
            var settings = AssetDatabase.LoadAssetAtPath<Railcam2DSettings>(railcam2DSettingsPath);

            if (settings == null) {
                settings = ScriptableObject.CreateInstance<Railcam2DSettings>();

                settings.rail_width = 1f;
                settings.rail_node_handle_size = 1f;
                settings.rail_node_create_button_size = 1f;
                settings.control_point_line_width = 1f;
                settings.control_point_handle_size = 1f;
                settings.rail_node_tracking_xy_color = new Color(1f, 0.8f, 0f);
                settings.rail_node_tracking_x_color = new Color(1f, 1f, 1f);
                settings.rail_node_tracking_y_color = new Color(1f, 1f, 1f);
                settings.rail_node_handle_color = new Color(1f, 0.8f, 0f);
                settings.rail_node_create_button_color = new Color(1f, 1f, 1f);
                settings.rail_node_delete_button_color = new Color(1f, 1f, 1f);
                settings.quadratic_control_point_handle_color = new Color(1f, 1f, 1f);
                settings.cubic_control_point_1_handle_color = new Color(1f, 1f, 1f);
                settings.cubic_control_point_2_handle_color = new Color(1f, 1f, 1f);
                settings.control_point_1_line_color = new Color(1f, 1f, 1f);
                settings.control_point_2_line_color = new Color(1f, 1f, 1f);
                settings.rail_name_text_color = new Color(1f, 1f, 1f);
                settings.rail_name_text_size = 1;
                settings.rail_name_text_background_color = new Color(1f, 1f, 1f);
                settings.rail_node_index_text_color = new Color(1f, 1f, 1f);
                settings.rail_node_index_text_size = 1;
                settings.rail_node_index_text_background_color = new Color(1f, 1f, 1f);
                settings.grid_snap_size = new Vector3(1, 1, 1);
                settings.rail_node_default_curve_type = CurveType.Linear;
                settings.rail_node_default_tracking_axis = TrackingAxis.XY;
                settings.on_create_rail_node_inherit_curve_type = true;
                settings.on_create_rail_node_inherit_tracking_axis = true;
                settings.is_antialiasing_enabled = true;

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
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_node_default_curve_type"), new GUIContent("node default curve type"));
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_node_default_tracking_axis"), new GUIContent("node default tracking axis"));
                        EditorGUILayout.PropertyField(settings.FindProperty("on_create_rail_node_inherit_curve_type"), new GUIContent("inherit curve type on create"));
                        EditorGUILayout.PropertyField(settings.FindProperty("on_create_rail_node_inherit_tracking_axis"), new GUIContent("inherit tracking axis on create"));
                        EditorGUILayout.Space();
                        EditorGUILayout.LabelField("Size", subheadingStyle);
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_width"), new GUIContent("rail"));
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_node_handle_size"), new GUIContent("node handle"));
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_node_create_button_size"), new GUIContent("node create button"));
                        EditorGUILayout.PropertyField(settings.FindProperty("control_point_line_width"), new GUIContent("control point line"));
                        EditorGUILayout.PropertyField(settings.FindProperty("control_point_handle_size"), new GUIContent("control point handle"));
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_name_text_size"), new GUIContent("name text"));
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_node_index_text_size"), new GUIContent("node index text"));
                        EditorGUILayout.PropertyField(settings.FindProperty("grid_snap_size"), new GUIContent("grid snap"));
                        EditorGUILayout.Space();
                        EditorGUILayout.LabelField("Color", subheadingStyle);
                        EditorGUILayout.PropertyField(settings.FindProperty("is_antialiasing_enabled"), new GUIContent("antialiasing"));
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_node_tracking_xy_color"), new GUIContent("tracking xy"));
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_node_tracking_x_color"), new GUIContent("tracking x"));
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_node_tracking_y_color"), new GUIContent("tracking y"));
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_node_handle_color"), new GUIContent("node handle"));
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_node_create_button_color"), new GUIContent("node create button"));
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_node_delete_button_color"), new GUIContent("node delete button"));
                        EditorGUILayout.PropertyField(settings.FindProperty("quadratic_control_point_handle_color"), new GUIContent("quadratic control point handle"));
                        EditorGUILayout.PropertyField(settings.FindProperty("cubic_control_point_1_handle_color"), new GUIContent("cubic control point 1 handle"));
                        EditorGUILayout.PropertyField(settings.FindProperty("control_point_1_line_color"), new GUIContent("control point 1 line"));
                        EditorGUILayout.PropertyField(settings.FindProperty("cubic_control_point_2_handle_color"), new GUIContent("cubic control point 2 handle"));
                        EditorGUILayout.PropertyField(settings.FindProperty("control_point_2_line_color"), new GUIContent("control point 2 line"));
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_name_text_color"), new GUIContent("name text"));
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_name_text_background_color"), new GUIContent("name background"));
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_node_index_text_color"), new GUIContent("node index text"));
                        EditorGUILayout.PropertyField(settings.FindProperty("rail_node_index_text_background_color"), new GUIContent("node index background"));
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
