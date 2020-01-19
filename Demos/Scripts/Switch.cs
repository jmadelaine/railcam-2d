using UnityEngine;
using UnityEngine.Events;

public class Switch : MonoBehaviour {
    public Transform Player;
    public bool IsActivated;
    public Vector2 Size;
    public UnityEvent Activate;
    public UnityEvent Deactivate;

    void Update() {
        if (Input.GetKeyDown(KeyCode.Space)
            && Player != null
            && Mathf.Abs(transform.position.x - Player.position.x) <= Size.x / 2
            && Mathf.Abs(transform.position.y - Player.position.y) <= Size.y / 2) {

            var rod = transform.Find("Lever");

            if (IsActivated) {
                IsActivated = false;
                if (rod != null) {
                    rod.transform.eulerAngles = new Vector3(0, 0, 30);
                }
                Deactivate.Invoke();
            } else {
                IsActivated = true;
                if (rod != null) {
                    rod.transform.eulerAngles = new Vector3(0, 0, -30);
                }
                Activate.Invoke();
            }
        }
    }
}
