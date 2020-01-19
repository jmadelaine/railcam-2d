using Railcam2D;
using UnityEngine;

public class RailActivator : MonoBehaviour {
    public void Activate() {
        var rail = this.GetComponent<Rail>();

        if (rail != null) {
            rail.Active = true;
        }
    }

    public void Deactivate() {
        var rail = this.GetComponent<Rail>();

        if (rail != null) {
            rail.Active = false;
        }
    }
}
