using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using System.Text.RegularExpressions;

namespace Railcam2D
{
    public static class EditorRailUtilities
    {
        public static Regex RailNameRegex = new Regex(@"^Rail [\d]+$");

        public static void RenderRailPath(Rail rail)
        {
            var nodes = rail.Nodes;
            if(nodes.Count < 2)
            {
                return;
            }

            var width = 8f;

			for(var i = 0; i < nodes.Count - 1; ++i)
			{
                var node = nodes[i];
                var nextNode = nodes[i + 1];
                var controlPoints = node.ControlPoints;

                if(controlPoints.Length < 1)
                {
                    Handles.DrawAAPolyLine(width, node.Position, nextNode.Position);
                }
                else if(controlPoints.Length == 1)
                {
                    Handles.DrawBezier(node.Position, nextNode.Position, controlPoints[0], controlPoints[0], Handles.color, null, width);
                }
                else
                {
                    Handles.DrawBezier(node.Position, nextNode.Position, controlPoints[0], controlPoints[1], Handles.color, null, width);
                }
			}
        }
    }
}