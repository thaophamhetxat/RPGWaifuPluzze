#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Runtime dev overlay (ARCHITECTURE.md §3.5). Opens with F1 (PC/Editor), 3-finger tap, or 5 taps/clicks in the top-left 200x200 corner (mobile / Editor).
    /// The corner gesture only OPENS the overlay (when closed); close with F1 or the X button — so clicks on the window itself never toggle it by accident.
    /// IMGUI only — no scene changes, no Canvas, no GameObject added to any scene. Excluded from Release builds by the #if wrapper (whole file + the GameRoot reference).
    /// </summary>
    public class DevOverlayController : MonoBehaviour
    {
        private const float TapRegionSize = 200f;
        private const float TapWindowSeconds = 2f;
        private const int TapsToOpen = 5;

        private bool isOpen;
        private int activeTab; // 0 = Transform, 1 = Visual
        private Rect windowRect = new Rect(20, 20, 560, 760);
        private readonly TransformTunerTab transformTab = new TransformTunerTab();
        private readonly VisualTunerTab visualTab = new VisualTunerTab();

        private int tapCount;
        private float firstTapTime;
        private bool threeFingerHeld;
        private string lastSceneName = string.Empty;

        public bool IsOpen => isOpen;

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F1))
            {
                Toggle();
            }
            if (Input.touchCount >= 3)
            {
                if (!threeFingerHeld)
                {
                    threeFingerHeld = true;
                    Toggle();
                }
            }
            else
            {
                threeFingerHeld = false;
            }
            if (Input.touchCount == 1 && Input.GetTouch(0).phase == TouchPhase.Began)
            {
                RegisterCornerTap(Input.GetTouch(0).position);
            }
            if (Input.GetMouseButtonDown(0))
            {
                RegisterCornerTap(Input.mousePosition);
            }
            string sceneName = SceneManager.GetActiveScene().name;
            if (sceneName != lastSceneName)
            {
                lastSceneName = sceneName;
                transformTab.Refresh();
                visualTab.Refresh();
            }
        }

        private void RegisterCornerTap(Vector2 position)
        {
            if (isOpen) return;
            if (position.x > TapRegionSize || position.y < Screen.height - TapRegionSize) return;
            if (tapCount == 0 || Time.unscaledTime - firstTapTime > TapWindowSeconds)
            {
                tapCount = 0;
                firstTapTime = Time.unscaledTime;
            }
            tapCount++;
            if (tapCount >= TapsToOpen)
            {
                tapCount = 0;
                Toggle();
            }
        }

        public void Toggle()
        {
            isOpen = !isOpen;
            if (isOpen)
            {
                transformTab.Refresh();
                visualTab.Refresh();
            }
        }

        private void OnGUI()
        {
            if (!isOpen) return;
            windowRect = GUILayout.Window(0, windowRect, DrawWindow, "DevTools (F1 to close)");
        }

        private void DrawWindow(int windowId)
        {
            GUILayout.Label("Scene: " + SceneManager.GetActiveScene().name);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Transform", GUILayout.Height(40))) activeTab = 0;
            if (GUILayout.Button("Visual", GUILayout.Height(40))) activeTab = 1;
            if (GUILayout.Button("X", GUILayout.Width(40), GUILayout.Height(40))) isOpen = false;
            GUILayout.EndHorizontal();
            if (activeTab == 0) transformTab.Draw();
            else visualTab.Draw();
            GUI.DragWindow();
        }

        public static float SliderRow(string label, float value, float min, float max, float step)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(90));
            float newValue = GUILayout.HorizontalSlider(value, min, max);
            if (GUILayout.Button("-", GUILayout.Width(30))) newValue = value - step;
            if (GUILayout.Button("+", GUILayout.Width(30))) newValue = value + step;
            GUILayout.Label(newValue.ToString("F2"), GUILayout.Width(60));
            GUILayout.EndHorizontal();
            return Mathf.Clamp(newValue, min, max);
        }
    }
}
#endif
