using System;
using UnityEngine;

namespace Railcam2D {
    [Serializable]
    public class CameraTarget {

        [RangeAttribute(0f, 1f)]
        public float InfluenceX = 1;

        [RangeAttribute(0f, 1f)]
        public float InfluenceY = 1;

        public Transform Transform = null;

        public Vector3 Position {
            get {
                return Transform == null ? Vector3.zero : Transform.position;
            }
        }
    }
}
