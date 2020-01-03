using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;

namespace Railcam2D {

    public class NodeDetails {
        public Node Node { get; set; }
        public Vector2 ClosestPoint { get; set; }
        public float Interpolation { get; set; }
        public float SqDistance { get; set; }

        public override string ToString() {
            return "ClosestPoint: " + ClosestPoint + "  SqDistance: " + SqDistance + "  Interpolation: " + Interpolation;
        }
    }

    public static class RailUtilities {
        public static Rail[] GetRails() {
            return Object.FindObjectsOfType<Rail>().OrderBy(r => r.gameObject.name).ToArray();
        }

        /// <summary>Returns Vector2 representing the position the camera should be on the next frame. Used by Railcam 2D Core.</summary>
        public static Vector2 GetCameraPosition(Rail rail, Vector2 targetPosition) {
            var sw1 = new Stopwatch();
            var sw2 = new Stopwatch();
            sw1.Start();

            if (rail == null) {
                UnityEngine.Debug.LogError("The Railcam2D Rail component was null");
                return targetPosition;
            }

            var nodes = rail.Nodes;

            if (nodes == null || nodes.Count < 2) {
                var railName = rail.gameObject != null ? "'" + rail.gameObject.name + "' " : "";
                UnityEngine.Debug.LogError("The Railcam2D Rail component " + railName + "has less than 2 nodes. All rails must have at least 2 nodes.");
                return targetPosition;
            }

            sw2.Start();

            var nodeDetailsList = CreateNodeDetailsList(rail, targetPosition);

            sw2.Stop();

            NodeDetails closestNodeDetails = null;

            // Find closest node by sqDistance
            for (var i = 0; i < nodeDetailsList.Count; ++i) {
                var nodeDetails = nodeDetailsList[i];
                if (closestNodeDetails == null || nodeDetails.SqDistance <= closestNodeDetails.SqDistance) {
                    closestNodeDetails = nodeDetails;
                }
            }

            if (closestNodeDetails == null || closestNodeDetails.Node == null) {
                return targetPosition;
            }

            // Adjust for followAxis
            if (closestNodeDetails.Node.FollowAxis != FollowAxis.XY) {
                var nodeIndex = nodeDetailsList.IndexOf(closestNodeDetails);
                if (nodeIndex > 0 && closestNodeDetails.ClosestPoint == closestNodeDetails.Node.Position) {
                    var node = nodes[nodeIndex];
                    var prevNode = nodes[nodeIndex - 1];
                    var isFollowAxisCompatible = CanFirstFollowAxisGoToSecondFollowAxis(node.FollowAxis, prevNode.FollowAxis);
                    while (nodeIndex > 0 && isFollowAxisCompatible && closestNodeDetails.ClosestPoint == closestNodeDetails.Node.Position) {
                        closestNodeDetails = nodeDetailsList[nodeIndex - 1];
                        --nodeIndex;
                        if (nodeIndex > 0) {
                            node = nodes[nodeIndex];
                            prevNode = nodes[nodeIndex - 1];
                            isFollowAxisCompatible = CanFirstFollowAxisGoToSecondFollowAxis(node.FollowAxis, prevNode.FollowAxis);
                        }
                    }
                } else if (nodeIndex < nodeDetailsList.Count - 2) {
                    var node = nodes[nodeIndex];
                    var nextNode = nodes[nodeIndex - 1];
                    var isFollowAxisCompatible = CanFirstFollowAxisGoToSecondFollowAxis(node.FollowAxis, nextNode.FollowAxis);
                    if (closestNodeDetails.ClosestPoint == nextNode.Position) {
                        while (nodeIndex < nodeDetailsList.Count - 2 && isFollowAxisCompatible && closestNodeDetails.ClosestPoint == nextNode.Position) {
                            closestNodeDetails = nodeDetailsList[nodeIndex + 1];
                            ++nodeIndex;
                            if (nodeIndex < nodeDetailsList.Count - 2) {
                                node = nodes[nodeIndex];
                                nextNode = nodes[nodeIndex + 1];
                                isFollowAxisCompatible = CanFirstFollowAxisGoToSecondFollowAxis(node.FollowAxis, nextNode.FollowAxis);
                            }
                        }
                    }
                }
            }

            var t = closestNodeDetails.Interpolation;

            var effects = rail.Effects;

            if (effects != null && effects.Count > 0) {
                var nodeActiveEffects = effects.Where(e => e.Active && e.NodeIndex == nodeDetailsList.IndexOf(closestNodeDetails)).ToArray();
                t = EffectUtilities.GetEffectedInterpolation(nodeActiveEffects, t);
            }

            var res = t != closestNodeDetails.Interpolation
                ? closestNodeDetails.Node.CurveType == CurveType.Linear
                ? LinearBezierUtilities.GetPoint(closestNodeDetails.Node.Position, nodeDetailsList[nodeDetailsList.IndexOf(closestNodeDetails)].Node.Position, t)
                : QuadraticBezierUtilities.GetPoint(closestNodeDetails.Node.Position, closestNodeDetails.Node.CurveControlPoint, nodeDetailsList[nodeDetailsList.IndexOf(closestNodeDetails)].Node.Position, t)
                : closestNodeDetails.ClosestPoint;

            sw1.Stop();
            UnityEngine.Debug.Log("1:  " + sw1.Elapsed.Ticks + "  2:  " + sw2.Elapsed.Ticks);

            return res;
        }

