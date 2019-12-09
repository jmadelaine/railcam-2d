using System.Diagnostics;
using System.Linq;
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
                var tMin = 0f;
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
                if (tMin >= 0f && sqrMagMin < pToA0SqrMag && sqrMagMin < pToA1SqrMag) 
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

        // public static float[] SolveCubicEquationWithCardanoMethod(float a, float b, float c, float d)
        // {
        //     if(a == 0)
        //     {
        //         return new float[0];
        //     }

        //     var z = a;
        //     a = b / z;
        //     b = c / z;
        //     c = d / z;
        //     var p = -(a * a / 3) + b;
        //     var q = (a * a * a * 2 / 27) - (a * b / 3) + c;
        //     d = q * q / 4 + p * p * p / 27;
            
        //     if (d > 0)
        //     {
        //         var rootD = Mathf.Sqrt(d);
        //         var u = RealCubeRoot(-q / 2 + rootD);
        //         var v = RealCubeRoot(-q / 2 - rootD);
        //         return new float[1] { u + v - a / 3 };
        //     }
        //     else if (d == 0)
        //     {
        //         var u = RealCubeRoot(-q / 2);
        //         return new float[2]
        //         {
        //             u + u - a / 3,
        //             -(u + u) / 2 - a / 3
        //         };
        //     }
        //     else
        //     {
        //         var r = Mathf.Sqrt(-p * p * p / 27);
        //         var arcTan = Mathf.Atan(Mathf.Sqrt(-d) / q * 2);
                
        //         if (q > 0)
        //         {
        //             arcTan = Mathf.PI + arcTan;
        //         }

        //         var thirdOfA = a / 3;
        //         var RCubeRoot = RealCubeRoot(r);
        //         var pi2 = Mathf.PI * 2;
        //         var pi4 = Mathf.PI * 4;

        //         return new float[3]
        //         {
        //             RCubeRoot * (Mathf.Cos((6 * Mathf.PI - arcTan) / 3) + Mathf.Cos(arcTan / 3)) - thirdOfA,
        //             RCubeRoot * (Mathf.Cos((pi2 + arcTan) / 3) + Mathf.Cos((pi4 - arcTan) / 3)) - thirdOfA,
        //             RCubeRoot * (Mathf.Cos((pi4 + arcTan) / 3) + Mathf.Cos((pi2 - arcTan) / 3)) - thirdOfA
        //         };
        //     }
        // }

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
