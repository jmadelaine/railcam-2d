using UnityEngine;

namespace Railcam2D {
    [System.Serializable]
    public class Effect {
        public int NodeIndex = -1;
        [RangeAttribute(0f, 1f)]
        public float TargetPosition = 0.25f;
        [RangeAttribute(0f, 1f)]
        public float CameraPosition = 0.5f;

        // TODO: implement active
        public bool Active = true;
    }
}
