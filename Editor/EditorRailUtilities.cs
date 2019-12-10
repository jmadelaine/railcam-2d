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

            var lineTex = new Texture2D(1, 3);
            lineTex.SetPixels(new Color[] { new Color(1, 1, 1, 0), new Color(0.75f, 0.75f, 0.75f, 1), new Color(1, 1, 1, 1)}, 0);

			for(var i = 0; i < nodes.Count - 1; ++i)
			{
                var node = nodes[i];
                var nextNode = nodes[i + 1];
                var controlPoints = node.ControlPoints;

                if(controlPoints.Length < 1)
                {
                    Handles.DrawAAPolyLine(lineTex, width, node.Position, nextNode.Position);
                }
                else if(controlPoints.Length == 1)
                {
                    Handles.DrawBezier(node.Position, nextNode.Position, controlPoints[0], controlPoints[0], Handles.color, lineTex, width);
                }
                else
                {
                    Handles.DrawBezier(node.Position, nextNode.Position, controlPoints[0], controlPoints[1], Handles.color, lineTex, width);
                }
			}
        }
    }
}