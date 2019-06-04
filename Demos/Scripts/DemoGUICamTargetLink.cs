using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Railcam2D
{
    public class DemoGUICamTargetLink : MonoBehaviour
    {
        private Vector3 TargetPosition;
        private Vector3 CamPos;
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
            CamPos = new Vector3(transform.position.x, transform.position.y, -0.01f);

            TargetPosition = GetComponentInParent<Railcam2DCore>().IntendedPosition;
            TargetPosition = TargetPosition + new Vector3(0f, 0f, -0.01f);

            _line.positionCount = 2;
            _line.SetPositions(new Vector3[]
            {
                TargetPosition,
                CamPos
            });
        }
    }
}
