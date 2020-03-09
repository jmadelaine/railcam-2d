using Railcam2D;
using UnityEngine;

public class CustomCamera : MonoBehaviour
{

    // Target object's Transform
    public Transform Target;

    // Cache scene rails
    private Rail[] _rails;

    private void Awake()
    {
        // Initialize scene rails cache
        _rails = Object.FindObjectsOfType<Rail>();
    }

    void LateUpdate()
    {

        // Pre position calculations happen here

        // Calculate new position using rails
        var newPosition = RailUtilities.GetCameraPosition(Target.position, _rails);

        // Post position calculations happen here, e.g. smoothing

        // Set camera position
        transform.position = new Vector3(newPosition.x, newPosition.y, transform.position.z);
    }

    // Optional method to refresh rail cache
    public void FindRails()
    {
        _rails = Object.FindObjectsOfType<Rail>();
    }
}
