using UnityEditor;
using UnityEngine;

namespace Railcam2D {
    [CustomEditor(typeof(EmptyCameraComponent))]
    public class MoveSceneViewWithCamera : Editor {

        private Transform _cameraTransform;
        private bool _isEnabled = true;

        public void OnEnable() {
            Debug.Log("enabling");
            var cam = (EmptyCameraComponent)target;
            Debug.Log(cam);
            if (cam != null) {
                _cameraTransform = cam.transform;
            }

            if (_cameraTransform == null) {
                return;
            }

            if (_isEnabled && SceneView.lastActiveSceneView != null) {
                var camera = _cameraTransform.GetComponentInChildren<Camera>();

                if (camera != null) {
                    // if (camera.orthographic) {
                    //     SceneView.lastActiveSceneView.size = 32f;
                    // } else {
                    //     SceneView.lastActiveSceneView.size = 12f;
                    // }
                }
            }
        }

        public void OnSceneGUI() {
            if (_cameraTransform == null) {
                return;
            }

            if (_isEnabled) {
                SceneView.lastActiveSceneView.pivot = _cameraTransform.position;
                SceneView.lastActiveSceneView.rotation = _cameraTransform.rotation;
            }
        }

        public override void OnInspectorGUI() {
            if (_cameraTransform == null) {
                return;
            }
            Debug.Log(SceneView.lastActiveSceneView.size);

            var newIsEnabled = EditorGUILayout.Toggle(new GUIContent("Enabled", ""), _isEnabled);
            if (_isEnabled != newIsEnabled) {
                _isEnabled = newIsEnabled;
            }
        }
    }
}
