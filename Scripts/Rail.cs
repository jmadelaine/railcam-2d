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

        /// <summary>Returns Vector3 representing the position the camera should be on the next frame. Used by Railcam 2D Core.</summary>
        public Vector3 GetCameraPosition(Vector3 cameraPosition, Vector3 targetPosition)
        {
            if (_core == null || Nodes.Count < 2)
            {
                return targetPosition;
            }

            // The node that controls the rail segment the camera is nearest to
            // RailNode primaryCameraNode = GetPrimaryNodeByProximalRailSegment(cameraPosition);

            // The node that controls the rail segment the target is nearest to
            RailNode primaryTargetNode = GetPrimaryNodeByProximalRailSegment(targetPosition);

            Debug.Log(Nodes.IndexOf(primaryTargetNode));


            primaryTargetNode = ApplyRecursive(targetPosition, primaryTargetNode);

            // if (primaryCameraNode == primaryTargetNode)
            // {
                return GetPointOnLineUsingTrackingAxis(targetPosition, primaryTargetNode.Position, Nodes[Nodes.IndexOf(primaryTargetNode) + 1].Position, primaryTargetNode.TrackingAxis);
            // else
            // {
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
            // }
        }

        // TODO:
        // What we really want is a method of determining the primary node that gets primary node by intersection if
        // the closest node is further away than the closest intersecting node is on the relative axis,
        // i.e. if target is at 0x0y, proximal node is -10x0y but intersecting node is -5x 30y, then clearly the intersecting node
        // is primary, whereas if intersecting node is -5 but proximal node is -4x, or is it?
        // What determines whether a proximal node gets favoured over an intersecting node?


