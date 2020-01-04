using System.Collections.Generic;
using UnityEngine;

namespace Railcam2D {
    public static class RailUtilities {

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
            closestNodeDetails = GetAdjustedClosestNodeDetailsForCompatibleFollowAxis(targetPosition, nodeDetailsList, nodeDetailsList.IndexOf(closestNodeDetails));

            var t = closestNodeDetails.Interpolation;
            var effects = rail.Effects;

            if (effects != null && effects.Count > 0) {
                t = GetEffectedInterpolation(effects.ToArray(), nodeDetailsList.IndexOf(closestNodeDetails), t);
            }

            var res =
                closestNodeDetails.Node.CurveType == CurveType.Linear
                ? GetPointOnLinearCurve(closestNodeDetails.Node.Position, nodes[nodeDetailsList.IndexOf(closestNodeDetails) + 1].Position, t)
                : GetPointOnQuadraticCurve(closestNodeDetails.Node.Position, closestNodeDetails.Node.CurveControlPoint, nodes[nodeDetailsList.IndexOf(closestNodeDetails) + 1].Position, t);

            return res;
        }

        public static Vector2 GetPointOnLinearCurve(Vector2 a0, Vector2 a1, float t) {
            return a0 * (1 - t)
                + a1 * t;
        }

        public static Vector2 GetPointOnQuadraticCurve(Vector2 a0, Vector2 c0, Vector2 a1, float t) {
            return a0 * (1 - t) * (1 - t)
                + c0 * 2 * t * (1 - t)
                + a1 * t * t;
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
                    point = GetPointOnLinearCurve(node.Position, nextNode.Position, t);
                    sqDistance = GetSqDistanceToPoint(p, point, node.FollowAxis);
                } else {
                    var tVals = GetInterpolationValuesThatSatisfyPoint(p, node.Position, node.CurveControlPoint, nextNode.Position, node.FollowAxis);
                    if (node.FollowAxis == FollowAxis.XY) {
                        tVals.Add(0f);
                        tVals.Add(1f);
                    }
                    for (var j = 0; j < tVals.Count; ++j) {
                        // Find correct t value
                        var tVal = tVals[j];
                        if (tVal >= 0 && tVal <= 1) {
                            var currentPoint = GetPointOnQuadraticCurve(node.Position, node.CurveControlPoint, nextNode.Position, tVal);
                            var currentSqDistance = GetSqDistanceToPoint(p, currentPoint, node.FollowAxis);
                            if (currentSqDistance <= sqDistance) {
                                t = tVal;
                                sqDistance = currentSqDistance;
                                point = currentPoint;
                            }
                        }
                    }

                    if (t < 0) {
                        var sqDistanceToNode = GetSqDistanceToPointOnFollowAxis(p, node.Position, node.FollowAxis);
                        var sqDistanceToNextNode = GetSqDistanceToPointOnFollowAxis(p, nextNode.Position, node.FollowAxis);
                        var sqDistanceToBoundPoint = float.MaxValue;
                        var curveBoundT = -1f;
                        var curveBoundPoint = Vector2.zero;

                        if (node.FollowAxis != FollowAxis.XY) {
                            curveBoundT = node.FollowAxis == FollowAxis.X
                                ? GetMaxPointForCurve(node.Position.x, node.CurveControlPoint.x, nextNode.Position.x)
                                : GetMaxPointForCurve(node.Position.y, node.CurveControlPoint.y, nextNode.Position.y);

                            curveBoundPoint = GetPointOnQuadraticCurve(node.Position, node.CurveControlPoint, nextNode.Position, curveBoundT);

                            if (curveBoundT >= 0 && curveBoundT <= 1) {
                                sqDistanceToBoundPoint = GetSqDistanceToPointOnFollowAxis(p, curveBoundPoint, node.FollowAxis);
                            }
                        }

                        if (sqDistanceToBoundPoint <= sqDistanceToNode && sqDistanceToBoundPoint <= sqDistanceToNextNode) {
                            t = curveBoundT;
                            sqDistance = GetSqDistanceToPoint(p, curveBoundPoint, node.FollowAxis);
                            point = curveBoundPoint;
                        } else if (sqDistanceToNode < sqDistanceToNextNode) {
                            t = 0;
                            sqDistance = GetSqDistanceToPoint(p, node.Position, node.FollowAxis);
                            point = node.Position;
                        } else {
                            t = 1;
                            sqDistance = GetSqDistanceToPoint(p, nextNode.Position, node.FollowAxis);
                            point = nextNode.Position;
                        }
                    }
                }

