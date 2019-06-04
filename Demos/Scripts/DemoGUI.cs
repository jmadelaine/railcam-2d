using UnityEngine;
using UnityEngine.SceneManagement;

public class DemoGUI : MonoBehaviour
{
    private static bool _gizmosVisible = true;
    private static bool _orthographicCamera = false;
    private Vector2 _buttonSize = new Vector2(100f, 24f);
    private float _screenWidth;

    private void Awake()
    {
        _screenWidth = Screen.width;
        ShowGizmos(_gizmosVisible);
        SetCameraToOrthographic(_orthographicCamera);
    }

    private void OnGUI()
    {
        LevelSelectButton(0, new Vector2(10f, 10f), _buttonSize, "Basic Triggers");
        LevelSelectButton(1, new Vector2(10f, 39f), _buttonSize, "Rail FX");
        LevelSelectButton(2, new Vector2(10f, 68f), _buttonSize, "Multiple Rails");
        GizmosButton(new Vector2(_screenWidth - 145f, 10f), new Vector2(90f, 24f));
        OrthographicCameraButton(new Vector2(_screenWidth - 50f, 10f), new Vector2(40f, 24f));
    }

    private void ShowGizmos(bool toggle)
    {
        for (int i = 0; i < transform.childCount; i++)
            transform.GetChild(i).gameObject.SetActive(toggle);

        var debugText = GameObject.Find("DebugText");
        if(debugText != null)
        {
            for (int i = 0; i < debugText.transform.childCount; i++)
                debugText.transform.GetChild(i).gameObject.SetActive(toggle);
        }
    }

    public void LevelSelectButton(int index, Vector2 position, Vector2 size, string text)
    {
        var style = new GUIStyle(GUI.skin.button);

        if (SceneManager.GetActiveScene().buildIndex == index)
        {
            style.normal.textColor = Color.green;
            style.hover.textColor = Color.green;
        }

        if (GUI.Button(new Rect(position, size), text, style))
            if (SceneManager.GetActiveScene().buildIndex != index)
                SceneManager.LoadScene(index);
    }

    private void GizmosButton(Vector2 position, Vector2 size)
    {    
        string text = "";

        if(_gizmosVisible)
            text = "Gizmos: ON";
        else
            text = "Gizmos: OFF";

        if (GUI.Button(new Rect(position, size), text))
        {
            if (_gizmosVisible)
            {
                _gizmosVisible = false;
                ShowGizmos(_gizmosVisible);
            }
            else
            {
                _gizmosVisible = true;
                ShowGizmos(_gizmosVisible);
            }
        }
    }

    private void OrthographicCameraButton(Vector2 position, Vector2 size)
    {
        string text = "";

        if (_orthographicCamera)
            text = "2D";
        else
            text = "2.5D";

        if (GUI.Button(new Rect(position, size), text))
        {
            if (_orthographicCamera)
            {
                _orthographicCamera = false;
                SetCameraToOrthographic(_orthographicCamera);
            }
            else
            {
                _orthographicCamera = true;
                SetCameraToOrthographic(_orthographicCamera);
            }
        }
    }

    private void SetCameraToOrthographic(bool toggle)
    {
        var camera = FindObjectOfType<Camera>();
        camera.orthographic = toggle;
    }

    public static void DrawWireDisc(LineRenderer line, Vector3 position, float radius)
    {
        // vertex count proportional to circumference
        int vertexCount = (int)(radius * 2 * Mathf.PI);
        if (vertexCount < 32) vertexCount = 32;

        // vertex position
        float x, y;

        // starting angle
        float angle = 0f;

        // Vertex Array
        var vertices = new Vector3[vertexCount + 1];

        // calculate vertices and draw faces between them
        for (int i = 0; i < (vertices.Length); i++)
        {
            x = (Mathf.Sin(Mathf.Deg2Rad * angle) * radius) + position.x;
            y = (Mathf.Cos(Mathf.Deg2Rad * angle) * radius) + position.y;

            vertices[i] = new Vector3(x, y, position.z);

            angle += (360f / vertexCount);
        }

        line.positionCount = vertices.Length;
        line.SetPositions(vertices);

    }

    public static void DrawWireRectangle(LineRenderer line, Vector3 position, Vector2 size)
    {
        var v1 = position + new Vector3(-size.x * 0.5f, size.y * 0.5f, 0f);
        var v2 = position + (Vector3)size * 0.5f;
        var v3 = position + new Vector3(size.x * 0.5f, -size.y * 0.5f, 0f);
        var v4 = position - (Vector3)size * 0.5f;

        line.positionCount = 5;
        line.SetPositions(new Vector3[] { v1, v2, v3, v4, v1 });
    }
}
