using UnityEngine;
using UnityEngine.UI;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Generates an anti-aliased rounded rectangle, pill, or circle Sprite with optional
    /// vertical gradient and border onto an attached UI Image.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Image))]
    public class MainHallRoundedPanel : MonoBehaviour
    {
        [SerializeField] private float cornerRadius = 24f;
        [SerializeField] private float borderWidth = 2f;
        [SerializeField] private Color topColor = new Color32(0x0E, 0x0D, 0x10, 190);
        [SerializeField] private Color midColor = new Color32(0x16, 0x15, 0x1A, 190);
        [SerializeField] private Color bottomColor = new Color32(0x2A, 0x28, 0x2E, 190);
        [SerializeField] private Color borderColor = new Color32(0xDE, 0xBA, 0x6A, 255);

        private Texture2D _generatedTexture;
        private Sprite _generatedSprite;
        private Vector2Int _lastSize;

        public void Configure(
            float radius,
            float border,
            Color top,
            Color mid,
            Color bottom,
            Color borderCol)
        {
            cornerRadius = radius;
            borderWidth = border;
            topColor = top;
            midColor = mid;
            bottomColor = bottom;
            borderColor = borderCol;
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

            int width = Mathf.Clamp(Mathf.RoundToInt(rt.rect.width), 8, 1024);
            int height = Mathf.Clamp(Mathf.RoundToInt(rt.rect.height), 8, 1024);
            if (width <= 8 || height <= 8)
            {
                width = Mathf.Clamp(Mathf.RoundToInt(rt.sizeDelta.x), 8, 1024);
                height = Mathf.Clamp(Mathf.RoundToInt(rt.sizeDelta.y), 8, 1024);
            }

            _lastSize = new Vector2Int(width, height);
            ReleaseResources();

            _generatedTexture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };

            float halfW = width * 0.5f;
            float halfH = height * 0.5f;
            float r = Mathf.Clamp(cornerRadius, 0f, Mathf.Min(halfW, halfH));
            float innerHalfW = halfW - r;
            float innerHalfH = halfH - r;

            var pixels = new Color32[width * height];

            for (int y = 0; y < height; y++)
            {
                // y = 0 is bottom in Texture2D, y = height - 1 is top
                float v = height > 1 ? 1f - (float)y / (height - 1) : 0.5f;
                Color fill = v < 0.5f
                    ? Color.Lerp(topColor, midColor, v * 2f)
                    : Color.Lerp(midColor, bottomColor, (v - 0.5f) * 2f);

                float py = Mathf.Abs((y + 0.5f) - halfH) - innerHalfH;
                float qy = Mathf.Max(py, 0f);

                for (int x = 0; x < width; x++)
                {
                    float px = Mathf.Abs((x + 0.5f) - halfW) - innerHalfW;
                    float qx = Mathf.Max(px, 0f);

                    float dist = Mathf.Sqrt(qx * qx + qy * qy) + Mathf.Min(Mathf.Max(px, py), 0f) - r;
                    // Outer anti-aliased coverage (inside is dist <= 0)
                    float outerAlpha = Mathf.Clamp01(0.5f - dist);

                    if (outerAlpha <= 0f)
                    {
                        pixels[y * width + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color finalColor;
                    if (borderWidth > 0f)
                    {
                        // Inner edge of border is at dist = -borderWidth
                        float borderMix = Mathf.Clamp01(0.5f - (-borderWidth - dist));
                        finalColor = Color.Lerp(fill, borderColor, borderMix);
                        finalColor.a *= outerAlpha;
                    }
                    else
                    {
                        finalColor = fill;
                        finalColor.a *= outerAlpha;
                    }

                    pixels[y * width + x] = finalColor;
                }
            }

            _generatedTexture.SetPixels32(pixels);
            _generatedTexture.Apply(false, true);

            _generatedSprite = Sprite.Create(
                _generatedTexture,
                new Rect(0, 0, width, height),
                new Vector2(0.5f, 0.5f),
                100f);
            _generatedSprite.hideFlags = HideFlags.HideAndDontSave;

            image.sprite = _generatedSprite;
            image.type = Image.Type.Simple;
            image.color = Color.white;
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
