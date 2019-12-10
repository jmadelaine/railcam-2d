using UnityEngine;
using UnityEditor;

namespace Railcam2D
{
    [CustomEditor(typeof(Rail))]
    public class RailEditor : Editor
    {
        public void OnSceneGUI()
        {
            var rail = (Rail)target;
            if (target == null)
            {
                return;
            }

            EditorRailUtilities.RenderRailPath(rail);
        }

        public override void OnInspectorGUI()
        {
            var rail = (Rail)target;
            if (target == null)
            {
                return;
            }

            GUIUtilities.ComponentHelpBox(rail, "Use Rail Manager on the parent object to edit this rail.");
        }
    }
}

