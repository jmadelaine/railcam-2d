using UnityEngine;

namespace Railcam2D {
    [System.Serializable]
    public class Effect {
        public bool Active = true;
        [RangeAttribute(0f, 1f)]
        public float CameraInterpolation = 0.5f;
        [RangeAttribute(0f, 1f)]
        public float TargetInterpolation = 0.25f;
        public int WaypointIndex = -1;
    }
}
