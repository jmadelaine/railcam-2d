using UnityEngine;
using Railcam2D;

public class SmoothRailTransition : MonoBehaviour
{
    private Rail[] _rails;
    public Transform Target;
    public Vector2 SmoothingOnRail = new Vector2(0.25f, 0.25f);
    public Vector2 SmoothingBetweenRails = new Vector2(2.5f, 2.5f);
    public float MaxSquareDistanceFromRail = 50f;

    private void Awake()
    {
        _rails = Object.FindObjectsOfType<Rail>();
    }

    private void LateUpdate()
    {
        (var currentRail, var newPosition) = RailUtilities.GetRailAndCameraPosition(Target.position, _rails);
        var sqrDistanceAwayFromRail = RailUtilities.GetDisplacementToRail(transform.position, currentRail).sqrMagnitude;

        var isBetweenRails = sqrDistanceAwayFromRail > MaxSquareDistanceFromRail;
        var smoothing = Vector2.Lerp(
            SmoothingBetweenRails,
            SmoothingOnRail,
            1 - Mathf.Min(sqrDistanceAwayFromRail, MaxSquareDistanceFromRail) / MaxSquareDistanceFromRail
        );

        var smoothedPosition = RailUtilities.Smooth(transform.position, newPosition, smoothing, Time.deltaTime);

        transform.position = new Vector3(
            smoothedPosition.x,
            smoothedPosition.y,
            transform.position.z);
    }
}