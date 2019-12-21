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
    }
}
