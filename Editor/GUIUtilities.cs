using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Railcam2D {
    public static class GUIUtilities {
        private static EditorApplication.CallbackFunction callbackRemoveObject = new EditorApplication.CallbackFunction(Remove);
        private static GameObject childObjectToDelete;

        private static void Remove() {
            Undo.DestroyObjectImmediate(childObjectToDelete);
            EditorApplication.delayCall -= callbackRemoveObject;
        }

        public static void RemoveChildObject(GameObject objectToRemove) {
            childObjectToDelete = objectToRemove;
            EditorApplication.delayCall += callbackRemoveObject;
            GUIUtility.ExitGUI();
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
