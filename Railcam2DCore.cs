using System.Collections.Generic;
using UnityEngine;

namespace Railcam2D {
    [DisallowMultipleComponent]
    [RequireComponent (typeof (Camera))]
    public class Railcam2DCore : MonoBehaviour {
        /// <summary>Determines whether or not Railcam 2D Core controls camera movement.</summary>
        public bool Active = true;

        /// <summary>The Update method used to move the camera.</summary>
        public UpdateMethod UpdateMethod;

        /// <summary>Determines whether or not the camera starts on a rail.</summary>
        public Rail StartOnRail;

        /// <summary>The target the camera follows.</summary>
        public List<CameraTarget> Targets = new List<CameraTarget> ();

        /// <summary>Offsets camera position along the x-axis.</summary>
        public float OffsetX;

        /// <summary>Offsets camera position along the y-axis.</summary>
        public float OffsetY;

        /// <summary>Smooths camera movement along the x-axis.</summary>
        public float SmoothX = 1.5f;

        /// <summary>Smooths camera movement along the y-axis.</summary>
        public float SmoothY = 1.5f;

        /// <summary>The Camera moved by Railcam 2D Core.</summary>
        public Camera Camera { get { return _camera; } }
        private Camera _camera;

        /// <summary>The list of Rail components used by Railcam 2D Core.</summary>
        public List<Rail> Rails { get { return _rails; } }
        private List<Rail> _rails;

        /// <summary>The list of Trigger components used by Railcam 2D Core.</summary>
        public List<Trigger> Triggers { get { return _triggers; } }
        private List<Trigger> _triggers;

        /// <summary>The camera's half screen width in world units.</summary>
        public Vector2 ScreenSizeInWorldUnits { get { return _screenSizeInWorldUnits; } }
        private Vector2 _screenSizeInWorldUnits;

        /// <summary>The position the camera moves towards, without applying offset.</summary>
        public Vector3 IntendedPositionWithoutOffset { get { return _intendedPositionWithoutOffset; } }
        private Vector3 _intendedPositionWithoutOffset;

        /// <summary>The position the camera moves towards, with offset applied.</summary>
        public Vector3 IntendedPosition { get { return _intendedPosition; } }
        private Vector3 _intendedPosition;

        /// <summary>Returns true if the camera is on a rail.</summary>
        public bool OnRail { get { return (_currentRail != null); } }

        /// <summary>The Rail component the camera is currently on.</summary>
        public Rail CurrentRail {
            get { return _currentRail; }
            set {
                for (int i = 0; i < _rails.Count; i++) {
                    if (_rails[i] == value) {
                        _currentRail = value;
                        return;
                    }
                }
                UnityEngine.Debug.LogError ("The Rail you are trying to set is not a child of the Railcam2DCore game object");
            }
        }
        private Rail _currentRail;

        /// <summary>The Trigger component the camera is currently within.</summary>
        public Trigger CurrentTrigger { get { return _currentTrigger; } }
        private Trigger _currentTrigger;

        private float _cameraPositionZ;

        private float _cameraAspect;

        private float _cameraFieldOfView;

        private bool _staticPosition;

        private Vector3 _smoothedPosition;

        private Vector3 _boundPosition;

        // allows SmoothX and SmoothY values to resemble seconds
        private const float _smoothingConstant = 0.2f;

        private void Awake () {
            // Set camera
            if (_camera == null) {
                _camera = GetComponent<Camera> ();
                if (_camera == null)
                    _camera = gameObject.AddComponent<Camera> ();
            }

            SetRails ();

            SetTriggers ();

            if (StartOnRail != null)
                CurrentRail = StartOnRail;

            // Set camera values to detect changes in screen size
            _cameraPositionZ = transform.position.z;
            _cameraAspect = _camera.aspect;
            _cameraFieldOfView = _camera.fieldOfView;

            _intendedPositionWithoutOffset = transform.position;
            _intendedPosition = transform.position;
            _smoothedPosition = transform.position;
        }

        private void FixedUpdate () {
            if (UpdateMethod == UpdateMethod.FixedUpdate && Active) {
                UpdatePosition (Time.fixedDeltaTime);
            }
        }

        private void LateUpdate () {
            if (UpdateMethod == UpdateMethod.LateUpdate && Active) {
                UpdatePosition (Time.deltaTime);
            }
        }