// Currently works for trackingaxis.x only
// TODO: make more efficient and less verbose.

    public RailNode ApplyRecursive(Vector3 targetPosition, RailNode node)
    {
        var i = Nodes.IndexOf(node);
        var nextNode = Nodes[i + 1];
        var segment = nextNode.Position - node.Position;
        var isPositiveDirection = segment.x >= 0;

        if(node.TrackingAxis == TrackingAxis.X)
        {
            if((isPositiveDirection && targetPosition.x >= nextNode.Position.x)
                || (!isPositiveDirection && targetPosition.x <= nextNode.Position.x))
            {
                if(i == Nodes.Count - 2)
                {
                    return node;
                }

                var ascendingNode = nextNode;
                while(Nodes.IndexOf(ascendingNode) < Nodes.Count - 2)
                {
                    var firstNode = ascendingNode;
                    var secondNode = Nodes[Nodes.IndexOf(ascendingNode) + 1];

                    var d = secondNode.Position - firstNode.Position;

                    if((d.x >= 0 && targetPosition.x >= secondNode.Position.x) || (d.x < 0 && targetPosition.x <= secondNode.Position.x))
                    {
                        ascendingNode = secondNode;
                    }
                    else 
                    {
                        break;
                    }
                }

                return ascendingNode;
            }
            else if((isPositiveDirection && targetPosition.x < node.Position.x)
                || (!isPositiveDirection && targetPosition.x > node.Position.x))
            {
                if(i == 0)
                {
                    return node;
                }

                var descendingNode = node;
                while(Nodes.IndexOf(descendingNode) > 0)
                {
                    var firstNode = Nodes[Nodes.IndexOf(descendingNode) - 1];
                    var secondNode = descendingNode;

                    var d = secondNode.Position - firstNode.Position;

                    if((d.x >= 0 && targetPosition.x < firstNode.Position.x) || (d.x < 0 && targetPosition.x > firstNode.Position.x))
                    {
                        descendingNode = firstNode;
                    }
                    else 
                    {
                        descendingNode = firstNode;
                        break;
                    }
                }

                return descendingNode;
            }
        }

        return node;
    }

        public RailNode GetPrimaryNodeByProximalRailSegment(Vector3 point)
        {
            RailNode proximalNode = null;
            float closestDistanceToSegment = float.MaxValue;
            Vector3? closestPointOnRail = null;

            for(var i = 0; i < Nodes.Count - 1; ++i)
            {
                var n = Nodes[i];
                var nextNode = Nodes[i + 1];

                    var closestPointOnTheRail = GetClosestPointOnLineToPoint(point, n.Position, nextNode.Position);
                    var closestDistance = ((Vector2)closestPointOnTheRail - (Vector2)point).sqrMagnitude;

                    if(proximalNode == null || closestDistance < closestDistanceToSegment)
                    {
                        closestDistanceToSegment = closestDistance;
                        proximalNode = n;
                        closestPointOnRail = closestPointOnTheRail;
                    }
            }

            return proximalNode;
        }

        // This method has the advantage of always tracking the true tracking axis even if close to a different node
        // public RailNode GetPrimaryNodeByIntersectionOfClosestRailSegment(Vector3 point)
        // {
        //     RailNode proximalNode = null;
        //     float closestDistanceToSegment = float.MaxValue;

        //     for(var i = 0; i < Nodes.Count - 1; ++i)
        //     {
        //         var n = Nodes[i];
        //         var nextNode = Nodes[i + 1];

        //         var v1 = n.TrackingAxis == TrackingAxis.X ? n.Position.x - point.x : n.Position.y - point.y;
        //         var v2 = n.TrackingAxis == TrackingAxis.X ? nextNode.Position.x - point.x : nextNode.Position.y - point.y;

        //         // If segment crosses point
        //         if(v1 * v2 <= 0)
        //         {
        //             var closest =
        //                 GetPointOnLineWithTrackingAxis(point, n.Position, nextNode.Position, n.TrackingAxis);

        //             var closestDistance = Mathf.Abs(n.TrackingAxis == TrackingAxis.X ? point.y - closest.y : point.x - closest.x);

        //             if(proximalNode == null || closestDistance < closestDistanceToSegment)
        //             {
        //                 closestDistanceToSegment = closestDistance;
        //                 proximalNode = n;
        //             }
        //         }                
        //     }

        //     if(proximalNode == null)
        //     {
        //         // TODO: Don't just get closest node, need to get closest x node or closest y node
        //         proximalNode = GetClosestNodeToPoint(point, Nodes);
        //     }

        //     return proximalNode;
        // }

        // This method favors a closer node even if the target is past the end of the node.
        // public RailNode GetPrimaryNode(Vector3 point)
        // {
        //     var proximalNode = GetClosestNodeToPoint(point, Nodes);
        //     var proximalNodeIndex = Nodes.IndexOf(proximalNode);

        //     if (proximalNodeIndex == 0)
        //     {
        //         return proximalNode;
        //     }

        //     var prevNode = Nodes[proximalNodeIndex - 1];

        //     if(proximalNodeIndex == Nodes.Count - 1)
        //     {
        //         return prevNode;
        //     }

        //     var nextNode = Nodes[proximalNodeIndex + 1];

        //     if(prevNode.TrackingAxis == proximalNode.TrackingAxis)
        //     {
        //         var directionPrevSegment = proximalNode.Position - prevNode.Position;
        //         var directionNextSegment = nextNode.Position - proximalNode.Position;
                
        //         if((prevNode.TrackingAxis == TrackingAxis.X && directionNextSegment.x >= 0 && point.x < proximalNode.Position.x)
        //             || (prevNode.TrackingAxis == TrackingAxis.Y && directionNextSegment.y >= 0 && point.y < proximalNode.Position.y))
        //         {
        //             return prevNode;
        //         }

        //         if((prevNode.TrackingAxis == TrackingAxis.X && directionNextSegment.x >= 0 && point.x >= proximalNode.Position.x)
        //             || (prevNode.TrackingAxis == TrackingAxis.Y && directionNextSegment.y >= 0 && point.y >= proximalNode.Position.y))
        //         {
        //             return proximalNode;
        //         }
        //     }

        //     var prevSegmentPos = GetPointOnLineWithTrackingAxis(point, prevNode.Position, proximalNode.Position, prevNode.TrackingAxis);
        //     var nextSegmentPos = GetPointOnLineWithTrackingAxis(point, proximalNode.Position, nextNode.Position, proximalNode.TrackingAxis);

        //     return (prevSegmentPos - point).sqrMagnitude < (nextSegmentPos - point).sqrMagnitude ? prevNode : proximalNode; 
        // }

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

        // public RailNode GetClosestNodeToPoint(Vector2 point, List<RailNode> nodes)
        // {
        //     RailNode node = null;
        //     var smallestSqDistance = float.MaxValue;

        //     foreach(var n in nodes)
        //     {
        //         var sqMag = ((Vector2)n.Position - point).sqrMagnitude;
        //         if(sqMag < smallestSqDistance)
        //         {
        //             smallestSqDistance = sqMag;
        //             node = n;
        //         }
        //     }

        //     return node;
        // }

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