        private static List<NodeDetails> CreateNodeDetailsList(Rail rail, Vector2 p) {
            var nodeDetailsList = new List<NodeDetails>();

            if (rail == null) {
                return nodeDetailsList;
            }

            var nodes = rail.Nodes;

            if (nodes == null || nodes.Count < 2) {
                return nodeDetailsList;
            }

            for (var i = 0; i < nodes.Count - 1; ++i) {
                var node = nodes[i];
                var nextNode = nodes[i + 1];
                var t = float.MaxValue;
                var sqDistance = float.MaxValue;
                var point = Vector2.zero;

                if (node.CurveType == CurveType.Linear) {
                    t = LinearBezierUtilities.GetClosestInterpolationToPoint(p, node.Position, nextNode.Position, node.FollowAxis);
                    point = LinearBezierUtilities.GetPoint(node.Position, nextNode.Position, t);
                    sqDistance = GetSqDistanceToPointByFollowAxis(p, point, node.FollowAxis);
                } else {
                    var tVals = QuadraticBezierUtilities.GetInterpolationValuesThatSatisfyPoint(p, node.Position, node.CurveControlPoint, nextNode.Position, node.FollowAxis);

                    for (var j = 0; j < tVals.Length; ++j) {
                        // Find correct t value
                        var tVal = tVals[j];
                        if (tVal >= 0 && tVal <= 1) {
                            var currentPoint = QuadraticBezierUtilities.GetPoint(node.Position, node.CurveControlPoint, nextNode.Position, tVal);
                            var currentSqDistance = GetSqDistanceToPointByFollowAxis(p, currentPoint, node.FollowAxis);
                            if (currentSqDistance <= sqDistance) {
                                t = tVal;
                                sqDistance = currentSqDistance;
                                point = currentPoint;
                            }
                        }

                    }

                    if (t < 0 || t > 1) {
                        var curveBoundT = node.CurveType == CurveType.Quadratic && node.FollowAxis != FollowAxis.XY
                            ? node.FollowAxis == FollowAxis.X
                            ? QuadraticBezierUtilities.GetMaxPointForCurve(node.Position.x, node.CurveControlPoint.x, nextNode.Position.x)
                            : QuadraticBezierUtilities.GetMaxPointForCurve(node.Position.y, node.CurveControlPoint.y, nextNode.Position.y)
                            : -1;

                        var curveBoundPoint = QuadraticBezierUtilities.GetPoint(node.Position, node.CurveControlPoint, nextNode.Position, curveBoundT);

                        var sqDistanceToNode = GetSqDistanceToPointByFollowAxis(p, node.Position, node.FollowAxis);
                        var sqDistanceToNextNode = GetSqDistanceToPointByFollowAxis(p, nextNode.Position, node.FollowAxis);
                        var sqDistanceToBoundPoint = curveBoundT >= 0 && curveBoundT <= 1
                            ? GetSqDistanceToPointByFollowAxis(p, curveBoundPoint, node.FollowAxis)
                            : float.MaxValue;

                        if (sqDistanceToBoundPoint <= sqDistanceToNode && sqDistanceToBoundPoint <= sqDistanceToNextNode) {
                            t = curveBoundT;
                            sqDistance = sqDistanceToBoundPoint;
                            point = curveBoundPoint;
                        } else if (sqDistanceToNextNode <= sqDistanceToNode) {
                            t = 1;
                            sqDistance = sqDistanceToNextNode;
                            point = nextNode.Position;
                        } else {
                            t = 0;
                            sqDistance = sqDistanceToNode;
                            point = node.Position;
                        }
                    }
                }

                nodeDetailsList.Add(new NodeDetails {
                    Node = node,
                        ClosestPoint = point,
                        Interpolation = t,
                        SqDistance = sqDistance
                });
            }

            return nodeDetailsList;
        }

