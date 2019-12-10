using System.Collections.Generic;
using UnityEngine;

namespace Railcam2D
{
    [DisallowMultipleComponent]
    public class Rail : MonoBehaviour
    {
        public List<RailNode> Nodes = new List<RailNode>();

        private void Awake()
        {
            if (transform.parent == null)
            {
                Debug.LogError("The game object " + gameObject.name + " has no parent. Rail components require a parent object with a Railcam2DCore component.");
            }
            else if (GetComponentInParent<Railcam2DCore>() == null)
            {
                Debug.LogError("Railcam2DCore component not found on parent of game object " + gameObject.name + ". Rail components require a parent object with a Railcam2DCore component.");
            }
        }
    }
}
