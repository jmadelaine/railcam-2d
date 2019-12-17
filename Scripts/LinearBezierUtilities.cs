using UnityEngine;

namespace Railcam2D {
    public static class LinearBezierUtilities {
        public static Vector3 GetProximalPointOnLineClamped(Vector3 p, Vector3 a, Vector3 b) {
            var aToBV3 = b - a;
            var aToBV2 = (Vector2)b - (Vector2)a;
            var sqMagAToProximalPoint = Vector2.Dot((Vector2)p - (Vector2)a, aToBV2) / aToBV2.sqrMagnitude;

            return ClampPoint(
                new Vector3(
                    a.x + aToBV3.x * sqMagAToProximalPoint,
                    a.y + aToBV3.y * sqMagAToProximalPoint,
                    a.z + aToBV3.z * sqMagAToProximalPoint
                ),
                a,
                b);
        }

        public static Vector3 GetProximalPointOnLineByTrackingAxis(Vector3 p, Vector3 a, Vector3 b, TrackingAxis axis) {
            if (axis == TrackingAxis.XY) {
                return GetProximalPointOnLineClamped(p, a, b);
            }

            var pClamped = ClampPoint(p, a, b);

            var invLerp = axis == TrackingAxis.X
                ? Mathf.InverseLerp(a.x, b.x, pClamped.x)
                : Mathf.InverseLerp(a.y, b.y, pClamped.y);

            return new Vector3(
                Mathf.Lerp(a.x, b.x, invLerp),
                Mathf.Lerp(a.y, b.y, invLerp),
                Mathf.Lerp(a.z, b.z, invLerp)
            );
        }

        public static Vector3 ClampPoint(Vector3 p, Vector3 a, Vector3 b) {
            return new Vector3(
                Mathf.Clamp(p.x, Mathf.Min(a.x, b.x), Mathf.Max(a.x, b.x)),
                Mathf.Clamp(p.y, Mathf.Min(a.y, b.y), Mathf.Max(a.y, b.y)),
                Mathf.Clamp(p.z, Mathf.Min(a.z, b.z), Mathf.Max(a.z, b.z)));
        }
    }
}
