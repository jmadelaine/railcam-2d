using System.Collections.Generic;
using UnityEngine;

namespace Railcam2D {
    [DisallowMultipleComponent]
    public class Rail : MonoBehaviour {
        public List<RailNode> Nodes = new List<RailNode> ();
        public List<Effect> Effects = new List<Effect> ();

        private void Awake () {
            if (Object.FindObjectsOfType<Railcam2DCore> ().Length < 1) {
                Debug.LogError ("Railcam2DCore component not found in scene. Railcam2D Rail components require a Railcam2DCore component to be present.");
            }
        }
    }
}