using System.Collections.Generic;
using UnityEngine;

namespace Railcam2D {
    public class Rail : MonoBehaviour {
        public bool Active = true;
        public List<Waypoint> Waypoints = new List<Waypoint>();
        public List<Effect> Effects = new List<Effect>();

        public void Activate() {
            Active = true;
        }

        public void Deactivate() {
            Active = false;
        }
    }
}
