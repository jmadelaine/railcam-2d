using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Railcam2D {
    public static class RailUtilities {
        public static Rail[] GetRails() {
            return Object.FindObjectsOfType<Rail>().OrderBy(r => r.gameObject.name).ToArray();
        }

        /// <summary>Returns Vector3 representing the position the camera should be on the next frame. Used by Railcam 2D Core.</summary>
        public static Vector2 GetCameraPosition(Rail rail, Vector2 oldCameraPosition, Vector2 targetPosition) {
            var nodes = rail.Nodes;

            if (nodes.Count < 2) {
                return targetPosition;
            }

            var proximalNode = GetProximalNodeToPoint(targetPosition, nodes);

            if (proximalNode.TrackingAxis != TrackingAxis.XY) {
                proximalNode = GetAdjustedProximalNodeToPoint(targetPosition, proximalNode, nodes);
            }

            // TODO: should this t caluclation of effects come before adjusted proximal node?

            var nextNode = nodes[nodes.IndexOf(proximalNode) + 1];

            var t = proximalNode.CurveType == CurveType.Linear
                ? LinearBezierUtilities.GetClosestTToPoint(targetPosition, proximalNode.Position, nextNode.Position, proximalNode.TrackingAxis)
                : QuadraticBezierUtilities.GetClosestTToPoint(targetPosition, proximalNode.Position, proximalNode.ControlPoints[0], nextNode.Position, proximalNode.TrackingAxis);

            if (rail.Effects != null && rail.Effects.Count > 0) {
                var proximalNodeEffects = rail.Effects.Where(e => e.Active && e.NodeIndex == nodes.IndexOf(proximalNode)).ToArray();
                t = EffectUtilities.GetEffectedPosition(proximalNodeEffects, t);
            }

            return proximalNode.CurveType == CurveType.Linear
                ? LinearBezierUtilities.GetPoint(proximalNode.Position, nextNode.Position, t)
                : QuadraticBezierUtilities.GetPoint(proximalNode.Position, proximalNode.ControlPoints[0], nextNode.Position, t);
        }

        public static RailNode GetProximalNodeToPoint(Vector2 p, List<RailNode> nodes) {
            if (nodes.Count < 2) {
                return null;
            }

            RailNode proximalNode = null;
            var sqMagMin = float.MaxValue;

            for (var i = 0; i < nodes.Count - 1; ++i) {
                var node = nodes[i];
                var nextNode = nodes[i + 1];
                var curveType = node.CurveType;

                var proximalPoint = GetClosestPointOnCurveByCurveTypeAndTrackingAxis(p, node, nextNode);

                var sqMag = (proximalPoint - p).sqrMagnitude;

                if (sqMag <= sqMagMin) {
                    proximalNode = node;
                    sqMagMin = sqMag;
                }
            }

            return proximalNode;
        }

        public static Vector2 GetClosestPointOnCurveByCurveTypeAndTrackingAxis(Vector2 p, RailNode n0, RailNode n1) {
            return n0.CurveType == CurveType.Linear
                ? LinearBezierUtilities.GetPoint(
                    n0.Position,
                    n1.Position,
                    LinearBezierUtilities.GetClosestTToPoint(p, n0.Position, n1.Position, n0.TrackingAxis)
                )
                : QuadraticBezierUtilities.GetPoint(
                    n0.Position,
                    n0.ControlPoints[0],
                    n1.Position,
                    QuadraticBezierUtilities.GetClosestTToPoint(
                        p,
                        n0.Position,
                        n0.ControlPoints[0],
                        n1.Position, n0.TrackingAxis));
        }

        public static RailNode GetAdjustedProximalNodeToPoint(Vector2 p, RailNode n0, List<RailNode> nodes) {
            var n0Index = nodes.IndexOf(n0);
            // TODO: if n0index == nodes.Count, return
            var n1 = nodes[n0Index + 1];

            // TODO: This is the current position, already calculated, so we should pass it in? maybe
            var adjustedProximalPoint = GetClosestPointOnCurveByCurveTypeAndTrackingAxis(p, n0, n1);

            if (n0Index > 0 && adjustedProximalPoint == n0.Position) {
                // Loop backwards through nodes of same tracking axis
                for (var i = n0Index; i > 0; --i) {
                    if (adjustedProximalPoint == n0.Position) {
                        var prevNode = nodes[i - 1];
                        if (TrackingAxisIsCompatible(prevNode.TrackingAxis, n0.TrackingAxis)) {
                            n0 = prevNode;
                            n1 = nodes[i];
                            adjustedProximalPoint = GetClosestPointOnCurveByCurveTypeAndTrackingAxis(p, n0, n1);
                        } else {
                            break;
                        }
                    } else {
                        break;
                    }
                }
            } else if (n0Index < nodes.Count - 2 && adjustedProximalPoint == n1.Position) {
                // Loop forwards through nodes of same tracking axis
                for (var i = n0Index; i < nodes.Count - 2; ++i) {
                    if (adjustedProximalPoint == n1.Position) {
                        if (TrackingAxisIsCompatible(n0.TrackingAxis, n1.TrackingAxis)) {
                            n0 = n1;
                            n1 = nodes[i + 2];
                            adjustedProximalPoint = GetClosestPointOnCurveByCurveTypeAndTrackingAxis(p, n0, n1);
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

        private static bool TrackingAxisIsCompatible(TrackingAxis currentAxis, TrackingAxis axisToTest) {
            return currentAxis == TrackingAxis.XY || axisToTest == TrackingAxis.XY || currentAxis == axisToTest;
        }
    }
}
