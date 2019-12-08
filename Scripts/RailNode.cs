using UnityEngine;

namespace Railcam2D
{
    [System.Serializable]
    public class RailNode
    {
        /// <summary>The position of the RailNode in the Scene.</summary>
        public Vector3 Position;
        public TrackingAxis TrackingAxis;
        [Range(0f, 0.5f)]
        public float Join;
        public UnitOfMeasurement JoinUnit;
        [Range(0f, 0.5f)]
        public float Leave;
        public UnitOfMeasurement LeaveUnit;
    }
}
