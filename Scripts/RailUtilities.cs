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
                t = GetEffectedInterpolation(nodeActiveEffects, t);
            }

            return t != closestNodeDetails.Interpolation
                ? closestNodeDetails.Node.CurveType == CurveType.Linear
                ? GetPointOnStarightLine(closestNodeDetails.Node.Position, nodeDetailsList[nodeDetailsList.IndexOf(closestNodeDetails)].Node.Position, t)
                : GetPointOnQuadratic(closestNodeDetails.Node.Position, closestNodeDetails.Node.CurveControlPoint, nodeDetailsList[nodeDetailsList.IndexOf(closestNodeDetails)].Node.Position, t)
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
                    t = GetClosestInterpolationToPoint(p, node.Position, nextNode.Position, node.FollowAxis);
                    point = GetPointOnStarightLine(node.Position, nextNode.Position, t);
                    sqDistance = GetSqDistanceToPointByFollowAxisUseOppositeAxis(p, point, node.FollowAxis);
                } else {
                    var tVals = GetInterpolationValuesThatSatisfyPoint(p, node.Position, node.CurveControlPoint, nextNode.Position, node.FollowAxis);

                    for (var j = 0; j < tVals.Length; ++j) {
                        // Find correct t value
                        var tVal = tVals[j];
                        if (tVal >= 0 && tVal <= 1) {
                            var currentPoint = GetPointOnQuadratic(node.Position, node.CurveControlPoint, nextNode.Position, tVal);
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
                                ? GetMaxPointForCurve(node.Position.x, node.CurveControlPoint.x, nextNode.Position.x)
                                : GetMaxPointForCurve(node.Position.y, node.CurveControlPoint.y, nextNode.Position.y);

                            curveBoundPoint = GetPointOnQuadratic(node.Position, node.CurveControlPoint, nextNode.Position, curveBoundT);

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

        public static Vector2 GetPointOnStarightLine(Vector2 a0, Vector2 a1, float t) {
            return a0 * (1 - t)
                + a1 * t;
        }

        public static float GetClosestInterpolationToPoint(Vector2 p, Vector2 a0, Vector2 a1, FollowAxis axis = FollowAxis.XY) {
            if (axis == FollowAxis.X) {
                return Mathf.InverseLerp(a0.x, a1.x, p.x);
            }

            if (axis == FollowAxis.Y) {
                return Mathf.InverseLerp(a0.y, a1.y, p.y);
            }

            var a0a1 = a1 - a0;
            return Mathf.Clamp(Vector2.Dot(p - a0, a0a1) / a0a1.sqrMagnitude, 0, 1);
        }

        public static Vector2 GetPointOnQuadratic(Vector2 a0, Vector2 c0, Vector2 a1, float t) {
            return a0 * (1 - t) * (1 - t)
                + c0 * 2 * t * (1 - t)
                + a1 * t * t;
        }

        public static float[] GetInterpolationValuesThatSatisfyPoint(Vector2 p, Vector2 a0, Vector2 c0, Vector2 a1, FollowAxis axis) {
            if (axis == FollowAxis.XY) {
                var a0c0 = c0 - a0;
                var c0_ = a1 - c0 - a0c0;
                var pa0 = a0 - p;

                var a = c0_.x * c0_.x + c0_.y * c0_.y;
                var b = 3 * (a0c0.x * c0_.x + a0c0.y * c0_.y);
                var c = 2 * (a0c0.x * a0c0.x + a0c0.y * a0c0.y) + pa0.x * c0_.x + pa0.y * c0_.y;
                var d = pa0.x * a0c0.x + pa0.y * a0c0.y;

                return SolveCubicEquation(a, b, c, d);
            } else {
                var a = axis == FollowAxis.X ? a0.x - 2 * c0.x + a1.x : a0.y - 2 * c0.y + a1.y;
                var b = axis == FollowAxis.X ? 2 * (c0.x - a0.x) : 2 * (c0.y - a0.y);
                var c = axis == FollowAxis.X ? a0.x - p.x : a0.y - p.y;

                return SolveQuadraticEquation(a, b, c);
            }
        }

        public static float GetMaxPointForCurve(float a0, float c0, float a1) {
            if (2 * c0 == a0 + a1) {
                return -1f;
            }

            return (c0 - a0) / (2 * c0 - a0 - a1);
        }

        private static float SolveLinearEquation(float a, float b) {
            return -b / a;
        }

        private static float[] SolveQuadraticEquation(float a, float b, float c) {
            if (a == 0) {
                return new float[] {
                SolveLinearEquation(b, c)
                };
            }

            var discriminant = b * b - 4f * a * c;
            var rootD = Mathf.Sqrt(discriminant);

            if (discriminant < 0f) {
                return new float[0];
            } else {
                return new float[2] {
                    (-b + rootD) / (2 * a),
                    (-b - rootD) / (2 * a)
                };
            }
        }

        // Cardano method
        private static float[] SolveCubicEquation(float a, float b, float c, float d) {
            if (a == 0) {
                return SolveQuadraticEquation(b, c, d);
            }

            b /= a;
            c /= a;
            d /= a;
            var p = (3 * c - b * b) / 3;
            var q = (2 * b * b * b - 9 * b * c + 27 * d) / 27;

            if (p == 0) {
                return new float[1] {
                GetRealCubeRoot(-q)
                };
            }

            var discriminant = q * q / 4 + p * p * p / 27;

            if (discriminant == 0) {
                return new float[1] {
                GetRealCubeRoot(q / 2) - b / 3
                };
            }

            if (discriminant > 0) {
                return new float[1] {
                    GetRealCubeRoot(-(q / 2) + Mathf.Sqrt(discriminant))
                        - GetRealCubeRoot((q / 2) + Mathf.Sqrt(discriminant))
                        - b / 3
                };
            }

            var r = Mathf.Sqrt(Mathf.Pow(-(p / 3), 3));
            var phi = Mathf.Acos(-(q / (2 * r)));
            var s = 2 * GetRealCubeRoot(r);

            return new float[3] {
                s * Mathf.Cos(phi / 3) - b / 3,
                    s * Mathf.Cos((phi + 2 * Mathf.PI) / 3) - b / 3,
                    s * Mathf.Cos((phi + 4 * Mathf.PI) / 3) - b / 3
            };
        }

        private static float GetRealCubeRoot(float a) {
            return a < 0 ? -Mathf.Pow(-a, 1f / 3) : Mathf.Pow(a, 1f / 3);
        }

        public static float GetEffectedInterpolation(Effect[] effects, float t) {
            if (effects == null) {
                return t;
            }

            for (var i = 0; i < effects.Length; ++i) {
                var effect = effects[i];

                if (!effect.Active) {
                    continue;
                }

                var cP = Mathf.Clamp(effect.CameraInterpolation, 0, 1);
                var tP = Mathf.Clamp(effect.TargetInterpolation, 0, 1);

                t = Mathf.Clamp(t, 0, 1);

                if (t <= tP && tP != 0) {
                    t = cP * t / tP;
                } else {
                    t = cP + (1 - cP) * (t - tP) / (1 - tP);
                }
            }

            return Mathf.Clamp(t, 0, 1);
        }
    }
}
