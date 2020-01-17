using UnityEngine;

public class PlayerMovement : MonoBehaviour {
    public float WalkVelocity = 16;
    public float JumpVelocity = 32;
    public float Gravity = 112;
    public float Acceleration = 64;

    private CharacterController _controller;
    private Vector3 _currentVelocity = Vector3.zero;
    private Vector3 _previousVelocity = Vector3.zero;

    private void Awake() {
        _controller = GetComponent<CharacterController>();
    }

    private void Update() {
        _currentVelocity = _previousVelocity;

        _currentVelocity.x = GetHorizontalVelocity(_currentVelocity.x, GetHorizontalIntendedDirection());
        _currentVelocity.y = GetVerticalVelocity(_currentVelocity.y, GetVerticalIntendedDirection());

        _previousVelocity = _currentVelocity;

        var directionH = Input.GetAxis("Horizontal");
        if (directionH < 0) {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(transform.rotation.x, 270, transform.rotation.z), 0.2f);
        } else if (directionH > 0) {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(transform.rotation.x, 90, transform.rotation.z), 0.2f);
        }

        _controller.Move(_currentVelocity * Time.deltaTime);
    }

    private int GetHorizontalIntendedDirection() {
        var direction = 0;

        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) {
            direction += 1;
        }

        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
            direction -= 1;

        return direction;
    }

    private int GetVerticalIntendedDirection() {
        var direction = 0;

        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.Space))
            direction = 1;

        return direction;
    }

    private float GetHorizontalVelocity(float currentVelocityX, int directionX) {
        var maxVelocity = WalkVelocity * directionX;

        if (_controller.collisionFlags == CollisionFlags.Sides) {
            currentVelocityX = 0;
        }

        if (directionX == 0 && _controller.collisionFlags != CollisionFlags.Below) {
            return currentVelocityX;
        }

        // If no acceleration or maxVelocity is reached
        if (Acceleration == 0 || (currentVelocityX == maxVelocity))
            return currentVelocityX;

        var accelerationWithDirection =
            (maxVelocity < 0 || (currentVelocityX > 0 && maxVelocity == 0))
            ? -Acceleration
            : Acceleration;

        currentVelocityX += accelerationWithDirection * Time.deltaTime;

        // If cross from negative to positive velocity or vice versa when direction == 0
        if ((directionX == 0)
            && ((accelerationWithDirection < 0 && currentVelocityX < 0)
                || (accelerationWithDirection > 0 && currentVelocityX > 0))) {
            return 0;
        }

        // If overshoot negative maxVelocity
        if (maxVelocity < 0) {
            if (currentVelocityX <= maxVelocity)
                return maxVelocity;
        }

        // If overshoot positive maxVelocity
        if (maxVelocity > 0) {
            if (currentVelocityX >= maxVelocity)
                return maxVelocity;
        }

        return Mathf.Min(WalkVelocity, Mathf.Max(-WalkVelocity, currentVelocityX));
    }

    private float GetVerticalVelocity(float currentVelocityY, int directionY) {
        // Resets velocity when on a surface
        // Set as negative to prevent bumping when moving down slopes
        if (_controller.collisionFlags == CollisionFlags.Below
            || _controller.collisionFlags == CollisionFlags.Above)
            currentVelocityY = -4;

        // Apply gravity
        currentVelocityY -= Gravity * Time.deltaTime;

        // Apply jump
        if (directionY > 0)
            currentVelocityY = JumpVelocity;

        return currentVelocityY;
    }
}
