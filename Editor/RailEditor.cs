using UnityEditor;
using UnityEngine;

namespace Railcam2D {
    [CustomEditor (typeof (Rail))]
    public class RailEditor : Editor {
        public override void OnInspectorGUI () {
            var rail = (Rail) target;
            if (target == null) {
                return;
            }

            GUIUtilities.ComponentHelpBox (rail, "Use a Rail Manager to edit this rail.");
        }
    }
}