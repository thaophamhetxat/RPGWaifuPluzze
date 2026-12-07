#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Runtime dev overlay (ARCHITECTURE.md §3.5). Opens with F1 (PC/Editor), 4-finger tap, or 5 taps/clicks in the top-left 200x200 corner (mobile / Editor).
    /// The corner gesture only OPENS the overlay (when closed); close with F1 or the X button — so clicks on the window itself never toggle it by accident.
    /// IMGUI only — no scene changes, no Canvas, no GameObject added to any scene. Excluded from Release builds by the #if wrapper (whole file + the GameRoot reference).
    /// </summary>
    public class DevOverlayController : MonoBehaviour
    {
        private const float TapRegionSize = 200f;
        private const float TapWindowSeconds = 2f;
        private const int TapsToOpen = 5;
        private const float BaseWindowWidth = 560f;
        private const float BaseWindowHeight = 760f;
        private const float ScreenMargin = 10f;
        private static readonly float[] ZoomLevels = { 1f, 1.5f, 2f };

        private bool isOpen;
        private int activeTab; // 0 = Transform, 1 = Visual
        private Rect windowRect = new Rect(20, 20, BaseWindowWidth, BaseWindowHeight);
        private readonly TransformTunerTab transformTab = new TransformTunerTab();
        private readonly VisualTunerTab visualTab = new VisualTunerTab();

        private int tapCount;
        private float firstTapTime;
        private bool multiFingerHeld;
        private float zoomScale = 1f;
        private Vector2 scrollPosition;
        private string lastSceneName = string.Empty;
        private HeroController cachedHeroController;
        private int lastHeroTabIndex = -1;
        private bool lastHeroSlot2Active;
        private int touchCountOverride = -1;

        public bool IsOpen => isOpen;
        public float ZoomScale => zoomScale;
        public Rect WindowRect => windowRect;
        public TransformTunerTab TransformTab => transformTab;

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F1))
            {
                Toggle();
            }

            EvaluateTouchTrigger();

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
                cachedHeroController = Object.FindAnyObjectByType<HeroController>();
                lastHeroTabIndex = -1;
                lastHeroSlot2Active = false;
                transformTab.Refresh();
                visualTab.Refresh();
            }

            if (isOpen)
            {
                if (cachedHeroController == null)
                {
                    cachedHeroController = Object.FindAnyObjectByType<HeroController>();
                }
                if (cachedHeroController != null)
                {
                    bool slot2Active = cachedHeroController.FormationSlot2StageRoot != null &&
                                       cachedHeroController.FormationSlot2StageRoot.gameObject.activeInHierarchy;
                    if (cachedHeroController.ActiveTabIndex != lastHeroTabIndex || slot2Active != lastHeroSlot2Active)
                    {
                        lastHeroTabIndex = cachedHeroController.ActiveTabIndex;
                        lastHeroSlot2Active = slot2Active;
                        transformTab.Refresh();
                    }
                }
            }
        }

        private void EvaluateTouchTrigger()
        {
            bool isFourFingerTouch = touchCountOverride >= 0 ? touchCountOverride == 4 : Input.touchCount == 4;
            if (isFourFingerTouch)
            {
                if (!multiFingerHeld)
                {
                    multiFingerHeld = true;
                    Toggle();
                }
            }
            else
            {
                multiFingerHeld = false;
            }
        }

        public void SimulateTouchCount(int count)
        {
            touchCountOverride = count;
            EvaluateTouchTrigger();
            touchCountOverride = -1;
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
                cachedHeroController = Object.FindAnyObjectByType<HeroController>();
                lastHeroTabIndex = cachedHeroController != null ? cachedHeroController.ActiveTabIndex : -1;
                lastHeroSlot2Active = cachedHeroController != null &&
                                      cachedHeroController.FormationSlot2StageRoot != null &&
                                      cachedHeroController.FormationSlot2StageRoot.gameObject.activeInHierarchy;
                transformTab.Refresh();
                visualTab.Refresh();
            }
            else
            {
                zoomScale = 1f;
                scrollPosition = Vector2.zero;
            }
        }

        public void CloseOverlay()
        {
            isOpen = false;
            zoomScale = 1f;
            scrollPosition = Vector2.zero;
        }

        public void SetZoomScale(float scale)
        {
            zoomScale = Mathf.Clamp(scale, 1f, 2f);
            ClampWindowToScreen(Screen.width, Screen.height);
        }

        public Rect GetScaledScreenRect(float screenWidth, float screenHeight)
        {
            float effW = ResolveEffectiveWidth(screenWidth, zoomScale);
            float effH = ResolveEffectiveHeight(screenHeight, zoomScale);
            float scaledW = effW * zoomScale;
            float scaledH = effH * zoomScale;
            float maxX = Mathf.Max(0f, screenWidth - scaledW);
            float maxY = Mathf.Max(0f, screenHeight - scaledH);
            float clampedX = Mathf.Clamp(windowRect.x, 0f, maxX);
            float clampedY = Mathf.Clamp(windowRect.y, 0f, maxY);
            return new Rect(clampedX, clampedY, scaledW, scaledH);
        }

        public void ClampWindowToScreen(float screenWidth, float screenHeight)
        {
            float effW = ResolveEffectiveWidth(screenWidth, zoomScale);
            float effH = ResolveEffectiveHeight(screenHeight, zoomScale);
            ClampWindowToScreen(screenWidth, screenHeight, effW, effH);
        }

        public void SetWindowPositionForTest(Vector2 pos)
        {
            windowRect.x = pos.x;
            windowRect.y = pos.y;
        }

        private void ClampWindowToScreen(float screenWidth, float screenHeight, float effectiveW, float effectiveH)
        {
            if (screenWidth <= 0f || screenHeight <= 0f) return;
            float scaledW = effectiveW * zoomScale;
            float scaledH = effectiveH * zoomScale;
            float maxX = Mathf.Max(0f, screenWidth - scaledW);
            float maxY = Mathf.Max(0f, screenHeight - scaledH);
            windowRect.x = Mathf.Clamp(windowRect.x, 0f, maxX);
            windowRect.y = Mathf.Clamp(windowRect.y, 0f, maxY);
        }

        private static float ResolveEffectiveWidth(float screenWidth, float scale)
        {
            if (screenWidth <= 0f) return BaseWindowWidth;
            return Mathf.Min(BaseWindowWidth, Mathf.Max(320f, Mathf.Floor((screenWidth - ScreenMargin * 2f) / scale)));
        }

        private static float ResolveEffectiveHeight(float screenHeight, float scale)
        {
            if (screenHeight <= 0f) return BaseWindowHeight;
            return Mathf.Min(BaseWindowHeight, Mathf.Max(240f, Mathf.Floor((screenHeight - ScreenMargin * 2f) / scale)));
        }

        private void OnGUI()
        {
            if (!isOpen) return;

            float screenW = Screen.width;
            float screenH = Screen.height;
            float effectiveW = ResolveEffectiveWidth(screenW, zoomScale);
            float effectiveH = ResolveEffectiveHeight(screenH, zoomScale);
            ClampWindowToScreen(screenW, screenH, effectiveW, effectiveH);

            Matrix4x4 prevMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(
                new Vector3(windowRect.x, windowRect.y, 0f),
                Quaternion.identity,
                new Vector3(zoomScale, zoomScale, 1f));
            try
            {
                Rect localRect = new Rect(0f, 0f, effectiveW, effectiveH);
                Rect draggedRect = GUILayout.Window(0, localRect, DrawWindow, "DevTools (F1 / 4 ngón / 5 chạm góc)");
                if (draggedRect.position != Vector2.zero)
                {
                    windowRect.x += draggedRect.x * zoomScale;
                    windowRect.y += draggedRect.y * zoomScale;
                }
                windowRect.width = draggedRect.width;
                windowRect.height = draggedRect.height;
                ClampWindowToScreen(screenW, screenH, effectiveW, effectiveH);
            }
            finally
            {
                GUI.matrix = prevMatrix;
            }
        }

        private void DrawWindow(int windowId)
        {
            GUILayout.Label("Scene: " + SceneManager.GetActiveScene().name);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Transform", GUILayout.Height(40))) activeTab = 0;
            if (GUILayout.Button("Visual", GUILayout.Height(40))) activeTab = 1;
            Color prevColor = GUI.color;
            for (int i = 0; i < ZoomLevels.Length; i++)
            {
                float level = ZoomLevels[i];
                bool isActiveZoom = Mathf.Approximately(zoomScale, level);
                GUI.color = isActiveZoom ? new Color(1f, 0.88f, 0.45f, 1f) : prevColor;
                string label = Mathf.Approximately(level, 1.5f) ? "1.5×" : $"{level:0}×";
                float width = Mathf.Approximately(level, 1.5f) ? 56f : 48f;
                if (GUILayout.Button(label, GUILayout.Width(width), GUILayout.Height(40)))
                {
                    SetZoomScale(level);
                }
            }
            GUI.color = prevColor;
            if (GUILayout.Button("X", GUILayout.Width(40), GUILayout.Height(40))) CloseOverlay();
            GUILayout.EndHorizontal();

            scrollPosition = GUILayout.BeginScrollView(scrollPosition);
            if (activeTab == 0) transformTab.Draw();
            else visualTab.Draw();
            GUILayout.EndScrollView();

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
