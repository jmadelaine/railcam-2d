using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace Railcam2D {
    [CustomEditor(typeof(Railcam2DCore))]
    public class Railcam2DCoreEditor : Editor {
        private GUIContent _content;

        private Rail[] _rails;

        private int _currentStartOnRailDropDownIndex = 0;

        private SerializedObject _settings;

        private ReorderableList _cameraTargetsReorderableList;

        private Railcam2DCore _railcam2dCore;

        public void OnEnable() {
            _railcam2dCore = (Railcam2DCore)target;
            if (_railcam2dCore == null) {
                return;
            }

            _settings = Railcam2DSettings.GetSerializedSettings();

            _rails = GetRailsOrderedByName();

            _cameraTargetsReorderableList = new ReorderableList(_railcam2dCore.Targets, typeof(CameraTarget)) {
                headerHeight = 0,
                    onAddCallback = (list) => {
                        _railcam2dCore.Targets.Add(new CameraTarget());
                    },
                    drawElementCallback = (rect, index, isActive, isFocused) => {
                        var target = (CameraTarget)_railcam2dCore.Targets[index];

                        rect.y += 4;

                        EditorGUI.PrefixLabel(new Rect(rect.x, rect.y, 80, 10), new GUIContent("Transform", "The target transform"));
                        var newTransform = (Transform)EditorGUI.ObjectField(new Rect(
                                rect.x + 80,
                                rect.y,
                                rect.width - 80,
                                EditorGUIUtility.singleLineHeight),
                            target.Transform, typeof(Transform), true);
                        if (target.Transform != newTransform) {
                            Undo.RecordObject(_railcam2dCore, "Change target transform");
                            target.Transform = newTransform;
                        }

                        EditorGUI.PrefixLabel(new Rect(rect.x, rect.y + EditorGUIUtility.singleLineHeight + 4, 80, 10), new GUIContent("Influence X", "The target transform"));
                        var newInfluenceX = EditorGUI.Slider(new Rect(
                                rect.x + 80,
                                rect.y + EditorGUIUtility.singleLineHeight + 4,
                                rect.width - 80,
                                EditorGUIUtility.singleLineHeight),
                            target.InfluenceX, 0, 1);
                        if (target.InfluenceX != newInfluenceX) {
                            Undo.RecordObject(_railcam2dCore, "Change target influence x");
                            target.InfluenceX = newInfluenceX;
                        }

                        EditorGUI.PrefixLabel(new Rect(rect.x, rect.y + (EditorGUIUtility.singleLineHeight + 4) * 2, 80, 10), new GUIContent("Influence Y", "The target transform"));
                        var newInfluenceY = EditorGUI.Slider(new Rect(
                                rect.x + 80,
                                rect.y + (EditorGUIUtility.singleLineHeight + 4) * 2,
                                rect.width - 80,
                                EditorGUIUtility.singleLineHeight),
                            target.InfluenceY, 0, 1);
                        if (target.InfluenceY != newInfluenceY) {
                            Undo.RecordObject(_railcam2dCore, "Change target influence y");
                            target.InfluenceY = newInfluenceY;
                        }
                    }
            };
        }

        public void OnSceneGUI() {
            if (_railcam2dCore == null) {
                return;
            }

            var handleSize = HandleUtility.GetHandleSize(Vector3.zero) * 0.2f;

            if (_railcam2dCore.GetComponent<RailManager>() == null) {
                _rails = GetRailsOrderedByName();

                for (int i = 0; i < _rails.Length; ++i) {
                    if (_rails[i].Nodes.Count > 1) {
                        RenderRailPath(_rails[i]);
                    }
                }
            }
        }

        public Rail[] GetRailsOrderedByName() {
            return Object.FindObjectsOfType<Rail>().OrderBy(r => r.gameObject.name).ToArray();
        }

        public void RenderRailPath(Rail rail) {
            if (rail == null || rail.gameObject == null) {
                return;
            }

            var nodes = rail.Nodes;
            if (nodes.Count < 2) {
                return;
            }

            var oldHandleColor = Handles.color;
            var xyColor = _settings.FindProperty("rail_node_follow_xy_color").colorValue;
            var xColor = _settings.FindProperty("rail_node_follow_x_color").colorValue;
            var yColor = _settings.FindProperty("rail_node_follow_y_color").colorValue;
            var width = _settings.FindProperty("rail_width").floatValue;
            var isAntialiasingEnabled = _settings.FindProperty("is_antialiasing_enabled").boolValue;

            var lineTex = new Texture2D(1, 3);

            if (isAntialiasingEnabled) {
                lineTex.SetPixels(new Color[] { new Color(1, 1, 1, 0), new Color(0.75f, 0.75f, 0.75f, 1), new Color(1, 1, 1, 1) }, 0);
            } else {
                lineTex.SetPixels(new Color[] { new Color(1, 1, 1, 1), new Color(1, 1, 1, 1), new Color(1, 1, 1, 1) }, 0);
            }

            var zPos = rail.gameObject.transform.position.z;

            for (var i = 0; i < nodes.Count - 1; ++i) {
                var node = nodes[i];
                var nextNode = nodes[i + 1];

                Handles.color = node.FollowAxis == FollowAxis.XY ? xyColor : node.FollowAxis == FollowAxis.X ? xColor : yColor;
                var nodePosV3 = new Vector3(node.Position.x, node.Position.y, zPos);
                var nextNodePosV3 = new Vector3(nextNode.Position.x, nextNode.Position.y, zPos);

                if (node.CurveType == CurveType.Linear) {
                    Handles.DrawAAPolyLine(lineTex, width, nodePosV3, nextNodePosV3);
                } else {
                    var controlPoint = node.CurveControlPoint;
                    var controlPointPosV3 = new Vector3(node.CurveControlPoint.x, node.CurveControlPoint.y, zPos);
                    Handles.DrawBezier(nodePosV3, nextNodePosV3, nodePosV3 + ((controlPointPosV3 - nodePosV3) * 2 / 3), nextNodePosV3 + ((controlPointPosV3 - nextNodePosV3) * 2 / 3), Handles.color, lineTex, width);
                }
            }

            Handles.color = oldHandleColor;
        }

        public override void OnInspectorGUI() {
            if (_railcam2dCore == null) {
                return;
            }

            serializedObject.Update();

            _rails = GetRailsOrderedByName();

            _currentStartOnRailDropDownIndex = GetStartOnRailDropDownIndex();

            DrawMainEditor();

            serializedObject.ApplyModifiedProperties();
        }

        /// <summary>Returns StartOnRailDropDownIndex based on Railcam2D.StartOnRail</summary>
        /// <param name="railcam2DCore">The Railcam2DCore component selected in the Inspector</param>
        private int GetStartOnRailDropDownIndex() {
            if (_rails.Length > 0 && _railcam2dCore.Rail != null) {
                for (int i = 0; i < _rails.Length; i++) {
                    var rail = _rails[i];
                    if (rail == _railcam2dCore.Rail)
                        return i + 1;
                }
            }
            return 0;
        }

        private void DrawMainEditor() {
            // Used to detect changes to values
            var currentUpdateMethod = _railcam2dCore.UpdateMethod;
            var currentActive = _railcam2dCore.Active;
            var currentOffsetX = _railcam2dCore.OffsetX;
            var currentOffsetY = _railcam2dCore.OffsetY;
            var currentSmoothX = _railcam2dCore.SmoothX;
            var currentSmoothY = _railcam2dCore.SmoothY;

            EditorGUILayout.Space();

            // Target

            if (_cameraTargetsReorderableList != null) {
                _cameraTargetsReorderableList.elementHeight = _railcam2dCore.Targets.Count < 1 ? EditorGUIUtility.singleLineHeight : (EditorGUIUtility.singleLineHeight + 4) * 3 + 8;
                EditorGUILayout.LabelField(new GUIContent("Targets", "Object transforms the camera will follow"));
                _cameraTargetsReorderableList.DoLayoutList();
            }

            EditorGUILayout.Space();

            // Active
            _content = new GUIContent("Active", "Determines whether or not the Railcam 2D component controls camera movement");
            var newActive = EditorGUILayout.Toggle(_content, currentActive);
            if (_railcam2dCore.Active != newActive) {
                Undo.RecordObject(_railcam2dCore, "Change Active");
                _railcam2dCore.Active = newActive;
            }

            EditorGUILayout.Space();

            // Update Method
            _content = new GUIContent("Update Method", "The Update method used to move the camera");
            var newUpdateMethod = EditorGUILayout.EnumPopup(_content, currentUpdateMethod);
            if (_railcam2dCore.UpdateMethod != (UpdateMethod)newUpdateMethod) {
                Undo.RecordObject(_railcam2dCore, "Change Update Method");
                _railcam2dCore.UpdateMethod = (UpdateMethod)newUpdateMethod;
            }

            EditorGUILayout.Space();

            // Offset Label
            _content = new GUIContent("Offset", "Offsets camera position along the given axis");
            EditorGUILayout.LabelField(_content);

            // Offset X
            _content = new GUIContent("X", "");
            var newOffsetX = EditorGUILayout.Slider(_content, currentOffsetX, -1f, 1f);
            if (_railcam2dCore.OffsetX != newOffsetX) {
                Undo.RecordObject(_railcam2dCore, "Change Offset X");
                _railcam2dCore.OffsetX = newOffsetX;
            }

            // Offset Y
            _content = new GUIContent("Y", "");
            var newOffsetY = EditorGUILayout.Slider(_content, currentOffsetY, -1f, 1f);
            if (_railcam2dCore.OffsetY != newOffsetY) {
                Undo.RecordObject(_railcam2dCore, "Change Offset Y");
                _railcam2dCore.OffsetY = newOffsetY;
            }

            EditorGUILayout.Space();

            // Smooth Label
            _content = new GUIContent("Smooth", "Smooths camera movement along the given axis");
            EditorGUILayout.LabelField(_content);

            // Smooth X
            _content = new GUIContent("X", "");
            var newSmoothX = EditorGUILayout.FloatField(_content, currentSmoothX);
            if (_railcam2dCore.SmoothX != newSmoothX) {
                Undo.RecordObject(_railcam2dCore, "Change Smooth X");
                _railcam2dCore.SmoothX = newSmoothX;
            }

            // Smooth Y
            _content = new GUIContent("Y", "");
            var newSmoothY = EditorGUILayout.FloatField(_content, currentSmoothY);
            if (_railcam2dCore.SmoothY != newSmoothY) {
                Undo.RecordObject(_railcam2dCore, "Change Smooth Y");
                _railcam2dCore.SmoothY = newSmoothY;
            }

            EditorGUILayout.Space();

            RenderRailPopup(_railcam2dCore);

            EditorGUILayout.Space();
            EditorGUILayout.Space();

            DrawRailEditingButton(_railcam2dCore);

            EditorGUILayout.Space();
        }

        private void RenderRailPopup(Railcam2DCore railcam2DCore) {
            var labels = new List<GUIContent>() {
                new GUIContent("-")
            };

            for (int i = 0; i < _rails.Length; ++i) {
                labels.Add(new GUIContent(_rails[i].gameObject.name));
            }

            var newindex = EditorGUILayout.Popup(new GUIContent("Rail", "The rail the camera starts the scene attached to. Set as null (\"-\") to prevent the camera starting on a rail"), _currentStartOnRailDropDownIndex, labels.ToArray());
            if (_currentStartOnRailDropDownIndex != newindex) {
                Undo.RecordObject(railcam2DCore, "Change Start On Rail");
                _currentStartOnRailDropDownIndex = newindex;
                if (newindex != 0) {
                    railcam2DCore.Rail = _rails[newindex - 1];
                } else {
                    railcam2DCore.Rail = null;
                }
            }
        }

        private void ManagerLabel(string text, string toolTip) {
            var style = new GUIStyle("Label");
            style.alignment = TextAnchor.MiddleLeft;
            _content = new GUIContent(text, toolTip);
            GUILayout.Label(_content, style, GUILayout.Height(24f));
        }

        /// <summary>Draws a button that toggles on-scene rail editing and the adding or removing of a Rail Manager component</summary>
        /// <param name="railcam2DCore">The Railcam2DCore component selected in the Inspector</param>
        private void DrawRailEditingButton(Railcam2DCore railcam2DCore) {

            var oldGUIColor = GUI.color;

            if (railcam2DCore.GetComponent(typeof(RailManager)) == null) {
                if (GUILayout.Button("Enable Rail Editing", GUILayout.Height(32f)))
                    Undo.AddComponent<RailManager>(railcam2DCore.gameObject);
            } else {
                GUI.color = new Color32(154, 181, 217, 255);
                if (GUILayout.Button("Disable Rail Editing", GUILayout.Height(32f))) {
                    Undo.DestroyObjectImmediate(railcam2DCore.GetComponent(typeof(RailManager)));
                    GUIUtility.ExitGUI();
                }
            }

            GUI.color = oldGUIColor;
        }
    }
}