        private static float GetSqDistanceToPointByFollowAxis(Vector2 p0, Vector2 p1, FollowAxis axis) {
            return axis == FollowAxis.XY
                ? (p0 - p1).sqrMagnitude
                : axis == FollowAxis.X
                ? (p0.y - p1.y) * (p0.y - p1.y) : (p0.x - p1.x) * (p0.x - p1.x);
        }
        public static Node GetNodeOfClosestSegmentToTarget(Vector2 p, List<Node> nodes) {
            if (nodes.Count < 2) {
                return null;
            }

            Node closestNode = null;
            var sqMagMin = float.MaxValue;

            for (var i = 0; i < nodes.Count - 1; ++i) {
                var node = nodes[i];
                var sqMag = (GetClosestPointOnCurveByCurveTypeAndFollowAxis(p, node, nodes[i + 1]) - p).sqrMagnitude;

                if (sqMag <= sqMagMin) {
                    closestNode = node;
                    sqMagMin = sqMag;
                }
            }

            return closestNode;
        }

        public static Vector2 GetClosestPointOnCurveByCurveTypeAndFollowAxis(Vector2 p, Node n0, Node n1) {
            return n0.CurveType == CurveType.Linear
                ? LinearBezierUtilities.GetPoint(
                    n0.Position,
                    n1.Position,
                    LinearBezierUtilities.GetClosestInterpolationToPoint(p, n0.Position, n1.Position, n0.FollowAxis)
                )
                : QuadraticBezierUtilities.GetPoint(
                    n0.Position,
                    n0.CurveControlPoint,
                    n1.Position,
                    QuadraticBezierUtilities.GetClosestInterpolationToPoint(
                        p,
                        n0.Position,
                        n0.CurveControlPoint,
                        n1.Position, n0.FollowAxis));
        }

        public static Node GetNodeAdjustedForFollowAxis(Vector2 p, Node n0, List<Node> nodes) {
            var n0Index = nodes.IndexOf(n0);

            if (n0Index > nodes.Count - 2) {
                return n0;
            }

            var n1 = nodes[n0Index + 1];

            // TODO: This is the current position, already calculated, so we should pass it in? maybe
            var adjustedProximalPoint = GetClosestPointOnCurveByCurveTypeAndFollowAxis(p, n0, n1);

            if (n0Index > 0 && adjustedProximalPoint == n0.Position) {
                // Loop backwards through nodes of same follow axis
                for (var i = n0Index; i > 0; --i) {
                    if (adjustedProximalPoint == n0.Position) {
                        var prevNode = nodes[i - 1];
                        if (CanFirstFollowAxisGoToSecondFollowAxis(prevNode.FollowAxis, n0.FollowAxis)) {
                            n0 = prevNode;
                            n1 = nodes[i];
                            adjustedProximalPoint = GetClosestPointOnCurveByCurveTypeAndFollowAxis(p, n0, n1);
                        } else {
                            break;
                        }
                    } else {
                        break;
                    }
                }
            } else if (n0Index < nodes.Count - 2 && adjustedProximalPoint == n1.Position) {
                // Loop forwards through nodes of same follow axis
                for (var i = n0Index; i < nodes.Count - 2; ++i) {
                    if (adjustedProximalPoint == n1.Position) {
                        if (CanFirstFollowAxisGoToSecondFollowAxis(n0.FollowAxis, n1.FollowAxis)) {
                            n0 = n1;
                            n1 = nodes[i + 2];
                            adjustedProximalPoint = GetClosestPointOnCurveByCurveTypeAndFollowAxis(p, n0, n1);
                        } else {
                            break;
                        }
                    } else {
                        break;
                    }
                }
            }
            return n0;
        }

        private static bool CanFirstFollowAxisGoToSecondFollowAxis(FollowAxis axis0, FollowAxis axis1) {
            return axis1 == FollowAxis.XY || axis1 == axis0;
        }
    }
}
