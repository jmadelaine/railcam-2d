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
            var closestNodeDetails = GetClosestNodeDetailsToPoint(targetPosition, nodeDetailsList);

            if (closestNodeDetails.Node.FollowAxis != FollowAxis.XY) {
                closestNodeDetails = AdjustClosestNodeDetailsForCompatibleFollowAxis(nodes, nodeDetailsList, nodeDetailsList.IndexOf(closestNodeDetails));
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

            var nodes = rail.Nodes;

            for (var i = 0; i < nodes.Count - 1; ++i) {
                var node = nodes[i];
                var nextNode = nodes[i + 1];
                var t = -1f;
                var sqDistance = float.MaxValue;
                var point = Vector2.zero;

                if (node.CurveType == CurveType.Linear) {
                    t = LinearBezierUtilities.GetClosestInterpolationToPoint(p, node.Position, nextNode.Position, node.FollowAxis);
                    point = LinearBezierUtilities.GetPoint(node.Position, nextNode.Position, t);
                    sqDistance = GetSqDistanceToPointByFollowAxisUseOppositeAxis(p, point, node.FollowAxis);
                } else {
                    var tVals = QuadraticBezierUtilities.GetInterpolationValuesThatSatisfyPoint(p, node.Position, node.CurveControlPoint, nextNode.Position, node.FollowAxis);

                    for (var j = 0; j < tVals.Length; ++j) {
                        // Find correct t value
                        var tVal = tVals[j];
                        if (tVal >= 0 && tVal <= 1) {
                            var currentPoint = QuadraticBezierUtilities.GetPoint(node.Position, node.CurveControlPoint, nextNode.Position, tVal);
                            var currentSqDistance = GetSqDistanceToPointByFollowAxisUseOppositeAxis(p, currentPoint, node.FollowAxis);
                            if (currentSqDistance <= sqDistance) {
                                t = tVal;
                                sqDistance = currentSqDistance;
                                point = currentPoint;
                            }
                        }

                    }

                    if (t < 0) {
                        var sqDistanceToNode = GetSqDistanceToPointByFollowAxisUseSameAxis(p, node.Position, node.FollowAxis);
                        var sqDistanceToNextNode = GetSqDistanceToPointByFollowAxisUseSameAxis(p, nextNode.Position, node.FollowAxis);
                        var sqDistanceToBoundPoint = float.MaxValue;
                        var curveBoundT = -1f;
                        var curveBoundPoint = Vector2.zero;

                        if (node.FollowAxis != FollowAxis.XY) {
                            curveBoundT = node.FollowAxis == FollowAxis.X
                                ? QuadraticBezierUtilities.GetMaxPointForCurve(node.Position.x, node.CurveControlPoint.x, nextNode.Position.x)
                                : QuadraticBezierUtilities.GetMaxPointForCurve(node.Position.y, node.CurveControlPoint.y, nextNode.Position.y);

                            curveBoundPoint = QuadraticBezierUtilities.GetPoint(node.Position, node.CurveControlPoint, nextNode.Position, curveBoundT);

                            if (curveBoundT >= 0 && curveBoundT <= 1) {
                                sqDistanceToBoundPoint = GetSqDistanceToPointByFollowAxisUseSameAxis(p, curveBoundPoint, node.FollowAxis);
                            }
                        }

                        if (sqDistanceToBoundPoint <= sqDistanceToNode && sqDistanceToBoundPoint <= sqDistanceToNextNode) {
                            t = curveBoundT;
                            sqDistance = GetSqDistanceToPointByFollowAxisUseOppositeAxis(p, curveBoundPoint, node.FollowAxis);
                            point = curveBoundPoint;
                        } else if (sqDistanceToNode < sqDistanceToNextNode) {
                            t = 0;
                            sqDistance = GetSqDistanceToPointByFollowAxisUseOppositeAxis(p, node.Position, node.FollowAxis);
                            point = node.Position;
                        } else {
                            t = 1;
                            sqDistance = GetSqDistanceToPointByFollowAxisUseOppositeAxis(p, nextNode.Position, node.FollowAxis);
                            point = nextNode.Position;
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

        private static NodeDetails GetClosestNodeDetailsToPoint(Vector2 p, List<NodeDetails> list) {
            NodeDetails details = null;

            for (var i = 0; i < list.Count; ++i) {
                var d = list[i];
                if (details == null || d.SqDistance <= details.SqDistance) {
                    details = d;
                }
            }

            return details;
        }

        private static NodeDetails AdjustClosestNodeDetailsForCompatibleFollowAxis(List<Node> nodes, List<NodeDetails> list, int i) {
            var details = list[i];
            Debug.Log(i);

            if (i > 0 && details.ClosestPoint == details.Node.Position) {
                var node = nodes[i];
                var prevNode = nodes[i - 1];
                var isFollowAxisCompatible = CanWeMoveFromFirstFollowAxisToSecondFollowAxis(node.FollowAxis, prevNode.FollowAxis);
                while (i > 0 && isFollowAxisCompatible && details.ClosestPoint == details.Node.Position) {
                    details = list[i - 1];
                    --i;
                    if (i > 0) {
                        node = nodes[i];
                        prevNode = nodes[i - 1];
                        isFollowAxisCompatible = CanWeMoveFromFirstFollowAxisToSecondFollowAxis(node.FollowAxis, prevNode.FollowAxis);
                    }
                }
            } else if (i < list.Count - 1) {
                var node = nodes[i];
                var nextNode = nodes[i + 1];
                var isFollowAxisCompatible = CanWeMoveFromFirstFollowAxisToSecondFollowAxis(node.FollowAxis, nextNode.FollowAxis);
                if (details.ClosestPoint == nextNode.Position) {
                    while (i < list.Count - 1 && isFollowAxisCompatible && details.ClosestPoint == nextNode.Position) {
                        details = list[i + 1];
                        ++i;
                        if (i < list.Count - 1) {
                            node = nodes[i];
                            nextNode = nodes[i + 1];
                            isFollowAxisCompatible = CanWeMoveFromFirstFollowAxisToSecondFollowAxis(node.FollowAxis, nextNode.FollowAxis);
                        }
                    }
                }
            }

            return details;
        }

        private static float GetSqDistanceToPointByFollowAxisUseOppositeAxis(Vector2 p0, Vector2 p1, FollowAxis axis) {
            return axis == FollowAxis.XY
                ? (p0 - p1).sqrMagnitude
                : axis == FollowAxis.X
                ? (p0.y - p1.y) * (p0.y - p1.y) : (p0.x - p1.x) * (p0.x - p1.x);
        }

        private static float GetSqDistanceToPointByFollowAxisUseSameAxis(Vector2 p0, Vector2 p1, FollowAxis axis) {
            return axis == FollowAxis.XY
                ? (p0 - p1).sqrMagnitude
                : axis == FollowAxis.X
                ? (p0.x - p1.x) * (p0.x - p1.x) : (p0.y - p1.y) * (p0.y - p1.y);
        }

        private static bool CanWeMoveFromFirstFollowAxisToSecondFollowAxis(FollowAxis axis0, FollowAxis axis1) {
            return axis1 == FollowAxis.XY || axis1 == axis0;
        }
    }
}
