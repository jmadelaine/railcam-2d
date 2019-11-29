using UnityEngine;

namespace Railcam2D
{
    [System.Serializable]
    public class RailNode
    {
        /// <summary>The position of the RailNode in the Scene.</summary>
        public Vector3 Position;
        public TrackingAxis TrackingAxis;
        public float Join;
        public UnitOfMeasurement JoinUnit;
        public float Leave;
        public UnitOfMeasurement LeaveUnit;
    }
}
