using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using System.Text.RegularExpressions;

namespace Railcam2D
{
    public static class GUIUtilities
    {
        #region Misc GUI
        // Used by RemoveChildObject
        private static EditorApplication.CallbackFunction callbackRemoveObject = new EditorApplication.CallbackFunction(Remove);
        private static GameObject childObjectToDelete;

        public static Regex RailNameRegex = new Regex(@"^Rail [\d]+$");

        private static void Remove()
        {
            Undo.DestroyObjectImmediate(childObjectToDelete);
            EditorApplication.delayCall -= callbackRemoveObject;
        }

        /// <summary>Removes an object and allows the process to be undone</summary>
        /// <param name="objectToRemove">The object to remove</param>
        public static void RemoveChildObject(GameObject objectToRemove)
        {
            childObjectToDelete = objectToRemove;
            EditorApplication.delayCall += callbackRemoveObject;
            GUIUtility.ExitGUI();
        }

        /// <summary>Displays a HelpBox on a Rail or Trigger component</summary>
        /// <param name="component">The component to display the HelpBox on</param>
        /// <param name="text">The text to display if the component has a parent object with a Railcam2D component</param>
        public static void ComponentHelpBox(Component component, string text)
        {
            string message = "";
            MessageType messageType = MessageType.None;

            if (component.transform.parent == null)
            {
                message = "This component requires a parent object with a Railcam2D component attached.";
                messageType = MessageType.Error;
            }
            else if (component.transform.parent.GetComponent<Railcam2DCore>() == null)
            {
                message = "Railcam2D component not found on the parent object.";
                messageType = MessageType.Error;
            }
            else
            {
                message = text;
                messageType = MessageType.Info;
            }

            EditorGUILayout.Space();
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(message, messageType);
            EditorGUILayout.Space();
            EditorGUILayout.Space();
        }

        /// <summary>Creates a header box label</summary>
        /// <param name="text">The header text</param>
        public static void EditorHeader(string text)
        {
            var style = new GUIStyle("Label");
            style.fontSize = 18;
            style.alignment = TextAnchor.MiddleCenter;
            GUILayout.Label(text, style);
        }

        /// <summary>Draws a Label at the specified position with the specified text</summary>
        /// <param name="text">The text to draw</param>
        /// <param name="position">The position of the Label</param>
        /// <param name="color">The color of the text</param>
        public static void DrawTextAtPosition(string text, Vector2 position, Color color, bool backgroundVisible)
        {
            GUIStyle style = new GUIStyle("Label");
            style.normal.textColor = color;

            if(backgroundVisible)
            {
                var background = new Texture2D(1, 1);
                background.SetPixels(new Color[] { new Color32(0, 0, 0, 64) });
                style.normal.background = background;
            }

            int fontSize = 10;
            style.fontSize = fontSize;
            Handles.Label(position, text, style);
        }

        /// <summary>Returns the position of the scene view pivot rounded to an integer</summary>
        public static Vector3 GetRoundedScenePivot()
        {
            var pivot = Vector3.zero;

            if(SceneView.lastActiveSceneView != null)
            {
                pivot = SceneView.lastActiveSceneView.pivot;
            }

            var roundX = Mathf.Round(pivot.x);
            var roundY = Mathf.Round(pivot.y);
            var roundZ = Mathf.Round(pivot.z);
            return new Vector3(roundX, roundY, roundZ);
        }

        #endregion

        #region Trigger GUI
        /// <summary>The primary method for drawing a Trigger component on the scene view</summary>
        /// <param name="trigger">The trigger to draw</param>
        /// <param name="handleSize">Handle size</param>
        /// <param name="snapSize">Snap Size</param>
        /// <param name="drawEditorHandles">Indicates whether interactive handles should be drawn</param>
        public static void DrawTriggerOnScene(Trigger trigger, float handleSize, Vector3 snapSize, bool drawEditorHandles = false)
        {
            Handles.color = EditorPreferences.GetColor32(EditorPreferences.TriggerColorKey, EditorPreferences.TriggerColorValue);

            if (drawEditorHandles)
                DrawTriggerFreeMoveHandles(trigger, handleSize, snapSize);
            else
                Handles.DrawWireCube(trigger.Position, new Vector3(handleSize * 0.25f, handleSize * 0.25f, 0));

            // Trigger Shape
            if (trigger.Shape == TriggerShape.Rectangle)
            {
                // Draw Rectangle Editor Handles
                if(drawEditorHandles)
                    DrawDynamicRectangleTrigger(trigger, handleSize, snapSize);
            }
            else if(trigger.Shape == TriggerShape.Circle)
            {
                // Draw Circle Editor Handles
                if(drawEditorHandles)
                    DrawDynamicCircleTrigger(trigger, handleSize, snapSize);
            }

            // Trigger Name Text
            string triggerText = trigger.gameObject.name;

            // Trigger Event Text
            if (drawEditorHandles)
                triggerText += GetTriggerEventText(trigger);

            DrawTextAtPosition(triggerText, trigger.Position, Handles.color, true);
        }

