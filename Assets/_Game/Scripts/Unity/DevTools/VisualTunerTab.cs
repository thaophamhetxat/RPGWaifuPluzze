#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>DevTools tab: tune Camera.main (position Y/Z, rotation X, FOV) in the current scene. Copy Config exports the values as JSON for pasting back into a prompt/code.</summary>
    public class VisualTunerTab
    {
        private Camera mainCamera;
        private Vector3 initialPosition;
        private Vector3 initialRotation;
        private float initialFov;
        private string copiedMessage = string.Empty;
        private float copiedMessageTime;

        public string TargetName => mainCamera != null ? mainCamera.name : null;

        public void Refresh()
        {
            Camera newCamera = Camera.main;
            if (newCamera != mainCamera)
            {
                mainCamera = newCamera;
                if (mainCamera != null)
                {
                    initialPosition = mainCamera.transform.localPosition;
                    initialRotation = mainCamera.transform.localEulerAngles;
                    initialFov = mainCamera.fieldOfView;
                }
            }
        }

        public void Draw()
        {
            if (mainCamera == null)
            {
                GUILayout.Label("No camera in this scene.");
                return;
            }
            GUILayout.Label("Camera: " + mainCamera.name);
            Vector3 pos = mainCamera.transform.localPosition;
            Vector3 rot = mainCamera.transform.localEulerAngles;
            float fov = mainCamera.fieldOfView;
            pos.y = DevOverlayController.SliderRow("Cam Y", pos.y, 0f, 3f, 0.01f);
            pos.z = DevOverlayController.SliderRow("Cam Z", pos.z, 2f, 12f, 0.01f);
            rot.x = DevOverlayController.SliderRow("Rot X", rot.x, 0f, 20f, 0.5f);
            fov = DevOverlayController.SliderRow("FOV", fov, 30f, 80f, 0.5f);
            mainCamera.transform.localPosition = pos;
            mainCamera.transform.localEulerAngles = rot;
            mainCamera.fieldOfView = fov;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Copy Config", GUILayout.Height(40)))
            {
                string json = string.Format("{{\"camera\":{{\"position\":{{\"x\":{0:F2},\"y\":{1:F2},\"z\":{2:F2}}},\"rotation\":{{\"x\":{3:F1},\"y\":{4:F1},\"z\":{5:F1}}},\"fov\":{6:F1}}}}}", pos.x, pos.y, pos.z, rot.x, rot.y, rot.z, fov);
                GUIUtility.systemCopyBuffer = json;
                copiedMessage = "Copied: " + json;
                copiedMessageTime = Time.unscaledTime;
            }
            if (GUILayout.Button("Reset", GUILayout.Height(40)))
            {
                mainCamera.transform.localPosition = initialPosition;
                mainCamera.transform.localEulerAngles = initialRotation;
                mainCamera.fieldOfView = initialFov;
            }
            GUILayout.EndHorizontal();
            if (!string.IsNullOrEmpty(copiedMessage) && Time.unscaledTime - copiedMessageTime < 2f)
            {
                GUILayout.Label(copiedMessage);
            }
        }
    }
}
#endif
