using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Railcam2D
{
    public struct TKomplex
    {
        public float real;
        public float imag;
    };

    public static class CurveUtilities
    {
        public static Vector3 GetClosestPointOnCurve(Vector2 p, Vector2 a0, Vector2 a1, Vector2 c0)
        {
            var A = new Vector2(c0.x - a0.x, c0.y - a0.y);
            var B = new Vector2(a0.x - 2 * c0.x + a1.x, a0.y - 2 * c0.y + a1.y);
            var tempPos = new Vector2(a0.x - p.x, a0.y - p.y);
            var a = B.x * B.x + B.y * B.y;
            var b = 3 * (A.x * B.x + A.y * B.y);
            var c = 2 * (A.x * A.x + A.y * A.y) + tempPos.x * B.x + tempPos.y * B.y;
            var d = tempPos.x * A.x + tempPos.y * A.y;
            var solutions = SolveCardano(a, b, c, d);

            var tMin = -1f;
            var sqrMagMin = float.MaxValue;
            var pToA0SqrMag = (p - a0).sqrMagnitude;
            var pToA1SqrMag = (p - a1).sqrMagnitude;
            var posMinX = 0f;
            var posMinY = 0f;

            if (solutions.Count > 0)
            {
                // find the closest point:
                for (var i = 0; i < solutions.Count; ++i)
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
            else
            {
                // the closest point is one of the 2 end points
                if (pToA0SqrMag < pToA1SqrMag) 
                {
                    posMinX = a0.x;
                    posMinY = a0.y;
                }
                else 
                {
                    posMinX = a1.x;
                    posMinY = a1.y;
                }
            }
            
            return new Vector2(posMinX, posMinY);
        }

        public static float Xroot(float a, float x)
        {
            var i = 1f;
            if (a < 0)
            {
                i = -1;
            }

            return (i * Mathf.Exp(Mathf.Log(a * i) / x));
        }

        public static List<float> SolveCardano(float a, float b, float c, float d)
        {
            var res = new List<float>();

            TKomplex x1, x2, x3;
            float p, q, u, v;
            float r, alpha;

            if(a == 0)
            {
                return res;
            }

            var a1 = a;

            a = b / a1;
            b = c / a1;
            c = d / a1;

            p = -(a * a / 3f) + b;
            q = (2f / 27f * a * a * a) - (a * b / 3f) + c;
            d = q * q / 4f + p * p * p / 27f;
            if (Mathf.Abs(d) < Mathf.Pow(10f, -11f))
            {
                d = 0;
            }
            // 3 cases D > 0, D == 0 and D < 0
            if (d > 1e-20)
            {
                u = Xroot(-q / 2f + Mathf.Sqrt(d), 3f);
                v = Xroot(-q / 2f - Mathf.Sqrt(d), 3f);
                x1.real = u + v - a / 3f;
                x2.real = -(u + v) / 2f - a / 3f;
                x2.imag = Mathf.Sqrt(3f) / 2f * (u - v);
                x3.real = x2.real;
                x3.imag = -x2.imag;
                res.Add(x1.real);
            }
            if (Mathf.Abs(d) <= 1e-20)
            {
                u = Xroot(-q / 2f, 3f);
                v = Xroot(-q / 2f, 3f);
                x1.real = u + v - a / 3f;
                x2.real = -(u + v) / 2f - a / 3f;
                res.Add(x1.real);
                res.Add(x2.real);
            }
            if (d < -1e-20)
            {
                r = Mathf.Sqrt(-p * p * p / 27f);
                alpha = Mathf.Atan(Mathf.Sqrt(-d) / q * 2f);
                
                // if q > 0 the angle becomes  PI + alpha
                if (q > 0)
                {
                    alpha = Mathf.PI + alpha;
                }

                x1.real = Xroot(r, 3f) * (Mathf.Cos((6f * Mathf.PI - alpha) / 3f) + Mathf.Cos(alpha / 3f)) - a / 3f;
                x2.real = Xroot(r, 3f) * (Mathf.Cos((2f * Mathf.PI + alpha) / 3f) + Mathf.Cos((4f * Mathf.PI - alpha) / 3f)) - a / 3f;
                x3.real = Xroot(r, 3f) * (Mathf.Cos((4f * Mathf.PI + alpha) / 3f) + Mathf.Cos((2f * Mathf.PI - alpha) / 3f)) - a / 3f;

                res.Add(x1.real);
                res.Add(x2.real);
                res.Add(x3.real);
            }

            return res;
        }

        public static Vector2 GetInterpolatedPoint(Vector2 a0, Vector2 a1, Vector2 c0, float t)
        {
            var ab = Vector3.Lerp(a0, c0, t);
            var bc = Vector3.Lerp(c0, a1, t);
            return Vector3.Lerp(ab, bc, t);
        }
    }
}
