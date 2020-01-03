using UnityEngine;

public class ExistingCamera : MonoBehaviour {

    // TODO: delete this file!!!
    public Transform Target;
    public bool IsOnRail;
    public Railcam2D.Rail Rail;

    // If someone wants to use the rails but keep their current camera component, they can just do something like below:
    // Also, to edit rails, they just add the RailManager component from Scripts folder.

    private void LateUpdate() {
        if (Target != null) {
            if (IsOnRail && Rail != null) {
                var railcam2dPosition = Railcam2D.RailUtilities.GetCameraPosition(Rail, Target.position);
                transform.position = new Vector3(railcam2dPosition.x, railcam2dPosition.y, transform.position.z);
            } else {
                transform.position = new Vector3(Target.position.x, Target.position.y, transform.position.z);
            }
        }
    }
}
