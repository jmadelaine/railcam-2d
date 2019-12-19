using System;
using UnityEngine;

namespace Railcam2D {
    [Serializable]
    public class CameraTarget {
        public Transform Transform;
        public Vector3 Position {
            get {
                return Transform == null ? Vector3.zero : Transform.position;
            }
        }

        [RangeAttribute(0f, 1f)]
        public float InfluenceX = 1f;

        [RangeAttribute(0f, 1f)]
        public float InfluenceY = 1f;
    }
}
