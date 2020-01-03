using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Railcam2D {
    public static class RailUtilities {
        public static Rail[] GetRails() {
            return Object.FindObjectsOfType<Rail>().OrderBy(r => r.gameObject.name).ToArray();
        }

        /// <summary>Returns Vector2 representing the position the camera should be on the next frame. Used by Railcam 2D Core.</summary>
        public static Vector2 GetCameraPosition(Rail rail, Vector2 targetPosition) {
            if (rail == null) {
                Debug.LogError("The Railcam2D Rail component was null");
                return targetPosition;
            }

            var nodes = rail.Nodes;

            if (nodes == null || nodes.Count < 2) {
                var railName = rail.gameObject != null ? "'" + rail.gameObject.name + "' " : "";
                Debug.LogError("The Railcam2D Rail component " + railName + "has less than 2 nodes. All rails must have at least 2 nodes.");
                return targetPosition;
            }

            var nodeDetailsList = CreateNodeDetailsList(rail, targetPosition);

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

            return t != closestNodeDetails.Interpolation
                ? closestNodeDetails.Node.CurveType == CurveType.Linear
                ? LinearBezierUtilities.GetPoint(closestNodeDetails.Node.Position, nodeDetailsList[nodeDetailsList.IndexOf(closestNodeDetails)].Node.Position, t)
                : QuadraticBezierUtilities.GetPoint(closestNodeDetails.Node.Position, closestNodeDetails.Node.CurveControlPoint, nodeDetailsList[nodeDetailsList.IndexOf(closestNodeDetails)].Node.Position, t)
                : closestNodeDetails.ClosestPoint;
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

                        // TODO: if within bounds, should get distance using y vals for Horizontal, if outside of bounds
                        // use x val and y val?? I don't know

                        // Camera jumps to end of rail if outside of bounds and curve over 90 degrees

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

        private static bool CanFirstFollowAxisGoToSecondFollowAxis(FollowAxis axis0, FollowAxis axis1) {
            return axis1 == FollowAxis.XY || axis1 == axis0;
        }
    }
}
