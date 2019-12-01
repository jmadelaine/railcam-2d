using System.Collections.Generic;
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

            // var currentNode = nodes[0].Position;
            // var nextNode = nodes[1].Position;
            // var nextNextNode = nodes[2].Position;

            // return InterpolateVectors(currentNode, nextNode, nextNextNode, 0.75f);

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

        public static Vector3 GetInterpolatedPointOnRail(Rail rail, float t)
        {
        //     var ab = Vector3.Lerp(a, b, interpolationValue);
        //     var bc = Vector3.Lerp(b, c, interpolationValue);
        //     var ac3 = Vector3.Lerp(ab, bc, interpolationValue);

            var nodes = rail.Nodes;

            if(t <= 0)
            {
                return nodes[0].Position;
            }

            if(t >= 1)
            {
                return nodes[nodes.Count - 1].Position;
            }

            var joinsAndLeaves = new List<Vector3>();

            for(var i = 0; i < nodes.Count - 1; ++i)
            {
                joinsAndLeaves.Add(GetJoinPositionOfNode(nodes, i));
                joinsAndLeaves.Add(GetLeavePositionOfNode(nodes, i));
            }

            // incorrect start index
            // Just because I'm 33% along the rail, does not mean I have start index 1
            var startIndex = (int)(t * (((nodes.Count - 1) * 2) - 1));
            var endIndex = startIndex + 1;

            var startPos = joinsAndLeaves[startIndex];
            var endPos = endIndex == joinsAndLeaves.Count ? nodes[nodes.Count - 1].Position : joinsAndLeaves[endIndex];

            var startControlPos = nodes[(startIndex + 1) / 2].Position; 
            var endControlPos = nodes[(endIndex + 1) / 2].Position;

         // I think we are considering that all join and leaves are evenly spaced.
            // this is not the case!
            var overflowT = (t * (((nodes.Count - 1) * 2) - 1)) - startIndex;

            var localT = overflowT;
            var inverseLocalT = 1 - localT;

                // return Mathf.Pow(inverseLocalT, 3) * startPos
                //     + 3 * Mathf.Pow(inverseLocalT, 2) * localT * startControlPos
                //     + 3 * inverseLocalT * Mathf.Pow(localT, 2) * startControlPos
                //     + Mathf.Pow(localT, 3) * endPos;

                return Mathf.Pow(inverseLocalT, 2) * startPos
                    + 2 * Mathf.Pow(inverseLocalT, 1) * localT * startControlPos
                    + Mathf.Pow(localT, 2) * endPos;

        }

        public static Vector3 GetJoinPositionOfNode(List<RailNode> nodes, int i)
        {
            if(i >= nodes.Count - 1)
            {
                return nodes[nodes.Count - 1].Position;
            }

            var node = nodes[i];
            var nextNode = nodes[i + 1];

            // TODO: if percentage, clamp to 0 and 1
            return Vector3.Lerp(node.Position, nextNode.Position, node.Join);
        }

        public static Vector3 GetLeavePositionOfNode(List<RailNode> nodes, int i)
        {
            if(i >= nodes.Count - 1)
            {
                return nodes[nodes.Count - 1].Position;
            }

            var node = nodes[i];
            var nextNode = nodes[i + 1];

            // TODO: if percentage, clamp to 0 and 1
            return Vector3.Lerp(node.Position, nextNode.Position, node.Leave);
        }
    }
}
