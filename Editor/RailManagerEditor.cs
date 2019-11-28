using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using System.Linq;

namespace Railcam2D
{
    [CustomEditor(typeof(RailManager))]
    public class RailManagerEditor : Editor
    {
        #region Private Variables
        // Used for labels and tooltips
        private GUIContent _content;

        // All Rail components managed by the Rail Manager
        private List<Rail> _rails;

        // The index of the rail currently being edited
        private int _currentRailIndex = -1;

        // Forces SceneView.RepaintAll() due to SceneGUI of other editors being influenced by this editor
        private bool _repaintScene;
        #endregion

        #region Enable
        public void OnEnable()
        {
            var railManager = (RailManager)target;
            if (target == null)
                return;

            _rails = Utilities.GetRailsFromChildren(railManager.gameObject, true);

            if(_rails.Count > 0)
            {
                _currentRailIndex = 0;
            }
        }
        #endregion

        #region SceneGUI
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
            }

            // Sync editor values with scene if rail is displayed in editor
            if (_currentRailIndex != -1)
                Repaint();
        }
        #endregion

        #region InspectorGUI
        public override void OnInspectorGUI()
        {
            var railManager = (RailManager)target;
            if (target == null)
                return;

            _rails = Utilities.GetRailsFromChildren(railManager.gameObject, true);

            // Prevents index out of range exceptions if the adding of a rail is undone
            // while its values are displayed in the editor
            if (_currentRailIndex >= _rails.Count)
                _currentRailIndex = -1;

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

            EditorGUILayout.EndHorizontal();

            if(_rails.Count > 0 && _currentRailIndex > -1)
            {
                EditorGUILayout.Space();
                RenderActionButtons();
                EditorGUILayout.Space();
                InitializeMainEditor(railManager);
                EditorGUILayout.Space();
                EditorGUILayout.Space();
                EditorGUILayout.Space();
            }
        }
        #endregion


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


        #region Private Methods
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
            _content = new GUIContent("New Rail", "");
            if (GUILayout.Button(_content, GUILayout.Width(96f), GUILayout.Height(32f)))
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
            GUILayout.BeginHorizontal();


            // TODO: Why does this not populate 2 rails with same name?? It should!

                var railNames = new string[_rails.Count];
                for(var i = 0; i <  _rails.Count; ++i)
                {
                    railNames[i] = _rails[i].name;
                }

                var prevFontSize = EditorStyles.popup.fontSize; 
                var prevFixedHeight = EditorStyles.popup.fixedHeight;


                EditorStyles.popup.fontSize = 18;
                EditorStyles.popup.fixedHeight = 34f;

                var railIndex = EditorGUILayout.Popup(_currentRailIndex, railNames, GUILayout.Height(34f));
                if (_currentRailIndex != railIndex)
                {
                    _currentRailIndex = railIndex;
                }

                EditorStyles.popup.fontSize = prevFontSize;
                EditorStyles.popup.fixedHeight = prevFixedHeight;

            GUILayout.EndHorizontal();
        }

        private void RenderActionButtons()
        {
            GUILayout.BeginHorizontal();

            var rail = _rails[_currentRailIndex];

            // Button to find rail in Scene View
            if (GUILayout.Button(new GUIContent("Show in Scene", "Show in scene"), GUILayout.Height(24f)))
            {
                FindInScene(rail);
            }

            // Button to delete rail from Scene
            if (GUILayout.Button(new GUIContent("Delete rail", "Delete rail"), GUILayout.Height(24f)))
            {
                RemoveRail(rail);
            }

            GUILayout.EndHorizontal();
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

        /// <summary>Sets the currently displayed rail and text in the main editor</summary>
        /// <param name="railManager">The RailManager component selected in the Inspector</param>
        private void InitializeMainEditor(RailManager railManager)
        {
            // Default values
            Rail currentRail = null;

            // If a rail is supposed to be displayed
            if(_currentRailIndex != -1 && _rails[_currentRailIndex] != null)
            {
                currentRail = _rails[_currentRailIndex];
            }

            DrawMainEditor(currentRail);
        }

        /// <summary>Draws the main editor used for editing rail values</summary>
        /// <param name="rail">The Rail component whose values to display</param>
        /// <param name="heading">The string to display in the EditorHeader</param>
        private void DrawMainEditor(Rail rail)
        {
            // Default values used when rail == null.
            Color currentColor = Color.grey;
            EditorGUILayout.Space();

            // Rail Nodes
            if(rail != null)
                ListRailNodes(rail);
        }
        
        /// <summary>Displays a list of nodes for the current rail</summary>
        /// <param name="rail">The Rail component whose nodes to display</param>
        private void ListRailNodes(Rail rail)
        {
            List<RailNode> nodes = rail.Nodes;

            // Column Labels
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Node #", GUILayout.Width(60f));
            EditorGUILayout.LabelField("Position", GUILayout.MinWidth(105f));
            EditorGUILayout.LabelField("Tracking Axis", GUILayout.MinWidth(40f));
            EditorGUILayout.EndHorizontal();

            for (int i = 0; i < nodes.Count; i++)
            {
                var node = nodes[i];
                EditorGUILayout.BeginHorizontal();

                // Row Label
                EditorGUILayout.LabelField("Node " + i.ToString(), GUILayout.Width(60f));

                // Position
                var newPosition = EditorGUILayout.Vector3Field(GUIContent.none, node.Position, GUILayout.MinWidth(105f));
                if (node.Position != newPosition)
                {
                    Undo.RecordObject(rail, "Move Node");
                    node.Position = newPosition;
                }

                var newTrackingAxis = (TrackingAxis)EditorGUILayout.EnumPopup(node.TrackingAxis, GUILayout.Width(80f));
                if (node.TrackingAxis != newTrackingAxis)
                {
                    Undo.RecordObject(rail, "Change Node Tracking Axis");
                    node.TrackingAxis = newTrackingAxis;
                }

                // Buttons for shifting, inserting, and removing nodes
                NodeEditorButtons(rail, i);
                EditorGUILayout.EndHorizontal();
            }

            // Button to add node
            _content = new GUIContent("\u002b", "Add node");
            if (GUILayout.Button(_content))
            {
                Vector3 newNodePos;
                if (nodes.Count > 0)
                    newNodePos = nodes[nodes.Count - 1].Position + new Vector3(2f, 2f, 0f);
                else
                    newNodePos = GUIUtilities.GetRoundedScenePivot();

                GUIUtilities.AddRailNode(rail, newNodePos);
                _repaintScene = true;
            }
        }

        /// <summary>Creates Buttons for organising a rail's nodes</summary>
        /// <param name="rail">The rail whose nodes are being edited</param>
        /// <param name="i">Index of the node to be edited</param>
        private void NodeEditorButtons(Rail rail, int i)
        {
            var nodes = rail.Nodes;

            // Shift Up
            _content = new GUIContent("\u25b2", "Shift up");
            if (GUILayout.Button(_content, EditorStyles.miniButtonLeft, GUILayout.Width(20f)))
                if (i > 0)
                {
                    Undo.RecordObject(rail, "Shift Node Up");
                    var node = nodes[i];
                    nodes.RemoveAt(i);
                    nodes.Insert(i - 1, node);
                    _repaintScene = true;
                }

            // Shift Down
            _content = new GUIContent("\u25bc", "Shift down");
            if (GUILayout.Button(_content, EditorStyles.miniButtonMid, GUILayout.Width(20f)))
                if (i < nodes.Count - 1)
                {
                    Undo.RecordObject(rail, "Shift Node Down");
                    var node = nodes[i];
                    nodes.RemoveAt(i);
                    nodes.Insert(i + 1, node);
                    _repaintScene = true;
                }

            // Insert
            _content = new GUIContent("\u002b", "Insert");
            if (GUILayout.Button(_content, EditorStyles.miniButtonMid, GUILayout.Width(20f)))
            {
                Vector3 newNodePos;
                if (i == 0)
                    newNodePos = nodes[i].Position - new Vector3(2f, 2f, 0f);
                else
                    newNodePos = (nodes[i].Position + nodes[i - 1].Position) * 0.5f;

                GUIUtilities.InsertRailNode(rail, i, newNodePos);
                _repaintScene = true;
            }

            // Remove
            _content = new GUIContent("\u2212", "Remove");
            if (GUILayout.Button(_content, EditorStyles.miniButtonRight, GUILayout.Width(20f)))
                if (nodes.Count > 2)
                {
                    GUIUtilities.RemoveRailNode(rail, i);
                    _repaintScene = true;
                }
        }
        #endregion
    }
}
