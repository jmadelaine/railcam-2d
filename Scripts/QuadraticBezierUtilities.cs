using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Railcam2D {
    public static class QuadraticBezierUtilities {
        public static Vector3 GetClosestPointOnQuadraticBezier(Vector3 p, Vector3 a0, Vector3 a1, Vector3 c0) {
            var a0c0 = c0 - a0;
            var c0_ = a1 - c0 - a0c0;
            var pa0 = a0 - p;

            var a = c0_.x * c0_.x + c0_.y * c0_.y;
            var b = 3 * (a0c0.x * c0_.x + a0c0.y * c0_.y);
            var c = 2 * (a0c0.x * a0c0.x + a0c0.y * a0c0.y) + pa0.x * c0_.x + pa0.y * c0_.y;
            var d = pa0.x * a0c0.x + pa0.y * a0c0.y;

            var solutions = SolveCubicEquationWithCardanoMethod(a, b, c, d);

            var pToA0SqrMag = (p - a0).sqrMagnitude;
            var pToA1SqrMag = (p - a1).sqrMagnitude;

            if (solutions.Length > 0) {
                var tMin = float.MaxValue;
                var sqrMagMin = float.MaxValue;
                var posMinX = 0f;
                var posMinY = 0f;

                for (var i = 0; i < solutions.Length; ++i) {
                    var t = solutions[i];
                    if (t >= 0 && t <= 1) {
                        var pos = GetInterpolatedPoint(a0, c0, a1, t);
                        var dist = (p - pos).sqrMagnitude;
                        if (dist < sqrMagMin) {
                            tMin = t;
                            sqrMagMin = dist;
                            posMinX = pos.x;
                            posMinY = pos.y;
                        }
                    }
                }

                if (tMin >= 0 && tMin <= 1) {
                    return new Vector2(posMinX, posMinY);
                }
            }

            if (pToA0SqrMag < pToA1SqrMag) {
                return new Vector2(a0.x, a0.y);
            } else {
                return new Vector2(a1.x, a1.y);
            }
        }

        public static float RealCubeRoot(float a) {
            return a < 0 ? -Mathf.Pow(-a, 1f / 3) : Mathf.Pow(a, 1f / 3);
        }

        public static float[] GetTOnBezier(float p0, float p1, float p2, float p) {
            var a = p0 - 2 * p1 + p2;
            if (a == 0) {
                a = 0.00000001f;
            }

            var b = 2 * (p1 - p0);
            var c = p0 - p;

            return SolveQuadraticEquation(a, b, c);
        }

        public static float[] SolveQuadraticEquation(float a, float b, float c) {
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

        public static float[] SolveCubicEquationWithCardanoMethod(float a, float b, float c, float d) {
            b /= a;
            c /= a;
            d /= a;

            var p = (3 * c - b * b) / 3;
            var q = (2 * b * b * b - 9 * b * c + 27 * d) / 27;

            if (p == 0) {
                return new float[1] {
                RealCubeRoot(-q)
                };
            } else if (q == 0) {
                return new float[2] {
                Mathf.Sqrt(-p), -Mathf.Sqrt(-p)
                };
            } else {
                var discriminant = q * q / 4 + p * p * p / 27;

                if (discriminant == 0) {
                    return new float[1] {
                    RealCubeRoot(q / 2) - b / 3
                    };
                } else if (discriminant > 0) {
                    return new float[1] {
                        RealCubeRoot(-(q / 2) + Mathf.Sqrt(discriminant))
                            - RealCubeRoot((q / 2) + Mathf.Sqrt(discriminant))
                            - b / 3
                    };
                } else {
                    var r = Mathf.Sqrt(Mathf.Pow(-(p / 3), 3));
                    var phi = Mathf.Acos(-(q / (2 * r)));
                    var s = 2 * RealCubeRoot(r);

                    return new float[3] {
                        s * Mathf.Cos(phi / 3) - b / 3,
                            s * Mathf.Cos((phi + 2 * Mathf.PI) / 3) - b / 3,
                            s * Mathf.Cos((phi + 4 * Mathf.PI) / 3) - b / 3
                    };
                }
            }
        }

        // public static Vector3 GetLinearInterpolatedPoint(Vector3 a0, Vector3 a1, float t) {
        //     return a0 * (1 - t)
        //         + a1 * t;
        // }

        public static Vector3 GetInterpolatedPoint(Vector3 a0, Vector3 c0, Vector3 a1, float t) {
            return a0 * (1 - t) * (1 - t)
                + c0 * 2 * t * (1 - t)
                + a1 * t * t;
        }
    }
}