        /// <summary>The primary method that moves the camera. This method is called by the selected Update Method.</summary>
        private void UpdatePosition (float deltaTime) {
            if (Targets.Count < 1) {
                return;
            }

            var targetPosition = GetTargetsPosition ();

            var newPos = _currentRail == null ?
                targetPosition :
                RailUtilities.GetCameraPosition (_currentRail, transform.position, targetPosition);

            var zPos = _currentRail == null ? transform.position.z : _currentRail.gameObject.transform.position.z;

            if (OffsetX != 0) {
                newPos.x += OffsetX;
            }

            if (OffsetY != 0) {
                newPos.y += OffsetY;
            }

            var distanceToIntendedPos = newPos - (Vector2) transform.position;

            if (SmoothX > 0) {
                newPos.x -= Utilities.ExponentialDecay (distanceToIntendedPos.x, deltaTime, 1f / (SmoothX * _smoothingConstant));
            }

            if (SmoothY > 0) {
                newPos.y -= Utilities.ExponentialDecay (distanceToIntendedPos.y, deltaTime, 1f / (SmoothY * _smoothingConstant));
            }

            SetPosition (new Vector3 (newPos.x, newPos.y, transform.position.z));
        }

        public Vector2 GetTargetsPosition () {
            if (Targets.Count < 1) {
                return transform.position;
            }

            var targetX = 0f;
            var targetY = 0f;
            var totalInfluenceX = 0f;
            var totalInfluenceY = 0f;
            var relevantTargetsForX = 0;
            var relevantTargetsForY = 0;

            for (int i = 0; i < Targets.Count; ++i) {
                var target = Targets[i];

                if (target == null || target.Transform == null) {
                    Targets.RemoveAt (i);
                    continue;
                }

                if (target.InfluenceX > 0) {
                    targetX += target.Position.x * target.InfluenceX;
                    totalInfluenceX += target.InfluenceX;
                    ++relevantTargetsForX;
                }

                if (target.InfluenceY > 0) {
                    targetY += target.Position.y * target.InfluenceY;
                    totalInfluenceY += target.InfluenceY;
                    ++relevantTargetsForY;
                }
            }

            if (relevantTargetsForX == 1) {
                totalInfluenceX = Mathf.Max (totalInfluenceX, 1);
                totalInfluenceY = Mathf.Max (totalInfluenceY, 1);
            }

            if (totalInfluenceX > 0) {
                targetX /= totalInfluenceX;
            }

            if (totalInfluenceY > 0) {
                targetY /= totalInfluenceY;
            }

            return new Vector2 (targetX, targetY);
        }

        /// <summary>Sets a list of all Rail components attached to this object's children with a node count higher than 1.</summary>
        private void SetRails () {
            _rails = Utilities.GetRailsFromChildren (gameObject, false);
        }

        /// <summary>Sets a list of all Trigger components attached to this object's children except for Generic Triggers.</summary>
        private void SetTriggers () {
            _triggers = Utilities.GetTriggersFromChildren (gameObject, false);
        }

        private void SetPosition (Vector3 position) {
            transform.position = new Vector3 (position.x, position.y, transform.position.z);
        }

#if UNITY_EDITOR

        private void OnDrawGizmosSelected () {
            if (Targets.Count < 1) {
                return;
            }

            var camera = GetComponent<Camera> ();
            var gizmoZPos = transform.position.z + Mathf.Abs (transform.position.z) * transform.forward.z;

            // Current camera position
            var screenSizeY = Utilities.GetScreenSizeInWorldUnits (camera, Mathf.Abs (transform.position.z)).y;
            var cameraPos = new Vector3 (transform.position.x, transform.position.y, gizmoZPos);
            Utilities.GizmosDrawWireDisc (cameraPos, screenSizeY * 0.02f);
            Utilities.GizmosDrawWireDisc (cameraPos, screenSizeY * 0.015f);
            Gizmos.DrawRay (cameraPos - new Vector3 (screenSizeY * 0.02f, 0f, 0f), new Vector2 (screenSizeY * 0.04f, 0f));
            Gizmos.DrawRay (cameraPos - new Vector3 (0f, screenSizeY * 0.02f, 0f), new Vector2 (0f, screenSizeY * 0.04f));

            // Intended Position
            var intendedPos = new Vector3 (_intendedPosition.x, _intendedPosition.y, gizmoZPos);
            Utilities.GizmosDrawWireDisc (intendedPos, screenSizeY * 0.01f);
            Gizmos.DrawRay (intendedPos - new Vector3 (screenSizeY * 0.01f, 0f, 0f), new Vector2 (screenSizeY * 0.02f, 0f));
            Gizmos.DrawRay (intendedPos - new Vector3 (0f, screenSizeY * 0.01f, 0f), new Vector2 (0f, screenSizeY * 0.02f));
            Gizmos.DrawLine (cameraPos, intendedPos);

            // Offset
            if (OffsetX > 0f || OffsetY > 0f) {
                var intendedPosWithoutOffset = new Vector3 (_intendedPositionWithoutOffset.x, _intendedPositionWithoutOffset.y, gizmoZPos);
                Gizmos.DrawWireSphere (intendedPosWithoutOffset, screenSizeY * 0.0125f);
                Gizmos.DrawLine (intendedPosWithoutOffset, intendedPos);
            }
        }

#endif

    }
}