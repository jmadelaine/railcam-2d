using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Railcam2D
{
    public class DemoGUICamera : MonoBehaviour
    {
        private Vector3 Position = new Vector3(0f, 0f, 11.24f);
        private float Radius = 0.75f;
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
        }

        void LateUpdate()
        {
            DemoGUI.DrawWireDisc(_line, Position, Radius);
        }
    }
}