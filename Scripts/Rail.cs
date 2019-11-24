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
                    Debug.LogError("The game object " + gameObject.name + " has no parent. Rail components require a parent object with a Railcam2DCore component.");
                else
                {
                    _core = GetComponentInParent<Railcam2DCore>();
                    if (_core == null)
                        Debug.LogError("Railcam2DCore component not found on parent of game object " + gameObject.name + ". Rail components require a parent object with a Railcam2DCore component.");
                }
            }
        }

        /// <summary>Returns Vector3 representing the position the camera should be on the next frame. Used by Railcam 2D Core.</summary>
        public Vector3 GetCameraPosition(Vector3 cameraPosition, Vector3 targetPosition)
        {
            if (_core == null || Nodes.Count < 2)
            {
                return targetPosition;
            }

            // The node that controls the rail segment the camera is nearest to
            RailNode primaryCameraNode = GetPrimaryNode(cameraPosition);

            // The node that controls the rail segment the target is nearest to
            RailNode primaryTargetNode = GetPrimaryNode(targetPosition);

            if (primaryCameraNode == primaryTargetNode)
            {
                return GetPointOnLineWithOrientation(targetPosition, primaryTargetNode.Position, Nodes[Nodes.IndexOf(primaryTargetNode) + 1].Position, primaryTargetNode.Orientation);
            }
            else
            {
                // TODO: Camera should be on different rail segment than it currently is,
                // so camera should move along rail until it reaches the correct segment.

                // Camera must traverse all rails between itself and the targetposition,
                // To set a new position for the camera, we need to know how far it will travel in the next frame, and
                // then apply this distance along the rail track.

                // How can we calculate the distance it will travel in the next frame? Smoothing?
                // So maybe smoothing should consider whether on rail or not.
                // If no rail, smoothing just calculates new position based on target position and smooth factor,
                // but if on rail, smoothing needs to calculate total distance along rail to target position,
                // then calculates what distance it will move this frame, and apply it to this distance, along the rail.

                return GetPointOnLineWithOrientation(targetPosition, primaryTargetNode.Position, Nodes[Nodes.IndexOf(primaryTargetNode) + 1].Position, primaryTargetNode.Orientation);
            }
        }

        public RailNode GetPrimaryNode(Vector3 point)
        {
            var proximalNode = GetClosestNodeToPoint(point, Nodes);
            var proximalNodeIndex = Nodes.IndexOf(proximalNode);

            if (proximalNodeIndex == 0)
            {
                return proximalNode;
            }

            var prevNode = Nodes[proximalNodeIndex - 1];

            if(proximalNodeIndex == Nodes.Count - 1)
            {
                return prevNode;
            }

            var nextNode = Nodes[proximalNodeIndex + 1];

            if(prevNode.Orientation == proximalNode.Orientation)
            {
                var directionPrevSegment = proximalNode.Position - prevNode.Position;
                var directionNextSegment = nextNode.Position - proximalNode.Position;
                
                if((prevNode.Orientation == TrackingOrientation.Horizontal && directionNextSegment.x >= 0 && point.x < proximalNode.Position.x)
                    || (prevNode.Orientation == TrackingOrientation.Vertical && directionNextSegment.y >= 0 && point.y < proximalNode.Position.y))
                {
                    return prevNode;
                }

                return proximalNode;
            }

            var prevSegmentPos = GetPointOnLineWithOrientation(point, prevNode.Position, proximalNode.Position, prevNode.Orientation);
            var nextSegmentPos = GetPointOnLineWithOrientation(point, proximalNode.Position, nextNode.Position, proximalNode.Orientation);

            return (prevSegmentPos - point).sqrMagnitude < (nextSegmentPos - point).sqrMagnitude ? prevNode : proximalNode; 
        }

        public Vector3 GetPointOnLineWithOrientation(Vector3 point, Vector3 a, Vector3 b, TrackingOrientation orientation)
        {
            var posClamped = new Vector3(
                Mathf.Clamp(point.x, Mathf.Min(a.x, b.x), Mathf.Max(a.x, b.x)),
                Mathf.Clamp(point.y, Mathf.Min(a.y, b.y), Mathf.Max(a.y, b.y)),
                Mathf.Clamp(point.z, Mathf.Min(a.z, b.z), Mathf.Max(a.z, b.z)));

            var invLerp =
                orientation == TrackingOrientation.Horizontal
                    ? Mathf.InverseLerp(a.x, b.x, posClamped.x)
                    : Mathf.InverseLerp(a.y, b.y, posClamped.y);

            return new Vector3(
                Mathf.Lerp(a.x, b.x, invLerp),
                Mathf.Lerp(a.y, b.y, invLerp),
                Mathf.Lerp(a.z, b.z, invLerp)
            );
        }

        public RailNode GetClosestNodeToPoint(Vector3 point, List<RailNode> nodes)
        {
            RailNode node = null;
            var smallestSqDistance = float.MaxValue;

            foreach(var n in nodes)
            {
                var sqMag = (n.Position - point).sqrMagnitude;
                if(sqMag < smallestSqDistance)
                {
                    smallestSqDistance = sqMag;
                    node = n;
                }
            }

            return node;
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
