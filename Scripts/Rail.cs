using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR

using UnityEditor;

#endif

namespace Railcam2D
{
    [DisallowMultipleComponent]
    public class Rail : MonoBehaviour
    {
        public List<RailNode> Nodes = new List<RailNode>();

        private void Awake()
        {
            if (transform.parent == null)
            {
                Debug.LogError("The game object " + gameObject.name + " has no parent. Rail components require a parent object with a Railcam2DCore component.");
            }
            else if (GetComponentInParent<Railcam2DCore>() == null)
            {
                Debug.LogError("Railcam2DCore component not found on parent of game object " + gameObject.name + ". Rail components require a parent object with a Railcam2DCore component.");
            }
        }

        #if UNITY_EDITOR

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = EditorPreferences.GetColor32(EditorPreferences.RailColorKey, EditorPreferences.RailColorValue);
            var handleSize = HandleUtility.GetHandleSize(Vector3.zero) * 0.2f;
            var nodeHandleSize = (transform.parent == null || GetComponentInParent<RailManager>() == null) ? handleSize * 0.25f : handleSize;
            var nodeGizmoSize = new Vector2(nodeHandleSize, nodeHandleSize);

            for (int i = 0; i < Nodes.Count; i++)
            {
                // Nodes
                Gizmos.DrawWireCube(Nodes[i].Position, nodeGizmoSize);
            }

            DrawRailPath();
        }

        /// <summary>Draws a line that represents a rail's path</summary>
        private void DrawRailPath()
        {
            for (int i = 0; i < Nodes.Count - 1; ++i)
            {
                Gizmos.DrawLine(Nodes[i].Position, Nodes[i + 1].Position);
            }
        }

        #endif
    }
}
