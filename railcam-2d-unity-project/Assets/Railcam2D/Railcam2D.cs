using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Railcam2D {
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public class Railcam2D : MonoBehaviour {
        public bool Active = true;
        public UpdateMethod UpdateMethod;
        public bool UseRails = true;
        public List<CameraTarget> Targets = new List<CameraTarget>();
        public Vector2 Offset;
        public Vector2 Smooth = new Vector2(0.25f, 0.25f);

        public Camera Camera { get; private set; }
        public Vector2 TargetPosition { get; private set; }

        private void Awake() {
            if (Camera == null) {
                Camera = GetComponent<Camera>();
                if (Camera == null) {
                    Camera = gameObject.AddComponent<Camera>();
                }
            }

            if (Active) {
                UpdateTargetPosition();
                transform.position = new Vector3(TargetPosition.x, TargetPosition.y, transform.position.z);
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

        public void Activate() {
            Active = true;
        }

        public void Deactivate() {
            Active = false;
        }

        public void ConnectRails() {
            UseRails = true;
        }

        public void DisconnectRails() {
            UseRails = false;
        }

        public void AddTarget(Transform transform) {
            AddTarget(transform, 1, 1);
        }

        public void AddTarget(Transform transform, float influenceX = 1, float influenceY = 1) {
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

        public void ClearTargets() {
            Targets.Clear();
        }

        public void UpdatePosition(float deltaTime) {
            if (!Active || Targets == null || Targets.Count < 1) {
                return;
            }

            UpdateTargetPosition();

            var newPos = UseRails
                ? RailUtilities.GetCameraPosition(TargetPosition)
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

        public void UpdateTargetPosition() {
            if (Targets == null || Targets.Count < 1) {
                TargetPosition = transform.position;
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

#if UNITY_EDITOR

        private void OnDrawGizmosSelected() {
            if (Targets.Count < 1) {
                return;
            }

            // var camera = GetComponent<Camera> ();
            // var gizmoZPos = transform.position.z + Mathf.Abs (transform.position.z) * transform.forward.z;

            // Current camera position
            // var screenSizeY = Utilities.GetScreenSizeInWorldUnits (camera, Mathf.Abs (transform.position.z)).y;
            // var cameraPos = new Vector3 (transform.position.x, transform.position.y, gizmoZPos);
            // Utilities.GizmosDrawWireDisc (cameraPos, screenSizeY * 0.02f);
            // Utilities.GizmosDrawWireDisc (cameraPos, screenSizeY * 0.015f);
            // Gizmos.DrawRay (cameraPos - new Vector3 (screenSizeY * 0.02f, 0f, 0f), new Vector2 (screenSizeY * 0.04f, 0f));
            // Gizmos.DrawRay (cameraPos - new Vector3 (0f, screenSizeY * 0.02f, 0f), new Vector2 (0f, screenSizeY * 0.04f));

            // // Intended Position
            // var intendedPos = new Vector3 (_intendedPosition.x, _intendedPosition.y, gizmoZPos);
            // Utilities.GizmosDrawWireDisc (intendedPos, screenSizeY * 0.01f);
            // Gizmos.DrawRay (intendedPos - new Vector3 (screenSizeY * 0.01f, 0f, 0f), new Vector2 (screenSizeY * 0.02f, 0f));
            // Gizmos.DrawRay (intendedPos - new Vector3 (0f, screenSizeY * 0.01f, 0f), new Vector2 (0f, screenSizeY * 0.02f));
            // Gizmos.DrawLine (cameraPos, intendedPos);

            // // Offset
            // if (OffsetX > 0f || OffsetY > 0f) {
            //     var intendedPosWithoutOffset = new Vector3 (_intendedPositionWithoutOffset.x, _intendedPositionWithoutOffset.y, gizmoZPos);
            //     Gizmos.DrawWireSphere (intendedPosWithoutOffset, screenSizeY * 0.0125f);
            //     Gizmos.DrawLine (intendedPosWithoutOffset, intendedPos);
            // }
        }

#endif

    }
}
