using UnityEngine;

namespace Railcam2D {
    public static class LinearBezierUtilities {
        public static Vector2 GetPoint(Vector2 a0, Vector2 a1, float t) {
            return a0 * (1 - t)
                + a1 * t;
        }

        public static float GetClosestInterpolationToPoint(Vector2 p, Vector2 a0, Vector2 a1, FollowAxis axis = FollowAxis.XY) {
            if (axis == FollowAxis.X) {
                return Mathf.InverseLerp(a0.x, a1.x, p.x);
            }

            if (axis == FollowAxis.Y) {
                return Mathf.InverseLerp(a0.y, a1.y, p.y);
            }

            var a0a1 = a1 - a0;
            return Mathf.Clamp(Vector2.Dot(p - a0, a0a1) / a0a1.sqrMagnitude, 0, 1);
        }
    }
}
