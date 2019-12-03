using System.Collections.Generic;
using UnityEngine;

namespace Railcam2D
{
    public static class RailUtilities
    {
        
        /// <summary>Returns Vector3 representing the position the camera should be on the next frame. Used by Railcam 2D Core.</summary>
        public static Vector3 GetCameraPosition(Rail rail, Vector3 oldCameraPosition, Vector3 targetPosition)
        {
            var nodes = rail.Nodes;

            if (nodes.Count < 2)
            {
                return targetPosition;
            }

            var newCameraPosition = Vector3.zero;
            RailNode proximalNode = null;
            var railProximityToTarget = float.MaxValue;

            for(var i = 0; i < nodes.Count - 1; ++i)
            {
                var currentNode = nodes[i];
                var nextNode = nodes[i + 1];

                var proximalPoint = GetClosestPointOnLine(
                    targetPosition,
                    currentNode.Position,
                    nextNode.Position);


                var proximity = ((Vector2)proximalPoint - (Vector2)targetPosition).sqrMagnitude;

                if (proximity <= railProximityToTarget)
                {
                    proximalNode = currentNode;
                    railProximityToTarget = proximity;
                    newCameraPosition = proximalPoint;
                }
            }

            if(proximalNode.TrackingAxis != TrackingAxis.XY)
            {
                var proximalNodeIndex = nodes.IndexOf(proximalNode);
                var nextNode = nodes[proximalNodeIndex + 1];

                var adjustedProximalPoint = GetClosestPointOnLineByTrackingAxis(
                    targetPosition,
                    proximalNode.Position,
                    nextNode.Position,
                    proximalNode.TrackingAxis);

                if(proximalNodeIndex > 0 && adjustedProximalPoint == proximalNode.Position)
                {
                    // Loop backwards through nodes of same tracking axis
                    for(var i = proximalNodeIndex; i > 0; --i)
                    {
                        if(adjustedProximalPoint == proximalNode.Position)
                        {
                            var prevNode = nodes[i - 1];

                            if(TrackingAxisIsCompatible(prevNode.TrackingAxis, proximalNode.TrackingAxis)
                            || GetClosestPointOnLine(
                                targetPosition,
                                prevNode.Position,
                                proximalNode.Position) == proximalNode.Position)
                            {
                                proximalNode = prevNode;
                                nextNode = nodes[i];
                                adjustedProximalPoint = GetClosestPointOnLineByTrackingAxis(
                                    targetPosition,
                                    proximalNode.Position,
                                    nextNode.Position,
                                    proximalNode.TrackingAxis);
                            }
                            else
                            {
                                break;
                            }
                        }
                        else
                        {
                            break;
                        }
                    }
                }
                else if(proximalNodeIndex < nodes.Count - 2 && adjustedProximalPoint == nextNode.Position)
                {
                    for(var i = proximalNodeIndex; i < nodes.Count - 2; ++i)
                    {
                        if(adjustedProximalPoint == nextNode.Position)
                        {
                            if(TrackingAxisIsCompatible(nextNode.TrackingAxis, proximalNode.TrackingAxis))
                            {
                                proximalNode = nextNode;
                                nextNode = nodes[i + 2];
                                adjustedProximalPoint = GetClosestPointOnLineByTrackingAxis(
                                    targetPosition,
                                    proximalNode.Position,
                                    nextNode.Position,
                                    proximalNode.TrackingAxis);
                            }
                            else
                            {
                                break;
                            }
                        }
                        else
                        {
                            break;
                        }
                    }
                }
                newCameraPosition = adjustedProximalPoint;
            }

            // now we've found proximal node, we check its tracking axis and loop forward or backward depending

            // Find the three nodes surrounding current position

            // var mainNodeIndex = nodes.IndexOf(nodeAffectingTargetPos);

            // var useNextNextNode =
            //     (newCameraPosition - nodeAffectingTargetPos.Position).sqrMagnitude
            //     >= (newCameraPosition - nodes[mainNodeIndex + 1].Position).sqrMagnitude;

            // RailNode n1 = null;
            // RailNode n2 = null;
            // RailNode n3 = null;

            // // TODO: check that newcameraposition is between n1.leave and n2.join, else return newcameraposition

            // if(useNextNextNode && mainNodeIndex < nodes.Count - 2)
            // {
            //     n1 = nodeAffectingTargetPos;
            //     n2 = nodes[mainNodeIndex + 1];
            //     n3 = nodes[mainNodeIndex + 2];

            //     // TODO: calculate lerp of newCameraPosition (t) between n1.leave and n2.join
            //     // Remember, bezier curves may have 2 solutions on a given axis
            //     var t = 0.5f;

            //     newCameraPosition = GetInterpolatedPointOnRail(n1, n2, n3, t);
            // }
            // else if(!useNextNextNode && mainNodeIndex < nodes.Count - 1 && mainNodeIndex > 0)
            // {
            //     n1 = nodes[mainNodeIndex - 1];
            //     n2 = nodeAffectingTargetPos;
            //     n3 = nodes[mainNodeIndex + 1];

            //     // TODO: calculate lerp of newCameraPosition (t) between n1.leave and n2.join
            //     // Remember, bezier curves may have 2 solutions on a given axis
            //     var t = 0.5f;

            //     newCameraPosition = GetInterpolatedPointOnRail(n1, n2, n3, t);
            // }

            return newCameraPosition;
        }

