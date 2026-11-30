using UnityEngine;
using UnityEngine.UI;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Procedural anti-aliased UI sprite generator for Bag.unity:
    /// rounded panels (including 9-sliced large panels and gradient buttons),
    /// stage edge-fade vignette, 360° rotation arcs, downward chevron, and stat icons.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Image))]
    public class BagProceduralGraphic : MonoBehaviour
    {
        public enum GraphicKind
        {
            RoundedPanel = 0,
            StageEdgeFade = 1,
            RotateArc360 = 2,
            ChevronDown = 3,
            StatHeart = 4,
            StatDrop = 5,
            StatSword = 6,
            StatShield = 7,
            StatLightning = 8,
            StatCritRate = 9,
            StatCritDmg = 10,
            StatDodge = 11,
            StatAccuracy = 12,
            NoticeBag = 13
        }

        [SerializeField] private GraphicKind kind = GraphicKind.RoundedPanel;
        [SerializeField] private float cornerRadius = 24f;
        [SerializeField] private float borderWidth = 2f;
        [SerializeField] private float edgeFadePixels = 60f;
        [SerializeField] private Color primaryColor = new Color32(0x10, 0x0F, 0x14, 240);
        [SerializeField] private Color secondaryColor = new Color32(0x18, 0x16, 0x1E, 240);
        [SerializeField] private Color borderColor = new Color32(0xDE, 0xBA, 0x6A, 255);

        private Texture2D _generatedTexture;
        private Sprite _generatedSprite;
        private Vector2Int _lastSize;

        public void ConfigureRoundedPanel(
            float radius,
            float border,
            Color topFill,
            Color bottomFill,
            Color borderCol)
        {
            kind = GraphicKind.RoundedPanel;
            cornerRadius = radius;
            borderWidth = border;
            primaryColor = topFill;
            secondaryColor = bottomFill;
            borderColor = borderCol;
            Rebuild();
        }

        public void ConfigureStageEdgeFade(float fadePx, Color fadeColor)
        {
            kind = GraphicKind.StageEdgeFade;
            edgeFadePixels = fadePx;
            primaryColor = fadeColor;
            Rebuild();
        }

        public void ConfigureIcon(GraphicKind iconKind, Color mainColor, Color accentColor)
        {
            kind = iconKind;
            primaryColor = mainColor;
            secondaryColor = accentColor;
            Rebuild();
        }

        private void OnEnable()
        {
            Rebuild();
        }

        private void OnRectTransformDimensionsChange()
        {
            var rt = transform as RectTransform;
            if (rt == null) return;
            var sz = new Vector2Int(Mathf.RoundToInt(rt.rect.width), Mathf.RoundToInt(rt.rect.height));
            if (sz.x > 0 && sz.y > 0 && sz != _lastSize)
            {
                Rebuild();
            }
        }

        private void OnDestroy()
        {
            ReleaseResources();
        }

        public void Rebuild()
        {
            var image = GetComponent<Image>();
            var rt = transform as RectTransform;
            if (image == null || rt == null) return;

            int rectW = Mathf.RoundToInt(rt.rect.width);
            int rectH = Mathf.RoundToInt(rt.rect.height);
            if (rectW <= 4 || rectH <= 4)
            {
                rectW = Mathf.RoundToInt(rt.sizeDelta.x);
                rectH = Mathf.RoundToInt(rt.sizeDelta.y);
            }

            rectW = Mathf.Max(rectW, 16);
            rectH = Mathf.Max(rectH, 16);
            _lastSize = new Vector2Int(rectW, rectH);

            ReleaseResources();

            switch (kind)
            {
                case GraphicKind.RoundedPanel:
                    BuildRoundedPanel(image, rectW, rectH);
                    break;
                case GraphicKind.StageEdgeFade:
                    BuildStageEdgeFade(image, rectW, rectH);
                    break;
                case GraphicKind.RotateArc360:
                    BuildRotateArc360(image);
                    break;
                case GraphicKind.ChevronDown:
                    BuildChevronDown(image);
                    break;
                case GraphicKind.StatHeart:
                    BuildStatHeart(image);
                    break;
                case GraphicKind.StatDrop:
                    BuildStatDrop(image);
                    break;
                case GraphicKind.StatSword:
                    BuildStatSword(image);
                    break;
                case GraphicKind.StatShield:
                    BuildStatShield(image);
                    break;
                case GraphicKind.StatLightning:
                    BuildStatLightning(image);
                    break;
                case GraphicKind.StatCritRate:
                    BuildStatCritRate(image);
                    break;
                case GraphicKind.StatCritDmg:
                    BuildStatCritDmg(image);
                    break;
                case GraphicKind.StatDodge:
                    BuildStatDodge(image);
                    break;
                case GraphicKind.StatAccuracy:
                    BuildStatAccuracy(image);
                    break;
                case GraphicKind.NoticeBag:
                    BuildNoticeBag(image);
                    break;
            }
        }

        private void BuildRoundedPanel(Image image, int rectW, int rectH)
        {
            bool useNineSlice = rectW > 1024 || rectH > 1024;
            int width = useNineSlice ? 128 : rectW;
            int height = useNineSlice ? 128 : rectH;

            float halfW = width * 0.5f;
            float halfH = height * 0.5f;
            float r = Mathf.Clamp(cornerRadius, 0f, Mathf.Min(halfW, halfH) - 1f);
            float innerHalfW = halfW - r;
            float innerHalfH = halfH - r;

            var pixels = new Color32[width * height];

            for (int y = 0; y < height; y++)
            {
                float v = height > 1 ? 1f - (float)y / (height - 1) : 0.5f;
                Color fill = Color.Lerp(primaryColor, secondaryColor, v);

                float py = Mathf.Abs((y + 0.5f) - halfH) - innerHalfH;
                float qy = Mathf.Max(py, 0f);

                for (int x = 0; x < width; x++)
                {
                    float px = Mathf.Abs((x + 0.5f) - halfW) - innerHalfW;
                    float qx = Mathf.Max(px, 0f);

                    float dist = Mathf.Sqrt(qx * qx + qy * qy) + Mathf.Min(Mathf.Max(px, py), 0f) - r;
                    float outerAlpha = Mathf.Clamp01(0.5f - dist);
                    if (outerAlpha <= 0f)
                    {
                        pixels[y * width + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color finalColor = fill;
                    if (borderWidth > 0f)
                    {
                        float borderMix = Mathf.Clamp01(0.5f - (-borderWidth - dist));
                        finalColor = Color.Lerp(fill, borderColor, borderMix);
                    }

                    finalColor.a *= outerAlpha;
                    pixels[y * width + x] = finalColor;
                }
            }

            Vector4 sliceBorder = Vector4.zero;
            if (useNineSlice)
            {
                float b = Mathf.Min(Mathf.Ceil(r + borderWidth + 4f), 56f);
                sliceBorder = new Vector4(b, b, b, b);
            }

            ApplyTexture(image, width, height, pixels, sliceBorder, useNineSlice ? Image.Type.Sliced : Image.Type.Simple);
        }

        private void BuildStageEdgeFade(Image image, int rectW, int rectH)
        {
            // Render at half resolution for fast generation, bilinear upscaling makes fade ultra-smooth.
            int width = Mathf.Clamp(rectW / 2, 64, 512);
            int height = Mathf.Clamp(rectH / 2, 64, 512);
            float fadeX = Mathf.Max(4f, edgeFadePixels * ((float)width / rectW));
            float fadeY = Mathf.Max(4f, edgeFadePixels * ((float)height / rectH));

            var pixels = new Color32[width * height];
            Color c = primaryColor;

            for (int y = 0; y < height; y++)
            {
                float distBottom = y + 0.5f;
                float distTop = (height - 1 - y) + 0.5f;
                float ay = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Min(distBottom, distTop) / fadeY));

                for (int x = 0; x < width; x++)
                {
                    float distLeft = x + 0.5f;
                    float distRight = (width - 1 - x) + 0.5f;
                    float ax = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Min(distLeft, distRight) / fadeX));

                    float alpha = Mathf.Clamp01(1f - (1f - ax) * (1f - ay)) * c.a;
                    pixels[y * width + x] = new Color(c.r, c.g, c.b, alpha);
                }
            }

            ApplyTexture(image, width, height, pixels, Vector4.zero, Image.Type.Simple);
        }

        private void BuildRotateArc360(Image image)
        {
            const int width = 220;
            const int height = 56;
            var pixels = new Color32[width * height];

            Vector2 center = new Vector2(width * 0.5f, height * 0.62f);
            float rx = 92f;
            float ry = 20f;
            float thickness = 3.0f;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    Vector2 rel = new Vector2((p.x - center.x) / rx, (p.y - center.y) / ry);
                    float r = rel.magnitude;
                    float angle = Mathf.Atan2(rel.y, rel.x) * Mathf.Rad2Deg; // -180..180

                    // Draw two curved arcs on the left and right lower-sides (-170..-115 and -65..-10)
                    bool inArc = (angle >= -172f && angle <= -116f) || (angle >= -64f && angle <= -8f);
                    float alpha = 0f;
                    if (inArc)
                    {
                        // Approximate pixel distance to ellipse
                        float gradScale = Mathf.Sqrt((rel.x / rx) * (rel.x / rx) + (rel.y / ry) * (rel.y / ry));
                        float distPx = gradScale > 1e-4f ? Mathf.Abs(r - 1f) / gradScale : 999f;
                        alpha = Mathf.Clamp01((thickness * 0.5f + 0.8f) - distPx);
                    }

                    // Left arrowhead pointing right-down at angle ~ -114 deg
                    Vector2 tipL = center + new Vector2(Mathf.Cos(-110f * Mathf.Deg2Rad) * rx, Mathf.Sin(-110f * Mathf.Deg2Rad) * ry);
                    float dArrowL = TriangleSdf(p, tipL, tipL + new Vector2(-12f, 5f), tipL + new Vector2(-9f, -6f));
                    alpha = Mathf.Max(alpha, Mathf.Clamp01(0.8f - dArrowL));

                    // Right arrowhead pointing left-down at angle ~ -70 deg
                    Vector2 tipR = center + new Vector2(Mathf.Cos(-70f * Mathf.Deg2Rad) * rx, Mathf.Sin(-70f * Mathf.Deg2Rad) * ry);
                    float dArrowR = TriangleSdf(p, tipR, tipR + new Vector2(12f, 5f), tipR + new Vector2(9f, -6f));
                    alpha = Mathf.Max(alpha, Mathf.Clamp01(0.8f - dArrowR));

                    if (alpha > 0.001f)
                    {
                        Color col = primaryColor;
                        col.a *= alpha;
                        pixels[y * width + x] = col;
                    }
                }
            }

            ApplyTexture(image, width, height, pixels, Vector4.zero, Image.Type.Simple);
        }

        private void BuildChevronDown(Image image)
        {
            const int size = 96;
            var pixels = new Color32[size * size];

            Vector2 left = new Vector2(22f, 60f);
            Vector2 mid = new Vector2(48f, 34f);
            Vector2 right = new Vector2(74f, 60f);
            float halfThickness = 5.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float d1 = SegmentSdf(p, left, mid) - halfThickness;
                    float d2 = SegmentSdf(p, mid, right) - halfThickness;
                    float d = Mathf.Min(d1, d2);
                    float alpha = Mathf.Clamp01(0.8f - d);
                    if (alpha > 0.001f)
                    {
                        Color col = primaryColor;
                        col.a *= alpha;
                        pixels[y * size + x] = col;
                    }
                }
            }

            ApplyTexture(image, size, size, pixels, Vector4.zero, Image.Type.Simple);
        }

        private void BuildStatHeart(Image image)
        {
            const int size = 96;
            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - 48f) / 34f;
                    float ny = (y + 0.5f - 44f) / 34f;
                    float ax = Mathf.Abs(nx);
                    // Classic heart implicit curve: (x^2 + (y - sqrt(|x|)*0.55)^2) - 0.85
                    float hy = ny - Mathf.Sqrt(ax) * 0.45f + 0.12f;
                    float f = (ax * ax + hy * hy) - 0.72f;
                    float distPx = f * 26f;
                    float alpha = Mathf.Clamp01(0.8f - distPx);
                    if (alpha > 0.001f)
                    {
                        float shade = Mathf.Clamp01((ny + 0.8f) * 0.55f);
                        Color col = Color.Lerp(secondaryColor, primaryColor, shade);
                        // Specular highlight on upper-left lobe
                        float hl = Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.35f, 0.35f));
                        if (hl < 0.25f)
                        {
                            col = Color.Lerp(col, Color.white, (1f - hl / 0.25f) * 0.35f);
                        }
                        col.a = alpha;
                        pixels[y * size + x] = col;
                    }
                }
            }

            ApplyTexture(image, size, size, pixels, Vector4.zero, Image.Type.Simple);
        }

        private void BuildStatDrop(Image image)
        {
            const int size = 96;
            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    // Bottom circle + top teardrop cone
                    float dCircle = Vector2.Distance(p, new Vector2(48f, 36f)) - 24f;
                    float dTri = TriangleSdf(p, new Vector2(48f, 84f), new Vector2(25f, 42f), new Vector2(71f, 42f));
                    float d = Mathf.Min(dCircle, dTri);
                    float alpha = Mathf.Clamp01(0.8f - d);
                    if (alpha > 0.001f)
                    {
                        float shade = Mathf.Clamp01((y - 12f) / 72f);
                        Color col = Color.Lerp(secondaryColor, primaryColor, shade);
                        float hl = Vector2.Distance(p, new Vector2(39f, 44f));
                        if (hl < 10f)
                        {
                            col = Color.Lerp(col, Color.white, (1f - hl / 10f) * 0.45f);
                        }
                        col.a = alpha;
                        pixels[y * size + x] = col;
                    }
                }
            }

            ApplyTexture(image, size, size, pixels, Vector4.zero, Image.Type.Simple);
        }

        private void BuildStatSword(Image image)
        {
            const int size = 96;
            var pixels = new Color32[size * size];

            // Diagonal sword from bottom-left (18,18) to top-right (80,80)
            Vector2 pommel = new Vector2(18f, 18f);
            Vector2 guardCenter = new Vector2(34f, 34f);
            Vector2 guardL = new Vector2(21f, 47f);
            Vector2 guardR = new Vector2(47f, 21f);
            Vector2 tip = new Vector2(80f, 80f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float dBlade = SegmentSdf(p, guardCenter, tip) - 5.2f;
                    float dGuard = SegmentSdf(p, guardL, guardR) - 4.2f;
                    float dGrip = SegmentSdf(p, pommel, guardCenter) - 3.6f;
                    float dPommel = Vector2.Distance(p, pommel) - 6.0f;

                    float dMetal = dBlade;
                    float dGold = Mathf.Min(dGuard, Mathf.Min(dGrip, dPommel));

                    float aMetal = Mathf.Clamp01(0.8f - dMetal);
                    float aGold = Mathf.Clamp01(0.8f - dGold);
                    float alpha = Mathf.Max(aMetal, aGold);
                    if (alpha > 0.001f)
                    {
                        Color col = aGold >= aMetal ? secondaryColor : primaryColor;
                        col.a = alpha;
                        pixels[y * size + x] = col;
                    }
                }
            }

            ApplyTexture(image, size, size, pixels, Vector4.zero, Image.Type.Simple);
        }

        private void BuildStatShield(Image image)
        {
            const int size = 96;
            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = Mathf.Abs(x + 0.5f - 48f) / 30f; // 0..1
                    float ny = (y + 0.5f - 14f) / 68f;          // 0 (bottom) .. 1 (top)

                    // Shield width profile from bottom tip (0) to top (1)
                    float maxW;
                    if (ny < 0f || ny > 1f)
                    {
                        maxW = -1f;
                    }
                    else if (ny < 0.55f)
                    {
                        // Curved taper to bottom tip
                        maxW = Mathf.Pow(ny / 0.55f, 0.65f);
                    }
                    else
                    {
                        // Slightly arched top
                        float topDrop = Mathf.Max(0f, (ny - 0.88f) / 0.12f);
                        maxW = 1f - topDrop * 0.12f;
                    }

                    float distX = (nx - maxW) * 30f;
                    float distY = Mathf.Max(-ny * 68f, (ny - 1f) * 68f);
                    float dist = Mathf.Max(distX, distY);

                    float alpha = Mathf.Clamp01(0.8f - dist);
                    if (alpha > 0.001f)
                    {
                        bool isBorder = dist > -6.0f;
                        Color col = isBorder ? primaryColor : secondaryColor;
                        col.a = alpha;
                        pixels[y * size + x] = col;
                    }
                }
            }

            ApplyTexture(image, size, size, pixels, Vector4.zero, Image.Type.Simple);
        }

        private void BuildStatLightning(Image image)
        {
            const int size = 96;
            var pixels = new Color32[size * size];

            Vector2 topTip = new Vector2(56f, 86f);
            Vector2 midLeft = new Vector2(28f, 44f);
            Vector2 midInnerR = new Vector2(50f, 44f);
            Vector2 midInnerL = new Vector2(45f, 52f);
            Vector2 midRight = new Vector2(68f, 52f);
            Vector2 botTip = new Vector2(40f, 10f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float d1 = TriangleSdf(p, topTip, midLeft, midInnerR);
                    float d2 = TriangleSdf(p, midInnerL, midRight, botTip);
                    float d = Mathf.Min(d1, d2);
                    float alpha = Mathf.Clamp01(0.8f - d);
                    if (alpha > 0.001f)
                    {
                        float shade = Mathf.Clamp01((y - 10f) / 76f);
                        Color col = Color.Lerp(secondaryColor, primaryColor, shade);
                        col.a = alpha;
                        pixels[y * size + x] = col;
                    }
                }
            }

            ApplyTexture(image, size, size, pixels, Vector4.zero, Image.Type.Simple);
        }

        private void BuildStatCritRate(Image image)
        {
            const int size = 96;
            var pixels = new Color32[size * size];
            Vector2 center = new Vector2(48f, 48f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float r = Vector2.Distance(p, center);
                    float dRing = Mathf.Abs(r - 24f) - 3.6f;
                    float dDot = r - 6.0f;

                    float dTop = SegmentSdf(p, new Vector2(48f, 66f), new Vector2(48f, 84f)) - 3.2f;
                    float dBot = SegmentSdf(p, new Vector2(48f, 12f), new Vector2(48f, 30f)) - 3.2f;
                    float dLeft = SegmentSdf(p, new Vector2(12f, 48f), new Vector2(30f, 48f)) - 3.2f;
                    float dRight = SegmentSdf(p, new Vector2(66f, 48f), new Vector2(84f, 48f)) - 3.2f;

                    float d = Mathf.Min(Mathf.Min(dRing, dDot), Mathf.Min(Mathf.Min(dTop, dBot), Mathf.Min(dLeft, dRight)));
                    float alpha = Mathf.Clamp01(0.8f - d);
                    if (alpha > 0.001f)
                    {
                        Color col = dDot < dRing ? secondaryColor : primaryColor;
                        col.a = alpha;
                        pixels[y * size + x] = col;
                    }
                }
            }

            ApplyTexture(image, size, size, pixels, Vector4.zero, Image.Type.Simple);
        }

        private void BuildStatCritDmg(Image image)
        {
            const int size = 96;
            var pixels = new Color32[size * size];
            Vector2 c = new Vector2(48f, 48f);
            float outer = 38f;
            float inner = 11.5f;

            Vector2 top = c + new Vector2(0f, outer);
            Vector2 bot = c + new Vector2(0f, -outer);
            Vector2 left = c + new Vector2(-outer, 0f);
            Vector2 right = c + new Vector2(outer, 0f);
            Vector2 ne = c + new Vector2(inner, inner);
            Vector2 nw = c + new Vector2(-inner, inner);
            Vector2 se = c + new Vector2(inner, -inner);
            Vector2 sw = c + new Vector2(-inner, -inner);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float dV = Mathf.Min(TriangleSdf(p, top, nw, ne), TriangleSdf(p, bot, se, sw));
                    float dH = Mathf.Min(TriangleSdf(p, right, ne, se), TriangleSdf(p, left, sw, nw));
                    float dCenter = Mathf.Max(Mathf.Abs(p.x - c.x) - inner, Mathf.Abs(p.y - c.y) - inner);
                    float d = Mathf.Min(Mathf.Min(dV, dH), dCenter);
                    float alpha = Mathf.Clamp01(0.8f - d);
                    if (alpha > 0.001f)
                    {
                        float distNorm = Mathf.Clamp01(Vector2.Distance(p, c) / outer);
                        Color col = Color.Lerp(primaryColor, secondaryColor, distNorm);
                        col.a = alpha;
                        pixels[y * size + x] = col;
                    }
                }
            }

            ApplyTexture(image, size, size, pixels, Vector4.zero, Image.Type.Simple);
        }

        private void BuildStatDodge(Image image)
        {
            const int size = 96;
            var pixels = new Color32[size * size];
            float halfThick = 5.0f;

            Vector2 aTop = new Vector2(20f, 70f);
            Vector2 aMid = new Vector2(42f, 48f);
            Vector2 aBot = new Vector2(20f, 26f);

            Vector2 bTop = new Vector2(48f, 70f);
            Vector2 bMid = new Vector2(70f, 48f);
            Vector2 bBot = new Vector2(48f, 26f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float dA = Mathf.Min(SegmentSdf(p, aTop, aMid), SegmentSdf(p, aMid, aBot)) - halfThick;
                    float dB = Mathf.Min(SegmentSdf(p, bTop, bMid), SegmentSdf(p, bMid, bBot)) - halfThick;
                    float aA = Mathf.Clamp01(0.8f - dA);
                    float aB = Mathf.Clamp01(0.8f - dB);
                    float alpha = Mathf.Max(aA, aB);
                    if (alpha > 0.001f)
                    {
                        Color col = aB >= aA ? primaryColor : secondaryColor;
                        col.a = alpha;
                        pixels[y * size + x] = col;
                    }
                }
            }

            ApplyTexture(image, size, size, pixels, Vector4.zero, Image.Type.Simple);
        }

        private void BuildStatAccuracy(Image image)
        {
            const int size = 96;
            var pixels = new Color32[size * size];
            Vector2 center = new Vector2(48f, 48f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float r = Vector2.Distance(p, center);
                    float dOuter = Mathf.Abs(r - 32f) - 3.6f;
                    float dMid = Mathf.Abs(r - 19f) - 3.4f;
                    float dCenter = r - 7.5f;
                    float d = Mathf.Min(dOuter, Mathf.Min(dMid, dCenter));
                    float alpha = Mathf.Clamp01(0.8f - d);
                    if (alpha > 0.001f)
                    {
                        Color col = dCenter < Mathf.Min(dOuter, dMid) ? primaryColor : Color.Lerp(secondaryColor, primaryColor, 0.55f);
                        col.a = alpha;
                        pixels[y * size + x] = col;
                    }
                }
            }

            ApplyTexture(image, size, size, pixels, Vector4.zero, Image.Type.Simple);
        }

        private void BuildNoticeBag(Image image)
        {
            const int size = 96;
            var pixels = new Color32[size * size];

            Vector2 bodyCenter = new Vector2(48f, 36f);
            Vector2 bodyHalf = new Vector2(28f, 22f);
            float bodyRadius = 8f;
            Vector2 handleCenter = new Vector2(48f, 58f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);

                    Vector2 q = new Vector2(Mathf.Abs(p.x - bodyCenter.x), Mathf.Abs(p.y - bodyCenter.y)) - (bodyHalf - new Vector2(bodyRadius, bodyRadius));
                    float dBody = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - bodyRadius;

                    float rHandle = Vector2.Distance(p, handleCenter);
                    float dHandle = p.y >= 56f ? (Mathf.Abs(rHandle - 16f) - 4.2f) : 999f;

                    float aBody = Mathf.Clamp01(0.8f - dBody);
                    float aHandle = Mathf.Clamp01(0.8f - dHandle);
                    float alpha = Mathf.Max(aBody, aHandle);
                    if (alpha > 0.001f)
                    {
                        Color col;
                        if (aBody >= aHandle)
                        {
                            float shade = Mathf.Clamp01((p.y - 14f) / 44f);
                            col = Color.Lerp(secondaryColor, primaryColor, shade);
                            float dClasp = Mathf.Max(Mathf.Abs(p.x - 48f) - 5f, Mathf.Abs(p.y - 46f) - 4f);
                            if (dClasp < 0f)
                            {
                                col = Color.Lerp(col, new Color(0.24f, 0.16f, 0.05f, 1f), 0.75f);
                            }
                        }
                        else
                        {
                            col = primaryColor;
                        }

                        col.a = alpha;
                        pixels[y * size + x] = col;
                    }
                }
            }

            ApplyTexture(image, size, size, pixels, Vector4.zero, Image.Type.Simple);
        }

        private void ApplyTexture(
            Image image,
            int width,
            int height,
            Color32[] pixels,
            Vector4 spriteBorder,
            Image.Type imageType)
        {
            _generatedTexture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            _generatedTexture.SetPixels32(pixels);
            _generatedTexture.Apply(false, true);

            _generatedSprite = Sprite.Create(
                _generatedTexture,
                new Rect(0, 0, width, height),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                spriteBorder);
            _generatedSprite.hideFlags = HideFlags.HideAndDontSave;

            image.sprite = _generatedSprite;
            image.type = imageType;
            image.color = Color.white;
        }

        private static float SegmentSdf(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(Vector2.Dot(ba, ba), 1e-5f));
            return (pa - ba * h).magnitude;
        }

        private static float TriangleSdf(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            Vector2 e0 = b - a, e1 = c - b, e2 = a - c;
            Vector2 v0 = p - a, v1 = p - b, v2 = p - c;

            Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Mathf.Max(Vector2.Dot(e0, e0), 1e-5f));
            Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Mathf.Max(Vector2.Dot(e1, e1), 1e-5f));
            Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Mathf.Max(Vector2.Dot(e2, e2), 1e-5f));

            float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
            Vector2 d = Vector2.Min(
                Vector2.Min(
                    new Vector2(Vector2.Dot(pq0, pq0), s * (v0.x * e0.y - v0.y * e0.x)),
                    new Vector2(Vector2.Dot(pq1, pq1), s * (v1.x * e1.y - v1.y * e1.x))),
                new Vector2(Vector2.Dot(pq2, pq2), s * (v2.x * e2.y - v2.y * e2.x)));

            return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
        }

        private void ReleaseResources()
        {
            if (_generatedSprite != null)
            {
                if (Application.isPlaying) Destroy(_generatedSprite);
                else DestroyImmediate(_generatedSprite);
                _generatedSprite = null;
            }

            if (_generatedTexture != null)
            {
                if (Application.isPlaying) Destroy(_generatedTexture);
                else DestroyImmediate(_generatedTexture);
                _generatedTexture = null;
            }
        }
    }
}
