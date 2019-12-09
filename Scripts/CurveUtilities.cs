using System.Collections.Generic;
using UnityEngine;

namespace Railcam2D
{
    public static class CurveUtilities
    {
        public static Vector3 GetClosestPointOnCurve(Vector2 p, Vector2 a0, Vector2 a1, Vector2 c0)
        {
            var Ax = c0.x - a0.x;
            var Ay = c0.y - a0.y;
            var Bx = a0.x - 2 * c0.x + a1.x;
            var By = a0.y - 2 * c0.y + a1.y;
            var Cx = a0.x - p.x;
            var Cy = a0.y - p.y;

            var a = Bx * Bx + By * By;
            var b = 3 * (Ax * Bx + Ay * By);
            var c = 2 * (Ax * Ax + Ay * Ay) + Cx * Bx + Cy * By;
            var d = Cx * Ax + Cy * Ay;

            var solutions = SolveCubicEquationWithCardanoMethod(a, b, c, d);

            var pToA0SqrMag = (p - a0).sqrMagnitude;
            var pToA1SqrMag = (p - a1).sqrMagnitude;

            if (solutions.Length > 0)
            {
                var tMin = float.MaxValue;
                var sqrMagMin = float.MaxValue;
                var posMinX = 0f;
                var posMinY = 0f;
                
                // find the closest point:
                for (var i = 0; i < solutions.Length; ++i)
                {
                    var t = solutions[i];
                    if (t >= 0 && t <= 1)
                    {
                        var pos = GetInterpolatedPoint(a0, a1, c0, t);
                        var dist = (p - pos).sqrMagnitude;
                        if (dist < sqrMagMin)
                        {
                            tMin = t;
                            sqrMagMin = dist;
                            posMinX = pos.x;
                            posMinY = pos.y;
                        }
                    }
                }

                if (tMin >= 0 && tMin <= 1) 
                {
                    return new Vector2(posMinX, posMinY);
                }
            }

            if (pToA0SqrMag < pToA1SqrMag) 
            {
                return new Vector2(a0.x, a0.y);
            }
            else 
            {
                return new Vector2(a1.x, a1.y);
            }
        }

        public static float RealCubeRoot(float a)
        {
            return a < 0 ? -Mathf.Pow(-a, 1f / 3) : Mathf.Pow(a, 1f / 3);
        }

        public static float[] GetYOnBezier(float p0, float p1, float p2, float p3, float x)
        {
            p0 -= x;
            p1 -= x;
            p2 -= x;
            p3 -= x;

            var roots = SolveCubicEquationWithCardanoMethod(
                p3 - 3 * p2 + 3 * p1 - p0,
                3 * p2 - 6 * p1 + 3 * p0,
                3 * p1 - 3 * p0,
                p0
            );

            var result = new List<float>();

            for (var i = 0; i < roots.Length; i++)
            {
                var root = roots[i];
                if (root >= 0 && root <= 1)
                {
                    result.Add(root);
                }
            }

            return result.ToArray();
        }

        public static float[] SolveCubicEquationWithCardanoMethod(float a, float b, float c, float d)
        {
            b /= a;
            c /= a;
            d /= a;

            var p = (3 * c - b * b) / 3;
            var q = (2 * b * b * b - 9 * b * c + 27 * d) / 27;

            if (p == 0)
            {
                return new float[1]
                {
                    RealCubeRoot(-q)
                };
            }
            else if (q == 0)
            {
                return new float[2]
                {
                    Mathf.Sqrt(-p),
                    -Mathf.Sqrt(-p)
                };
            }
            else
            {
                var discriminant =  q * q / 4 + p * p * p / 27;

                if (discriminant == 0)
                {
                    return new float[1]
                    {
                        RealCubeRoot(q / 2) - b / 3
                    };
                }
                else if (discriminant > 0)
                {
                    return new float[1]
                    {
                        RealCubeRoot(-(q / 2) + Mathf.Sqrt(discriminant))
                            - RealCubeRoot((q / 2) + Mathf.Sqrt(discriminant))
                            - b / 3
                    };
                }
                else
                {
                    var r = Mathf.Sqrt(Mathf.Pow(-(p / 3), 3));
                    var phi = Mathf.Acos(-(q / (2 * r)));
                    var s = 2 * RealCubeRoot(r);

                    return new float[3]
                    {
                        s * Mathf.Cos(phi / 3) - b / 3,
                        s * Mathf.Cos((phi + 2 * Mathf.PI) / 3) - b / 3,
                        s * Mathf.Cos((phi + 4 * Mathf.PI) / 3) - b / 3
                    };
                }
            }
        }

        public static Vector2 GetInterpolatedPoint(Vector2 a0, Vector2 a1, Vector2 c0, float t)
        {
            return Vector3.Lerp(
                Vector3.Lerp(a0, c0, t),
                Vector3.Lerp(c0, a1, t),
                t);
        }
    }
}
