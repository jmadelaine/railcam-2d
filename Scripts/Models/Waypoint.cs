using UnityEngine;

namespace Railcam2D {
    [System.Serializable]
    public class Waypoint {
        public Vector2 Position;
        public FollowAxis FollowAxis;
        public Vector2 CurveControlPoint;
        public CurveType CurveType;
    }
}