                nodeDetailsList.Add(new NodeDetails {
                    Node = node,
                        Interpolation = t,
                        SqDistance = sqDistance,
                        SqDistanceOnFollowAxis = GetSqDistanceToPointOnFollowAxis(p, point, node.FollowAxis)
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

        private static NodeDetails GetAdjustedClosestNodeDetailsForCompatibleFollowAxis(Vector2 p, List<NodeDetails> list, int i) {
            if (list[i].SqDistanceOnFollowAxis < 0.01f) {
                return list[i];
            }

            var candidates = LoopThroughCandidates(list, i, false);
            candidates.AddRange(LoopThroughCandidates(list, i, true));

            if (candidates.Count > 0) {
                return GetClosestNodeDetailsToPoint(p, candidates);
            }

            return list[i];
        }

        private static List<NodeDetails> LoopThroughCandidates(List<NodeDetails> list, int index, bool isAscendingTraversal) {
            var candidates = new List<NodeDetails>();
            var i = index;

            if (((i > 0 && !isAscendingTraversal) || (i < list.Count - 1 && isAscendingTraversal))) {
                var increment = isAscendingTraversal ? 1 : -1;
                var current = list[index];
                var next = list[i + increment];
                var validAxis = current.Node.FollowAxis;
                while (((i > 0 && !isAscendingTraversal) || (i < list.Count - 1 && isAscendingTraversal))
                    && (validAxis == FollowAxis.XY
                        || next.Node.FollowAxis == FollowAxis.XY
                        || next.Node.FollowAxis == validAxis)) {
                    if (next.Node.FollowAxis != FollowAxis.XY) {
                        if (validAxis == FollowAxis.XY) {
                            validAxis = next.Node.FollowAxis;
                        }
                        if (next.SqDistanceOnFollowAxis < current.SqDistanceOnFollowAxis && next.Node.FollowAxis == validAxis) {
                            candidates.Add(next);
                        }
                    }
                    current = next;
                    i += increment;
                    if (((i > 0 && !isAscendingTraversal) || (i < list.Count - 1 && isAscendingTraversal))) {
                        next = list[i + increment];
                    }
                }
            }

            return candidates;
        }

        private static float GetSqDistanceToPoint(Vector2 p0, Vector2 p1, FollowAxis axis) {
            return (p0 - p1).sqrMagnitude;
        }

        private static float GetSqDistanceToPointOnFollowAxis(Vector2 p0, Vector2 p1, FollowAxis axis) {
            return axis == FollowAxis.XY
                ? (p0 - p1).sqrMagnitude
                : axis == FollowAxis.X
                ? (p0.x - p1.x) * (p0.x - p1.x) : (p0.y - p1.y) * (p0.y - p1.y);
        }

        private static float GetClosestInterpolationToPoint(Vector2 p, Vector2 a0, Vector2 a1, FollowAxis axis = FollowAxis.XY) {
            if (axis == FollowAxis.X) {
                return Mathf.InverseLerp(a0.x, a1.x, p.x);
            }

            if (axis == FollowAxis.Y) {
                return Mathf.InverseLerp(a0.y, a1.y, p.y);
            }

            var a0a1 = a1 - a0;
            return Mathf.Clamp(Vector2.Dot(p - a0, a0a1) / a0a1.sqrMagnitude, 0, 1);
        }

        private static List<float> GetInterpolationValuesThatSatisfyPoint(Vector2 p, Vector2 a0, Vector2 c0, Vector2 a1, FollowAxis axis) {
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

        private static float GetMaxPointForCurve(float a0, float c0, float a1) {
            if (2 * c0 == a0 + a1) {
                return -1f;
            }

            return (c0 - a0) / (2 * c0 - a0 - a1);
        }

        private static float SolveLinearEquation(float a, float b) {
            return -b / a;
        }

        private static List<float> SolveQuadraticEquation(float a, float b, float c) {
            if (a == 0) {
                return new List<float> {
                SolveLinearEquation(b, c)
                };
            }

            var discriminant = b * b - 4f * a * c;
            var rootD = Mathf.Sqrt(discriminant);

            if (discriminant < 0f) {
                return new List<float>();
            } else {
                return new List<float> {
                    (-b + rootD) / (2 * a),
                    (-b - rootD) / (2 * a)
                };
            }
        }

        // Cardano method
        private static List<float> SolveCubicEquation(float a, float b, float c, float d) {
            if (a == 0) {
                return SolveQuadraticEquation(b, c, d);
            }

            b /= a;
            c /= a;
            d /= a;
            var p = (3 * c - b * b) / 3;
            var q = (2 * b * b * b - 9 * b * c + 27 * d) / 27;

            if (p == 0) {
                return new List<float> {
                GetRealCubeRoot(-q)
                };
            }

            var discriminant = q * q / 4 + p * p * p / 27;

            if (discriminant == 0) {
                return new List<float> {
                GetRealCubeRoot(q / 2) - b / 3
                };
            }

            if (discriminant > 0) {
                return new List<float> {
                    GetRealCubeRoot(-(q / 2) + Mathf.Sqrt(discriminant))
                    - GetRealCubeRoot((q / 2) + Mathf.Sqrt(discriminant))
                    - b / 3
                };
            }

            var r = Mathf.Sqrt(Mathf.Pow(-(p / 3), 3));
            var phi = Mathf.Acos(-(q / (2 * r)));
            var s = 2 * GetRealCubeRoot(r);

            return new List<float> {
                s * Mathf.Cos(phi / 3) - b / 3,
                s * Mathf.Cos((phi + 2 * Mathf.PI) / 3) - b / 3,
                s * Mathf.Cos((phi + 4 * Mathf.PI) / 3) - b / 3
            };
        }

        private static float GetRealCubeRoot(float a) {
            return a < 0 ? -Mathf.Pow(-a, 1f / 3) : Mathf.Pow(a, 1f / 3);
        }

        private static float GetEffectedInterpolation(Effect[] effects, int nodeIndex, float t) {
            if (effects == null) {
                return t;
            }

            for (var i = 0; i < effects.Length; ++i) {
                var effect = effects[i];
                if (!effect.Active || effect.NodeIndex != nodeIndex) {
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
