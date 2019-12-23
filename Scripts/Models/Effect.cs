using UnityEngine;

namespace Railcam2D {
    [System.Serializable]
    public class Effect {
        public int NodeIndex = -1;
        [RangeAttribute(0f, 1f)]
        // TODO: rename from position to lerp or interpolation, or something that doesn't sound like a vector
        public float TargetPosition = 0.25f;
        [RangeAttribute(0f, 1f)]
        // TODO: rename from position to lerp or interpolation, or something that doesn't sound like a vector
        public float CameraPosition = 0.5f;

        // TODO: implement active
        public bool Active = true;
    }
}
