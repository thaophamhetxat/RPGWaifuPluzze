#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>DevTools tab: tune the hero root transform (position + rotation Y) in the current scene. Hero root = RebelClauseAssembler.transform.parent, fallback to the assembler transform itself (RebelClauseTest). Copy Config exports the values as JSON for pasting back into a prompt/code.</summary>
    public class TransformTunerTab
    {
        private Transform heroRoot;
        private string heroRootScene = string.Empty;
        private Vector3 initialPosition;
        private float initialRotationY;
        private string copiedMessage = string.Empty;
        private float copiedMessageTime;

        public string TargetName => heroRoot != null ? heroRoot.name : null;

        public void Refresh()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            RebelClauseAssembler assembler = Object.FindFirstObjectByType<RebelClauseAssembler>();
            Transform newRoot = null;
            if (assembler != null)
            {
                newRoot = assembler.transform.parent != null ? assembler.transform.parent : assembler.transform;
            }
            if (newRoot != heroRoot || sceneName != heroRootScene)
            {
                heroRoot = newRoot;
                heroRootScene = sceneName;
                if (heroRoot != null)
                {
                    initialPosition = heroRoot.localPosition;
                    initialRotationY = heroRoot.localEulerAngles.y;
                }
            }
        }

        public void Draw()
        {
            if (heroRoot == null)
            {
                GUILayout.Label("No hero in this scene.");
                return;
            }
            GUILayout.Label("Hero root: " + heroRoot.name);
            Vector3 pos = heroRoot.localPosition;
            float rotY = heroRoot.localEulerAngles.y;
            pos.x = DevOverlayController.SliderRow("Pos X", pos.x, -2f, 2f, 0.01f);
            pos.y = DevOverlayController.SliderRow("Pos Y", pos.y, -1f, 2f, 0.01f);
            pos.z = DevOverlayController.SliderRow("Pos Z", pos.z, -3f, 1f, 0.01f);
            rotY = DevOverlayController.SliderRow("Rot Y", rotY, 0f, 360f, 1f);
            heroRoot.localPosition = pos;
            Vector3 euler = heroRoot.localEulerAngles;
            heroRoot.localEulerAngles = new Vector3(euler.x, rotY, euler.z);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Copy Config", GUILayout.Height(40)))
            {
                string json = string.Format("{{\"heroRoot\":\"{0}\",\"position\":{{\"x\":{1:F2},\"y\":{2:F2},\"z\":{3:F2}}},\"rotationY\":{4:F1}}}", heroRoot.name, pos.x, pos.y, pos.z, rotY);
                GUIUtility.systemCopyBuffer = json;
                copiedMessage = "Copied: " + json;
                copiedMessageTime = Time.unscaledTime;
            }
            if (GUILayout.Button("Reset", GUILayout.Height(40)))
            {
                heroRoot.localPosition = initialPosition;
                Vector3 e = heroRoot.localEulerAngles;
                heroRoot.localEulerAngles = new Vector3(e.x, initialRotationY, e.z);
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
