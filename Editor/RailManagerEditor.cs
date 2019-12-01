using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using System.Linq;

namespace Railcam2D
{
    [CustomEditor(typeof(RailManager))]
    public class RailManagerEditor : Editor
    {
        // Used for labels and tooltips
        private GUIContent _content;

        // All Rail components managed by the Rail Manager
        private List<Rail> _rails;

        // The index of the rail currently being edited
        private int _currentRailIndex = -1;

        // Forces SceneView.RepaintAll() due to SceneGUI of other editors being influenced by this editor
        private bool _repaintScene;

        private bool _isAdvancedEditorVisible = false;

        private LineRenderer _lineRenderer;

        public void OnEnable()
        {
            var railManager = (RailManager)target;
            if (target == null)
            {
                return;
            }

            _rails = Utilities.GetRailsFromChildren(railManager.gameObject, true);

            if(_rails.Count > 0)
            {
                _currentRailIndex = 0;
            }

            // if(!_lineRenderer)
            // {
            //     var lr = GetComponent<LineRenderer>();
            //     if(!lr)
            //     {
            //         var rail = this.AddComponent<Rail>();

            //     }
            // }
        }

        public void OnSceneGUI()
        {
            var railManager = (RailManager)target;
            if (target == null)
                return;

            _rails = Utilities.GetRailsFromChildren(railManager.gameObject, true);

            var handleSize = HandleUtility.GetHandleSize(Vector3.zero) * 0.2f;
            var snapValue = EditorPrefs.GetFloat(EditorPreferences.SnapKey, EditorPreferences.SnapValue);
            var snapSize = new Vector3(snapValue, snapValue, snapValue);

            // Allows node removal
            var nodeRemovalActive = false;
            if (Event.current.shift)
                nodeRemovalActive = true;

            // Allows new nodes to be snapped to grid when added
            var snapActive = false;
            if (Event.current.control)
                snapActive = true;

            // Draw rails
            for (int i = 0; i < _rails.Count; i++)
            {
                var rail = _rails[i];
                if (rail.Nodes.Count < 2)
                    continue;
                GUIUtilities.DrawRailOnScene(rail, handleSize, snapSize, snapActive, nodeRemovalActive, true);
                DrawRailCurve(rail);
            }

            // Sync editor values with scene if rail is displayed in editor
            if (_currentRailIndex != -1)
            {
                Repaint();
            }
        }

        public void DrawRailCurve(Rail rail)
        {
            var nodes = rail.Nodes;

            if(nodes.Count < 3)
            {
                return;
            }

            Handles.color = Color.blue;

			for(var i = 0; i < nodes.Count - 2; ++i)
			{
                var increment = 1f / (nodes.Count * 20);
                var n1 = nodes[i];
                var n2 = nodes[i + 1];
                var n3 = nodes[i + 2];

                if(n1.Leave == 0 || n2.Join == 0)
                {
                    continue;
                }

                var lastPos = Vector3.Lerp(n1.Position, n2.Position, 1 - n1.Leave / 2);

                for(var j = increment; j < 1f; j += increment)
                {
                    var pos = RailUtilities.GetInterpolatedPointOnRail(n1, n2, n3, j);
                    Handles.DrawAAPolyLine(lastPos, pos);
                    lastPos = pos;
                }
			}
        }

