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

        private float _handleSizeFactor = 0.2f;

        public void OnEnable() {
            _settings = Railcam2DSettings.GetSerializedSettings();

            _rails = GetRailsOrderedByName();
            SetCurrentRail(_rails.Length > 0 ? _rails[0] : null);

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

                        EditorGUI.LabelField(new Rect(rect.x, rect.y, rect.width, EditorGUIUtility.singleLineHeight), new GUIContent("Node " + index, ""));

                        var xyColor = _settings.FindProperty("rail_node_follow_xy_color").colorValue;
                        var xColor = _settings.FindProperty("rail_node_follow_x_color").colorValue;
                        var yColor = _settings.FindProperty("rail_node_follow_y_color").colorValue;

                        var oldGUIColor = GUI.color;
                        GUI.color = node.FollowAxis == FollowAxis.XY
                            ? xyColor
                            : node.FollowAxis == FollowAxis.X
                            ? xColor
                            : yColor;

                        EditorGUI.PrefixLabel(new Rect(rect.x, rect.y + EditorGUIUtility.singleLineHeight + 4, 80, 10), new GUIContent("Follow Axis", ""));
                        var newFollowAxis = (FollowAxis)EditorGUI.EnumPopup(
                            new Rect(
                                rect.x + 80,
                                rect.y + (EditorGUIUtility.singleLineHeight + 4),
                                rect.width - 80,
                                EditorGUIUtility.singleLineHeight),
                            node.FollowAxis);
                        if (node.FollowAxis != newFollowAxis) {
                            SetNodeFollowAxis(_rail, node, newFollowAxis);
                        }

                        GUI.color = oldGUIColor;

                        EditorGUI.PrefixLabel(new Rect(rect.x, rect.y + (EditorGUIUtility.singleLineHeight + 4) * 2, 80, 10), new GUIContent("Position", ""));
                        var newPosition = EditorGUI.Vector2Field(
                            new Rect(
                                rect.x + 80,
                                rect.y + (EditorGUIUtility.singleLineHeight + 4) * 2,
                                rect.width - 80,
                                EditorGUIUtility.singleLineHeight),
                            "",
                            node.Position);
                        if (node.Position != newPosition) {
                            SetNodePosition(_rail, node, newPosition);
                        }

                        EditorGUI.PrefixLabel(new Rect(rect.x, rect.y + (EditorGUIUtility.singleLineHeight + 4) * 3, 80, 10), new GUIContent("Curve", ""));
                        var newCurveType = (CurveType)EditorGUI.EnumPopup(new Rect(
                                rect.x + 80,
                                rect.y + (EditorGUIUtility.singleLineHeight + 4) * 3,
                                (rect.width - 80) / 2 - 1,
                                EditorGUIUtility.singleLineHeight),
                            node.CurveType);
                        if (node.CurveType != newCurveType) {
                            SetNodeCurveType(_rail, node, newCurveType);
                        }

                        if (node.CurveType == CurveType.Linear) {
                            GUI.enabled = false;
                        }

                        var newCurveControlPoint = EditorGUI.Vector2Field(new Rect(
                                rect.x + 80 + (rect.width - 80) / 2 + 1,
                                rect.y + (EditorGUIUtility.singleLineHeight + 4) * 3,
                                (rect.width - 80) / 2 - 1,
                                EditorGUIUtility.singleLineHeight),
                            "",
                            node.CurveControlPoint);
                        if (node.CurveControlPoint != newCurveControlPoint) {
                            SetNodeCurveControlPoint(_rail, node, newCurveControlPoint);
                        }

                        GUI.enabled = true;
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
                        var newCameraInterpolation = EditorGUI.Slider(new Rect(
                                rect.x + 80,
                                rect.y + (EditorGUIUtility.singleLineHeight + 4) * 2,
                                rect.width - 80,
                                EditorGUIUtility.singleLineHeight),
                            effect.CameraInterpolation, 0, 1);
                        if (effect.CameraInterpolation != newCameraInterpolation) {
                            SetEffectCameraInterpolation(_rail, effect, newCameraInterpolation);
                        }

                        EditorGUI.PrefixLabel(new Rect(rect.x, rect.y + (EditorGUIUtility.singleLineHeight + 4) * 3, 80, 10), new GUIContent("Target Pos", ""));
                        var newTargetInterpolation = EditorGUI.Slider(new Rect(
                                rect.x + 80,
                                rect.y + (EditorGUIUtility.singleLineHeight + 4) * 3,
                                rect.width - 80,
                                EditorGUIUtility.singleLineHeight),
                            effect.TargetInterpolation, 0, 1);
                        if (effect.TargetInterpolation != newTargetInterpolation) {
                            SetEffectTargetInterpolation(_rail, effect, newTargetInterpolation);
                        }
                    }
            };
        }

        public void OnSceneGUI() {
            _rails = GetRailsOrderedByName();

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
                    RenderNodeCreateButtons(rail, isGridSnapOn);
                    RenderNodePositionHandles(rail);
                    RenderNodeControlPointPositionHandles(rail, isGridSnapOn);
                    RenderEffectHandles(rail);
                }

            }

            // Sync editor values with scene if rail is displayed in editor
            if (_rail != null) {
                Repaint();
            }
        }

        public Rail[] GetRailsOrderedByName() {
            return UnityEngine.Object.FindObjectsOfType<Rail>().OrderBy(r => r.gameObject.name).ToArray();
        }

        public void RenderEffectHandles(Rail rail) {
            if (rail == null || rail.gameObject == null) {
                return;
            }

            var effects = rail.Effects;
            var nodes = rail.Nodes;

            var zPos = rail.gameObject.transform.position.z;

            var handleSize = HandleUtility.GetHandleSize(Vector2.zero);

            var oldHandleColor = Handles.color;

            var targetColor = _settings.FindProperty("rail_effect_target_point_color").colorValue;
            var xyColor = _settings.FindProperty("rail_node_follow_xy_color").colorValue;
            var xColor = _settings.FindProperty("rail_node_follow_x_color").colorValue;
            var yColor = _settings.FindProperty("rail_node_follow_y_color").colorValue;
            var railWidth = _settings.FindProperty("rail_width").floatValue;

            for (var i = 0; i < effects.Count; ++i) {
                var effect = effects[i];

                if (effect.NodeIndex > -1 && effect.NodeIndex < nodes.Count - 1) {
                    var node = nodes[effect.NodeIndex];
                    var nextNode = nodes[effect.NodeIndex + 1];

                    var camColor = node.FollowAxis == FollowAxis.XY ? xyColor : node.FollowAxis == FollowAxis.X ? xColor : yColor;

                    var camPos = node.CurveType == CurveType.Linear
                        ? RailUtilities.GetPointOnLinearCurve(node.Position, nextNode.Position, effect.CameraInterpolation)
                        : RailUtilities.GetPointOnQuadraticCurve(node.Position, node.CurveControlPoint, nextNode.Position, effect.CameraInterpolation);

                    var targetPos = node.CurveType == CurveType.Linear
                        ? RailUtilities.GetPointOnLinearCurve(node.Position, nextNode.Position, effect.TargetInterpolation)
                        : RailUtilities.GetPointOnQuadraticCurve(node.Position, node.CurveControlPoint, nextNode.Position, effect.TargetInterpolation);

                    var camPosV3 = new Vector3(camPos.x, camPos.y, zPos);
                    var targetPosV3 = new Vector3(targetPos.x, targetPos.y, zPos);

                    var tCam = effect.CameraInterpolation;
                    var tTarget = effect.TargetInterpolation;
                    var a0 = node.Position;
                    var c0 = node.CurveControlPoint;
                    var a1 = nextNode.Position;
                    var gradientCam = node.CurveType == CurveType.Linear
                        ? (a1.y - a0.y) / (a1.x - a0.x)
                        : (tCam * 2 * (a0.y - 2 * c0.y + a1.y) + 2 * (c0.y - a0.y)) / (tCam * 2 * (a0.x - 2 * c0.x + a1.x) + 2 * (c0.x - a0.x));
                    var angleCam = Vector2.Angle(new Vector2(1, 0), new Vector2(1, gradientCam));
                    if (gradientCam < 0) {
                        angleCam = -angleCam;
                    }

                    var gradientTarget = node.CurveType == CurveType.Linear
                        ? (a1.y - a0.y) / (a1.x - a0.x)
                        : (tTarget * 2 * (a0.y - 2 * c0.y + a1.y) + 2 * (c0.y - a0.y)) / (tTarget * 2 * (a0.x - 2 * c0.x + a1.x) + 2 * (c0.x - a0.x));
                    var angleTarget = Vector2.Angle(new Vector2(1, 0), new Vector2(1, gradientTarget));
                    if (gradientTarget < 0) {
                        angleTarget = -angleTarget;
                    }

                    var railWidthFactor = 0.03f;
                    var cameraV1 = Quaternion.Euler(0, 0, angleCam) * new Vector3(0.25f * _handleSizeFactor * handleSize, 0.75f * _handleSizeFactor * handleSize + railWidth * railWidthFactor * _handleSizeFactor * handleSize, 0);
                    var cameraV2 = Quaternion.Euler(0, 0, angleCam) * new Vector3(-0.25f * _handleSizeFactor * handleSize, 0.75f * _handleSizeFactor * handleSize + railWidth * railWidthFactor * _handleSizeFactor * handleSize, 0);
                    var cameraV3 = Quaternion.Euler(0, 0, angleCam) * new Vector3(0, railWidth * railWidthFactor * _handleSizeFactor * handleSize, 0);

                    var targetV1 = Quaternion.Euler(0, 0, angleTarget) * new Vector3(0.25f * _handleSizeFactor * handleSize, 0.75f * _handleSizeFactor * handleSize + railWidth * railWidthFactor * _handleSizeFactor * handleSize, 0);
                    var targetV2 = Quaternion.Euler(0, 0, angleTarget) * new Vector3(-0.25f * _handleSizeFactor * handleSize, 0.75f * _handleSizeFactor * handleSize + railWidth * railWidthFactor * _handleSizeFactor * handleSize, 0);
                    var targetV3 = Quaternion.Euler(0, 0, angleTarget) * new Vector3(0, railWidth * railWidthFactor * _handleSizeFactor * handleSize, 0);

                    Handles.color = camColor;
                    Handles.DrawAAConvexPolygon(camPosV3 + cameraV3, camPosV3 + cameraV1, camPosV3 + cameraV2);
                    Handles.DrawAAConvexPolygon(camPosV3 - cameraV3, camPosV3 - cameraV1, camPosV3 - cameraV2);
                    Handles.color = targetColor;
                    Handles.DrawAAConvexPolygon(targetPosV3 + targetV3, targetPosV3 + targetV1, targetPosV3 + targetV2);
                    Handles.DrawAAConvexPolygon(targetPosV3 - targetV3, targetPosV3 - targetV1, targetPosV3 - targetV2);
                }
            }

            Handles.color = oldHandleColor;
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
            var size = _settings.FindProperty("rail_node_handle_size").floatValue * _handleSizeFactor * HandleUtility.GetHandleSize(Vector2.zero);
            var labelOffset = new Vector3(size, -size * 1.5f, 0);
            var posV3 = new Vector3(nodes[0].Position.x, nodes[0].Position.y, rail.gameObject.transform.position.z) + labelOffset;

            RenderTextAtPosition(rail.gameObject.name, posV3, color, backgroundColor, textSize);
        }

        public void RenderNodeIndexLabels(Rail rail) {
            var nodes = rail.Nodes;

            var color = _settings.FindProperty("rail_node_index_text_color").colorValue;
            var backgroundColor = _settings.FindProperty("rail_node_index_text_background_color").colorValue;
            var textSize = _settings.FindProperty("rail_node_index_text_size").intValue;
            var size = _settings.FindProperty("rail_node_handle_size").floatValue * _handleSizeFactor * HandleUtility.GetHandleSize(Vector2.zero);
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
            var size = _settings.FindProperty("rail_node_handle_size").floatValue * _handleSizeFactor * HandleUtility.GetHandleSize(Vector2.zero);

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
            var nodes = rail.Nodes;

            if (nodes.Count < 2) {
                return;
            }

            var oldHandleColor = Handles.color;
            Handles.color = _settings.FindProperty("rail_node_create_button_color").colorValue;
            var size = _settings.FindProperty("rail_node_create_button_size").floatValue * _handleSizeFactor * HandleUtility.GetHandleSize(Vector2.zero);
            var snapSize = _settings.FindProperty("grid_snap_size").vector2Value;

            var prependButtonPos = nodes[0].CurveType == CurveType.Quadratic
                ? nodes[0].Position - (nodes[0].CurveControlPoint - nodes[0].Position).normalized * _handleSizeFactor * HandleUtility.GetHandleSize(Vector2.zero) * 2
                : nodes[0].Position - (nodes[1].Position - nodes[0].Position).normalized * _handleSizeFactor * HandleUtility.GetHandleSize(Vector2.zero) * 2;
            var appendButtonPos = nodes[nodes.Count - 2].CurveType == CurveType.Quadratic
                ? nodes[nodes.Count - 1].Position + (nodes[nodes.Count - 1].Position - nodes[nodes.Count - 2].CurveControlPoint).normalized * _handleSizeFactor * HandleUtility.GetHandleSize(Vector2.zero) * 2
                : nodes[nodes.Count - 1].Position + (nodes[nodes.Count - 1].Position - nodes[nodes.Count - 2].Position).normalized * _handleSizeFactor * HandleUtility.GetHandleSize(Vector2.zero) * 2;

            if (isGridSnapOn) {
                prependButtonPos =
                    new Vector2(Mathf.Round(prependButtonPos.x / snapSize.x) * snapSize.x, Mathf.Round(prependButtonPos.y / snapSize.y) * snapSize.y);
                appendButtonPos =
                    new Vector2(Mathf.Round(appendButtonPos.x / snapSize.x) * snapSize.x, Mathf.Round(appendButtonPos.y / snapSize.y) * snapSize.y);
            }

            var zPos = rail.gameObject.transform.position.z;

            for (int i = 0; i < nodes.Count; i++) {

                var node = nodes[i];

                if (i == 0) {
                    var posV3 = new Vector3(prependButtonPos.x, prependButtonPos.y, zPos);
                    if (Handles.Button(posV3, Quaternion.identity, size, size, Handles.RectangleHandleCap)) {
                        AddNode(rail, 0, prependButtonPos);
                    }
                }

                if (i < nodes.Count - 1) {
                    var pos = node.CurveType == CurveType.Quadratic
                        ? RailUtilities.GetPointOnQuadraticCurve(node.Position, node.CurveControlPoint, nodes[i + 1].Position, 0.5f)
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
                    var posV3 = new Vector3(appendButtonPos.x, appendButtonPos.y, zPos);
                    if (Handles.Button(posV3, Quaternion.identity, size, size, Handles.RectangleHandleCap)) {
                        AddNode(rail, nodes.Count, appendButtonPos);
                    }
                }
            }

            Handles.color = oldHandleColor;
        }

        public void RenderNodeControlPointPositionHandles(Rail rail, bool isGridSnapOn) {
            var oldHandleColor = Handles.color;
            var handleColor = _settings.FindProperty("control_point_handle_color").colorValue;
            var line1Color = _settings.FindProperty("control_point_line_1_color").colorValue;
            var line2Color = _settings.FindProperty("control_point_line_2_color").colorValue;
            var size = _settings.FindProperty("control_point_handle_size").floatValue * _handleSizeFactor * HandleUtility.GetHandleSize(Vector2.zero);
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

        public void RenderNodePositionHandles(Rail rail) {
            var nodes = rail.Nodes;
            var oldHandleColor = Handles.color;
            Handles.color = _settings.FindProperty("rail_node_handle_color").colorValue;
            var size = _settings.FindProperty("rail_node_handle_size").floatValue * _handleSizeFactor * HandleUtility.GetHandleSize(Vector2.zero);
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

            _rails = GetRailsOrderedByName();
            if (_rail == null && _rails.Length > 0) {
                for (var i = 0; i < _rails.Length; ++i) {
                    var rail = _rails[i];
                    if (rail.gameObject != null && rail.gameObject != railObjectToDestroy) {
                        SetCurrentRail(rail);
                        break;
                    }
                }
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

            if (_rail == null) {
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
                SetCurrentRail(_rails[newRailIndex]);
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

            Undo.RegisterCreatedObjectUndo(obj, "Add Rail Object");

            SetCurrentRail(rail);
        }

        private void DestroyRail(Rail rail) {
            if (rail.Nodes.Count < 3 || EditorUtility.DisplayDialog("Remove Rail?", "Do you really want to remove " + rail.gameObject.name + " from the scene?", "Remove", "Cancel")) {
                var railIndex = Array.IndexOf(_rails, rail);
                // SetCurrentRail(_rails.Length == 1 ? null : railIndex == 0 ? _rails[Array.IndexOf(_rails, rail) + 1] : _rails[Array.IndexOf(_rails, rail) - 1]);
                SetCurrentRail(null);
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

        public void SetCurrentRail(Rail rail) {
            if (_rail != rail) {
                _rail = rail;
                _nodes = rail == null ? new List<Node>() : rail.Nodes;
                _effects = rail == null ? new List<Effect>() : rail.Effects;
            }
        }

        public void AddNode(Rail rail, int index, Vector2 position) {
            SetCurrentRail(rail);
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

            if (index == 0) {
                newNode.CurveControlPoint = nodes.Count > 0
                    ? GetInitialControlPointPosition(newNode.Position, nodes[0].Position)
                    : Vector2.zero;
            } else {
                nodes[index - 1].CurveControlPoint = GetInitialControlPointPosition(nodes[index - 1].Position, newNode.Position);
            }

            if (index == nodes.Count) {
                nodes.Add(newNode);
            } else {
                nodes.Insert(index, newNode);
            }

            foreach (var e in rail.Effects) {
                if (e.NodeIndex >= index) {
                    e.NodeIndex += 1;
                }
            }

            _shouldRepaintScene = true;
        }

        public Vector2 GetInitialControlPointPosition(Vector2 a0, Vector2 a1) {
            var length = a1 - a0;
            var midpoint = a0 + (length / 2);
            return midpoint + ((a0 + (a1 - (a0 + Vector2.Perpendicular(length))) / 2) - midpoint) / 2;
        }

        public void RemoveNode(Rail rail, int index) {
            SetCurrentRail(rail);
            if (rail.Nodes.Count > 2) {
                Undo.RecordObject(rail, "Delete rail node");
                rail.Nodes.RemoveAt(index);

                foreach (var e in rail.Effects) {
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
            SetCurrentRail(rail);
            Undo.RecordObject(_rail, "Set node order");
            var node = rail.Nodes[oldIndex];
            rail.Nodes.RemoveAt(oldIndex);
            rail.Nodes.Insert(newIndex, node);

            foreach (var e in rail.Effects) {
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
            SetCurrentRail(rail);
            Undo.RecordObject(rail, "Set node follow axis");
            node.FollowAxis = followAxis;
            _shouldRepaintScene = true;
        }

        public void SetNodePosition(Rail rail, Node node, Vector2 position) {
            SetCurrentRail(rail);
            Undo.RecordObject(rail, "Set node position");
            node.Position = position;
            _shouldRepaintScene = true;
        }

        public void SetNodeCurveType(Rail rail, Node node, CurveType curveType) {
            SetCurrentRail(rail);
            Undo.RecordObject(rail, "Set node curve type");

            var index = rail.Nodes.IndexOf(node);
            if (curveType == CurveType.Quadratic && node.CurveType == CurveType.Linear && index < rail.Nodes.Count - 1) {
                node.CurveControlPoint = GetInitialControlPointPosition(node.Position, rail.Nodes[index + 1].Position);
            }

            node.CurveType = curveType;
            _shouldRepaintScene = true;
        }

        public void SetNodeCurveControlPoint(Rail rail, Node node, Vector2 curveControlPoint) {
            SetCurrentRail(rail);
            Undo.RecordObject(rail, "Set node curve control point");
            node.CurveControlPoint = curveControlPoint;
            _shouldRepaintScene = true;
        }

        public void AddEffect(Rail rail) {
            SetCurrentRail(rail);
            Undo.RecordObject(rail, "Add effect");
            rail.Effects.Add(new Effect());
        }

        public void RemoveEffect(Rail rail, int index) {
            SetCurrentRail(rail);
            Undo.RecordObject(rail, "Remove effect");
            rail.Effects.RemoveAt(index);
            _shouldRepaintScene = true;
        }

        public void SetEffectOrder(Rail rail, int oldIndex, int newIndex) {
            SetCurrentRail(rail);
            Undo.RecordObject(_rail, "Set effect order");
            var effect = rail.Effects[oldIndex];
            rail.Effects.RemoveAt(oldIndex);
            rail.Effects.Insert(newIndex, effect);
        }

        public void SetEffectActive(Rail rail, Effect effect, bool active) {
            SetCurrentRail(rail);
            Undo.RecordObject(rail, "Change effect active");
            effect.Active = active;
            _shouldRepaintScene = true;
        }

        public void SetEffectNode(Rail rail, Effect effect, int nodeIndex) {
            SetCurrentRail(rail);
            Undo.RecordObject(_rail, "Change effect node");
            effect.NodeIndex = nodeIndex;
            _shouldRepaintScene = true;
        }

        public void SetEffectCameraInterpolation(Rail rail, Effect effect, float interpolation) {
            SetCurrentRail(rail);
            Undo.RecordObject(_rail, "Change effect camera interpolation");
            effect.CameraInterpolation = interpolation;
            _shouldRepaintScene = true;
        }

        public void SetEffectTargetInterpolation(Rail rail, Effect effect, float interpolation) {
            SetCurrentRail(rail);
            Undo.RecordObject(_rail, "Change effect target interpolation");
            effect.TargetInterpolation = interpolation;
            _shouldRepaintScene = true;
        }
    }
}
