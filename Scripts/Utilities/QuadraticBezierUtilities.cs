using System;
using UnityEngine;

namespace Railcam2D {
    public static class QuadraticBezierUtilities {
        public static Vector2 GetPoint(Vector2 a0, Vector2 c0, Vector2 a1, float t) {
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
            }

            return axis == FollowAxis.X
                ? SolveQuadraticEquation(a0.x - 2 * c0.x + a1.x, 2 * (c0.x - a0.x), a0.x - p.x)
                : SolveQuadraticEquation(a0.y - 2 * c0.y + a1.y, 2 * (c0.y - a0.y), a0.y - p.y);

        }

        public static float GetClosestInterpolationToPoint(Vector2 p, Vector2 a0, Vector2 c0, Vector2 a1, FollowAxis axis = FollowAxis.XY) {

            if (axis == FollowAxis.X || axis == FollowAxis.Y) {
                return GetClosestInterpolationToPointSingleAxis(p, a0, c0, a1, axis);
            }

            var tVals = GetInterpolationValuesThatSatisfyPoint(p, a0, c0, a1, axis);

            var tValsWithMaxAndMin = new float[tVals.Length + 2];
            Array.Copy(tVals, tValsWithMaxAndMin, tVals.Length);
            Array.Copy(new float[] { 0f, 1f }, 0, tValsWithMaxAndMin, tVals.Length, 2);

            var closestT = float.MaxValue;
            var sqMagMin = float.MaxValue;
            for (var i = 0; i < tValsWithMaxAndMin.Length; ++i) {
                var t = tValsWithMaxAndMin[i];
                if (t >= 0 && t <= 1) {
                    var sqMag = (p - GetPoint(a0, c0, a1, t)).sqrMagnitude;
                    if (sqMag <= sqMagMin) {
                        closestT = t;
                        sqMagMin = sqMag;
                    }
                }
            }

            return closestT;
        }

        public static float GetClosestInterpolationToPointSingleAxis(Vector2 p, Vector2 a0, Vector2 c0, Vector2 a1, FollowAxis axis) {

            if (axis == FollowAxis.XY) {
                return 0;
            }

            var tVals = GetInterpolationValuesThatSatisfyPoint(p, a0, c0, a1, axis);

            var closestT = float.MaxValue;
            var dMin = float.MaxValue;
            for (var i = 0; i < tVals.Length; ++i) {
                var t = tVals[i];
                if (t >= 0 && t <= 1) {
                    var point = GetPoint(a0, c0, a1, t);
                    var d = Mathf.Abs(axis == FollowAxis.X ? p.y - point.y : p.x - point.x);
                    if (d <= dMin) {
                        closestT = t;
                        dMin = d;
                    }
                }
            }

            if (closestT <= 1) {
                return closestT;
            }

            var curveBoundT = axis == FollowAxis.X
                ? GetMaxPointForCurve(a0.x, c0.x, a1.x)
                : GetMaxPointForCurve(a0.y, c0.y, a1.y);

            var curveBoundPoint = GetPoint(a0, c0, a1, curveBoundT);

            var pToA0 = Mathf.Abs(axis == FollowAxis.X ? p.x - a0.x : p.y - a0.y);
            var pToA1 = Mathf.Abs(axis == FollowAxis.X ? p.x - a1.x : p.y - a1.y);
            var pToMaxPoint = Mathf.Abs(axis == FollowAxis.X ? p.x - curveBoundPoint.x : p.y - curveBoundPoint.y);

            return curveBoundT >= 0 && curveBoundT <= 1 && pToMaxPoint < pToA0 && pToMaxPoint < pToA1
                ? curveBoundT
                : pToA0 < pToA1
                ? 0
                : 1;
        }

        public static float GetMaxPointForCurve(float a0, float c0, float a1) {
            if (2 * c0 == a0 + a1) {
                return -1f;
            }

            return (c0 - a0) / (2 * c0 - a0 - a1);
        }

        private static float[] SolveQuadraticEquation(float a, float b, float c) {
            if (a == 0) {
                // prevent divide by zero error
                a = 0.00000001f;
            }

            var discriminant = b * b - 4f * a * c;

            if (discriminant < 0f) {
                return new float[0];
            } else {
                return new float[2] {
                    (-b + Mathf.Sqrt(discriminant)) / (2f * a),
                    (-b - Mathf.Sqrt(discriminant)) / (2f * a)
                };
            }
        }

        // Cardano method
        private static float[] SolveCubicEquation(float a, float b, float c, float d) {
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
    }
}
