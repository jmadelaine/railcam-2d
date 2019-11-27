using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR

using UnityEditor;

#endif

namespace Railcam2D
{
    public interface IRail
    {
        Vector3 GetCameraPosition(Vector3 cameraPosition, Vector3 targetPosition);
    }

    [DisallowMultipleComponent]
    public class Rail : MonoBehaviour, IRail
    {
        public List<RailNode> Nodes = new List<RailNode>();
        private Railcam2DCore _core;

        private void Awake()
        {
            if (_core == null)
            {
                if (transform.parent == null)
                    UnityEngine.Debug.LogError("The game object " + gameObject.name + " has no parent. Rail components require a parent object with a Railcam2DCore component.");
                else
                {
                    _core = GetComponentInParent<Railcam2DCore>();
                    if (_core == null)
                        UnityEngine.Debug.LogError("Railcam2DCore component not found on parent of game object " + gameObject.name + ". Rail components require a parent object with a Railcam2DCore component.");
                }
            }
        }

        private class NodeWithProximity
        {
            public RailNode Node { get; set; }
            public float Proximity { get; set; }
        }

        /// <summary>Returns Vector3 representing the position the camera should be on the next frame. Used by Railcam 2D Core.</summary>
        public Vector3 GetCameraPosition(Vector3 cameraPosition, Vector3 targetPosition)
        {
            if (_core == null || Nodes.Count < 2)
            {
                return targetPosition;
            }

            var newCameraPosition = Vector3.zero;

            var currentProximity = float.MaxValue;
            for(var i = 0; i < Nodes.Count - 1; ++i)
            {
                var n = Nodes[i];
                var nextNode = Nodes[i + 1];

                var proximalPoint = n.TrackingAxis == TrackingAxis.XY
                    ? GetClosestPointOnLineToPoint(targetPosition, n.Position, nextNode.Position)
                    : GetPointOnLineUsingTrackingAxis(targetPosition, n.Position, nextNode.Position, n.TrackingAxis);

                if(i < Nodes.Count - 2
                    && proximalPoint == nextNode.Position
                    && (n.TrackingAxis == TrackingAxis.XY
                        || nextNode.TrackingAxis == n.TrackingAxis))
                {

                    var directionN = nextNode.Position - n.Position;
                    var directionNext = Nodes[i + 2].Position - nextNode.Position;

                    if((nextNode.TrackingAxis == TrackingAxis.X && directionN.x != 0 && directionN.x < 0 == directionNext.x < 0)
                        || (nextNode.TrackingAxis == TrackingAxis.Y && directionN.y != 0 && directionN.y < 0 == directionNext.y < 0))
                    {
                        continue;
                    }
                    else
                    {
                        newCameraPosition = proximalPoint;
                        currentProximity = ((Vector2)proximalPoint - (Vector2)targetPosition).sqrMagnitude;
                        continue;
                    }
                }

                if(i > 0 && proximalPoint == n.Position
                    && !((n.TrackingAxis == TrackingAxis.X && targetPosition.x == n.Position.x)
                        || (n.TrackingAxis == TrackingAxis.Y && targetPosition.y == n.Position.y)))
                {
                    var prevTrackingAxis = Nodes[i - 1].TrackingAxis;
                    var thisProximity = ((Vector2)proximalPoint - (Vector2)targetPosition).sqrMagnitude;
                    if(prevTrackingAxis == TrackingAxis.XY || prevTrackingAxis == n.TrackingAxis)
                    {
                        if(thisProximity <= currentProximity)
                        {
                            newCameraPosition = proximalPoint;
                            currentProximity = ((Vector2)proximalPoint - (Vector2)targetPosition).sqrMagnitude;
                        }
                    }
                    continue;
                }

                var proximity = ((Vector2)proximalPoint - (Vector2)targetPosition).sqrMagnitude;

                if (proximity <= currentProximity)
                {
                    newCameraPosition = proximalPoint;
                    currentProximity = proximity;
                }
            }

            return newCameraPosition;
        }

        private float GetDirectionAlongAxis(Vector2 a, Vector2 b, TrackingAxis axis)
        {
            return axis == TrackingAxis.X ? b.x - a.x : b.y - a.y;
        }

        private Vector3 GetClosestPointOnLineToPoint(Vector3 p, Vector3 a, Vector3 b)
        {
            var aToBV3 = b - a;
            var aToBV2 = (Vector2)b - (Vector2)a;
            var aToPV2 = (Vector2)p - (Vector2)a;
            var sqMag = aToBV2.sqrMagnitude;

            var t = Vector2.Dot(aToPV2, aToBV2) / sqMag;

            return new Vector3(
                Mathf.Clamp(a.x + aToBV3.x * t, Mathf.Min(a.x, b.x), Mathf.Max(a.x, b.x)),
                Mathf.Clamp(a.y + aToBV3.y * t, Mathf.Min(a.y, b.y), Mathf.Max(a.y, b.y)),
                Mathf.Clamp(a.z + aToBV3.z * t, Mathf.Min(a.z, b.z), Mathf.Max(a.z, b.z))
            );
        }

        private Vector3 GetPointOnLineUsingTrackingAxis(Vector3 point, Vector3 a, Vector3 b, TrackingAxis trackingAxis)
        {
            var posClamped = new Vector3(
                Mathf.Clamp(point.x, Mathf.Min(a.x, b.x), Mathf.Max(a.x, b.x)),
                Mathf.Clamp(point.y, Mathf.Min(a.y, b.y), Mathf.Max(a.y, b.y)),
                Mathf.Clamp(point.z, Mathf.Min(a.z, b.z), Mathf.Max(a.z, b.z)));

            var invLerp =
                trackingAxis == TrackingAxis.X
                    ? Mathf.InverseLerp(a.x, b.x, posClamped.x)
                    : trackingAxis == TrackingAxis.Y
                        ? Mathf.InverseLerp(a.y, b.y, posClamped.y)
                        : Mathf.InverseLerp(a.z, b.z, posClamped.z);

            return new Vector3(
                Mathf.Lerp(a.x, b.x, invLerp),
                Mathf.Lerp(a.y, b.y, invLerp),
                Mathf.Lerp(a.z, b.z, invLerp)
            );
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
        /// <param name="rail">The rail whose path to draw</param>
        private void DrawRailPath()
        {
            for (int i = 0; i < Nodes.Count - 1; i++)
            {
                Gizmos.DrawLine(Nodes[i].Position, Nodes[i + 1].Position);
            }
        }

        #endif
    }
}