        /// <summary>Returns a string detailing the trigger's events</summary>
        /// <param name="trigger">The trigger whose event to draw</param>
        public static string GetTriggerEventText(Trigger trigger)
        {
            string triggerEventText = "";

            switch (trigger.Event)
            {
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

        /// <summary>Draws Free Move Handles for the specified trigger</summary>
        /// <param name="trigger">The trigger to draw handles for</param>
        /// <param name="handleSize">Handle size</param>
        /// <param name="snapSize">Snap size</param>
        public static void DrawTriggerFreeMoveHandles(Trigger trigger, float handleSize, Vector3 snapSize)
        {
            Handles.color = EditorPreferences.GetColor32(EditorPreferences.TriggerColorKey, EditorPreferences.TriggerColorValue);
            var moveHandleSize = 0.5f * handleSize;
            Vector2 newPosition = Handles.FreeMoveHandle(trigger.Position,
                Quaternion.identity,moveHandleSize, snapSize, Handles.RectangleHandleCap);
            if (trigger.Position != newPosition)
            {
                Undo.RecordObject(trigger, "Move Trigger");
                trigger.Position = newPosition;
            }
        }

        /// <summary>Draws a rectangle with interactive handles for size</summary>
        /// <param name="trigger">The trigger to draw as a rectangle</param>
        /// <param name="handleSize">Handle size</param>
        public static void DrawDynamicRectangleTrigger(Trigger trigger, float handleSize, Vector3 snapSize)
        {
            Handles.color = EditorPreferences.GetColor32(EditorPreferences.TriggerColorKey, EditorPreferences.TriggerColorValue);
            Handles.DrawLine(trigger.Position + new Vector2(0.5f * handleSize, 0f),
                trigger.Position + new Vector2(trigger.Size.x * 0.5f, 0f));
            Handles.DrawLine(trigger.Position + new Vector2(0f, 0.5f * handleSize),
                trigger.Position + new Vector2(0f, trigger.Size.y * 0.5f));

            float newSizeX = 2f *
                (Handles.FreeMoveHandle((trigger.Position + new Vector2(trigger.Size.x * 0.5f, 0f)),
                Quaternion.identity, 0.25f * handleSize, snapSize,
                Handles.RectangleHandleCap).x - trigger.Position.x);
            if (trigger.Size.x != newSizeX)
            {
                Undo.RecordObject(trigger, "Change Trigger Size");
                if (newSizeX < 0f)
                    newSizeX = 0f;
                trigger.Size.x = newSizeX;
            }

            float newSizeY = 2f *
                (Handles.FreeMoveHandle((trigger.Position + new Vector2(0f, trigger.Size.y * 0.5f)),
                Quaternion.identity, 0.25f * handleSize, snapSize,
                Handles.RectangleHandleCap).y - trigger.Position.y);
            if (trigger.Size.y != newSizeY)
            {
                Undo.RecordObject(trigger, "Change Trigger Size");
                if (newSizeY < 0f)
                    newSizeY = 0f;
                trigger.Size.y = newSizeY;
            }
        }

        /// <summary>Draws a circle with interactive handles for radius</summary>
        /// <param name="trigger">The trigger to draw as a circle</param>
        /// <param name="handleSize">Handle size</param>
        public static void DrawDynamicCircleTrigger(Trigger trigger, float handleSize, Vector3 snapSize)
        {
            Handles.color = EditorPreferences.GetColor32(EditorPreferences.TriggerColorKey, EditorPreferences.TriggerColorValue);
            Handles.DrawLine(trigger.Position + new Vector2(0.5f * handleSize, 0f),
                trigger.Position + new Vector2(trigger.Radius, 0f));
            float newRadius = Handles.FreeMoveHandle((trigger.Position + new Vector2(trigger.Radius, 0f)),
                Quaternion.identity, 0.25f * handleSize, snapSize,
                Handles.RectangleHandleCap).x - trigger.Position.x;
            if (trigger.Radius != newRadius)
            {
                Undo.RecordObject(trigger, "Change Trigger Radius");
                if (newRadius < 0f)
                    newRadius = 0f;
                trigger.Radius = newRadius;
            }
        }

        /// <summary>Creates a game object with a Trigger component as a child of the specified object</summary>
        /// <param name="parentObject">The game object to add a child with a Trigger component to</param>
        /// <param name="newIndex">The index to append to the child object's name</param>
        public static void AddTriggerObjectAsChild(GameObject parentObject, int newIndex)
        {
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