        public override void OnInspectorGUI()
        {
            var railManager = (RailManager)target;
            if (railManager == null)
            {
                return;
            }

            _rails = Utilities.GetRailsFromChildren(railManager.gameObject, true);

            // Prevents index out of range exceptions if the adding of a rail is undone
            // while its values are displayed in the editor
            if (_currentRailIndex >= _rails.Count)
            {
                _currentRailIndex = -1;
            }

            // Occurs when values have been changed that are represented visually on the Scene View
            if (_repaintScene)
            {
                SceneView.RepaintAll();
                _repaintScene = false;
            }

            // Editor Layout

            EditorGUILayout.Space();
            EditorGUILayout.Space();

            EditorGUILayout.BeginHorizontal();

            AddNewRailButton(railManager);

            if(_rails.Count > 0)
            {
                RenderRailPopup();
            }
            else
            {
                RenderHelpText();
            }


            if(_rails.Count > 0 && _currentRailIndex > -1)
            {
                RenderActionButtons();
            }
            
            EditorGUILayout.EndHorizontal();

            if(_rails.Count > 0 && _currentRailIndex > -1)
            {
                EditorGUILayout.Space();
                EditorGUILayout.BeginHorizontal();
                RenderBasicAdvancedToggle();
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.Space();

                if(_isAdvancedEditorVisible)
                {
                    RenderAdvancedRailInterface();
                }
                else
                {
                    RenderBasicRailInterface();
                }
            }

            EditorGUILayout.Space();
            EditorGUILayout.Space();
        }

        private void RenderHelpText()
        {
                GUILayout.BeginVertical();
                var headerStyle = new GUIStyle("Label")
                {
                    fontSize = 13,
                    alignment = TextAnchor.MiddleCenter
                };
                GUILayout.Label("Looks like you don't have any rails yet.", headerStyle);

                var bodyStyle = new GUIStyle("Label")
                {
                    fontSize = 11,
                    alignment = TextAnchor.MiddleCenter
                };
                GUILayout.Label("Add one using the 'New Rail' button.", bodyStyle);

                GUILayout.EndVertical();
        }

        /// <summary>Creates a Button that adds a child object with a Rail component to the game object</summary>
        /// <param name="railManager">The RailManager component selected in the Inspector</param>
        private void AddNewRailButton(RailManager railManager)
        {
            // Disallows rails being added when Editor in Play Mode
            if (EditorApplication.isPlaying)
            {
                GUI.enabled = false;
            }

            // Button to add a rail
            _content = new GUIContent("New Rail", "Add a new rail object to the scene");
            if (GUILayout.Button(_content, GUILayout.Width(96f), GUILayout.Height(24f)))
            {
                var nameIndexes = new int[_rails.Count];
                for (int i = 0; i < _rails.Count; ++i)
                {
                    var name = _rails[i].name;
                    if( GUIUtilities.RailNameRegex.IsMatch(name))
                    {
                        if(int.TryParse(name.Split(' ')[1], out int res))
                        {
                            nameIndexes[i] = res;
                        }
                    }
                }

                var index = nameIndexes.Length < 1 ? 0 : nameIndexes.Max() + 1;

                GUIUtilities.AddRailObjectAsChild(railManager.gameObject, index);

                // TODO: switch to new rail on update
                // _currentRailIndex = _rails.Count - 1;
            }

            GUI.enabled = true;
        }

        /// <summary>Displays a list of Rail components as a set of Buttons</summary>
        private void RenderRailPopup()
        {
            // TODO: Why does this not populate 2 rails with same name?? It should!

                var railNames = new string[_rails.Count];
                for(var i = 0; i <  _rails.Count; ++i)
                {
                    railNames[i] = _rails[i].name;
                }

                var prevFontSize = EditorStyles.popup.fontSize; 
                var prevFixedHeight = EditorStyles.popup.fixedHeight;


                EditorStyles.popup.fontSize = 17;
                EditorStyles.popup.fixedHeight = 26f;

                var railIndex = EditorGUILayout.Popup(_currentRailIndex, railNames, GUILayout.Height(24f));
                if (_currentRailIndex != railIndex)
                {
                    _currentRailIndex = railIndex;
                }

                EditorStyles.popup.fontSize = prevFontSize;
                EditorStyles.popup.fixedHeight = prevFixedHeight;
        }

