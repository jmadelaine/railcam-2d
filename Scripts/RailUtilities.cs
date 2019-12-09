using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEditor;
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
            RailNode proximalNode = GetProximalNodeToPoint(targetPosition, nodes);

            if(proximalNode.TrackingAxis != TrackingAxis.XY)
            {
                proximalNode = GetAdjustedProximalNodeToPoint(targetPosition, proximalNode, nodes);
            }

            var proximalNodeIndex = nodes.IndexOf(proximalNode);

            newCameraPosition = GetProximalPointOnLineByTrackingAxis(
                targetPosition,
                proximalNode.Position,
                nodes[proximalNodeIndex + 1].Position,
                proximalNode.TrackingAxis);

            var nextNode = nodes[proximalNodeIndex + 1];
            var prevNode = proximalNodeIndex == 0 ? null : nodes[proximalNodeIndex - 1];

            var sqMagCameraToEnd = (newCameraPosition - nextNode.Position).sqrMagnitude;
            var sqMagCameraToStart = (newCameraPosition - proximalNode.Position).sqrMagnitude;

            // TODO:
            // at this point, calculate if camera position is within either join or leave area
            // if not, return newcameraposition
            // if it is, continue on

            RailNode n1 = null;
            RailNode c1 = null;
            RailNode n2 = null;

            if(sqMagCameraToEnd <= sqMagCameraToStart)
            {
                n1 = proximalNode;
                c1 = nextNode;
                n2 = proximalNodeIndex < nodes.Count - 2 ? nodes[proximalNodeIndex + 2] : null;
            }
            else
            {
                n1 = prevNode;
                c1 = proximalNode;
                n2 = nextNode;
            }

            if(n1 == null || c1 == null || n2 == null)
            {
                return newCameraPosition;
            }

            // TODO: calculate sqmag join point and leave point

            // TODO: determine point on curve.


            // TODO: i think each segment should be a bezier curve, and each have control points.

            var leavePoint = Vector3.Lerp(n1.Position, c1.Position, 1 - (n1.Leave));
            var joinPoint = Vector3.Lerp(c1.Position, n2.Position, c1.Join);

            if(n1.TrackingAxis == n2.TrackingAxis && n1.TrackingAxis != TrackingAxis.XY)
            {
                // calculate t point on curve using either x or y exactly
                // remember, some curves can have teo solutions for x or y pos
                // use the closest of the two solutions.

                if(n1.TrackingAxis == TrackingAxis.X)
                {
                    // TODO: find curve bounding box x
                    // TODO: limit newcameraposition to bezier bounds

                    var tValues = CurveUtilities.GetYOnBezier(leavePoint.x, c1.Position.x, c1.Position.x, joinPoint.x, newCameraPosition.x);

                    // TODO: find t value that is closest to target position, not the lowest val

                    if(tValues.Length > 0)
                    {
                        var min = Mathf.Min(tValues);
                        newCameraPosition = CurveUtilities.GetInterpolatedPoint(leavePoint, joinPoint, c1.Position, min);
                    }
                }
                else
                {
                    // TODO: find curve bounding box y
                    // TODO: limit newcameraposition to bezier bounds

                    var tValues = CurveUtilities.GetYOnBezier(leavePoint.y, c1.Position.y, c1.Position.y, joinPoint.y, newCameraPosition.y);

                    // TODO: find t value that is closest to target position, not the lowest val
                    
                    if(tValues.Length > 0)
                    {
                        var min = Mathf.Min(tValues);
                        newCameraPosition = CurveUtilities.GetInterpolatedPoint(leavePoint, joinPoint, c1.Position, min);
                    }
                }
            }
            else
            {
                newCameraPosition = CurveUtilities.GetClosestPointOnCurve(targetPosition, leavePoint, joinPoint, c1.Position);
            }

            return newCameraPosition;
        }

        public static RailNode GetProximalNodeToPoint(Vector3 point, List<RailNode> nodes)
        {
            if(nodes.Count < 2)
            {
                return null;
            }

            RailNode proximalNode = null;
            var lowestSqMag = float.MaxValue;

            for(var i = 0; i < nodes.Count - 1; ++i)
            {
                var node = nodes[i];
                var nextNode = nodes[i + 1];

                var proximalPoint = GetProximalPointOnLineClamped(
                    point,
                    node.Position,
                    nextNode.Position);

                var sqMag = ((Vector2)proximalPoint - (Vector2)point).sqrMagnitude;

                if (sqMag <= lowestSqMag)
                {
                    proximalNode = node;
                    lowestSqMag = sqMag;
                }
            }

            return proximalNode;
        }

        public static bool PointIsToRightOfLine(Vector2 p, Vector2 a, Vector2 b)
        {
            return (p.x - a.x) * (b.y - a.y) - (p.y - a.y) * (b.x - a.x) >= 0;
        }

        public static RailNode GetAdjustedProximalNodeToPoint(Vector3 point, RailNode proximalNode, List<RailNode> nodes)
        {
                var proximalNodeIndex = nodes.IndexOf(proximalNode);
                var nextNode = nodes[proximalNodeIndex + 1];

                var adjustedProximalPoint = GetProximalPointOnLineByTrackingAxis(
                    point,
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
                            || GetProximalPointOnLineClamped(
                                point,
                                prevNode.Position,
                                proximalNode.Position) == proximalNode.Position)
                            {
                                proximalNode = prevNode;
                                nextNode = nodes[i];
                                adjustedProximalPoint = GetProximalPointOnLineByTrackingAxis(
                                    point,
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
                                adjustedProximalPoint = GetProximalPointOnLineByTrackingAxis(
                                    point,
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
                return proximalNode;
        }

        public static Vector3 GetProximalPointOnLine(Vector3 p, Vector3 a, Vector3 b)
        {
            var aToBV3 = b - a;
            var aToBV2 = (Vector2)b - (Vector2)a;
            var distanceFromAToProximalPoint = Vector2.Dot((Vector2)p - (Vector2)a, aToBV2) / aToBV2.sqrMagnitude;

            return 
                new Vector3(
                    a.x + aToBV3.x * distanceFromAToProximalPoint,
                    a.y + aToBV3.y * distanceFromAToProximalPoint,
                    a.z + aToBV3.z * distanceFromAToProximalPoint
                );
        }

        public static Vector3 GetProximalPointOnLineClamped(Vector3 p, Vector3 a, Vector3 b)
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

        public static Vector3 GetProximalPointOnLineByTrackingAxis(Vector3 p, Vector3 a, Vector3 b, TrackingAxis axis)
        {
            if(axis == TrackingAxis.XY)
            {
                return GetProximalPointOnLineClamped(p, a, b);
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

        public static Vector3 GetInterpolatedPointOnCurve(RailNode n1, RailNode c1, RailNode n2, float t)
        {
            var n1Pos = n1.Position;
            var c1Pos = c1.Position;
            var n2Pos = n2.Position;

            var leavePoint = Vector3.Lerp(n1Pos, c1Pos, 1 - (n1.Leave));
            var joinPoint = Vector3.Lerp(c1Pos, n2Pos, c1.Join);

            var ab = Vector3.Lerp(leavePoint, c1Pos, t);
            var bc = Vector3.Lerp(c1Pos, joinPoint, t);
            return Vector3.Lerp(ab, bc, t);
        }
    }
}
