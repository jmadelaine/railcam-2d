using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Railcam2D {
    public static class RailUtilities {
        public static Rail[] GetRails() {
            return Object.FindObjectsOfType<Rail>().OrderBy(r => r.gameObject.name).ToArray();
        }

        /// <summary>Returns Vector3 representing the position the camera should be on the next frame. Used by Railcam 2D Core.</summary>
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

            var node = GetNodeOfClosestSegmentToTarget(targetPosition, nodes);

            if (node.FollowAxis != FollowAxis.XY) {
                node = GetNodeAdjustedForFollowAxis(targetPosition, node, nodes);
            }

            // TODO: should this t caluclation of effects come before adjusted proximal node?

            var nextNode = nodes[nodes.IndexOf(node) + 1];

            var t = node.CurveType == CurveType.Linear
                ? LinearBezierUtilities.GetClosestInterpolationToPoint(targetPosition, node.Position, nextNode.Position, node.FollowAxis)
                : QuadraticBezierUtilities.GetClosestInterpolationToPoint(targetPosition, node.Position, node.CurveControlPoint, nextNode.Position, node.FollowAxis);

            var effects = rail.Effects;

            if (effects != null && effects.Count > 0) {
                var nodeActiveEffects = effects.Where(e => e.Active && e.NodeIndex == nodes.IndexOf(node)).ToArray();
                t = EffectUtilities.GetEffectedInterpolation(nodeActiveEffects, t);
            }

            return node.CurveType == CurveType.Linear
                ? LinearBezierUtilities.GetPoint(node.Position, nextNode.Position, t)
                : QuadraticBezierUtilities.GetPoint(node.Position, node.CurveControlPoint, nextNode.Position, t);
        }

        public static Node GetNodeOfClosestSegmentToTarget(Vector2 p, List<Node> nodes) {
            if (nodes.Count < 2) {
                return null;
            }

            Node proximalNode = null;
            var sqMagMin = float.MaxValue;

            for (var i = 0; i < nodes.Count - 1; ++i) {
                var node = nodes[i];
                var nextNode = nodes[i + 1];
                var curveType = node.CurveType;

                var proximalPoint = GetClosestPointOnCurveByCurveTypeAndFollowAxis(p, node, nextNode);

                var sqMag = (proximalPoint - p).sqrMagnitude;

                if (sqMag <= sqMagMin) {
                    proximalNode = node;
                    sqMagMin = sqMag;
                }
            }

            return proximalNode;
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
                        if (IsFollowAxisCompatible(prevNode.FollowAxis, n0.FollowAxis)) {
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
                        if (IsFollowAxisCompatible(n0.FollowAxis, n1.FollowAxis)) {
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

        private static bool IsFollowAxisCompatible(FollowAxis axis0, FollowAxis axis1) {
            return axis0 == FollowAxis.XY || axis1 == FollowAxis.XY || axis0 == axis1;
        }
    }
}
