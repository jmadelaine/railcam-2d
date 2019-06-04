using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Railcam2D
{
    public class DemoGUITarget : MonoBehaviour
    {
        private Vector3 Position;
        private float Radius = 0.5f;
        private Color Color = new Color(1f, 0.5f, 0f, 1f);
        private float LineWidth = 0.1f;
        private LineRenderer _line;

        void Awake()
        {
            _line = GetComponent<LineRenderer>();
            _line.startColor = Color;
            _line.endColor = Color;
            _line.startWidth = LineWidth;
            _line.endWidth = LineWidth;
            _line.useWorldSpace = true;
        }
        
        void LateUpdate()
        {
            Position = GetComponentInParent<Railcam2DCore>().IntendedPosition;
            Position = Position + new Vector3(0f, 0f, -0.01f);

            DemoGUI.DrawWireDisc(_line, Position, Radius);
        }
    }
}
