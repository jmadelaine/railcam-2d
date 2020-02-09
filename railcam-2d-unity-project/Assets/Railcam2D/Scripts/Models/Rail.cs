using System.Collections.Generic;
using UnityEngine;

namespace Railcam2D {
    public class Rail : MonoBehaviour {
        public bool Active = true;
        public List<Effect> Effects = new List<Effect>();
        public List<Waypoint> Waypoints = new List<Waypoint>();

        public void Activate() {
            Active = true;
        }

        public void Deactivate() {
            Active = false;
        }
    }
}
