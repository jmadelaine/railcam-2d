using UnityEngine;

namespace Railcam2D {
    public static class LinearBezierUtilities {
        public static Vector3 GetProximalPointOnLineClamped(Vector2 p, Vector2 a, Vector2 b) {
            var aToB = b - a;
            var sqMagAToProximalPoint = Vector2.Dot(p - a, aToB) / aToB.sqrMagnitude;

            return ClampPoint(
                new Vector2(
                    a.x + aToB.x * sqMagAToProximalPoint,
                    a.y + aToB.y * sqMagAToProximalPoint
                ),
                a,
                b);
        }

        public static Vector2 GetProximalPointOnLineByTrackingAxis(Vector2 p, Vector2 a, Vector2 b, TrackingAxis axis) {
            if (axis == TrackingAxis.XY) {
                return GetProximalPointOnLineClamped(p, a, b);
            }

            var pClamped = ClampPoint(p, a, b);

            var invLerp = axis == TrackingAxis.X
                ? Mathf.InverseLerp(a.x, b.x, pClamped.x)
                : Mathf.InverseLerp(a.y, b.y, pClamped.y);

            return new Vector2(
                Mathf.Lerp(a.x, b.x, invLerp),
                Mathf.Lerp(a.y, b.y, invLerp)
            );
        }

        public static Vector2 ClampPoint(Vector2 p, Vector2 a, Vector2 b) {
            return new Vector2(
                Mathf.Clamp(p.x, Mathf.Min(a.x, b.x), Mathf.Max(a.x, b.x)),
                Mathf.Clamp(p.y, Mathf.Min(a.y, b.y), Mathf.Max(a.y, b.y)));
        }
    }
}
