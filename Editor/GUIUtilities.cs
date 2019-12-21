using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Railcam2D {
    public static class GUIUtilities {
        private static EditorApplication.CallbackFunction callbackRemoveObject = new EditorApplication.CallbackFunction(Remove);
        private static GameObject childObjectToDelete;

        public static Regex RailNameRegex = new Regex(@"^Rail [\d]+$");

        private static void Remove() {
            Undo.DestroyObjectImmediate(childObjectToDelete);
            EditorApplication.delayCall -= callbackRemoveObject;
        }

        public static void RemoveChildObject(GameObject objectToRemove) {
            childObjectToDelete = objectToRemove;
            EditorApplication.delayCall += callbackRemoveObject;
            GUIUtility.ExitGUI();
        }

        public static void ComponentHelpBox(Component component, string text) {
            string message = "";
            MessageType messageType = MessageType.None;

            if (Object.FindObjectsOfType<Railcam2DCore>().Length < 1) {
                message = "Railcam2DCore component not found in scene. Railcam2D Rail components require a Railcam2DCore component to be present.";
                messageType = MessageType.Error;
            } else {
                message = text;
                messageType = MessageType.Info;
            }

            EditorGUILayout.Space();
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(message, messageType);
            EditorGUILayout.Space();
            EditorGUILayout.Space();
        }

        public static void EditorHeader(string text) {
            var style = new GUIStyle("Label");
            style.fontSize = 18;
            style.alignment = TextAnchor.MiddleCenter;
            GUILayout.Label(text, style);
        }

        public static Vector3 GetRoundedScenePivot() {
            var pivot = Vector3.zero;

            if (SceneView.lastActiveSceneView != null) {
                pivot = SceneView.lastActiveSceneView.pivot;
            }

            var roundX = Mathf.Round(pivot.x);
            var roundY = Mathf.Round(pivot.y);
            var roundZ = Mathf.Round(pivot.z);
            return new Vector3(roundX, roundY, roundZ);
        }

        public static void StartListItem(int lines, int i, int topOfList) {
            var margin = EditorGUIUtility.standardVerticalSpacing * 4;
            var itemX = margin * 2;
            var itemRight = margin;
            var itemWidth = EditorGUIUtility.currentViewWidth - itemX - itemRight;
            var itemHeight = (EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing) * lines + margin * 1.5f;
            var itemY = topOfList + ((itemHeight + margin) * i);

            EditorGUI.DrawRect(
                new Rect(
                    itemX,
                    itemY,
                    itemWidth,
                    itemHeight),
                new Color(0.89f, 0.89f, 0.89f));

            EditorGUI.DrawRect(
                new Rect(
                    itemX - 2,
                    itemY,
                    1,
                    itemHeight + 2),
                new Color(0.6f, 0.6f, 0.6f));

            EditorGUI.DrawRect(
                new Rect(
                    itemX - 2,
                    itemY + itemHeight,
                    itemWidth + 2,
                    1),
                new Color(0.5f, 0.5f, 0.5f));

            EditorGUI.DrawRect(
                new Rect(
                    itemX - 2,
                    itemY + itemHeight + 1,
                    itemWidth + 2,
                    1),
                new Color(0.7f, 0.7f, 0.7f));

            EditorGUILayout.BeginVertical();
            EditorGUILayout.LabelField("", GUILayout.Width(0), GUILayout.Height(margin));
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("", GUILayout.Width(margin / 2), GUILayout.Height(0));
            EditorGUILayout.BeginVertical();
        }

        public static void EndListItem() {
            var margin = EditorGUIUtility.standardVerticalSpacing * 4;
            EditorGUILayout.EndVertical();
            EditorGUILayout.LabelField("", GUILayout.Width(margin / 2));
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField("", GUILayout.Width(0), GUILayout.Height(margin));
            EditorGUILayout.EndVertical();
        }

        #region Trigger GUI
        public static void DrawTriggerOnScene(Trigger trigger, float handleSize, Vector3 snapSize, bool drawEditorHandles = false) {
            if (drawEditorHandles)
                DrawTriggerFreeMoveHandles(trigger, handleSize, snapSize);
            else
                Handles.DrawWireCube(trigger.Position, new Vector3(handleSize * 0.25f, handleSize * 0.25f, 0));

            // Trigger Shape
            if (trigger.Shape == TriggerShape.Rectangle) {
                // Draw Rectangle Editor Handles
                if (drawEditorHandles)
                    DrawDynamicRectangleTrigger(trigger, handleSize, snapSize);
            } else if (trigger.Shape == TriggerShape.Circle) {
                // Draw Circle Editor Handles
                if (drawEditorHandles)
                    DrawDynamicCircleTrigger(trigger, handleSize, snapSize);
            }

            // Trigger Name Text
            string triggerText = trigger.gameObject.name;

            // Trigger Event Text
            if (drawEditorHandles)
                triggerText += GetTriggerEventText(trigger);

            // DrawTextAtPosition(triggerText, trigger.Position, Handles.color, true);
        }

        public static string GetTriggerEventText(Trigger trigger) {
            string triggerEventText = "";

            switch (trigger.Event) {
                case TriggerEvent.ConnectToSelectedRail:
                    if (trigger.SelectedRail != null)
                        triggerEventText = "\nConnect: " + trigger.SelectedRail.name;
                    break;
                case TriggerEvent.DisconnectFromSelectedRail:
                    if (trigger.SelectedRail != null)
                        triggerEventText = "\nDisconnect: " + trigger.SelectedRail.name;
                    break;
                case TriggerEvent.DisconnectFromAllRails:
                    triggerEventText = "\nDisconnect: ALL";
                    break;
                case TriggerEvent.Generic:
                    triggerEventText = "\nGeneric";
                    break;
                default:
                    break;
            }

            return triggerEventText;
        }

        public static void DrawTriggerFreeMoveHandles(Trigger trigger, float handleSize, Vector3 snapSize) {
            var moveHandleSize = 0.5f * handleSize;
            Vector2 newPosition = Handles.FreeMoveHandle(trigger.Position,
                Quaternion.identity, moveHandleSize, snapSize, Handles.RectangleHandleCap);
            if (trigger.Position != newPosition) {
                Undo.RecordObject(trigger, "Move Trigger");
                trigger.Position = newPosition;
            }
        }

        public static void DrawDynamicRectangleTrigger(Trigger trigger, float handleSize, Vector3 snapSize) {
            Handles.DrawLine(trigger.Position + new Vector2(0.5f * handleSize, 0f),
                trigger.Position + new Vector2(trigger.Size.x * 0.5f, 0f));
            Handles.DrawLine(trigger.Position + new Vector2(0f, 0.5f * handleSize),
                trigger.Position + new Vector2(0f, trigger.Size.y * 0.5f));

            float newSizeX = 2f
                * (Handles.FreeMoveHandle((trigger.Position + new Vector2(trigger.Size.x * 0.5f, 0f)),
                    Quaternion.identity, 0.25f * handleSize, snapSize,
                    Handles.RectangleHandleCap).x - trigger.Position.x);
            if (trigger.Size.x != newSizeX) {
                Undo.RecordObject(trigger, "Change Trigger Size");
                if (newSizeX < 0f)
                    newSizeX = 0f;
                trigger.Size.x = newSizeX;
            }

            float newSizeY = 2f
                * (Handles.FreeMoveHandle((trigger.Position + new Vector2(0f, trigger.Size.y * 0.5f)),
                    Quaternion.identity, 0.25f * handleSize, snapSize,
                    Handles.RectangleHandleCap).y - trigger.Position.y);
            if (trigger.Size.y != newSizeY) {
                Undo.RecordObject(trigger, "Change Trigger Size");
                if (newSizeY < 0f)
                    newSizeY = 0f;
                trigger.Size.y = newSizeY;
            }
        }

        public static void DrawDynamicCircleTrigger(Trigger trigger, float handleSize, Vector3 snapSize) {
            Handles.DrawLine(trigger.Position + new Vector2(0.5f * handleSize, 0f),
                trigger.Position + new Vector2(trigger.Radius, 0f));
            float newRadius = Handles.FreeMoveHandle((trigger.Position + new Vector2(trigger.Radius, 0f)),
                Quaternion.identity, 0.25f * handleSize, snapSize,
                Handles.RectangleHandleCap).x - trigger.Position.x;
            if (trigger.Radius != newRadius) {
                Undo.RecordObject(trigger, "Change Trigger Radius");
                if (newRadius < 0f)
                    newRadius = 0f;
                trigger.Radius = newRadius;
            }
        }

        /// <summary>Creates a game object with a Trigger component as a child of the specified object</summary>
        /// <param name="parentObject">The game object to add a child with a Trigger component to</param>
        /// <param name="newIndex">The index to append to the child object's name</param>
        public static void AddTriggerObjectAsChild(GameObject parentObject, int newIndex) {
            var triggerObj = new GameObject();
            triggerObj.transform.parent = parentObject.transform;
            triggerObj.transform.position = parentObject.transform.position;
            triggerObj.name = "Trigger " + newIndex.ToString();

            var triggerComponent = triggerObj.AddComponent<Trigger>();
            triggerComponent.Position = GetRoundedScenePivot();
            triggerComponent.StartActive = true;
            triggerComponent.ScanInterval = 0.1f;
            triggerComponent.Radius = 5f;
            triggerComponent.Size = new Vector2(10f, 10f);

            Undo.RegisterCreatedObjectUndo(triggerObj, "Add Trigger Object");
        }
        #endregion
    }
}
