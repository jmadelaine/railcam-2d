using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace Railcam2D {

    public enum TabViewType {
        Nodes,
        Effects
    }

    [CustomEditor(typeof(RailManager))]
    public class RailManagerEditor : Editor {
        public static Regex RailNameRegex = new Regex(@"^Rail [\d]+$");
        private static EditorApplication.CallbackFunction callbackRemoveObject = new EditorApplication.CallbackFunction(DestroyImmediate);
        private static GameObject railObjectToDestroy;
        private Rail[] _rails;
        private Rail _rail;
        private List<Effect> _effects = new List<Effect>();
        private ReorderableList _effectsList;
        private List<Node> _nodes = new List<Node>();
        private ReorderableList _nodesList;
        private bool _shouldRepaintScene;
        private TabViewType _currentTabViewType;
        private SerializedObject _settings;

        public void OnEnable() {
            _settings = Railcam2DSettings.GetSerializedSettings();

            _rails = RailUtilities.GetRails();
            _rail = _rails.Length > 0 ? _rails[0] : null;

            if (_rail != null) {
                _nodes = _rail.Nodes;
                _effects = _rail.Effects;
            }

            _nodesList = new ReorderableList(_nodes, typeof(Node)) {
                headerHeight = 0,
                    onAddCallback = (list) => {
                        var nodes = _rail.Nodes;
                        AddNode(_rail, nodes.Count, nodes[nodes.Count - 1].Position + new Vector2(10f, 10f));
                        _shouldRepaintScene = true;
                    },
                    onRemoveCallback = (list) => {
                        RemoveNode(_rail, list.index);
                    },
                    onCanRemoveCallback = (list) => {
                        return _rail.Nodes.Count > 2;
                    },
                    onReorderCallbackWithDetails = (list, oldIndex, newIndex) => {
                        // list has already been reordered, so we need to reverse the reorder,
                        // then reorder again but utilizing ability to undo.
                        var oldNode = _rail.Nodes[newIndex];
                        _rail.Nodes.RemoveAt(newIndex);
                        _rail.Nodes.Insert(oldIndex, oldNode);
                        SetNodeOrder(_rail, oldIndex, newIndex);
                    },
                    drawElementCallback = (rect, index, isActive, isFocused) => {
                        rect.y += 4;

                        var node = (Node)_nodesList.list[index];

                        // var nodeLabels = new List<GUIContent>();
                        // if (_rails.Length > 0 && _railIndex > -1) {
                        //     for (int i = 0; i < _rail.Nodes.Count - 1; ++i) {
                        //         nodeLabels.Add(new GUIContent(i.ToString()));
                        //     }
                        // }

                        var xyColor = _settings.FindProperty("rail_node_follow_xy_color").colorValue;
                        var xColor = _settings.FindProperty("rail_node_follow_x_color").colorValue;
                        var yColor = _settings.FindProperty("rail_node_follow_y_color").colorValue;

                        var oldGUIColor = GUI.color;
                        GUI.color = node.FollowAxis == FollowAxis.XY
                            ? xyColor
                            : node.FollowAxis == FollowAxis.X
                            ? xColor
                            : yColor;

                        EditorGUI.PrefixLabel(new Rect(rect.x, rect.y, 80, 10), new GUIContent("Follow Axis", ""));
                        var newFollowAxis = (FollowAxis)EditorGUI.EnumPopup(
                            new Rect(
                                rect.x + 80,
                                rect.y,
                                rect.width - 80,
                                EditorGUIUtility.singleLineHeight),
                            node.FollowAxis);
                        if (node.FollowAxis != newFollowAxis) {
                            SetNodeFollowAxis(_rail, node, newFollowAxis);
                        }

                        GUI.color = oldGUIColor;

                        EditorGUI.PrefixLabel(new Rect(rect.x, rect.y + EditorGUIUtility.singleLineHeight + 4, 80, 10), new GUIContent("Position", ""));
                        var newPosition = EditorGUI.Vector2Field(
                            new Rect(
                                rect.x + 80,
                                rect.y + EditorGUIUtility.singleLineHeight + 4,
                                rect.width - 80,
                                EditorGUIUtility.singleLineHeight),
                            "",
                            node.Position);
                        if (node.Position != newPosition) {
                            SetNodePosition(_rail, node, newPosition);
                        }

                        EditorGUI.PrefixLabel(new Rect(rect.x, rect.y + (EditorGUIUtility.singleLineHeight + 4) * 2, 80, 10), new GUIContent("Curve Type", ""));
                        var newCurveType = (CurveType)EditorGUI.EnumPopup(new Rect(
                                rect.x + 80,
                                rect.y + (EditorGUIUtility.singleLineHeight + 4) * 2,
                                rect.width - 80,
                                EditorGUIUtility.singleLineHeight),
                            node.CurveType);
                        if (node.CurveType != newCurveType) {
                            SetNodeCurveType(_rail, node, newCurveType);
                        }

                        if (node.CurveType == CurveType.Quadratic) {
                            EditorGUI.PrefixLabel(new Rect(rect.x, rect.y + (EditorGUIUtility.singleLineHeight + 4) * 3, 80, 10), new GUIContent("CP Pos", ""));
                            var newCurveControlPoint = EditorGUI.Vector2Field(new Rect(
                                    rect.x + 80,
                                    rect.y + (EditorGUIUtility.singleLineHeight + 4) * 3,
                                    rect.width - 80,
                                    EditorGUIUtility.singleLineHeight),
                                "",
                                node.CurveControlPoint);
                            if (node.CurveControlPoint != newCurveControlPoint) {
                                SetNodeCurveControlPoint(_rail, node, newCurveControlPoint);
                            }
                        }
                    }
            };

            _effectsList = new ReorderableList(_effects, typeof(Effect)) {
                headerHeight = 0,
                    onAddCallback = (list) => {
                        AddEffect(_rail);
                    },
                    onRemoveCallback = (list) => {
                        RemoveEffect(_rail, list.index);
                    },
                    onReorderCallbackWithDetails = (list, oldIndex, newIndex) => {
                        // list has already been reordered, so we need to reverse the reorder,
                        // then reorder again but utilizing ability to undo.
                        var oldEffect = _rail.Effects[newIndex];
                        _rail.Effects.RemoveAt(newIndex);
                        _rail.Effects.Insert(oldIndex, oldEffect);
                        SetEffectOrder(_rail, oldIndex, newIndex);
                    },
                    drawElementCallback = (rect, index, isActive, isFocused) => {
                        rect.y += 4;

                        var effect = (Effect)_effectsList.list[index];

                        var nodeLabels = new List<GUIContent>() {
                            new GUIContent("-")
                        };
                        for (int i = 0; i < _rail.Nodes.Count; ++i) {
                            nodeLabels.Add(new GUIContent(i.ToString()));
                        }

                        EditorGUI.PrefixLabel(new Rect(rect.x, rect.y, 80, 10), new GUIContent("Active", ""));
                        var newActive = EditorGUI.Toggle(
                            new Rect(
                                rect.x + 80,
                                rect.y,
                                16,
                                EditorGUIUtility.singleLineHeight),
                            effect.Active);
                        if (effect.Active != newActive) {
                            SetEffectActive(_rail, effect, newActive);
                        }

                        var nodeIndexPlusOne = effect.NodeIndex + 1;
                        EditorGUI.PrefixLabel(new Rect(rect.x, rect.y + EditorGUIUtility.singleLineHeight + 4, 80, 10), new GUIContent("Node", ""));
                        var newNodeIndexPlusOne = EditorGUI.Popup(
                            new Rect(
                                rect.x + 80,
                                rect.y + EditorGUIUtility.singleLineHeight + 4,
                                rect.width - 80,
                                EditorGUIUtility.singleLineHeight),
                            nodeIndexPlusOne, nodeLabels.ToArray());
                        if (nodeIndexPlusOne != newNodeIndexPlusOne) {
                            SetEffectNode(_rail, effect, newNodeIndexPlusOne - 1);
                        }

                        EditorGUI.PrefixLabel(new Rect(rect.x, rect.y + (EditorGUIUtility.singleLineHeight + 4) * 2, 80, 10), new GUIContent("Cam Pos", ""));
                        var newCameraPosition = EditorGUI.Slider(new Rect(
                                rect.x + 80,
                                rect.y + (EditorGUIUtility.singleLineHeight + 4) * 2,
                                rect.width - 80,
                                EditorGUIUtility.singleLineHeight),
                            effect.CameraPosition, 0, 1);
                        if (effect.CameraPosition != newCameraPosition) {
                            SetEffectCameraPosition(_rail, effect, newCameraPosition);
                        }

                        EditorGUI.PrefixLabel(new Rect(rect.x, rect.y + (EditorGUIUtility.singleLineHeight + 4) * 3, 80, 10), new GUIContent("Target Pos", ""));
                        var newTargetPosition = EditorGUI.Slider(new Rect(
                                rect.x + 80,
                                rect.y + (EditorGUIUtility.singleLineHeight + 4) * 3,
                                rect.width - 80,
                                EditorGUIUtility.singleLineHeight),
                            effect.TargetPosition, 0, 1);
                        if (effect.TargetPosition != newTargetPosition) {
                            SetEffectTargetPosition(_rail, effect, newTargetPosition);
                        }
                    }
            };
        }

        public void OnSceneGUI() {
            _rails = RailUtilities.GetRails();

            var isNodeDeleteModeOn = Event.current.shift;
            var isGridSnapOn = Event.current.control;

            // TODO: possibly don't render full rail here if not current rail
            // TODO: possibly render an edit button for any rail that is not current rail

            for (int i = 0; i < _rails.Length; i++) {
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
            if (_rail != null) {
                Repaint();
            }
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

        public void RenderRailNameLabel(Rail rail) {
            var nodes = rail.Nodes;

            if (nodes.Count < 1) {
                return;
            }

            var color = _settings.FindProperty("rail_name_text_color").colorValue;
            var backgroundColor = _settings.FindProperty("rail_name_text_background_color").colorValue;
            var textSize = _settings.FindProperty("rail_name_text_size").intValue;
            var size = _settings.FindProperty("rail_node_handle_size").floatValue * HandleUtility.GetHandleSize(Vector2.zero);
            var labelOffset = new Vector3(size, -size * 1.5f, 0);
            var posV3 = new Vector3(nodes[0].Position.x, nodes[0].Position.y, rail.gameObject.transform.position.z) + labelOffset;

            RenderTextAtPosition(rail.gameObject.name, posV3, color, backgroundColor, textSize);
        }

        public void RenderNodeIndexLabels(Rail rail) {
            var nodes = rail.Nodes;

            var color = _settings.FindProperty("rail_node_index_text_color").colorValue;
            var backgroundColor = _settings.FindProperty("rail_node_index_text_background_color").colorValue;
            var textSize = _settings.FindProperty("rail_node_index_text_size").intValue;
            var size = _settings.FindProperty("rail_node_handle_size").floatValue * HandleUtility.GetHandleSize(Vector2.zero);
            var labelOffset = new Vector3(-size, -size * 1.5f, 0);

            for (int i = 0; i < nodes.Count; ++i) {
                var posV3 = new Vector3(nodes[i].Position.x, nodes[i].Position.y, rail.gameObject.transform.position.z) + labelOffset;
                RenderTextAtPosition(i.ToString(), posV3, color, backgroundColor, textSize);
            }
        }

        public void RenderTextAtPosition(string text, Vector3 position, Color color, Color backgroundColor, int size) {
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
            var size = _settings.FindProperty("rail_node_handle_size").floatValue * HandleUtility.GetHandleSize(Vector2.zero);

            var zPos = rail.gameObject.transform.position.z;

            for (int i = 0; i < nodes.Count; ++i) {
                var posV3 = new Vector3(nodes[i].Position.x, nodes[i].Position.y, zPos);
                if (Handles.Button(posV3, Quaternion.identity, size, size, Handles.DotHandleCap)) {
                    RemoveNode(rail, i);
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
            var size = _settings.FindProperty("rail_node_create_button_size").floatValue * HandleUtility.GetHandleSize(Vector2.zero);
            var snapSize = _settings.FindProperty("grid_snap_size").vector2Value;

            var nodes = rail.Nodes;
            var buttonOffsetSize = 4f * size;
            var buttonOffset = isGridSnapOn
                ? new Vector2(
                    Mathf.Max(buttonOffsetSize, Mathf.Round(buttonOffsetSize / snapSize.x) * snapSize.x),
                    Mathf.Max(buttonOffsetSize, Mathf.Round(buttonOffsetSize / snapSize.y) * snapSize.y))
                : new Vector2(buttonOffsetSize, buttonOffsetSize);

            var zPos = rail.gameObject.transform.position.z;

            for (int i = 0; i < nodes.Count; i++) {

                var node = nodes[i];

                if (i == 0) {
                    var pos = nodes[i].Position - new Vector2(buttonOffset.x, buttonOffset.y);
                    var posV3 = new Vector3(pos.x, pos.y, zPos);

                    if (Handles.Button(posV3, Quaternion.identity, size, size, Handles.RectangleHandleCap)) {
                        AddNode(rail, 0, pos);
                    }
                }

                if (i < nodes.Count - 1) {
                    var pos = node.CurveType == CurveType.Quadratic
                        ? QuadraticBezierUtilities.GetPoint(node.Position, node.CurveControlPoint, nodes[i + 1].Position, 0.5f)
                        : (nodes[i].Position + nodes[i + 1].Position) / 2;

                    if (isGridSnapOn) {
                        pos.x = Mathf.Round(pos.x / snapSize.x) * snapSize.x;
                        pos.y = Mathf.Round(pos.y / snapSize.y) * snapSize.y;
                    }

                    var posV3 = new Vector3(pos.x, pos.y, zPos);

                    if (Handles.Button(posV3, Quaternion.identity, size, size, Handles.RectangleHandleCap)) {
                        AddNode(rail, i + 1, pos);
                    }
                }

                if (i == nodes.Count - 1) {
                    var pos = nodes[i].Position + new Vector2(buttonOffset.x, buttonOffset.y);
                    var posV3 = new Vector3(pos.x, pos.y, zPos);
                    if (Handles.Button(posV3, Quaternion.identity, size, size, Handles.RectangleHandleCap)) {
                        AddNode(rail, nodes.Count, pos);
                    }
                }
            }

            Handles.color = oldHandleColor;
        }

        public void RenderNodesControlPointsPositionHandles(Rail rail, bool isGridSnapOn) {
            var oldHandleColor = Handles.color;
            var handleColor = _settings.FindProperty("control_point_handle_color").colorValue;
            var line1Color = _settings.FindProperty("control_point_line_1_color").colorValue;
            var line2Color = _settings.FindProperty("control_point_line_2_color").colorValue;
            var size = _settings.FindProperty("control_point_handle_size").floatValue * HandleUtility.GetHandleSize(Vector2.zero);
            var width = _settings.FindProperty("control_point_line_width").floatValue;
            var snapSize = _settings.FindProperty("grid_snap_size").vector2Value;
            var isAntialiasingEnabled = _settings.FindProperty("is_antialiasing_enabled").boolValue;
            var lineTex = new Texture2D(1, 3);
            var zPos = rail.gameObject.transform.position.z;
            var nodes = rail.Nodes;

            if (isAntialiasingEnabled) {
                lineTex.SetPixels(new Color[] { new Color(1, 1, 1, 0), new Color(0.75f, 0.75f, 0.75f, 1), new Color(1, 1, 1, 1) }, 0);
            } else {
                lineTex.SetPixels(new Color[] { new Color(1, 1, 1, 1), new Color(1, 1, 1, 1), new Color(1, 1, 1, 1) }, 0);
            }

            for (int i = 0; i < nodes.Count - 1; ++i) {
                var node = nodes[i];
                var nextNode = nodes[i + 1];

                if (node.CurveType == CurveType.Quadratic) {
                    var controlPointPosV3 = new Vector3(node.CurveControlPoint.x, node.CurveControlPoint.y, zPos);
                    var nodePosV3 = new Vector3(node.Position.x, node.Position.y, zPos);
                    var nextNodePosV3 = new Vector3(nextNode.Position.x, nextNode.Position.y, zPos);

                    Handles.color = handleColor;
                    var newControlPoint = (Vector2)Handles.FreeMoveHandle(controlPointPosV3, Quaternion.identity, size, snapSize, Handles.CircleHandleCap);
                    if (node.CurveControlPoint != newControlPoint) {
                        SetNodeCurveControlPoint(rail, node, newControlPoint);
                    }
                    Handles.color = line1Color;
                    Handles.DrawAAPolyLine(lineTex, width, nodePosV3, controlPointPosV3);
                    Handles.color = line2Color;
                    Handles.DrawAAPolyLine(lineTex, width, nextNodePosV3, controlPointPosV3);
                }
            }

            Handles.color = oldHandleColor;
        }

        public void RenderNodesPositionHandles(Rail rail) {
            var nodes = rail.Nodes;
            var oldHandleColor = Handles.color;
            Handles.color = _settings.FindProperty("rail_node_handle_color").colorValue;
            var size = _settings.FindProperty("rail_node_handle_size").floatValue * HandleUtility.GetHandleSize(Vector2.zero);
            var snapSize = _settings.FindProperty("grid_snap_size").vector2Value;
            var zPos = rail.gameObject.transform.position.z;

            for (int i = 0; i < nodes.Count; ++i) {
                var node = nodes[i];
                var nodePosV3 = new Vector3(node.Position.x, node.Position.y, zPos);

                Vector2 newPosition = Handles.FreeMoveHandle(nodePosV3, Quaternion.identity, size, snapSize, Handles.RectangleHandleCap);
                if (node.Position != newPosition) {
                    SetNodePosition(rail, node, newPosition);
                }
            }

            Handles.color = oldHandleColor;
        }

        public override void OnInspectorGUI() {
            serializedObject.Update();

            _rails = RailUtilities.GetRails();
            if (_rail == null && _rails.Length > 0 && _rails[0].gameObject != null && _rails[0].gameObject != railObjectToDestroy) {
                _rail = _rails[0];
            }

            if (_rail != null) {
                _nodesList.list = _rail.Nodes;
                _effectsList.list = _rail.Effects;
            } else {
                _nodesList.list = new List<Node>();
                _effectsList.list = new List<Effect>();
            }

            if (_shouldRepaintScene) {

                SceneView.RepaintAll();
                _shouldRepaintScene = false;
            }

            EditorGUILayout.Space();
            EditorGUILayout.BeginHorizontal();
            RenderNewRailButton();

            if (_rail == null || _rails.Length < 1) {
                RenderNoRailsText();
                EditorGUILayout.EndHorizontal();
                return;
            }

            RenderRailPopup();
            RenderActionButtons();

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();
            EditorGUILayout.BeginHorizontal();
            RenderTabSwitcher();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.Space();
            EditorGUILayout.Space();

            if (_currentTabViewType == TabViewType.Effects) {
                RenderEffectsTab();
            } else {
                RenderNodesTab();
            }

            EditorGUILayout.Space();

            serializedObject.ApplyModifiedProperties();
        }

        private void RenderNewRailButton() {
            if (EditorApplication.isPlaying) {
                GUI.enabled = false;
            }

            if (GUILayout.Button(new GUIContent("New Rail", "Add a new rail object to the scene"), GUILayout.Width(96f), GUILayout.Height(24f))) {
                var nameIndexes = new int[_rails.Length];
                for (int i = 0; i < _rails.Length; ++i) {
                    var name = _rails[i].name;
                    if (RailNameRegex.IsMatch(name)) {
                        if (int.TryParse(name.Split(' ')[1], out int res)) {
                            nameIndexes[i] = res;
                        }
                    }
                }

                var index = nameIndexes.Length < 1 ? 0 : nameIndexes.Max() + 1;
                CreateRail(index);
            }

            GUI.enabled = true;
        }

        private void RenderNoRailsText() {
            GUILayout.BeginVertical();
            var headerStyle = new GUIStyle("Label") {
                fontSize = 13,
                alignment = TextAnchor.MiddleCenter
            };
            GUILayout.Label("Add a rail using the button", headerStyle, GUILayout.Height(24f));

            GUILayout.EndVertical();
        }

        private void RenderRailPopup() {
            var railNames = new string[_rails.Length];
            for (var i = 0; i < _rails.Length; ++i) {
                railNames[i] = _rails[i].name;
            }

            var style = new GUIStyle("popup");
            style.fixedHeight = 24f;
            style.fontSize = 17;

            var railIndex = Array.IndexOf(_rails, _rail);
            var newRailIndex = EditorGUILayout.Popup(railIndex, railNames, style, GUILayout.Height(24f));
            if (railIndex != newRailIndex) {
                _rail = _rails[newRailIndex];
            }
        }

        private void RenderActionButtons() {
            if (GUILayout.Button(new GUIContent("Show", "Move the scene view to this rail's position"), GUILayout.Height(24f))) {
                if (_rail.Nodes.Count > 1 && SceneView.lastActiveSceneView != null) {
                    float sceneViewHeight = 0f;
                    float sceneViewPadding = 1.5f;
                    float railDisplacementX = Mathf.Abs(_rail.Nodes[0].Position.x - _rail.Nodes[_rail.Nodes.Count - 1].Position.x);
                    float railDisplacementY = Mathf.Abs(_rail.Nodes[0].Position.y - _rail.Nodes[_rail.Nodes.Count - 1].Position.y);
                    if (railDisplacementX != 0f || railDisplacementY != 0f) {
                        if (railDisplacementX / SceneView.lastActiveSceneView.camera.aspect > railDisplacementY)
                            sceneViewHeight = railDisplacementX / SceneView.lastActiveSceneView.camera.aspect;
                        else
                            sceneViewHeight = railDisplacementY;

                        if (sceneViewHeight != 0)
                            SceneView.lastActiveSceneView.size = sceneViewHeight * sceneViewPadding;
                    }
                    SceneView.lastActiveSceneView.pivot = (_rail.Nodes[0].Position + _rail.Nodes[_rail.Nodes.Count - 1].Position) * 0.5f;
                }
            }

            if (GUILayout.Button(new GUIContent("Delete", "Remove this rail's game object from the scene"), GUILayout.Height(24f))) {
                DestroyRail(_rail);
            }
        }

        private void RenderTabSwitcher() {
            var oldGUIColor = GUI.color;
            var activeColor = new Color32(154, 181, 217, 255);

            if (_currentTabViewType == TabViewType.Nodes) {
                GUI.color = activeColor;
            }

            if (GUILayout.Button(new GUIContent("Nodes", "Show nodes editor"), EditorStyles.miniButtonLeft, GUILayout.Height(18f))) {
                _currentTabViewType = TabViewType.Nodes;
            }

            if (_currentTabViewType == TabViewType.Effects) {
                GUI.color = activeColor;
            } else {
                GUI.color = oldGUIColor;
            }

            if (GUILayout.Button(new GUIContent("Effects", "Show effects editor"), EditorStyles.miniButtonRight, GUILayout.Height(18f))) {
                _currentTabViewType = TabViewType.Effects;
            }

            GUI.color = oldGUIColor;
        }

        private void RenderNodesTab() {
            if (_rail == null) {
                return;
            }

            if (_nodesList != null) {
                _nodesList.elementHeight = _rail.Nodes.Count < 1 ? EditorGUIUtility.singleLineHeight : (EditorGUIUtility.singleLineHeight + 4) * 4 + 8;
                _nodesList.DoLayoutList();
            }
        }

        private void RenderEffectsTab() {
            if (_rail == null) {
                return;
            }

            if (_effectsList != null) {
                _effectsList.elementHeight = _rail.Effects.Count < 1 ? EditorGUIUtility.singleLineHeight : (EditorGUIUtility.singleLineHeight + 4) * 4 + 8;
                _effectsList.DoLayoutList();
            }
        }

        public void CreateRail(int newIndex) {
            var obj = new GameObject();
            obj.name = "Rail " + newIndex.ToString();

            var rail = obj.AddComponent<Rail>();
            Vector2 node1Pos = GUIUtilities.GetRoundedScenePivot();

            AddNode(rail, 0, node1Pos);
            AddNode(rail, 1, node1Pos + new Vector2(10f, 0f));

            _rail = rail;

            Undo.RegisterCreatedObjectUndo(obj, "Add Rail Object");
        }

        private void DestroyRail(Rail rail) {
            if (rail.Nodes.Count < 3 || EditorUtility.DisplayDialog("Remove Rail?", "Do you really want to remove " + rail.gameObject.name + " from the scene?", "Remove", "Cancel")) {
                var railIndex = Array.IndexOf(_rails, rail);
                _rail = _rails.Length == 1 ? null : railIndex == 0 ? _rails[Array.IndexOf(_rails, rail) + 1] : _rails[Array.IndexOf(_rails, rail) - 1];
                railObjectToDestroy = rail.gameObject;
                EditorApplication.delayCall += callbackRemoveObject;
                GUIUtility.ExitGUI();
            }
        }

        private static void DestroyImmediate() {
            if (railObjectToDestroy != null) {
                Undo.DestroyObjectImmediate(railObjectToDestroy);
            }
            EditorApplication.delayCall -= callbackRemoveObject;
        }

        public void AddNode(Rail rail, int index, Vector2 position) {
            Undo.RecordObject(rail, "Insert rail node");

            var nodes = rail.Nodes;
            var defaultFollowAxis = (FollowAxis)_settings.FindProperty("rail_node_default_follow_axis").enumValueIndex;
            var shouldInheritFollowAxis = _settings.FindProperty("on_create_rail_node_inherit_follow_axis").boolValue;
            var defaultCurveType = (CurveType)_settings.FindProperty("rail_node_default_curve_type").enumValueIndex;
            var shouldInheritCurveType = _settings.FindProperty("on_create_rail_node_inherit_curve_type").boolValue;

            var newNode = new Node() {
                Position = position
            };

            if (nodes.Count > 0 && shouldInheritFollowAxis) {
                newNode.FollowAxis = index == 0 ? nodes[0].FollowAxis : nodes[index - 1].FollowAxis;
            } else {
                newNode.FollowAxis = defaultFollowAxis;
            }

            if (nodes.Count > 0 && shouldInheritCurveType) {
                newNode.CurveType = index == 0 ? nodes[0].CurveType : nodes[index - 1].CurveType;
            } else {
                newNode.CurveType = defaultCurveType;
            }

            // TODO: create at correct place
            newNode.CurveControlPoint = Vector2.zero;

            if (index == nodes.Count) {
                nodes.Add(newNode);
            } else {
                nodes.Insert(index, newNode);
            }

            foreach (var e in _effects) {
                if (e.NodeIndex >= index) {
                    e.NodeIndex += 1;
                }
            }

            _shouldRepaintScene = true;
        }

        public void RemoveNode(Rail rail, int index) {
            if (rail.Nodes.Count > 2) {
                Undo.RecordObject(rail, "Delete rail node");
                rail.Nodes.RemoveAt(index);

                foreach (var e in _effects) {
                    if (e.NodeIndex == index) {
                        e.NodeIndex = -1;
                    } else if (e.NodeIndex > index) {
                        e.NodeIndex -= 1;
                    }
                }

                _shouldRepaintScene = true;
            }
        }

        public void SetNodeOrder(Rail rail, int oldIndex, int newIndex) {
            Undo.RecordObject(_rail, "Set node order");
            var node = rail.Nodes[oldIndex];
            rail.Nodes.RemoveAt(oldIndex);
            rail.Nodes.Insert(newIndex, node);

            foreach (var e in _effects) {
                if (e.NodeIndex == oldIndex) {
                    e.NodeIndex = newIndex;
                } else if (e.NodeIndex < oldIndex && e.NodeIndex >= newIndex) {
                    e.NodeIndex += 1;
                } else if (e.NodeIndex > oldIndex && e.NodeIndex <= newIndex) {
                    e.NodeIndex -= 1;
                }
            }

            _shouldRepaintScene = true;
        }

        public void SetNodeFollowAxis(Rail rail, Node node, FollowAxis followAxis) {
            Undo.RecordObject(rail, "Set node follow axis");
            node.FollowAxis = followAxis;
            _shouldRepaintScene = true;
        }

        public void SetNodePosition(Rail rail, Node node, Vector2 position) {
            Undo.RecordObject(rail, "Set node position");
            node.Position = position;
            _shouldRepaintScene = true;
        }

        public void SetNodeCurveType(Rail rail, Node node, CurveType curveType) {
            Undo.RecordObject(rail, "Set node curve type");
            node.CurveType = curveType;
            _shouldRepaintScene = true;
            // TODO: if updating from linear to quadratic, should we reposition the control point?
        }

        public void SetNodeCurveControlPoint(Rail rail, Node node, Vector2 curveControlPoint) {
            Undo.RecordObject(rail, "Set node curve control point");
            node.CurveControlPoint = curveControlPoint;
            _shouldRepaintScene = true;
        }

        public void AddEffect(Rail rail) {
            Undo.RecordObject(rail, "Add effect");
            rail.Effects.Add(new Effect());
        }

        public void RemoveEffect(Rail rail, int index) {
            Undo.RecordObject(rail, "Remove effect");
            rail.Effects.RemoveAt(index);
        }

        public void SetEffectOrder(Rail rail, int oldIndex, int newIndex) {
            Undo.RecordObject(_rail, "Set effect order");
            var effect = rail.Effects[oldIndex];
            rail.Effects.RemoveAt(oldIndex);
            rail.Effects.Insert(newIndex, effect);
        }

        public void SetEffectActive(Rail rail, Effect effect, bool active) {
            Undo.RecordObject(rail, "Change effect active");
            effect.Active = active;
        }

        public void SetEffectNode(Rail rail, Effect effect, int nodeIndex) {
            Undo.RecordObject(_rail, "Change effect node");
            effect.NodeIndex = nodeIndex;
        }

        public void SetEffectCameraPosition(Rail rail, Effect effect, float position) {
            Undo.RecordObject(_rail, "Change effect camera position");
            effect.CameraPosition = position;
        }

        public void SetEffectTargetPosition(Rail rail, Effect effect, float position) {
            Undo.RecordObject(_rail, "Change effect target position");
            effect.TargetPosition = position;
        }
    }
}
