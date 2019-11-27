using UnityEngine;

namespace Railcam2D
{
    public static class RailUtilities
    {
        
        /// <summary>Returns Vector3 representing the position the camera should be on the next frame. Used by Railcam 2D Core.</summary>
        public static Vector3 GetCameraPosition(Rail rail, Vector3 oldCameraPosition, Vector3 targetPosition)
        {
            var nodes = rail.Nodes;

            if (nodes.Count < 2)
            {
                return targetPosition;
            }

            var newCameraPosition = Vector3.zero;
            var railProximityToTarget = float.MaxValue;

            for(var i = 0; i < nodes.Count - 1; ++i)
            {
                var currentNode = nodes[i];
                var nextNode = nodes[i + 1];

                var proximalPoint = currentNode.TrackingAxis == TrackingAxis.XY
                    ? GetProximalPointOnLine(targetPosition, currentNode.Position, nextNode.Position)
                    : GetProximalPointOnLineUsingTrackingAxis(targetPosition, currentNode.Position, nextNode.Position, currentNode.TrackingAxis);

                if(i < nodes.Count - 2
                    && proximalPoint == nextNode.Position
                    && (currentNode.TrackingAxis == TrackingAxis.XY
                        || nextNode.TrackingAxis == currentNode.TrackingAxis))
                {

                    var directionN = nextNode.Position - currentNode.Position;
                    var directionNext = nodes[i + 2].Position - nextNode.Position;

                    if((nextNode.TrackingAxis == TrackingAxis.X && directionN.x != 0 && directionN.x < 0 == directionNext.x < 0)
                        || (nextNode.TrackingAxis == TrackingAxis.Y && directionN.y != 0 && directionN.y < 0 == directionNext.y < 0))
                    {
                        continue;
                    }
                    else
                    {
                        newCameraPosition = proximalPoint;
                        railProximityToTarget = ((Vector2)proximalPoint - (Vector2)targetPosition).sqrMagnitude;
                        continue;
                    }
                }

                if(i > 0 && proximalPoint == currentNode.Position
                    && !((currentNode.TrackingAxis == TrackingAxis.X && targetPosition.x == currentNode.Position.x)
                        || (currentNode.TrackingAxis == TrackingAxis.Y && targetPosition.y == currentNode.Position.y)))
                {
                    var prevTrackingAxis = nodes[i - 1].TrackingAxis;
                    var thisProximity = ((Vector2)proximalPoint - (Vector2)targetPosition).sqrMagnitude;
                    if(prevTrackingAxis == TrackingAxis.XY || prevTrackingAxis == currentNode.TrackingAxis)
                    {
                        if(thisProximity <= railProximityToTarget)
                        {
                            newCameraPosition = proximalPoint;
                            railProximityToTarget = ((Vector2)proximalPoint - (Vector2)targetPosition).sqrMagnitude;
                        }
                    }
                    continue;
                }

                var proximity = ((Vector2)proximalPoint - (Vector2)targetPosition).sqrMagnitude;

                if (proximity <= railProximityToTarget)
                {
                    newCameraPosition = proximalPoint;
                    railProximityToTarget = proximity;
                }
            }

            return newCameraPosition;
        }

        public static Vector3 GetProximalPointOnLine(Vector3 p, Vector3 a, Vector3 b)
        {
            var aToBV3 = b - a;
            var aToBV2 = (Vector2)b - (Vector2)a;
            var distanceFromAToProximalPoint =
                Vector2.Dot((Vector2)p - (Vector2)a, aToBV2) / aToBV2.sqrMagnitude;

            return  ClampPoint(
                new Vector3(
                    a.x + aToBV3.x * distanceFromAToProximalPoint,
                    a.y + aToBV3.y * distanceFromAToProximalPoint,
                    a.z + aToBV3.z * distanceFromAToProximalPoint
                ),
                a,
                b);
        }

        public static Vector3 GetProximalPointOnLineUsingTrackingAxis(Vector3 p, Vector3 a, Vector3 b, TrackingAxis axis)
        {
            var pClamped = ClampPoint(p, a, b);

            var invLerp =
                axis == TrackingAxis.X
                    ? Mathf.InverseLerp(a.x, b.x, pClamped.x)
                    : axis == TrackingAxis.Y
                        ? Mathf.InverseLerp(a.y, b.y, pClamped.y)
                        : Mathf.InverseLerp(a.z, b.z, pClamped.z);

            return new Vector3(
                Mathf.Lerp(a.x, b.x, invLerp),
                Mathf.Lerp(a.y, b.y, invLerp),
                Mathf.Lerp(a.z, b.z, invLerp)
            );
        }

        public static Vector3 ClampPoint(Vector3 p, Vector3 a, Vector3 b)
        {
            return new Vector3(
                Mathf.Clamp(p.x, Mathf.Min(a.x, b.x), Mathf.Max(a.x, b.x)),
                Mathf.Clamp(p.y, Mathf.Min(a.y, b.y), Mathf.Max(a.y, b.y)),
                Mathf.Clamp(p.z, Mathf.Min(a.z, b.z), Mathf.Max(a.z, b.z)));
        }
    }
}
