using System.Collections.Generic;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace Railcam2D {
    [CustomEditor (typeof (Railcam2DCore))]
    public class Railcam2DCoreEditor : Editor {
        // Used for labels and tooltips
        private GUIContent _content;

        // All Rail components managed by the Rail Manager
        private Rail[] _rails;

        // All Trigger components managed by the Trigger Manager
        private List<Trigger> _triggers;

        // Used to display the StartOnRail value in a Popup
        private int _currentStartOnRailDropDownIndex = 0;

        private SerializedObject _settings;

        private ReorderableList _targetList;

        public void OnEnable () {
            var railcam2DCore = (Railcam2DCore) target;
            if (target == null)
                return;

            _settings = Railcam2DSettings.GetSerializedSettings ();

            _rails = Utilities.GetRails ();

            _targetList = new ReorderableList (serializedObject, serializedObject.FindProperty ("Targets"), true, false, true, true);

            _targetList.onAddCallback = (list) => {
                railcam2DCore.Targets.Add (new CameraTarget ());
            };

            _targetList.drawElementCallback = (rect, index, isActive, isFocused) => {
                var element = _targetList.serializedProperty.GetArrayElementAtIndex (index);

                rect.y += 2;

                EditorGUI.PrefixLabel (new Rect (rect.x, rect.y, 80, 10), new GUIContent ("Transform", "The target transform"));
                EditorGUI.PropertyField (new Rect (
                        rect.x + 80,
                        rect.y,
                        rect.width - 80,
                        EditorGUIUtility.singleLineHeight),
                    element.FindPropertyRelative ("Transform"), GUIContent.none);

                EditorGUI.PrefixLabel (new Rect (rect.x, rect.y + EditorGUIUtility.singleLineHeight + 4, 80, 10), new GUIContent ("InfluenceX", "How much does this target horizontal position influences the camera position?"));
                EditorGUI.PropertyField (new Rect (
                        rect.x + 80,
                        rect.y + EditorGUIUtility.singleLineHeight + 4,
                        rect.width - 80,
                        EditorGUIUtility.singleLineHeight),
                    element.FindPropertyRelative ("InfluenceX"), GUIContent.none);

                EditorGUI.PrefixLabel (new Rect (rect.x, rect.y + (EditorGUIUtility.singleLineHeight + 4) * 2, 80, 10), new GUIContent ("InfluenceY", "How much does this target vertical position influences the camera position?"));
                EditorGUI.PropertyField (new Rect (
                        rect.x + 80,
                        rect.y + (EditorGUIUtility.singleLineHeight + 4) * 2,
                        rect.width - 80,
                        EditorGUIUtility.singleLineHeight),
                    element.FindPropertyRelative ("InfluenceY"), GUIContent.none);
            };

            _targetList.headerHeight = 0;
        }

        public void OnSceneGUI () {
            var railcam2DCore = (Railcam2DCore) target;
            if (target == null)
                return;

            var handleSize = HandleUtility.GetHandleSize (Vector3.zero) * 0.2f;

            // If no Rail Manager component on game object, draw uneditable rails
            if (railcam2DCore.GetComponent<RailManager> () == null) {
                _rails = Utilities.GetRails ();

                for (int i = 0; i < _rails.Length; i++) {
                    var rail = _rails[i];
                    if (rail.Nodes.Count < 2) {
                        continue;
                    }

                    RenderRailPath (rail);
                }
            }

            // If no Trigger Manager component on game object, draw uneditable triggers
            if (railcam2DCore.GetComponent<TriggerManager> () == null) {
                _triggers = Utilities.GetTriggersFromChildren (railcam2DCore.gameObject, true);

                for (int i = 0; i < _triggers.Count; i++) {
                    var currentTrigger = _triggers[i];
                    // GUIUtilities.DrawTriggerOnScene(currentTrigger, handleSize, snapSize);
                }
            }
        }

        public void RenderRailPath (Rail rail) {
            if (rail == null || rail.gameObject == null) {
                return;
            }

            var nodes = rail.Nodes;
            if (nodes.Count < 2) {
                return;
            }

            var oldHandleColor = Handles.color;
            var xyColor = _settings.FindProperty ("rail_node_tracking_xy_color").colorValue;
            var xColor = _settings.FindProperty ("rail_node_tracking_x_color").colorValue;
            var yColor = _settings.FindProperty ("rail_node_tracking_y_color").colorValue;
            var width = _settings.FindProperty ("rail_width").floatValue;
            var isAntialiasingEnabled = _settings.FindProperty ("is_antialiasing_enabled").boolValue;

            var lineTex = new Texture2D (1, 3);

            if (isAntialiasingEnabled) {
                lineTex.SetPixels (new Color[] { new Color (1, 1, 1, 0), new Color (0.75f, 0.75f, 0.75f, 1), new Color (1, 1, 1, 1) }, 0);
            } else {
                lineTex.SetPixels (new Color[] { new Color (1, 1, 1, 1), new Color (1, 1, 1, 1), new Color (1, 1, 1, 1) }, 0);
            }

            var zPos = rail.gameObject.transform.position.z;

            for (var i = 0; i < nodes.Count - 1; ++i) {
                var node = nodes[i];
                var nextNode = nodes[i + 1];
                var controlPoints = node.ControlPoints;

                Handles.color = node.TrackingAxis == TrackingAxis.XY ? xyColor : node.TrackingAxis == TrackingAxis.X ? xColor : yColor;
                var nodePosV3 = new Vector3 (node.Position.x, node.Position.y, zPos);
                var nextNodePosV3 = new Vector3 (nextNode.Position.x, nextNode.Position.y, zPos);

                if (controlPoints.Length == 0) {
                    Handles.DrawAAPolyLine (lineTex, width, nodePosV3, nextNodePosV3);
                } else {
                    var controlPointPosV3 = new Vector3 (node.ControlPoints[0].x, node.ControlPoints[0].y, zPos);
                    Handles.DrawBezier (nodePosV3, nextNodePosV3, nodePosV3 + ((controlPointPosV3 - nodePosV3) * 2 / 3), nextNodePosV3 + ((controlPointPosV3 - nextNodePosV3) * 2 / 3), Handles.color, lineTex, width);
                }
            }

            Handles.color = oldHandleColor;
        }

        public override void OnInspectorGUI () {

            serializedObject.Update ();

            var railcam2DCore = (Railcam2DCore) target;
            if (target == null)
                return;

            _rails = Utilities.GetRails ();

            _currentStartOnRailDropDownIndex = GetStartOnRailDropDownIndex (railcam2DCore);

            DrawMainEditor (railcam2DCore);

            serializedObject.ApplyModifiedProperties ();
        }

        /// <summary>Returns StartOnRailDropDownIndex based on Railcam2D.StartOnRail</summary>
        /// <param name="railcam2DCore">The Railcam2DCore component selected in the Inspector</param>
        private int GetStartOnRailDropDownIndex (Railcam2DCore railcam2DCore) {
            if (_rails.Length > 0 && railcam2DCore.Rail != null) {
                for (int i = 0; i < _rails.Length; i++) {
                    var rail = _rails[i];
                    if (rail == railcam2DCore.Rail)
                        return i + 1;
                }
            }
            return 0;
        }

        /// <summary>Draws the editor in the Inspector</summary>
        /// <param name="railcam2DCore">The Railcam2DCore component selected in the Inspector</param>
        private void DrawMainEditor (Railcam2DCore railcam2DCore) {
            // Used to detect changes to values
            var currentUpdateMethod = railcam2DCore.UpdateMethod;
            var currentActive = railcam2DCore.Active;
            var currentOffsetX = railcam2DCore.OffsetX;
            var currentOffsetY = railcam2DCore.OffsetY;
            var currentSmoothX = railcam2DCore.SmoothX;
            var currentSmoothY = railcam2DCore.SmoothY;

            EditorGUILayout.Space ();
            EditorGUILayout.Space ();

            // Target

            if (_targetList != null) {
                _targetList.elementHeight = railcam2DCore.Targets.Count < 1 ? EditorGUIUtility.singleLineHeight : (EditorGUIUtility.singleLineHeight + 4) * 3 + 4;
                EditorGUILayout.LabelField (new GUIContent ("Targets", "Object transforms the camera will follow"));
                _targetList.DoLayoutList ();
            }

            EditorGUILayout.Space ();

            // Active
            _content = new GUIContent ("Active", "Determines whether or not the Railcam 2D component controls camera movement");
            var newActive = EditorGUILayout.Toggle (_content, currentActive);
            if (railcam2DCore.Active != newActive) {
                Undo.RecordObject (railcam2DCore, "Change Active");
                railcam2DCore.Active = newActive;
            }

            EditorGUILayout.Space ();

            // Update Method
            _content = new GUIContent ("Update Method", "The Update method used to move the camera");
            var newUpdateMethod = EditorGUILayout.EnumPopup (_content, currentUpdateMethod);
            if (railcam2DCore.UpdateMethod != (UpdateMethod) newUpdateMethod) {
                Undo.RecordObject (railcam2DCore, "Change Update Method");
                railcam2DCore.UpdateMethod = (UpdateMethod) newUpdateMethod;
            }

            EditorGUILayout.Space ();

            // Offset Label
            _content = new GUIContent ("Offset", "Offsets camera position along the given axis");
            EditorGUILayout.LabelField (_content);

            // Offset X
            _content = new GUIContent ("X", "");
            var newOffsetX = EditorGUILayout.Slider (_content, currentOffsetX, -1f, 1f);
            if (railcam2DCore.OffsetX != newOffsetX) {
                Undo.RecordObject (railcam2DCore, "Change Offset X");
                railcam2DCore.OffsetX = newOffsetX;
            }

            // Offset Y
            _content = new GUIContent ("Y", "");
            var newOffsetY = EditorGUILayout.Slider (_content, currentOffsetY, -1f, 1f);
            if (railcam2DCore.OffsetY != newOffsetY) {
                Undo.RecordObject (railcam2DCore, "Change Offset Y");
                railcam2DCore.OffsetY = newOffsetY;
            }

            EditorGUILayout.Space ();

            // Smooth Label
            _content = new GUIContent ("Smooth", "Smooths camera movement along the given axis");
            EditorGUILayout.LabelField (_content);

            // Smooth X
            _content = new GUIContent ("X", "");
            var newSmoothX = EditorGUILayout.FloatField (_content, currentSmoothX);
            if (railcam2DCore.SmoothX != newSmoothX) {
                Undo.RecordObject (railcam2DCore, "Change Smooth X");
                railcam2DCore.SmoothX = newSmoothX;
            }

            // Smooth Y
            _content = new GUIContent ("Y", "");
            var newSmoothY = EditorGUILayout.FloatField (_content, currentSmoothY);
            if (railcam2DCore.SmoothY != newSmoothY) {
                Undo.RecordObject (railcam2DCore, "Change Smooth Y");
                railcam2DCore.SmoothY = newSmoothY;
            }

            EditorGUILayout.Space ();

            // Start On Rail
            DrawStartOnRailPopup (railcam2DCore);

            EditorGUILayout.Space ();
            EditorGUILayout.Space ();

            // Line
            GUILayout.Box ("", GUILayout.Height (1f), GUILayout.ExpandWidth (true));

            EditorGUILayout.Space ();

            // Editing Buttons
            DrawRailEditingButton (railcam2DCore);
            DrawTriggerEditingButton (railcam2DCore);

            EditorGUILayout.Space ();
            EditorGUILayout.Space ();
        }

        /// <summary>Draws a Popup representing Railcam2D.StartOnRail</summary>
        /// <param name="railcam2DCore">The Railcam2DCore component selected in the Inspector</param>
        private void DrawStartOnRailPopup (Railcam2DCore railcam2DCore) {
            var labels = new List<GUIContent> () {
                new GUIContent ("-")
            };

            for (int i = 0; i < _rails.Length; ++i) {
                labels.Add (new GUIContent (_rails[i].gameObject.name));
            }

            var newindex = EditorGUILayout.Popup (new GUIContent ("Rail", "The rail the camera starts the scene attached to. Set as null (\"-\") to prevent the camera starting on a rail"), _currentStartOnRailDropDownIndex, labels.ToArray ());
            if (_currentStartOnRailDropDownIndex != newindex) {
                Undo.RecordObject (railcam2DCore, "Change Start On Rail");
                _currentStartOnRailDropDownIndex = newindex;
                if (newindex != 0) {
                    railcam2DCore.Rail = _rails[newindex - 1];
                } else {
                    railcam2DCore.Rail = null;
                }
            }
        }

        /// <summary>A Label preceding the buttons for enabling Rail Editing and Trigger Editing</summary>
        /// <param name="text">The label text</param>
        /// <param name="toolTip">The label tooltip</param>
        private void ManagerLabel (string text, string toolTip) {
            var style = new GUIStyle ("Label");
            style.alignment = TextAnchor.MiddleLeft;
            _content = new GUIContent (text, toolTip);
            GUILayout.Label (_content, style, GUILayout.Height (24f));
        }

        /// <summary>Draws a button that toggles on-scene rail editing and the adding or removing of a Rail Manager component</summary>
        /// <param name="railcam2DCore">The Railcam2DCore component selected in the Inspector</param>
        private void DrawRailEditingButton (Railcam2DCore railcam2DCore) {
            EditorGUILayout.BeginHorizontal ();
            ManagerLabel ("Rail Editing", "Enable on-scene rail editing and add a Rail Manager component to the game object");

            var oldGUIColor = GUI.color;

            if (railcam2DCore.GetComponent (typeof (RailManager)) == null) {
                if (GUILayout.Button ("Enable", GUILayout.Height (24f), GUILayout.Width (130f)))
                    Undo.AddComponent<RailManager> (railcam2DCore.gameObject);
            } else {
                GUI.color = new Color32 (154, 181, 217, 255);
                if (GUILayout.Button ("Enabled", GUILayout.Height (24f), GUILayout.Width (130f))) {
                    Undo.DestroyObjectImmediate (railcam2DCore.GetComponent (typeof (RailManager)));
                    GUIUtility.ExitGUI ();
                }
            }

            GUI.color = oldGUIColor;
            EditorGUILayout.EndHorizontal ();
        }

        /// <summary>Draws a button that toggles on-scene trigger editing and the adding or removing of a Trigger Manager component</summary>
        /// <param name="railcam2DCore">The Railcam2DCore component selected in the Inspector</param>
        private void DrawTriggerEditingButton (Railcam2DCore railcam2DCore) {
            EditorGUILayout.BeginHorizontal ();
            ManagerLabel ("Trigger Editing", "Enable on-scene trigger editing and add a Trigger Manager component to the game object");

            var oldGUIColor = GUI.color;
            if (railcam2DCore.GetComponent (typeof (TriggerManager)) == null) {
                if (GUILayout.Button ("Enable", GUILayout.Height (24f), GUILayout.Width (130f)))
                    Undo.AddComponent<TriggerManager> (railcam2DCore.gameObject);
            } else {
                GUI.color = new Color32 (154, 181, 217, 255);
                if (GUILayout.Button ("Enabled", GUILayout.Height (24f), GUILayout.Width (130f))) {
                    Undo.DestroyObjectImmediate (railcam2DCore.GetComponent (typeof (TriggerManager)));
                    GUIUtility.ExitGUI ();
                }
            }

            GUI.color = oldGUIColor;
            EditorGUILayout.EndHorizontal ();
        }
    }
}