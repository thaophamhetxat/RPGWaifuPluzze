using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Controls the Hero screen (Hero.unity): manages tabs (Anh hùng / Đội hình),
    /// back-button tab behavior, camera/hero framing per tab, drag-rotate toggling,
    /// and crisp procedural sprites for cards and formation UI.
    /// </summary>
    [ExecuteAlways]
    public class HeroController : MonoBehaviour
    {
        private static readonly Color GoldColor = new Color32(0xDE, 0xBA, 0x6A, 255);
        private static readonly Color MutedTabColor = new Color32(0xBD, 0xB4, 0xA2, 255);

        [Header("Scene References")]
        [SerializeField] private SceneNavigator sceneNavigator;
        [SerializeField] private Camera mainCamera;
        [SerializeField] private Transform heroRoot;
        [SerializeField] private GameObject heroDragZone;
        [SerializeField] private GameObject currencyPillsRoot;
        [SerializeField] private GameObject heroTabContent;
        [SerializeField] private GameObject formationTabContent;
        [SerializeField] private Button backButton;
        [SerializeField] private Button outfitButton;
        [SerializeField] private Button expandStatsButton;
        [SerializeField] private Button[] tabButtons;
        [SerializeField] private Button[] heroCardButtons;
        [SerializeField] private Sprite tabActiveSprite;
        [SerializeField] private Sprite tabInactiveSprite;

        [Header("Tab Camera & Hero Framing")]
        [SerializeField] private Vector3 heroTabCameraPos = new Vector3(0f, 0.50f, 9.20f);
        [SerializeField] private Vector3 heroTabCameraEuler = new Vector3(12f, 180f, 0f);
        [SerializeField] private float heroTabCameraFov = 55f;
        [SerializeField] private Vector3 heroTabHeroPos = Vector3.zero;
        [SerializeField] private Vector3 heroTabHeroEuler = Vector3.zero;

        [SerializeField] private Vector3 formationTabCameraPos = new Vector3(0f, 0.45f, 8.20f);
        [SerializeField] private Vector3 formationTabCameraEuler = new Vector3(11f, 180f, 0f);
        [SerializeField] private float formationTabCameraFov = 55f;
        [SerializeField] private Vector3 formationTabHeroPos = new Vector3(-0.42f, -0.55f, 0f);
        [SerializeField] private Vector3 formationTabHeroEuler = Vector3.zero;

        [Header("Formation Display-Only Buttons")]
        [SerializeField] private Button formationStageSlot2Button;
        [SerializeField] private Button formationCard1Button;
        [SerializeField] private Button formationCard2Button;

        [Header("Procedural Card & HUD Graphics")]
        [SerializeField] private Image[] silhouetteImages;
        [SerializeField] private Image[] padlockImages;
        [SerializeField] private Image[] starImages;
        [SerializeField] private Image expTrackImage;
        [SerializeField] private Image expFillImage;
        [SerializeField] private Image equippedBadgeImage;

        [Header("Procedural Formation Graphics")]
        [SerializeField] private Image formationRingImage;
        [SerializeField] private Image formationPlusCircleImage;
        [SerializeField] private Image formationCard2PlusImage;
        [SerializeField] private Image badgeMainImage;
        [SerializeField] private Image badgeSupportImage;

        [SerializeField] private int activeTabIndex;

        private readonly List<Texture2D> _runtimeTextures = new List<Texture2D>();
        private readonly List<Sprite> _runtimeSprites = new List<Sprite>();

        public int ActiveTabIndex => activeTabIndex;
        public Transform HeroRoot => heroRoot;
        public GameObject HeroDragZone => heroDragZone;
        public GameObject CurrencyPillsRoot => currencyPillsRoot;
        public GameObject HeroTabContent => heroTabContent;
        public GameObject FormationTabContent => formationTabContent;
        public Button BackButton => backButton;
        public Button OutfitButton => outfitButton;
        public Button ExpandStatsButton => expandStatsButton;
        public Button[] TabButtons => tabButtons;
        public Button[] HeroCardButtons => heroCardButtons;
        public Button FormationStageSlot2Button => formationStageSlot2Button;
        public Button FormationCard1Button => formationCard1Button;
        public Button FormationCard2Button => formationCard2Button;

        private void OnEnable()
        {
            ApplyProceduralSprites();
        }

        private void Start()
        {
            if (Application.isPlaying)
            {
                SelectTab(activeTabIndex);
            }
        }

        private void OnDestroy()
        {
            ReleaseRuntimeSprites();
        }

        public void SelectHeroTab() => SelectTab(0);
        public void SelectFormationTab() => SelectTab(1);

        public void SelectTab(int tabIndex)
        {
            // B23: only tabs 0 (Anh hùng) and 1 (Đội hình) are implemented; tabs 2 & 3 are display-only.
            if (tabIndex != 0 && tabIndex != 1)
            {
                return;
            }

            activeTabIndex = tabIndex;
            bool isHeroTab = (tabIndex == 0);

            if (heroTabContent != null) heroTabContent.SetActive(isHeroTab);
            if (formationTabContent != null) formationTabContent.SetActive(!isHeroTab);
            if (currencyPillsRoot != null) currencyPillsRoot.SetActive(isHeroTab);
            if (heroDragZone != null) heroDragZone.SetActive(isHeroTab);

            if (mainCamera != null)
            {
                mainCamera.transform.position = isHeroTab ? heroTabCameraPos : formationTabCameraPos;
                mainCamera.transform.rotation = Quaternion.Euler(isHeroTab ? heroTabCameraEuler : formationTabCameraEuler);
                mainCamera.fieldOfView = isHeroTab ? heroTabCameraFov : formationTabCameraFov;
            }

            if (heroRoot != null)
            {
                heroRoot.position = isHeroTab ? heroTabHeroPos : formationTabHeroPos;
                heroRoot.rotation = Quaternion.Euler(isHeroTab ? heroTabHeroEuler : formationTabHeroEuler);
            }

            UpdateTabVisuals();
        }

        public void OnBackClicked()
        {
            // On Đội hình / Nâng cấp / Kỹ năng -> return to tab Anh hùng; on Anh hùng -> return to MainHall.
            if (activeTabIndex != 0)
            {
                SelectTab(0);
                return;
            }

            if (sceneNavigator != null)
            {
                sceneNavigator.OpenMainHall();
            }
        }

        private void UpdateTabVisuals()
        {
            if (tabButtons == null) return;
            for (int i = 0; i < tabButtons.Length; i++)
            {
                if (tabButtons[i] == null) continue;
                bool isActive = (i == activeTabIndex);

                Image img = tabButtons[i].GetComponent<Image>();
                if (img != null)
                {
                    if (isActive && tabActiveSprite != null) img.sprite = tabActiveSprite;
                    else if (!isActive && tabInactiveSprite != null) img.sprite = tabInactiveSprite;
                }

                TMP_Text label = tabButtons[i].GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    label.color = isActive ? GoldColor : MutedTabColor;
                }
            }
        }

        public void ConfigureFormationTab(
            SceneNavigator nav,
            Camera cam,
            GameObject dragZone,
            GameObject pillsRoot,
            GameObject heroContent,
            GameObject formationContent,
            Sprite activeTabSpr,
            Sprite inactiveTabSpr,
            Vector3 formCamPos,
            Vector3 formCamEuler,
            float formCamFov,
            Vector3 formHeroPos,
            Vector3 formHeroEuler,
            Button stageSlot2Btn,
            Button card1Btn,
            Button card2Btn,
            Image ringImg,
            Image plusCircleImg,
            Image card2PlusImg,
            Image mainBadgeImg,
            Image supportBadgeImg)
        {
            sceneNavigator = nav;
            mainCamera = cam;
            heroDragZone = dragZone;
            currencyPillsRoot = pillsRoot;
            heroTabContent = heroContent;
            formationTabContent = formationContent;
            tabActiveSprite = activeTabSpr;
            tabInactiveSprite = inactiveTabSpr;

            formationTabCameraPos = formCamPos;
            formationTabCameraEuler = formCamEuler;
            formationTabCameraFov = formCamFov;
            formationTabHeroPos = formHeroPos;
            formationTabHeroEuler = formHeroEuler;

            formationStageSlot2Button = stageSlot2Btn;
            formationCard1Button = card1Btn;
            formationCard2Button = card2Btn;

            formationRingImage = ringImg;
            formationPlusCircleImage = plusCircleImg;
            formationCard2PlusImage = card2PlusImg;
            badgeMainImage = mainBadgeImg;
            badgeSupportImage = supportBadgeImg;

            ApplyProceduralSprites();
        }

        public void SetReferences(
            Transform hero,
            Button back,
            Button outfit,
            Button expandStats,
            Button[] tabs,
            Button[] cards,
            Image[] silhouettes,
            Image[] padlocks,
            Image[] stars,
            Image expTrack,
            Image expFill,
            Image equippedBadge)
        {
            heroRoot = hero;
            backButton = back;
            outfitButton = outfit;
            expandStatsButton = expandStats;
            tabButtons = tabs;
            heroCardButtons = cards;
            silhouetteImages = silhouettes;
            padlockImages = padlocks;
            starImages = stars;
            expTrackImage = expTrack;
            expFillImage = expFill;
            equippedBadgeImage = equippedBadge;
            activeTabIndex = 0;
            ApplyProceduralSprites();
        }

        public void ApplyProceduralSprites()
        {
            ReleaseRuntimeSprites();

            if (silhouetteImages != null && silhouetteImages.Length > 0)
            {
                Sprite silSprite = CreateSilhouetteSprite(128, 128);
                for (int i = 0; i < silhouetteImages.Length; i++)
                {
                    if (silhouetteImages[i] != null)
                    {
                        silhouetteImages[i].sprite = silSprite;
                        silhouetteImages[i].type = Image.Type.Simple;
                        silhouetteImages[i].preserveAspect = true;
                    }
                }
            }

            if (padlockImages != null && padlockImages.Length > 0)
            {
                Sprite lockSprite = CreatePadlockSprite(96, 96);
                for (int i = 0; i < padlockImages.Length; i++)
                {
                    if (padlockImages[i] != null)
                    {
                        padlockImages[i].sprite = lockSprite;
                        padlockImages[i].type = Image.Type.Simple;
                        padlockImages[i].preserveAspect = true;
                    }
                }
            }

            if (starImages != null && starImages.Length > 0)
            {
                Sprite starSprite = CreateStarSprite(64, 64);
                for (int i = 0; i < starImages.Length; i++)
                {
                    if (starImages[i] != null)
                    {
                        starImages[i].sprite = starSprite;
                        starImages[i].type = Image.Type.Simple;
                        starImages[i].preserveAspect = true;
                    }
                }
            }

            if (expTrackImage != null)
            {
                Sprite trackSprite = CreateCapsuleSprite(200, 18, new Color32(28, 26, 36, 255), new Color32(60, 56, 72, 255), 1.5f);
                expTrackImage.sprite = trackSprite;
                expTrackImage.type = Image.Type.Simple;
            }

            if (expFillImage != null)
            {
                Sprite fillSprite = CreateCapsuleSprite(66, 14, new Color32(76, 212, 114, 255), new Color32(118, 240, 150, 255), 0f);
                expFillImage.sprite = fillSprite;
                expFillImage.type = Image.Type.Simple;
            }

            if (equippedBadgeImage != null)
            {
                Sprite badgeSprite = CreateRoundedRectSprite(124, 34, 8f, new Color32(34, 138, 68, 235), new Color32(106, 224, 142, 255), 1.5f);
                equippedBadgeImage.sprite = badgeSprite;
                equippedBadgeImage.type = Image.Type.Simple;
            }

            if (formationRingImage != null)
            {
                formationRingImage.sprite = CreateEllipseRingSprite(200, 60, 4f, GoldColor);
                formationRingImage.type = Image.Type.Simple;
            }

            if (formationPlusCircleImage != null)
            {
                formationPlusCircleImage.sprite = CreatePlusCircleSprite(96, 96, new Color32(16, 15, 22, 235), GoldColor, 3.5f);
                formationPlusCircleImage.type = Image.Type.Simple;
                formationPlusCircleImage.preserveAspect = true;
            }

            if (formationCard2PlusImage != null)
            {
                formationCard2PlusImage.sprite = CreatePlusGlyphSprite(96, 96, GoldColor);
                formationCard2PlusImage.type = Image.Type.Simple;
                formationCard2PlusImage.preserveAspect = true;
            }

            if (badgeMainImage != null)
            {
                badgeMainImage.sprite = CreateRoundedRectSprite(126, 38, 8f, new Color32(20, 92, 48, 255), GoldColor, 2f);
                badgeMainImage.type = Image.Type.Simple;
            }

            if (badgeSupportImage != null)
            {
                badgeSupportImage.sprite = CreateRoundedRectSprite(126, 38, 8f, new Color32(40, 38, 48, 255), new Color32(110, 110, 120, 255), 2f);
                badgeSupportImage.type = Image.Type.Simple;
            }
        }

        private Sprite RegisterTexture(Texture2D tex)
        {
            tex.hideFlags = HideFlags.DontSave;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply(false, false);

            var sprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, 0.5f),
                100f);
            sprite.hideFlags = HideFlags.DontSave;

            _runtimeTextures.Add(tex);
            _runtimeSprites.Add(sprite);
            return sprite;
        }

        private void ReleaseRuntimeSprites()
        {
            for (int i = 0; i < _runtimeSprites.Count; i++)
            {
                if (_runtimeSprites[i] != null)
                {
                    if (Application.isPlaying) Destroy(_runtimeSprites[i]);
                    else DestroyImmediate(_runtimeSprites[i]);
                }
            }
            _runtimeSprites.Clear();

            for (int i = 0; i < _runtimeTextures.Count; i++)
            {
                if (_runtimeTextures[i] != null)
                {
                    if (Application.isPlaying) Destroy(_runtimeTextures[i]);
                    else DestroyImmediate(_runtimeTextures[i]);
                }
            }
            _runtimeTextures.Clear();
        }

        private Sprite CreateEllipseRingSprite(int w, int h, float strokePx, Color gold)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];
            float cx = w * 0.5f;
            float cy = h * 0.5f;
            float rx = cx - strokePx - 2f;
            float ry = cy - strokePx - 2f;
            float innerRx = rx * 0.78f;
            float innerRy = ry * 0.72f;

            for (int y = 0; y < h; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f) - cx;

                    // Approximate pixel distance to outer ellipse
                    float kOuter = Mathf.Sqrt((dx * dx) / (rx * rx) + (dy * dy) / (ry * ry));
                    float gradOuter = Mathf.Sqrt((dx * dx) / (rx * rx * rx * rx) + (dy * dy) / (ry * ry * ry * ry));
                    float distOuter = gradOuter > 1e-5f ? Mathf.Abs(kOuter - 1f) / gradOuter : 999f;

                    // Outer crisp 4px gold ring + soft glow
                    float outerAlpha = Mathf.Clamp01((strokePx * 0.5f + 0.7f - distOuter) / 1.4f);
                    float glowAlpha = Mathf.Exp(-distOuter * 0.28f) * 0.32f;

                    // Inner faint ring
                    float kInner = Mathf.Sqrt((dx * dx) / (innerRx * innerRx) + (dy * dy) / (innerRy * innerRy));
                    float gradInner = Mathf.Sqrt((dx * dx) / (innerRx * innerRx * innerRx * innerRx) + (dy * dy) / (innerRy * innerRy * innerRy * innerRy));
                    float distInner = gradInner > 1e-5f ? Mathf.Abs(kInner - 1f) / gradInner : 999f;
                    float innerAlpha = Mathf.Clamp01((1.6f - distInner) / 1.4f) * 0.35f;

                    // Subtle dark-gold interior fill
                    float fillAlpha = kOuter < 1f ? 0.14f * (1f - kOuter * 0.5f) : 0f;

                    float a = Mathf.Clamp01(Mathf.Max(outerAlpha, Mathf.Max(innerAlpha, glowAlpha + fillAlpha)));
                    if (a > 0.005f)
                    {
                        Color c = gold;
                        c.a = a;
                        pixels[y * w + x] = c;
                    }
                    else
                    {
                        pixels[y * w + x] = new Color32(0, 0, 0, 0);
                    }
                }
            }

            tex.SetPixels32(pixels);
            return RegisterTexture(tex);
        }

        private Sprite CreatePlusCircleSprite(int w, int h, Color fill, Color gold, float borderPx)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];
            float cx = w * 0.5f;
            float cy = h * 0.5f;
            float r = Mathf.Min(cx, cy) - 2f;

            float armHalfLen = r * 0.44f;
            float armHalfThick = r * 0.105f;

            for (int y = 0; y < h; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy) - r;
                    float outerAlpha = Mathf.Clamp01(0.7f - dist);
                    if (outerAlpha <= 0f)
                    {
                        pixels[y * w + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float borderMix = Mathf.Clamp01(0.7f - (-borderPx - dist));
                    Color c = Color.Lerp(fill, gold, borderMix);

                    // Plus glyph in center
                    float hBar = Mathf.Max(Mathf.Abs(dx) - armHalfLen, Mathf.Abs(dy) - armHalfThick);
                    float vBar = Mathf.Max(Mathf.Abs(dx) - armHalfThick, Mathf.Abs(dy) - armHalfLen);
                    float plusDist = Mathf.Min(hBar, vBar);
                    float plusMix = Mathf.Clamp01(0.7f - plusDist);
                    c = Color.Lerp(c, gold, plusMix);

                    c.a *= outerAlpha;
                    pixels[y * w + x] = c;
                }
            }

            tex.SetPixels32(pixels);
            return RegisterTexture(tex);
        }

        private Sprite CreatePlusGlyphSprite(int w, int h, Color gold)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];
            float cx = w * 0.5f;
            float cy = h * 0.5f;
            float armHalfLen = Mathf.Min(cx, cy) * 0.68f;
            float armHalfThick = Mathf.Min(cx, cy) * 0.14f;

            for (int y = 0; y < h; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float hBar = Mathf.Max(Mathf.Abs(dx) - armHalfLen, Mathf.Abs(dy) - armHalfThick);
                    float vBar = Mathf.Max(Mathf.Abs(dx) - armHalfThick, Mathf.Abs(dy) - armHalfLen);
                    float d = Mathf.Min(hBar, vBar);
                    float alpha = Mathf.Clamp01(0.7f - d);
                    if (alpha > 0f)
                    {
                        Color c = gold;
                        c.a *= alpha;
                        pixels[y * w + x] = c;
                    }
                    else
                    {
                        pixels[y * w + x] = new Color32(0, 0, 0, 0);
                    }
                }
            }

            tex.SetPixels32(pixels);
            return RegisterTexture(tex);
        }

        private Sprite CreateSilhouetteSprite(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];
            Color bodyColor = new Color32(82, 82, 92, 210);

            for (int y = 0; y < h; y++)
            {
                float ny = (y + 0.5f) / h;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f) / w;

                    float dxH = nx - 0.5f;
                    float dyH = ny - 0.72f;
                    float distHead = Mathf.Sqrt(dxH * dxH + dyH * dyH) - 0.175f;

                    float dxS = (nx - 0.5f) / 0.36f;
                    float dyS = (ny - 0.14f) / 0.34f;
                    float distShoulders = (Mathf.Sqrt(dxS * dxS + dyS * dyS) - 1f) * 0.34f;
                    if (ny < 0.08f) distShoulders = Mathf.Max(distShoulders, 0.08f - ny);

                    float dist = Mathf.Min(distHead, distShoulders);
                    float alpha = Mathf.Clamp01((0.015f - dist) / 0.03f);
                    if (alpha > 0f)
                    {
                        Color c = bodyColor;
                        c.a *= alpha;
                        pixels[y * w + x] = c;
                    }
                    else
                    {
                        pixels[y * w + x] = new Color32(0, 0, 0, 0);
                    }
                }
            }

            tex.SetPixels32(pixels);
            return RegisterTexture(tex);
        }

        private Sprite CreatePadlockSprite(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];
            Color goldTop = new Color32(238, 202, 114, 255);
            Color goldBot = new Color32(194, 148, 66, 255);
            Color keyholeCol = new Color32(34, 28, 20, 255);

            for (int y = 0; y < h; y++)
            {
                float ny = (y + 0.5f) / h;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f) / w;

                    float sx = nx - 0.5f;
                    float sy = Mathf.Max(ny - 0.62f, 0f);
                    float shackleRing = Mathf.Abs(Mathf.Sqrt(sx * sx + sy * sy) - 0.17f) - 0.042f;
                    if (ny < 0.50f) shackleRing = 1f;

                    float bx = Mathf.Abs(nx - 0.5f) - 0.22f;
                    float by = Mathf.Abs(ny - 0.33f) - 0.15f;
                    float bodyDist = Mathf.Sqrt(Mathf.Max(bx, 0f) * Mathf.Max(bx, 0f) + Mathf.Max(by, 0f) * Mathf.Max(by, 0f))
                                     + Mathf.Min(Mathf.Max(bx, by), 0f) - 0.06f;

                    float dist = Mathf.Min(shackleRing, bodyDist);
                    float alpha = Mathf.Clamp01((0.012f - dist) / 0.024f);
                    if (alpha <= 0f)
                    {
                        pixels[y * w + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float khCircle = Mathf.Sqrt((nx - 0.5f) * (nx - 0.5f) + (ny - 0.37f) * (ny - 0.37f)) - 0.052f;
                    float khSlotX = Mathf.Abs(nx - 0.5f) - 0.024f;
                    float khSlotY = Mathf.Abs(ny - 0.28f) - 0.065f;
                    float khSlot = Mathf.Max(khSlotX, khSlotY);
                    float khDist = Mathf.Min(khCircle, khSlot);

                    float khMask = Mathf.Clamp01((0.010f - khDist) / 0.020f);
                    Color baseCol = Color.Lerp(goldBot, goldTop, Mathf.Clamp01(ny));
                    Color finalCol = Color.Lerp(baseCol, keyholeCol, khMask);
                    finalCol.a *= alpha;
                    pixels[y * w + x] = finalCol;
                }
            }

            tex.SetPixels32(pixels);
            return RegisterTexture(tex);
        }

        private Sprite CreateStarSprite(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];
            Color goldLight = new Color32(252, 218, 122, 255);
            Color goldDark = new Color32(218, 166, 68, 255);

            const int points = 5;
            float outerR = 0.44f;
            float innerR = 0.19f;
            Vector2[] verts = new Vector2[points * 2];
            for (int i = 0; i < points * 2; i++)
            {
                float angle = Mathf.PI * 0.5f + i * Mathf.PI / points;
                float r = (i % 2 == 0) ? outerR : innerR;
                verts[i] = new Vector2(0.5f + Mathf.Cos(angle) * r, 0.5f + Mathf.Sin(angle) * r);
            }

            for (int y = 0; y < h; y++)
            {
                float ny = (y + 0.5f) / h;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f) / w;
                    Vector2 p = new Vector2(nx, ny);
                    float sd = SignedDistancePolygon(p, verts);
                    float alpha = Mathf.Clamp01((0.015f - sd) / 0.03f);
                    if (alpha > 0f)
                    {
                        Color c = Color.Lerp(goldDark, goldLight, Mathf.Clamp01(ny));
                        c.a *= alpha;
                        pixels[y * w + x] = c;
                    }
                    else
                    {
                        pixels[y * w + x] = new Color32(0, 0, 0, 0);
                    }
                }
            }

            tex.SetPixels32(pixels);
            return RegisterTexture(tex);
        }

        private Sprite CreateCapsuleSprite(int w, int h, Color fill, Color border, float borderPx)
        {
            return CreateRoundedRectSprite(w, h, h * 0.5f, fill, border, borderPx);
        }

        private Sprite CreateRoundedRectSprite(int w, int h, float radius, Color fill, Color border, float borderPx)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];
            float halfW = w * 0.5f;
            float halfH = h * 0.5f;
            float r = Mathf.Clamp(radius, 0f, Mathf.Min(halfW, halfH) - 0.5f);
            float innerW = halfW - r;
            float innerH = halfH - r;

            for (int y = 0; y < h; y++)
            {
                float py = Mathf.Abs((y + 0.5f) - halfH) - innerH;
                float qy = Mathf.Max(py, 0f);
                for (int x = 0; x < w; x++)
                {
                    float px = Mathf.Abs((x + 0.5f) - halfW) - innerW;
                    float qx = Mathf.Max(px, 0f);
                    float dist = Mathf.Sqrt(qx * qx + qy * qy) + Mathf.Min(Mathf.Max(px, py), 0f) - r;
                    float outerAlpha = Mathf.Clamp01(0.5f - dist);
                    if (outerAlpha <= 0f)
                    {
                        pixels[y * w + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color finalCol = fill;
                    if (borderPx > 0f)
                    {
                        float bMix = Mathf.Clamp01(0.5f - (-borderPx - dist));
                        finalCol = Color.Lerp(fill, border, bMix);
                    }
                    finalCol.a *= outerAlpha;
                    pixels[y * w + x] = finalCol;
                }
            }

            tex.SetPixels32(pixels);
            return RegisterTexture(tex);
        }

        private static float SignedDistancePolygon(Vector2 p, Vector2[] v)
        {
            float d = Vector2.SqrMagnitude(p - v[0]);
            float s = 1f;
            int n = v.Length;
            for (int i = 0, j = n - 1; i < n; j = i, i++)
            {
                Vector2 e = v[j] - v[i];
                Vector2 w = p - v[i];
                float t = Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
                Vector2 b = w - e * t;
                d = Mathf.Min(d, Vector2.Dot(b, b));

                bool c1 = p.y >= v[i].y;
                bool c2 = p.y < v[j].y;
                bool c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3))
                {
                    s = -s;
                }
            }
            return s * Mathf.Sqrt(d);
        }
    }
}
