using UnityEngine;
using UnityEngine.Events;

public class DoorControl : MonoBehaviour {
    public Transform Player;
    public Door Door;
    public bool IsActivated;
    public Vector2 Size;
    public UnityEvent Open;
    public UnityEvent Close;

    void Update() {
        if (Input.GetKeyDown(KeyCode.Return)
            && Player != null
            && Mathf.Abs(transform.position.x - Player.position.x) <= Size.x / 2
            && Mathf.Abs(transform.position.y - Player.position.y) <= Size.y / 2) {

            var rod = transform.Find("Lever");

            if (IsActivated) {
                IsActivated = false;
                if (rod != null) {
                    rod.transform.eulerAngles = new Vector3(0, 0, 30);
                }
                Close.Invoke();
            } else {
                IsActivated = true;
                if (rod != null) {
                    rod.transform.eulerAngles = new Vector3(0, 0, -30);
                }
                Open.Invoke();
            }
        }
    }
}
