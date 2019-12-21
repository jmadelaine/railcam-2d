using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Railcam2D {
    public static class Utilities {
        public static Vector2 GetScreenSizeInWorldUnits(Camera camera, float perspectiveDepth = 0f) {
            var height = 0f;

            // Height
            if (!camera.orthographic) {
                if (perspectiveDepth == 0f)
                    return Vector2.zero;

                height = Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * 0.5f) * perspectiveDepth * 2f;
            } else
                height = camera.orthographicSize * 2f;

            // Width
            var width = height * camera.aspect;

            return new Vector2(width, height);
        }

        public static bool RectangleContains(Vector2 point, Vector2 rectMidpoint, float rectWidth, float rectHeight) {
            if (Mathf.Abs(rectMidpoint.x - point.x) <= rectWidth * 0.5f
                && Mathf.Abs(rectMidpoint.y - point.y) <= rectHeight * 0.5f)
                return true;
            return false;
        }

        public static bool CircleContains(Vector2 point, Vector2 circleMidpoint, float circleRadius) {
            if ((circleMidpoint - point).sqrMagnitude <= circleRadius * circleRadius)
                return true;
            return false;
        }

        public static float ExponentialDecay(float value, float time, float rate) {
            return value * Mathf.Exp(-time * rate);
        }

#if UNITY_EDITOR

        // Custom Wire Disc Gizmo Method
        public static void GizmosDrawWireDisc(Vector3 position, float radius) {
            // vertex count proportional to circumference
            int vertexCount = (int)(radius * 2 * Mathf.PI);
            if (vertexCount < 32)vertexCount = 32;

            // vertex position
            float x, y;

            // starting angle
            float angle = 0f;

            // save previous vertex to draw side between this and current vertex
            var previousVertex = Vector3.zero;

            // calculate vertices and draw faces between them
            for (int i = 0; i <= (vertexCount); i++) {
                x = (Mathf.Sin(Mathf.Deg2Rad * angle) * radius) + position.x;
                y = (Mathf.Cos(Mathf.Deg2Rad * angle) * radius) + position.y;

                var currentVertex = new Vector3(x, y, position.z);

                // Draw side
                if (i > 0)
                    Gizmos.DrawLine(previousVertex, currentVertex);

                previousVertex = currentVertex;

                angle += (360f / vertexCount);
            }
        }

#endif

    }
}
