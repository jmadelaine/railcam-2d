using System.Collections.Generic;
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
            var nextNode = nodes[proximalNodeIndex + 1];

            newCameraPosition = GetProximalPointOnLineByTrackingAxis(
                targetPosition,
                proximalNode.Position,
                nextNode.Position,
                proximalNode.TrackingAxis);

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
    }
}