        public static Vector3 GetClosestPointOnLine(Vector3 p, Vector3 a, Vector3 b)
        {
            var aToBV3 = b - a;
            var aToBV2 = (Vector2)b - (Vector2)a;
            var distanceFromAToProximalPoint = Vector2.Dot((Vector2)p - (Vector2)a, aToBV2) / aToBV2.sqrMagnitude;

            return  ClampPoint(
                new Vector3(
                    a.x + aToBV3.x * distanceFromAToProximalPoint,
                    a.y + aToBV3.y * distanceFromAToProximalPoint,
                    a.z + aToBV3.z * distanceFromAToProximalPoint
                ),
                a,
                b);
        }

        public static Vector3 GetClosestPointOnLineByTrackingAxis(Vector3 p, Vector3 a, Vector3 b, TrackingAxis axis)
        {
            if(axis == TrackingAxis.XY)
            {
                return GetClosestPointOnLine(p, a, b);
            }

            var pClamped = ClampPoint(p, a, b);

            var invLerp = axis == TrackingAxis.X
                ? Mathf.InverseLerp(a.x, b.x, pClamped.x)
                : Mathf.InverseLerp(a.y, b.y, pClamped.y);

            return new Vector3(
                Mathf.Lerp(a.x, b.x, invLerp),
                Mathf.Lerp(a.y, b.y, invLerp),
                Mathf.Lerp(a.z, b.z, invLerp)
            );
        }

        private static bool TrackingAxisIsCompatible(TrackingAxis currentAxis, TrackingAxis axisToTest)
        {
            return currentAxis == TrackingAxis.XY || axisToTest == TrackingAxis.XY || currentAxis == axisToTest;
        }

        public static Vector3 ClampPoint(Vector3 p, Vector3 a, Vector3 b)
        {
            return new Vector3(
                Mathf.Clamp(p.x, Mathf.Min(a.x, b.x), Mathf.Max(a.x, b.x)),
                Mathf.Clamp(p.y, Mathf.Min(a.y, b.y), Mathf.Max(a.y, b.y)),
                Mathf.Clamp(p.z, Mathf.Min(a.z, b.z), Mathf.Max(a.z, b.z)));
        }

        public static Vector3 GetInterpolatedPointOnRail(RailNode n1, RailNode n2, RailNode n3, float t)
        {
            var n1Pos = n1.Position;
            var n2Pos = n2.Position;
            var n3Pos = n3.Position;

            var leavePoint = Vector3.Lerp(n1Pos, n2Pos, 1 - (n1.Leave / 2));
            var joinPoint = Vector3.Lerp(n2Pos, n3Pos, n2.Join / 2);

            var ab = Vector3.Lerp(leavePoint, n2Pos, t);
            var bc = Vector3.Lerp(n2Pos, joinPoint, t);
            return Vector3.Lerp(ab, bc, t);
        }

    }
}
