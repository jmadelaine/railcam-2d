using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Railcam2D {

    public enum ViewType {
        Position,
        Curve,
        Advanced,
    }

    [CustomEditor(typeof(RailManager))]
    public class RailManagerEditor : Editor {
        public static Regex RailNameRegex = new Regex(@"^Rail [\d]+$");

        // Used for labels and tooltips
        private GUIContent _content;

        // All Rail components managed by the Rail Manager
        private List<Rail> _rails;

        // The index of the rail currently being edited
        private int _currentRailIndex = -1;

        // Forces SceneView.RepaintAll() due to SceneGUI of other editors being influenced by this editor
        private bool _repaintScene;

        private bool _isAdvancedEditorVisible = false;

        private ViewType _viewType = ViewType.Position;

        private SerializedObject _settings;

        public void OnEnable() {
            var railManager = (RailManager)target;
            if (target == null) {
                return;
            }

            _settings = Railcam2DSettings.GetSerializedSettings();
            _rails = Utilities.GetRailsFromChildren(railManager.gameObject, true);

            if (_rails.Count > 0) {
                _currentRailIndex = 0;
            }
        }

        public void OnSceneGUI() {
            var railManager = (RailManager)target;
            if (target == null) {
                return;
            }

            _rails = Utilities.GetRailsFromChildren(railManager.gameObject, true);

            var snapValue = EditorPrefs.GetFloat(EditorPreferences.SnapKey, EditorPreferences.SnapValue);
            var snapSize = new Vector3(snapValue, snapValue, snapValue);

            // TODO: when clicking a create new button on scene, do we want to be changing z value??
            // Should we always set z value to same as adjacent node, or should we snap to nearest rounded z?

            var isNodeDeleteModeOn = Event.current.shift;
            var isGridSnapOn = Event.current.control;

            for (int i = 0; i < _rails.Count; i++) {
                var rail = _rails[i];

                RenderRailPath(rail);
                RenderRailNameLabel(rail);
                RenderNodeIndexLabels(rail);

                if (isNodeDeleteModeOn && rail.Nodes.Count > 2) {
                    RenderNodeDeleteButtons(rail);
                } else {
                    RenderNodesPositionHandles(rail);
                    RenderNodesControlPointsPositionHandles(rail, isGridSnapOn);
                    RenderNodeCreateButtons(rail, isGridSnapOn);
                }

            }

            // Sync editor values with scene if rail is displayed in editor
            if (_currentRailIndex != -1) {
                Repaint();
            }
        }

        public void RenderRailPath(Rail rail) {
            var nodes = rail.Nodes;
            if (nodes.Count < 2) {
                return;
            }

            var oldHandleColor = Handles.color;
            var xyColor = _settings.FindProperty("rail_node_tracking_xy_color").colorValue;
            var xColor = _settings.FindProperty("rail_node_tracking_x_color").colorValue;
            var yColor = _settings.FindProperty("rail_node_tracking_y_color").colorValue;
            var width = _settings.FindProperty("rail_width").floatValue;
            var isAntialiasingEnabled = _settings.FindProperty("is_antialiasing_enabled").boolValue;

            var lineTex = new Texture2D(1, 3);

            if (isAntialiasingEnabled) {
                lineTex.SetPixels(new Color[] { new Color(1, 1, 1, 0), new Color(0.75f, 0.75f, 0.75f, 1), new Color(1, 1, 1, 1) }, 0);
            } else {
                lineTex.SetPixels(new Color[] { new Color(1, 1, 1, 1), new Color(1, 1, 1, 1), new Color(1, 1, 1, 1) }, 0);
            }

            for (var i = 0; i < nodes.Count - 1; ++i) {
                var node = nodes[i];
                var nextNode = nodes[i + 1];
                var controlPoints = node.ControlPoints;

                Handles.color = node.TrackingAxis == TrackingAxis.XY ? xyColor : node.TrackingAxis == TrackingAxis.X ? xColor : yColor;

                if (controlPoints.Length < 1) {
                    Handles.DrawAAPolyLine(lineTex, width, node.Position, nextNode.Position);
                } else if (controlPoints.Length == 1) {
                    Handles.DrawBezier(node.Position, nextNode.Position, node.Position + ((controlPoints[0] - node.Position) * 2 / 3), nextNode.Position + ((controlPoints[0] - nextNode.Position) * 2 / 3), Handles.color, lineTex, width);
                } else {
                    Handles.DrawBezier(node.Position, nextNode.Position, controlPoints[0], controlPoints[1], Handles.color, lineTex, width);
                }
            }

            Handles.color = oldHandleColor;
        }

        public void RenderRailNameLabel(Rail rail) {
            var nodes = rail.Nodes;

            if (nodes.Count < 1) {
                return;
            }

            var color = _settings.FindProperty("rail_name_text_color").colorValue;
            var backgroundColor = _settings.FindProperty("rail_name_text_background_color").colorValue;
            var textSize = _settings.FindProperty("rail_name_text_size").intValue;
            var size = _settings.FindProperty("rail_node_handle_size").floatValue * HandleUtility.GetHandleSize(Vector3.zero);
            var labelOffset = new Vector3(size, -size * 1.5f, 0f);

            RenderTextAtPosition(rail.gameObject.name, nodes[0].Position + labelOffset, color, backgroundColor, textSize);
        }

        public void RenderNodeIndexLabels(Rail rail) {
            var nodes = rail.Nodes;

            var color = _settings.FindProperty("rail_node_index_text_color").colorValue;
            var backgroundColor = _settings.FindProperty("rail_node_index_text_background_color").colorValue;
            var textSize = _settings.FindProperty("rail_node_index_text_size").intValue;
            var size = _settings.FindProperty("rail_node_handle_size").floatValue * HandleUtility.GetHandleSize(Vector3.zero);

            var labelOffset = new Vector3(-size, -size * 1.5f, 0f);

            for (int i = 0; i < nodes.Count; ++i) {
                RenderTextAtPosition(i.ToString(), nodes[i].Position + labelOffset, color, backgroundColor, textSize);
            }
        }

        public void RenderTextAtPosition(string text, Vector2 position, Color color, Color backgroundColor, int size) {
            GUIStyle style = new GUIStyle("Label");
            style.fontSize = size;
            style.normal.textColor = color;
            style.normal.background = new Texture2D(1, 1);
            style.normal.background.SetPixels(new Color[] { backgroundColor });
            Handles.Label(position, text, style);
        }

        public void RenderNodeDeleteButtons(Rail rail) {
            var nodes = rail.Nodes;

            var oldHandleColor = Handles.color;
            Handles.color = _settings.FindProperty("rail_node_delete_button_color").colorValue;
            var size = _settings.FindProperty("rail_node_handle_size").floatValue * HandleUtility.GetHandleSize(Vector3.zero);

            for (int i = 0; i < nodes.Count; ++i) {
                if (Handles.Button(nodes[i].Position, Quaternion.identity, size, size, Handles.DotHandleCap)) {
                    RemoveRailNode(rail, i);
                }
            }

            Handles.color = oldHandleColor;
        }

        public void RenderNodeCreateButtons(Rail rail, bool isGridSnapOn) {
            // TODO: make first and last buttons appear past end of rail, dependent on direction,
            // not just at "buttonOffset"

            // TODO: when clicking button that is between 2 nodes, the new node should inherit
            // the curve type of the previous node, and should set its final control point to the same value
            // as the prev nodes final control point, the first control point should be
            // calculated from the prev nodes control point too
            // also, the prev node's final control point should be moved halfway back
            // i.e. if a large U shape line had the button clicked to add a node inbetween it,
            // it should turn into a W shaped line.

            // This also applies when creating nodes in the editor.

            // Also, when a new node is created and changed to cubic or quadratic curve, set sensible initial values
            // for control point positions.

            // TODO: render mid segment buttons halfway along curve

            var oldHandleColor = Handles.color;
            Handles.color = _settings.FindProperty("rail_node_create_button_color").colorValue;
            var size = _settings.FindProperty("rail_node_create_button_size").floatValue * HandleUtility.GetHandleSize(Vector3.zero);
            var snapSize = _settings.FindProperty("grid_snap_size").vector3Value;

            var nodes = rail.Nodes;
            var buttonOffsetSize = 4f * size;
            var buttonOffset = isGridSnapOn
                ? new Vector3(
                    Mathf.Max(buttonOffsetSize, Mathf.Round(buttonOffsetSize / snapSize.x) * snapSize.x),
                    Mathf.Max(buttonOffsetSize, Mathf.Round(buttonOffsetSize / snapSize.y) * snapSize.y),
                    Mathf.Max(buttonOffsetSize, Mathf.Round(buttonOffsetSize / snapSize.z) * snapSize.z))
                : new Vector3(buttonOffsetSize, buttonOffsetSize, buttonOffsetSize);

            for (int i = 0; i < nodes.Count; i++) {

                var node = nodes[i];

                if (i == 0) {
                    var pos = nodes[i].Position - new Vector3(buttonOffset.x, buttonOffset.y, 0);
                    if (Handles.Button(pos, Quaternion.identity, size, size, Handles.RectangleHandleCap)) {
                        InsertRailNode(rail, 0, pos);
                    }
                }

                if (i < nodes.Count - 1) {
                    var pos = node.ControlPoints.Length > 1
                        ? CurveUtilities.GetCubicInterpolatedPoint(node.Position, node.ControlPoints[0], node.ControlPoints[1], nodes[i + 1].Position, 0.5f)
                        : node.ControlPoints.Length == 1
                        ? CurveUtilities.GetQuadraticInterpolatedPoint(node.Position, node.ControlPoints[0], nodes[i + 1].Position, 0.5f)
                        : (nodes[i].Position + nodes[i + 1].Position) / 2;

                    if (isGridSnapOn) {
                        pos.x = Mathf.Round(pos.x / snapSize.x) * snapSize.x;
                        pos.y = Mathf.Round(pos.y / snapSize.y) * snapSize.y;
                        pos.z = Mathf.Round(pos.z / snapSize.z) * snapSize.z;
                    }

                    if (Handles.Button(pos, Quaternion.identity, size, size, Handles.RectangleHandleCap)) {
                        InsertRailNode(rail, i + 1, pos);
                    }
                }

                if (i == nodes.Count - 1) {
                    var pos = nodes[i].Position + new Vector3(buttonOffset.x, buttonOffset.y, 0);
                    if (Handles.Button(pos, Quaternion.identity, size, size, Handles.RectangleHandleCap)) {
                        InsertRailNode(rail, nodes.Count, pos);
                    }
                }
            }

            Handles.color = oldHandleColor;

        }

        public void RenderNodesControlPointsPositionHandles(Rail rail, bool isGridSnapOn) {
            var oldHandleColor = Handles.color;

            var quadraticHandleColor = _settings.FindProperty("quadratic_control_point_handle_color").colorValue;
            var cubicHandle1Color = _settings.FindProperty("cubic_control_point_1_handle_color").colorValue;
            var cubicHandle2Color = _settings.FindProperty("cubic_control_point_2_handle_color").colorValue;
            var line1Color = _settings.FindProperty("control_point_1_line_color").colorValue;
            var line2Color = _settings.FindProperty("control_point_2_line_color").colorValue;

            var size = _settings.FindProperty("control_point_handle_size").floatValue * HandleUtility.GetHandleSize(Vector3.zero);
            var width = _settings.FindProperty("control_point_line_width").floatValue;
            var snapSize = _settings.FindProperty("grid_snap_size").vector3Value;

            var nodes = rail.Nodes;

            var isAntialiasingEnabled = _settings.FindProperty("is_antialiasing_enabled").boolValue;

            var lineTex = new Texture2D(1, 3);

            if (isAntialiasingEnabled) {
                lineTex.SetPixels(new Color[] { new Color(1, 1, 1, 0), new Color(0.75f, 0.75f, 0.75f, 1), new Color(1, 1, 1, 1) }, 0);
            } else {
                lineTex.SetPixels(new Color[] { new Color(1, 1, 1, 1), new Color(1, 1, 1, 1), new Color(1, 1, 1, 1) }, 0);
            }

            for (int i = 0; i < nodes.Count - 1; ++i) {
                var node = nodes[i];
                var nextNode = nodes[i + 1];

                if (node.ControlPoints.Length == 1) {

                    Handles.color = quadraticHandleColor;
                    var newControlPoint0 = Handles.FreeMoveHandle(node.ControlPoints[0], Quaternion.identity, size, snapSize, Handles.RectangleHandleCap);
                    if (node.ControlPoints[0] != newControlPoint0) {
                        Undo.RecordObject(rail, "Move control point");
                        node.ControlPoints[0] = newControlPoint0;
                    }

                    Handles.color = line1Color;
                    Handles.DrawAAPolyLine(lineTex, width, node.Position, node.ControlPoints[0]);
                    Handles.color = line2Color;
                    Handles.DrawAAPolyLine(lineTex, width, nextNode.Position, node.ControlPoints[0]);

                } else if (node.ControlPoints.Length > 1) {

                    Handles.color = cubicHandle1Color;
                    var newControlPoint0 = Handles.FreeMoveHandle(node.ControlPoints[0], Quaternion.identity, size, snapSize, Handles.RectangleHandleCap);
                    if (node.ControlPoints[0] != newControlPoint0) {
                        Undo.RecordObject(rail, "Move control point");
                        node.ControlPoints[0] = newControlPoint0;
                    }

                    Handles.color = line1Color;
                    Handles.DrawAAPolyLine(lineTex, width, node.Position, node.ControlPoints[0]);
                    Handles.color = cubicHandle2Color;

                    var newControlPoint1 = Handles.FreeMoveHandle(node.ControlPoints[1], Quaternion.identity, size, snapSize, Handles.RectangleHandleCap);
                    if (node.ControlPoints[1] != newControlPoint1) {
                        Undo.RecordObject(rail, "Move control point");
                        node.ControlPoints[1] = newControlPoint1;
                    }

                    Handles.color = line2Color;
                    Handles.DrawAAPolyLine(lineTex, width, nextNode.Position, node.ControlPoints[1]);
                }
            }

            Handles.color = oldHandleColor;
        }

        public void RenderNodesPositionHandles(Rail rail) {
            var nodes = rail.Nodes;

            var oldHandleColor = Handles.color;
            Handles.color = _settings.FindProperty("rail_node_handle_color").colorValue;
            var size = _settings.FindProperty("rail_node_handle_size").floatValue * HandleUtility.GetHandleSize(Vector3.zero);
            var snapSize = _settings.FindProperty("grid_snap_size").vector3Value;

            for (int i = 0; i < nodes.Count; ++i) {
                var node = nodes[i];

                Vector3 newNodePosition = Handles.FreeMoveHandle(nodes[i].Position, Quaternion.identity, size, snapSize, Handles.RectangleHandleCap);
                if (nodes[i].Position != newNodePosition) {
                    Undo.RecordObject(rail, "Move node");
                    nodes[i].Position = newNodePosition;
                }
            }

            Handles.color = oldHandleColor;
        }

        public void AddRailObjectAsChild(GameObject parentObject, int newIndex) {
            var obj = new GameObject();
            obj.transform.parent = parentObject.transform;
            obj.transform.position = parentObject.transform.position;
            obj.name = "Rail " + newIndex.ToString();

            var rail = obj.AddComponent<Rail>();
            Vector3 node1Pos = GUIUtilities.GetRoundedScenePivot();

            InsertRailNode(rail, 0, node1Pos);
            InsertRailNode(rail, 1, node1Pos + new Vector3(10f, 0f, 0f));

            Undo.RegisterCreatedObjectUndo(obj, "Add Rail Object");
        }

        public void InsertRailNode(Rail rail, int index, Vector3 position) {
            var nodes = rail.Nodes;

            var defaultTrackingAxis = (TrackingAxis)_settings.FindProperty("rail_node_default_tracking_axis").enumValueIndex;
            var shouldInheritTrackingAxis = _settings.FindProperty("on_create_rail_node_inherit_tracking_axis").boolValue;
            var defaultCurveType = (CurveType)_settings.FindProperty("rail_node_default_curve_type").enumValueIndex;
            var shouldInheritCurveType = _settings.FindProperty("on_create_rail_node_inherit_curve_type").boolValue;

            var newNode = new RailNode() {
                Position = position
            };

            Undo.RecordObject(rail, "Insert rail node");

            if (nodes.Count > 0) {
                if (index == nodes.Count) {
                    nodes[index - 1].ControlPoints = CreateControlPoints(nodes[nodes.Count - 1].Position, position, shouldInheritCurveType && nodes.Count > 1 ? nodes[index - 2].CurveType : defaultCurveType);
                    nodes[index - 1].TrackingAxis = shouldInheritTrackingAxis && nodes.Count > 1 ? nodes[index - 2].TrackingAxis : defaultTrackingAxis;
                } else if (index == 0) {
                    newNode.ControlPoints = CreateControlPoints(position, nodes[index].Position, shouldInheritCurveType ? nodes[0].CurveType : defaultCurveType);
                    newNode.TrackingAxis = shouldInheritTrackingAxis ? nodes[0].TrackingAxis : defaultTrackingAxis;
                } else {
                    newNode.ControlPoints = CreateControlPoints(position, nodes[index].Position, shouldInheritCurveType ? nodes[index - 1].CurveType : defaultCurveType);
                    newNode.TrackingAxis = shouldInheritTrackingAxis ? nodes[index - 1].TrackingAxis : defaultTrackingAxis;
                }
            } else {
                newNode.ControlPoints = CreateControlPoints(position, position + new Vector3(10f, 0f, 0f), defaultCurveType);
                newNode.TrackingAxis = defaultTrackingAxis;
            }

            if (index == nodes.Count) {
                nodes.Add(newNode);
            } else {
                nodes.Insert(index, newNode);
            }
        }

        public Vector3[] CreateControlPoints(Vector3 a0, Vector3 a1, CurveType curveType) {
            if (curveType == CurveType.Linear) {
                return new Vector3[0];
            } else if (curveType == CurveType.Quadratic) {
                return new Vector3[1] {
                ((a0 + a1) / 2) + (Vector3.Cross(a0, a1).normalized * 2)
                };
            } else {
                return new Vector3[2] {
                    ((a0 + a1) * 0.25f) + (Vector3.Cross(a0, a1) / 2),
                    ((a0 + a1) * 0.75f) + (Vector3.Cross(a0, a1) / 2)
                };
            }
        }

        public void RemoveRailNode(Rail rail, int i) {
            Undo.RecordObject(rail, "Delete rail node");
            rail.Nodes.RemoveAt(i);
        }

        public void UpdateRailNodeCurve(RailNode node, CurveType curveType) {
            var currentControlPoints = node.ControlPoints;

            if (curveType == CurveType.Linear) {
                node.ControlPoints = new Vector3[0];
            } else if (curveType == CurveType.Quadratic) {
                if (node.ControlPoints.Length > 0) {
                node.ControlPoints = new Vector3[] {
                node.ControlPoints[0]
                    };
                } else {
                    // TODO: create new control point at appropriate position
                    node.ControlPoints = new Vector3[] {
                        Vector3.zero
                    };
                }
            } else {
                if (node.ControlPoints.Length > 1) {
                    node.ControlPoints = new Vector3[] {
                        node.ControlPoints[0],
                        node.ControlPoints[1]
                    };
                } else if (node.ControlPoints.Length > 0) {
                    node.ControlPoints = new Vector3[] {
                        node.ControlPoints[0],
                        Vector3.zero
                    };
                } else {
                    // TODO: create new control point at appropriate position
                    node.ControlPoints = new Vector3[] {
                        Vector3.zero,
                        Vector3.zero,
                    };
                }
            }
        }

        public override void OnInspectorGUI() {
            var railManager = (RailManager)target;
            if (railManager == null) {
                return;
            }

            _rails = Utilities.GetRailsFromChildren(railManager.gameObject, true);

            // Prevents index out of range exceptions if the adding of a rail is undone
            // while its values are displayed in the editor
            if (_currentRailIndex >= _rails.Count) {
                _currentRailIndex = -1;
            }

            if (_currentRailIndex == -1 && _rails.Count > 0) {
                _currentRailIndex = 0;
            }

            if (_rails.Count < 1) {
                _viewType = ViewType.Position;
            }

            // Occurs when values have been changed that are represented visually on the Scene View
            if (_repaintScene) {
                SceneView.RepaintAll();
                _repaintScene = false;
            }

            // Editor Layout

            EditorGUILayout.Space();
            EditorGUILayout.Space();

            EditorGUILayout.BeginHorizontal();

            AddNewRailButton(railManager);

            if (_rails.Count > 0) {
                RenderRailPopup();
            } else {
                RenderHelpText();
            }

            if (_rails.Count > 0 && _currentRailIndex > -1) {
                RenderActionButtons();
            }

            EditorGUILayout.EndHorizontal();

            if (_rails.Count > 0 && _currentRailIndex > -1) {
                EditorGUILayout.Space();
                EditorGUILayout.BeginHorizontal();
                RenderTabs();
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.Space();

                if (_viewType == ViewType.Advanced) {
                    RenderAdvancedTab();
                } else if (_viewType == ViewType.Curve) {
                    RenderCurveTab();
                } else {
                    RenderPositionTab();
                }
            }

            EditorGUILayout.Space();
            EditorGUILayout.Space();
        }

        private void RenderHelpText() {
            GUILayout.BeginVertical();
            var headerStyle = new GUIStyle("Label") {
                fontSize = 13,
                alignment = TextAnchor.MiddleCenter
            };
            GUILayout.Label("Looks like you don't have any rails yet.", headerStyle);

            var bodyStyle = new GUIStyle("Label") {
                fontSize = 11,
                alignment = TextAnchor.MiddleCenter
            };
            GUILayout.Label("Add one using the 'New Rail' button.", bodyStyle);

            GUILayout.EndVertical();
        }

        /// <summary>Creates a Button that adds a child object with a Rail component to the game object</summary>
        /// <param name="railManager">The RailManager component selected in the Inspector</param>
        private void AddNewRailButton(RailManager railManager) {
            if (EditorApplication.isPlaying) {
                GUI.enabled = false;
            }

            _content = new GUIContent("New Rail", "Add a new rail object to the scene");
            if (GUILayout.Button(_content, GUILayout.Width(96f), GUILayout.Height(24f))) {
                var nameIndexes = new int[_rails.Count];
                for (int i = 0; i < _rails.Count; ++i) {
                    var name = _rails[i].name;
                    if (GUIUtilities.RailNameRegex.IsMatch(name)) {
                        if (int.TryParse(name.Split(' ')[1], out int res)) {
                            nameIndexes[i] = res;
                        }
                    }
                }

                var index = nameIndexes.Length < 1 ? 0 : nameIndexes.Max() + 1;

                AddRailObjectAsChild(railManager.gameObject, index);
            }

            GUI.enabled = true;
        }

        private void RenderRailPopup() {
            var railNames = new string[_rails.Count];
            for (var i = 0; i < _rails.Count; ++i) {
                railNames[i] = _rails[i].name;
            }

            var prevFontSize = EditorStyles.popup.fontSize;
            var prevFixedHeight = EditorStyles.popup.fixedHeight;

            EditorStyles.popup.fontSize = 17;
            EditorStyles.popup.fixedHeight = 26f;

            var railIndex = EditorGUILayout.Popup(_currentRailIndex, railNames, GUILayout.Height(24f));
            if (_currentRailIndex != railIndex) {
                _currentRailIndex = railIndex;
            }

            EditorStyles.popup.fontSize = prevFontSize;
            EditorStyles.popup.fixedHeight = prevFixedHeight;
        }

        private void RenderActionButtons() {
            var rail = _rails[_currentRailIndex];

            // Button to find rail in Scene View
            if (GUILayout.Button(new GUIContent("Show", "Move the scene view to this rail's position"), GUILayout.Height(24f))) {
                FindInScene(rail);
            }

            // Button to delete rail from Scene
            if (GUILayout.Button(new GUIContent("Delete", "Remove this rail's game object from the scene"), GUILayout.Height(24f))) {
                RemoveRail(rail);
            }
        }

        /// <summary>Moves the Scene View to the specified rail</summary>
        /// <param name="rail">The rail to find in Scene</param>
        private void FindInScene(Rail rail) {
            if (rail.Nodes.Count > 1 && SceneView.lastActiveSceneView != null) {
                float sceneViewHeight = 0f;
                float sceneViewPadding = 1.5f;
                float railDisplacementX = Mathf.Abs(rail.Nodes[0].Position.x - rail.Nodes[rail.Nodes.Count - 1].Position.x);
                float railDisplacementY = Mathf.Abs(rail.Nodes[0].Position.y - rail.Nodes[rail.Nodes.Count - 1].Position.y);
                if (railDisplacementX != 0f || railDisplacementY != 0f) {
                    if (railDisplacementX / SceneView.lastActiveSceneView.camera.aspect > railDisplacementY)
                        sceneViewHeight = railDisplacementX / SceneView.lastActiveSceneView.camera.aspect;
                    else
                        sceneViewHeight = railDisplacementY;

                    if (sceneViewHeight != 0)
                        SceneView.lastActiveSceneView.size = sceneViewHeight * sceneViewPadding;
                }
                SceneView.lastActiveSceneView.pivot = (rail.Nodes[0].Position + rail.Nodes[rail.Nodes.Count - 1].Position) * 0.5f;
            }
        }

        /// <summary>Destroys a game object with the specified Rail component attached</summary>
        /// <param name="rail">The Rail component whose game object to destroy</param>
        private void RemoveRail(Rail rail) {
            if (rail.Nodes.Count < 3 || EditorUtility.DisplayDialog("Remove Rail?", "Do you really want to remove " + rail.gameObject.name + " from the scene?", "Remove", "Cancel")) {
                _currentRailIndex = _currentRailIndex == 0 && _rails.Count > 1 ? 0 : _currentRailIndex - 1;
                GUIUtilities.RemoveChildObject(rail.gameObject);
            }
        }

        private void RenderTabs() {
            var oldGUIColor = GUI.color;
            var activeColor = new Color32(154, 181, 217, 255);

            if (_viewType == ViewType.Position) {
                GUI.color = activeColor;
            }

            if (GUILayout.Button(new GUIContent("Position", "Show position editor"), EditorStyles.miniButtonLeft, GUILayout.Height(18f))) {
                _viewType = ViewType.Position;
            }

            if (_viewType == ViewType.Curve) {
                GUI.color = activeColor;
            } else {
                GUI.color = oldGUIColor;
            }

            if (GUILayout.Button(new GUIContent("Curve", "Show curve editor"), EditorStyles.miniButtonMid, GUILayout.Height(18f))) {
                _viewType = ViewType.Curve;
            }

            if (_viewType == ViewType.Advanced) {
                GUI.color = activeColor;
            } else {
                GUI.color = oldGUIColor;
            }

            if (GUILayout.Button(new GUIContent("Advanced", "Show advanced editor"), EditorStyles.miniButtonRight, GUILayout.Height(18f))) {
                _viewType = ViewType.Advanced;
            }

            GUI.color = oldGUIColor;
        }

        private void RenderPositionTab() {
            if (_currentRailIndex < 0) {
                return;
            }

            var rail = _rails[_currentRailIndex];

            if (rail == null) {
                return;
            }

            // Column Labels
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Node", GUILayout.Width(30f));
            EditorGUILayout.LabelField("", GUILayout.Width(18f));
            EditorGUILayout.LabelField("Position", GUILayout.MinWidth(120f));
            EditorGUILayout.LabelField("", GUILayout.Width(36f));
            EditorGUILayout.EndHorizontal();

            var nodes = rail.Nodes;

            for (int i = 0; i < nodes.Count; ++i) {
                var node = nodes[i];
                EditorGUILayout.BeginHorizontal();

                // Row Label
                EditorGUILayout.LabelField(i.ToString(), GUILayout.Width(30f));

                if (GUILayout.Button(new GUIContent("\u002b", "Insert node before"), EditorStyles.miniButton, GUILayout.Width(18f))) {
                    var newNodePos = i == 0
                        ? nodes[i].Position - new Vector3(2f, 2f, 0f)
                        : (nodes[i].Position + nodes[i - 1].Position) * 0.5f;

                    Undo.RecordObject(rail, "Add rail node");
                    InsertRailNode(rail, i, newNodePos);
                    _repaintScene = true;
                }

                // Position Start
                var newNodePosition = EditorGUILayout.Vector3Field(GUIContent.none, node.Position, GUILayout.MinWidth(120f));
                if (node.Position != newNodePosition) {
                    Undo.RecordObject(rail, "Move rail node");
                    node.Position = newNodePosition;
                    _repaintScene = true;
                }

                if (GUILayout.Button(new GUIContent("\u002b", "Insert node after"), EditorStyles.miniButton, GUILayout.Width(18f))) {
                    var newNodePos = i == nodes.Count - 1
                        ? nodes[i].Position + new Vector3(2f, 2f, 0f)
                        : (nodes[i].Position + nodes[i + 1].Position) * 0.5f;

                    Undo.RecordObject(rail, "Add rail node");
                    InsertRailNode(rail, i + 1, newNodePos);
                    _repaintScene = true;
                }

                if (nodes.Count > 2 && GUILayout.Button(new GUIContent("\u2212", "Delete node"), EditorStyles.miniButton, GUILayout.Width(18f))) {
                    RemoveRailNode(rail, i);
                    _repaintScene = true;
                }

                EditorGUILayout.EndHorizontal();
            }
        }

        private void RenderCurveTab() {
            if (_currentRailIndex < 0) {
                return;
            }

            var rail = _rails[_currentRailIndex];

            if (rail == null) {
                return;
            }

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Node", GUILayout.Width(30f));
            EditorGUILayout.LabelField("Curve", GUILayout.Width(75f));
            EditorGUILayout.EndHorizontal();

            var curveTypes = CurveType.GetValues(typeof(CurveType))
                .Cast<int>()
                .Select(x => ((CurveType)x).ToString())
                .ToArray();

            List<RailNode> nodes = rail.Nodes;

            for (int i = 0; i < nodes.Count - 1; ++i) {
                var node = nodes[i];
                EditorGUILayout.BeginHorizontal();

                EditorGUILayout.LabelField(i.ToString(), GUILayout.Width(30f));

                var controlPointClampedLength = Mathf.Clamp(node.ControlPoints.Length, 0, 2);

                var newCurveType = (int)EditorGUILayout.Popup(controlPointClampedLength, curveTypes, GUILayout.Width(75f));
                if (node.ControlPoints.Length != newCurveType) {
                    Undo.RecordObject(rail, "Change node curve type");
                    UpdateRailNodeCurve(node, (CurveType)newCurveType);
                    _repaintScene = true;
                }

                var bodyStyle = new GUIStyle("Label") {
                    fontSize = 11,
                    alignment = TextAnchor.MiddleCenter
                };

                if (node.ControlPoints.Length < 1) {
                    GUILayout.Label("No control points", bodyStyle);
                } else if (node.ControlPoints.Length == 1) {
                    var newControlPoint0 = EditorGUILayout.Vector3Field(GUIContent.none, node.ControlPoints[0], GUILayout.MinWidth(120f));
                    if (node.ControlPoints[0] != newControlPoint0) {
                        Undo.RecordObject(rail, "Move control point");
                        node.ControlPoints[0] = newControlPoint0;
                        _repaintScene = true;
                    }

                    GUILayout.Label("No second control point", bodyStyle);
                } else {
                    var newControlPoint0 = EditorGUILayout.Vector3Field(GUIContent.none, node.ControlPoints[0], GUILayout.MinWidth(120f));
                    if (node.ControlPoints[0] != newControlPoint0) {
                        Undo.RecordObject(rail, "Move control point");
                        node.ControlPoints[0] = newControlPoint0;
                        _repaintScene = true;
                    }

                    var newControlPoint1 = EditorGUILayout.Vector3Field(GUIContent.none, node.ControlPoints[1], GUILayout.MinWidth(120f));
                    if (node.ControlPoints[1] != newControlPoint1) {
                        Undo.RecordObject(rail, "Move control point");
                        node.ControlPoints[1] = newControlPoint1;
                        _repaintScene = true;
                    }
                }

                EditorGUILayout.EndHorizontal();
            }
        }

        private void RenderAdvancedTab() {
            if (_currentRailIndex < 0) {
                return;
            }

            var rail = _rails[_currentRailIndex];

            if (rail == null) {
                return;
            }

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Node", GUILayout.Width(30f));
            EditorGUILayout.LabelField("Tracking", GUILayout.Width(60f));
            EditorGUILayout.EndHorizontal();

            var xyColor = _settings.FindProperty("rail_node_tracking_xy_color").colorValue;
            var xColor = _settings.FindProperty("rail_node_tracking_x_color").colorValue;
            var yColor = _settings.FindProperty("rail_node_tracking_y_color").colorValue;

            var nodes = rail.Nodes;

            for (int i = 0; i < nodes.Count - 1; ++i) {
                var node = nodes[i];
                EditorGUILayout.BeginHorizontal();

                EditorGUILayout.LabelField(i.ToString(), GUILayout.Width(30f));

                var oldGUIColor = GUI.color;
                GUI.color = node.TrackingAxis == TrackingAxis.XY
                    ? xyColor
                    : node.TrackingAxis == TrackingAxis.X
                    ? xColor
                    : yColor;

                var newTrackingAxis = (TrackingAxis)EditorGUILayout.EnumPopup(node.TrackingAxis, GUILayout.Width(60f));
                if (node.TrackingAxis != newTrackingAxis) {
                    Undo.RecordObject(rail, "Change node tracking axis");
                    node.TrackingAxis = newTrackingAxis;
                    _repaintScene = true;
                }

                GUI.color = oldGUIColor;

                EditorGUILayout.EndHorizontal();
            }
        }
    }
}
