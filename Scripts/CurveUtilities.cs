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
       
            var solutions = SolveCardano(a, b, c, d);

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

        public static float XRoot(float a, float x)
        {
            float i = a < 0 ? -1 : 1;
            return (i * Mathf.Exp(Mathf.Log(a * i) / x));
        }

        public static float[] SolveCardano(float a, float b, float c, float d)
        {
            if(a == 0)
            {
                return new float[0];
            }

            var z = a;
            a = b / z;
            b = c / z;
            c = d / z;
            var p = -(a * a / 3) + b;
            var q = (a * a * a * 2 / 27) - (a * b / 3) + c;
            d = q * q / 4 + p * p * p / 27;
            
            if (d > 0)
            {
                var rootD = Mathf.Sqrt(d);
                var u = XRoot(-q / 2 + rootD, 3);
                var v = XRoot(-q / 2 - rootD, 3);
                return new float[1] { u + v - a / 3 };
            }
            else if (d == 0)
            {
                var u = XRoot(-q / 2, 3);
                return new float[2]
                {
                    u + u - a / 3,
                    -(u + u) / 2 - a / 3
                };
            }
            else
            {
                var r = Mathf.Sqrt(-p * p * p / 27);
                var arcTan = Mathf.Atan(Mathf.Sqrt(-d) / q * 2);
                
                if (q > 0)
                {
                    arcTan = Mathf.PI + arcTan;
                }

                var thirdOfA = a / 3;
                var xRootR3 = XRoot(r, 3);
                var pi2 = Mathf.PI * 2;
                var pi4 = Mathf.PI * 4;

                return new float[3]
                {
                    xRootR3 * (Mathf.Cos((6 * Mathf.PI - arcTan) / 3) + Mathf.Cos(arcTan / 3)) - thirdOfA,
                    xRootR3 * (Mathf.Cos((pi2 + arcTan) / 3) + Mathf.Cos((pi4 - arcTan) / 3)) - thirdOfA,
                    xRootR3 * (Mathf.Cos((pi4 + arcTan) / 3) + Mathf.Cos((pi2 - arcTan) / 3)) - thirdOfA
                };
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
