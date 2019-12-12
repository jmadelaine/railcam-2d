using UnityEditor;
using UnityEngine;

namespace Railcam2D {
    [CustomEditor(typeof(Rail))]
    public class RailEditor : Editor {
        public override void OnInspectorGUI() {
            var rail = (Rail)target;
            if (target == null) {
                return;
            }

            GUIUtilities.ComponentHelpBox(rail, "Use Rail Manager on the parent object to edit this rail.");
        }
    }
}
