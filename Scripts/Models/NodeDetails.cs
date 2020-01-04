using UnityEngine;

namespace Railcam2D {
    public class NodeDetails {
        public Node Node { get; set; }
        public Vector2 ClosestPoint { get; set; }
        public float Interpolation { get; set; }
        public float SqDistance { get; set; }
        public float SqDistanceOnFollowAxis { get; set; }
    }
}
