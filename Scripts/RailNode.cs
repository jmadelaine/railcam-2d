using UnityEngine;

namespace Railcam2D
{
    [System.Serializable]
    public class RailNode
    {
        /// <summary>The position of the RailNode in the Scene.</summary>
        public Vector3 Position;
        public TrackingAxis TrackingAxis;
        public Vector3[] ControlPoints;
        public CurveType CurveType
        {
            get
            {
                return (CurveType)Mathf.Clamp(ControlPoints.Length, 0, 2); 
            }
        }
    }
}
