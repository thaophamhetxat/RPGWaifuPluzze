using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Controls the Hero screen (Hero.unity): manages tabs, hero grid cards,
    /// outfit/expand-stats buttons (display-only in B22), and generates crisp
    /// procedural sprites for card icons (silhouette, padlock, stars, pills).
    /// </summary>
    [ExecuteAlways]
    public class HeroController : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private Transform heroRoot;
        [SerializeField] private Button backButton;
        [SerializeField] private Button outfitButton;
        [SerializeField] private Button expandStatsButton;
        [SerializeField] private Button[] tabButtons;
        [SerializeField] private Button[] heroCardButtons;

        [Header("Procedural Card & HUD Graphics")]
        [SerializeField] private Image[] silhouetteImages;
        [SerializeField] private Image[] padlockImages;
        [SerializeField] private Image[] starImages;
        [SerializeField] private Image expTrackImage;
        [SerializeField] private Image expFillImage;
        [SerializeField] private Image equippedBadgeImage;

        [SerializeField] private int activeTabIndex;

        private readonly List<Texture2D> _runtimeTextures = new List<Texture2D>();
        private readonly List<Sprite> _runtimeSprites = new List<Sprite>();

        public int ActiveTabIndex => activeTabIndex;
        public Transform HeroRoot => heroRoot;
        public Button BackButton => backButton;
        public Button OutfitButton => outfitButton;
        public Button ExpandStatsButton => expandStatsButton;
        public Button[] TabButtons => tabButtons;
        public Button[] HeroCardButtons => heroCardButtons;

        private void OnEnable()
        {
            ApplyProceduralSprites();
        }

        private void OnDestroy()
        {
            ReleaseRuntimeSprites();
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

        private Sprite CreateSilhouetteSprite(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];
            Color bodyColor = new Color32(82, 82, 92, 210);

            for (int y = 0; y < h; y++)
            {
                float ny = (y + 0.5f) / h; // 0 bottom, 1 top
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f) / w;

                    // Head circle at (0.5, 0.72), radius 0.175
                    float dxH = nx - 0.5f;
                    float dyH = ny - 0.72f;
                    float distHead = Mathf.Sqrt(dxH * dxH + dyH * dyH) - 0.175f;

                    // Shoulders ellipse at (0.5, 0.14), rx 0.36, ry 0.36, clipped to ny >= 0.08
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

                    // Shackle (arch): center (0.5, 0.60), radius 0.17, thickness 0.045, ny >= 0.52
                    float sx = nx - 0.5f;
                    float sy = Mathf.Max(ny - 0.62f, 0f);
                    float shackleRing = Mathf.Abs(Mathf.Sqrt(sx * sx + sy * sy) - 0.17f) - 0.042f;
                    if (ny < 0.50f) shackleRing = 1f;

                    // Body rounded rect: center (0.5, 0.33), halfSize (0.28, 0.21), r=0.06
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

                    // Keyhole cutout inside body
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

            // 5-pointed star polygon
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
