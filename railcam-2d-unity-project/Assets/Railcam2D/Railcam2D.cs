using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Railcam2D {
    ///<summary>A component that moves the camera using rails.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public class Railcam2D : MonoBehaviour {
        ///<summary>Determines whether or not Railcam 2D controls the camera.</summary>
        public bool Active = true;
        ///<summary>Offsets the camera position from its target position.</summary>
        public Vector2 Offset = Vector2.zero;
        ///<summary>Determines whether or not Railcam 2D uses rails to calculate camera position.</summary>
        public bool RailsConnected = true;
        ///<summary>Determines the degree of smoothing applied to camera movement.</summary>
        public Vector2 Smooth = new Vector2(0.25f, 0.25f);
        ///<summary>A list of CameraTargets used to calculate the camera's target position.</summary>
        public List<CameraTarget> Targets = new List<CameraTarget>();
        ///<summary>Determines the Unity update method in which to move the camera.</summary>
        public UpdateMethod UpdateMethod;

        ///<summary>The position the camera is moving toward.</summary>
        public Vector2 TargetPosition { get; private set; } = Vector2.zero;

        private Rail[] _rails;

        private void Awake() {
            FindRails();

            if (Active) {
                if (RailsConnected) {
                    // Do not smooth on first position update 
                    var smooth = Smooth;
                    Smooth = Vector2.zero;
                    UpdatePosition(0);
                    Smooth = smooth;
                } else {
                    UpdateTargetPosition();
                    transform.position = new Vector3(TargetPosition.x, TargetPosition.y, transform.position.z);
                }
            }
        }

        private void FixedUpdate() {
            if (UpdateMethod == UpdateMethod.FixedUpdate && Active) {
                UpdatePosition(Time.fixedDeltaTime);
            }
        }

        private void LateUpdate() {
            if (UpdateMethod == UpdateMethod.LateUpdate && Active) {
                UpdatePosition(Time.deltaTime);
            }
        }

        ///<summary>Sets Active to true.</summary>
        public void Activate() {
            Active = true;
        }

        ///<summary>Adds a new target to the list of CameraTargets.</summary>
        public void AddTarget(Transform transform) {
            AddTarget(transform, 1, 1);
        }

        ///<summary>Adds a new target to the list of CameraTargets.</summary>
        public void AddTarget(Transform transform, float influenceX, float influenceY) {
            if (transform == null) {
                Debug.LogError("The Transform was null. A Camera Target requires a Transform component");
                return;
            }

            Targets.Add(new CameraTarget() {
                Transform = transform,
                    InfluenceX = Mathf.Clamp(influenceX, 0, 1),
                    InfluenceY = Mathf.Clamp(influenceY, 0, 1)
            });
        }

        ///<summary>Removes all targets from the list of CameraTargets.</summary>
        public void ClearTargets() {
            Targets.Clear();
        }

        ///<summary>Sets RailsConnected to true.</summary>
        public void ConnectRails() {
            RailsConnected = true;
        }

        ///<summary>Sets Active to false.</summary>
        public void Deactivate() {
            Active = false;
        }

        ///<summary>Sets RailsConnected to false.</summary>
        public void DisconnectRails() {
            RailsConnected = false;
        }

        ///<summary>Updates Railcam 2D's rail cache. This should be called after adding a rail to the scene during runtime.</summary>
        public void FindRails() {
            _rails = Object.FindObjectsOfType<Rail>();
        }

        ///<summary>Removes the specified target from the list of CameraTargets.</summary>
        public void RemoveTarget(Transform transform) {
            if (transform == null) {
                return;
            }

            var target = Targets.FirstOrDefault(t => t.Transform == transform);

            if (target == null) {
                return;
            }

            Targets.Remove(target);
        }

        ///<summary>Calculates a new target position and moves the Railcam 2D game object toward it.</summary>
        public void UpdatePosition(float deltaTime) {
            if (!Active || Targets == null || Targets.Count < 1) {
                return;
            }

            UpdateTargetPosition();

            var newPos = RailsConnected
                ? RailUtilities.GetCameraPosition(TargetPosition, _rails)
                : TargetPosition;

            if (Offset.x != 0) {
                newPos.x += Offset.x;
            }

            if (Offset.y != 0) {
                newPos.y += Offset.y;
            }

            if (Smooth.x > 0 || Smooth.y > 0) {
                var displacementFromIntendedPos = newPos - (Vector2)transform.position;
                if (Smooth.x != 0) {
                    newPos.x -= ExponentialDecay(displacementFromIntendedPos.x, deltaTime, 1 / Mathf.Abs(Smooth.x));
                }

                if (Smooth.y != 0) {
                    newPos.y -= ExponentialDecay(displacementFromIntendedPos.y, deltaTime, 1 / Mathf.Abs(Smooth.y));
                }
            }

            transform.position = new Vector3(newPos.x, newPos.y, transform.position.z);
        }

        ///<summary>Calculates a new target position.</summary>
        public void UpdateTargetPosition() {
            if (Targets == null || Targets.Count < 1) {
                TargetPosition = transform.position;
            }

            if (Targets.Count == 1 && Targets[0] != null && Targets[0].Transform != null) {
                TargetPosition = Targets[0].Position;
                return;
            }

            var targetX = 0f;
            var targetY = 0f;
            var totalInfluenceX = 0f;
            var totalInfluenceY = 0f;
            var targetsForXCount = 0;
            var targetsForYCount = 0;

            for (int i = 0; i < Targets.Count; ++i) {
                var target = Targets[i];

                if (target == null || target.Transform == null) {
                    Targets.RemoveAt(i);
                    continue;
                }

                if (target.InfluenceX > 0) {
                    targetX += target.Position.x * target.InfluenceX;
                    totalInfluenceX += target.InfluenceX;
                    ++targetsForXCount;
                }

                if (target.InfluenceY > 0) {
                    targetY += target.Position.y * target.InfluenceY;
                    totalInfluenceY += target.InfluenceY;
                    ++targetsForYCount;
                }
            }

            if (targetsForXCount == 1) {
                totalInfluenceX = Mathf.Max(totalInfluenceX, 1);
                totalInfluenceY = Mathf.Max(totalInfluenceY, 1);
            }

            if (totalInfluenceX > 0) {
                targetX /= totalInfluenceX;
            }

            if (totalInfluenceY > 0) {
                targetY /= totalInfluenceY;
            }

            TargetPosition = new Vector2(targetX, targetY);
        }

        private static float ExponentialDecay(float value, float time, float rate) {
            return value * Mathf.Exp(-time * rate);
        }
    }
}
