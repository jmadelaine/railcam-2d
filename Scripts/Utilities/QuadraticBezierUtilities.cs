using System;
using System.Linq;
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

            var res = axis == FollowAxis.X
                ? SolveQuadraticEquation(a0.x - 2 * c0.x + a1.x, 2 * (c0.x - a0.x), a0.x - p.x)
                : SolveQuadraticEquation(a0.y - 2 * c0.y + a1.y, 2 * (c0.y - a0.y), a0.y - p.y);

            Debug.Log(string.Join("  ", res.ToList().ConvertAll(v => v.ToString())));
            return res;
        }

        public static float GetMaxPointForCurve(float a0, float c0, float a1) {
            if (2 * c0 == a0 + a1) {
                return -1f;
            }

            return (c0 - a0) / (2 * c0 - a0 - a1);
        }

        // TODO: returns 0 when rail position at n1.position.x == -10, n1.controlPoint.x == 0, n2.position.x == 10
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
