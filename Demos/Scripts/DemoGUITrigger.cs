using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Railcam2D
{
    public class DemoGUITrigger : MonoBehaviour
    {
        public Trigger trigger;
        public Color Color;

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
            if(trigger.Shape == TriggerShape.Circle)
                DemoGUI.DrawWireDisc(_line, trigger.Position, trigger.Radius);
            else
                DemoGUI.DrawWireRectangle(_line, trigger.Position, trigger.Size);
        }
    }
}