        private void RenderActionButtons()
        {
            var rail = _rails[_currentRailIndex];

            // Button to find rail in Scene View
            if (GUILayout.Button(new GUIContent("Show", "Move the scene view to this rail's position"), GUILayout.Height(24f)))
            {
                FindInScene(rail);
            }

            // Button to delete rail from Scene
            if (GUILayout.Button(new GUIContent("Delete", "Remove this rail's game object from the scene"), GUILayout.Height(24f)))
            {
                RemoveRail(rail);
            }
        }

        /// <summary>Moves the Scene View to the specified rail</summary>
        /// <param name="rail">The rail to find in Scene</param>
        private void FindInScene(Rail rail)
        {
            if (rail.Nodes.Count > 1 && SceneView.lastActiveSceneView != null)
            {
                float sceneViewHeight = 0f;
                float sceneViewPadding = 1.5f;
                float railDisplacementX = Mathf.Abs(rail.Nodes[0].Position.x - rail.Nodes[rail.Nodes.Count - 1].Position.x);
                float railDisplacementY = Mathf.Abs(rail.Nodes[0].Position.y - rail.Nodes[rail.Nodes.Count - 1].Position.y);
                if (railDisplacementX != 0f || railDisplacementY != 0f)
                {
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
        private void RemoveRail(Rail rail)
        {
            if (rail.Nodes.Count < 3  || EditorUtility.DisplayDialog("Remove Rail?", "Do you really want to remove " + rail.gameObject.name + " from the scene?", "Remove", "Cancel"))
            {
                _currentRailIndex = _currentRailIndex == 0 && _rails.Count > 1 ? 0 : _currentRailIndex - 1;
                GUIUtilities.RemoveChildObject(rail.gameObject);
            }
        }

        private void RenderBasicAdvancedToggle()
        {
            var oldGUIColor = GUI.color;

            if(!_isAdvancedEditorVisible)
            {
                GUI.color = new Color32(154, 181, 217, 255);
            }

            if (GUILayout.Button(new GUIContent("Basic", "Show basic editor"), EditorStyles.miniButtonLeft, GUILayout.Height(18f)))
            {
                _isAdvancedEditorVisible = false;
            }

            GUI.color = GUI.color != oldGUIColor
                ? GUI.color = oldGUIColor
                : GUI.color = new Color32(154, 181, 217, 255);

            if (GUILayout.Button(new GUIContent("Advanced", "Show advanced editor"), EditorStyles.miniButtonRight, GUILayout.Height(18f)))
            {
                _isAdvancedEditorVisible = true;
            }

            if(GUI.color != oldGUIColor)
            {
                GUI.color = oldGUIColor;
            }
        }

        private void RenderBasicRailInterface()
        {
            if(_currentRailIndex < 0)
            {
                return;
            }

            var rail = _rails[_currentRailIndex];

            if(rail == null)
            {
                return;
            }

            // Column Labels
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Node", GUILayout.Width(30f));
            EditorGUILayout.LabelField("", GUILayout.Width(18f));
            EditorGUILayout.LabelField("Position", GUILayout.MinWidth(120f));
            EditorGUILayout.LabelField("", GUILayout.Width(36f));
            EditorGUILayout.EndHorizontal();

            List<RailNode> nodes = rail.Nodes;

            for (int i = 0; i < nodes.Count; ++i)
            {
                var node = nodes[i];
                EditorGUILayout.BeginHorizontal();

                // Row Label
                EditorGUILayout.LabelField(i.ToString(), GUILayout.Width(30f));

                if (GUILayout.Button(new GUIContent("\u002b", "Insert node before"), EditorStyles.miniButton, GUILayout.Width(18f)))
                {
                    var newNodePos = i == 0
                        ? nodes[i].Position - new Vector3(2f, 2f, 0f)
                            : (nodes[i].Position + nodes[i - 1].Position) * 0.5f;

                    Undo.RecordObject(rail, "Add rail node");
                    GUIUtilities.AddRailNode(rail, i, newNodePos);
                    _repaintScene = true;
                }

                // Position Start
                var newNodePosition = EditorGUILayout.Vector3Field(GUIContent.none, node.Position, GUILayout.MinWidth(120f));
                if (node.Position != newNodePosition)
                {
                    Undo.RecordObject(rail, "Move rail node");
                    node.Position = newNodePosition;
                    _repaintScene = true;
                }

                if (GUILayout.Button(new GUIContent("\u002b", "Insert node after"), EditorStyles.miniButton, GUILayout.Width(18f)))
                {
                    var newNodePos = i == nodes.Count - 1
                        ? nodes[i].Position + new Vector3(2f, 2f, 0f)
                            : (nodes[i].Position + nodes[i + 1].Position) * 0.5f;

                    Undo.RecordObject(rail, "Add rail node");
                    GUIUtilities.AddRailNode(rail, i + 1, newNodePos);
                    _repaintScene = true;
                }

                if (nodes.Count > 2 && GUILayout.Button(new GUIContent("\u2212", "Delete node"), EditorStyles.miniButton, GUILayout.Width(18f)))
                {
                    Undo.RecordObject(rail, "Delete rail node");
                    GUIUtilities.RemoveRailNode(rail, i);
                    _repaintScene = true;
                }

                EditorGUILayout.EndHorizontal();
            }
        }

        private void RenderAdvancedRailInterface()
        {
            if(_currentRailIndex < 0)
            {
                return;
            }

            var rail = _rails[_currentRailIndex];

            if(rail == null)
            {
                return;
            }

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Node", GUILayout.Width(30f));
            EditorGUILayout.LabelField("Join", GUILayout.MinWidth(45f));
            EditorGUILayout.LabelField("", GUILayout.Width(36f));
            EditorGUILayout.LabelField("Leave", GUILayout.MinWidth(45f));
            EditorGUILayout.LabelField("", GUILayout.Width(36f));
            EditorGUILayout.LabelField("Tracking Axis", GUILayout.MinWidth(60f));
            EditorGUILayout.EndHorizontal();

            var units = new string[2]
            {
                "%",
                "WU"
            };

            List<RailNode> nodes = rail.Nodes;

            for (int i = 0; i < nodes.Count - 1; ++i)
            {
                var node = nodes[i];
                EditorGUILayout.BeginHorizontal();

                EditorGUILayout.LabelField(i.ToString(), GUILayout.Width(30f));

                var newJoin = EditorGUILayout.FloatField(node.Join, GUILayout.MinWidth(45f));
                if (node.Join != newJoin)
                {
                    Undo.RecordObject(rail, "Change node join value");
                    node.Join = newJoin;
                }

                var newJoinUnit = (UnitOfMeasurement)EditorGUILayout.Popup((int)node.JoinUnit, units, GUILayout.Width(36f));
                if (node.JoinUnit != newJoinUnit)
                {
                    Undo.RecordObject(rail, "Change node join unit");
                    node.JoinUnit = newJoinUnit;
                }

                var newLeave = EditorGUILayout.FloatField(node.Leave, GUILayout.MinWidth(45f));
                if (node.Leave != newLeave)
                {
                    Undo.RecordObject(rail, "Change node leave value");
                    node.Leave = newLeave;
                }

                var newLeaveUnit = (UnitOfMeasurement)EditorGUILayout.Popup((int)node.LeaveUnit, units, GUILayout.Width(36f));
                if (node.LeaveUnit != newLeaveUnit)
                {
                    Undo.RecordObject(rail, "Change node leave unit");
                    node.LeaveUnit = newLeaveUnit;
                }

                var newTrackingAxis = (TrackingAxis)EditorGUILayout.EnumPopup(node.TrackingAxis, GUILayout.MinWidth(60f));
                if (node.TrackingAxis != newTrackingAxis)
                {
                    Undo.RecordObject(rail, "Change node tracking axis");
                    node.TrackingAxis = newTrackingAxis;
                }

                EditorGUILayout.EndHorizontal();
            }
        }
    }
}
