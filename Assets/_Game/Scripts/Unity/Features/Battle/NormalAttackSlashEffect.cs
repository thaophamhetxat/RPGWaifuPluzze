using System.Collections.Generic;
using UnityEngine;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Shared runtime Sprite-animation slash effect for Hero Normal Attack (Attack1).
    /// Renders up to 3 ice-white/ice-blue layered SpriteRenderers (MainSlash, BladeTrail, WindTrail)
    /// at the boss hit point, auto-destroys when duration completes, and never blocks UI input.
    /// </summary>
    public class NormalAttackSlashEffect : MonoBehaviour
    {
        public const float DefaultDurationSeconds = 0.8f;
        public const float DefaultWorldScale = 2.2f;
        private const float MinDurationSeconds = 0.05f;

        // Ice-white / pale ice-blue palette matching Hero sword aura (never red).
        public static readonly Color MainSlashColor = new Color(0.92f, 0.98f, 1.00f, 1.00f);
        public static readonly Color BladeTrailColor = new Color(0.55f, 0.88f, 1.00f, 0.95f);
        public static readonly Color WindSlashColor = new Color(0.76f, 0.95f, 1.00f, 0.85f);

        // Holy white / pale gold palette for Isaiah (never red).
        public static readonly Color IsaiahMainColor = new Color(1.00f, 0.99f, 0.90f, 1.00f);
        public static readonly Color IsaiahTrailColor = new Color(1.00f, 0.93f, 0.68f, 0.95f);
        public static readonly Color IsaiahWindColor = new Color(1.00f, 0.95f, 0.78f, 0.85f);

        private enum LayerKind
        {
            MainSlash = 0,
            BladeTrail = 1,
            WindTrail = 2
        }

        private struct SlashLayer
        {
            public LayerKind Kind;
            public SpriteRenderer Renderer;
            public Transform Transform;
            public Color BaseColor;
            public float UnitScale;
        }

        private static int _activeCount;
        public static int ActiveEffectCount => _activeCount;

        private readonly List<SlashLayer> _layers = new List<SlashLayer>(3);
        private float _duration = DefaultDurationSeconds;
        private float _worldScale = DefaultWorldScale;
        private float _elapsed;
        private float _facingSign = 1f;
        private bool _isFinished;
        private bool _countedActive;

        public float Duration => _duration;
        public float Elapsed => _elapsed;
        public bool IsFinished => _isFinished;
        public int LayerCount => _layers.Count;
        public float FacingSign => _facingSign;
        public string EffectTag { get; private set; } = "Hero";

        /// <summary>
        /// Projects a UI RectTransform center (e.g., BossPlaceholderPanel) into world space
        /// on a plane slightly in front of targetPlaneZ so 3D SpriteRenderers stay visible.
        /// </summary>
        public static Vector3 ResolveRectTransformWorldPosition(
            RectTransform targetRect,
            float targetPlaneZ,
            Camera referenceCamera = null,
            float towardsCameraOffset = 0.35f)
        {
            if (targetRect == null)
            {
                return new Vector3(0f, 0f, targetPlaneZ);
            }

            Vector3 rectCenterWorld = targetRect.TransformPoint(targetRect.rect.center);
            Canvas canvas = targetRect.GetComponentInParent<Canvas>();
            Camera cam = referenceCamera != null ? referenceCamera : Camera.main;
            Camera uiCam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? (canvas.worldCamera != null ? canvas.worldCamera : cam)
                : null;

            if (cam != null)
            {
                Vector2 screenPt = RectTransformUtility.WorldToScreenPoint(uiCam, rectCenterWorld);
                float planeDist = Mathf.Max(0.5f, Mathf.Abs(targetPlaneZ - cam.transform.position.z) - towardsCameraOffset);
                return cam.ScreenToWorldPoint(new Vector3(screenPt.x, screenPt.y, planeDist));
            }

            return rectCenterWorld;
        }

        /// <summary>
        /// Spawns a runtime NormalAttackSlashEffect projected onto a UI RectTransform target.
        /// </summary>
        public static NormalAttackSlashEffect SpawnAtRectTransform(
            RectTransform targetRect,
            float targetPlaneZ,
            Vector3 attackDirection,
            Sprite mainSlashSprite,
            Sprite bladeTrailSprite,
            Sprite windTrailSprite,
            float durationSeconds = DefaultDurationSeconds,
            float worldScale = DefaultWorldScale,
            Camera referenceCamera = null,
            float towardsCameraOffset = 0.35f)
        {
            Vector3 worldPos = ResolveRectTransformWorldPosition(
                targetRect,
                targetPlaneZ,
                referenceCamera,
                towardsCameraOffset);

            return Spawn(
                worldPos,
                attackDirection,
                mainSlashSprite,
                bladeTrailSprite,
                windTrailSprite,
                durationSeconds,
                worldScale,
                referenceCamera);
        }

        /// <summary>
        /// Spawns a runtime NormalAttackSlashEffect at a world position oriented to face the camera.
        /// Returns null without creating a GameObject if all sprites are null.
        /// </summary>
        public static NormalAttackSlashEffect Spawn(
            Vector3 worldPosition,
            Vector3 attackDirection,
            Sprite mainSlashSprite,
            Sprite bladeTrailSprite,
            Sprite windTrailSprite,
            float durationSeconds = DefaultDurationSeconds,
            float worldScale = DefaultWorldScale,
            Camera referenceCamera = null,
            Color? mainColor = null,
            Color? trailColor = null,
            Color? windColor = null,
            int sortingOrderOffset = 0,
            string effectTag = "Hero")
        {
            if (mainSlashSprite == null && bladeTrailSprite == null && windTrailSprite == null)
            {
                Debug.LogWarning("[NormalAttackSlashEffect] All Attack1 sprites are null; skipping effect spawn.");
                return null;
            }

            Camera cam = referenceCamera != null ? referenceCamera : Camera.main;
            float facingSign;
            if (cam != null)
            {
                float dot = Vector3.Dot(attackDirection, cam.transform.right);
                facingSign = dot < -0.001f ? -1f : 1f;
            }
            else
            {
                facingSign = attackDirection.x < -0.001f ? -1f : 1f;
            }

            GameObject root = new GameObject("NormalAttackSlashEffect_Runtime");
            root.transform.position = worldPosition;
            root.transform.rotation = cam != null ? cam.transform.rotation : Quaternion.identity;
            root.transform.localScale = new Vector3(facingSign, 1f, 1f);

            NormalAttackSlashEffect effect = root.AddComponent<NormalAttackSlashEffect>();
            effect.Initialize(
                mainSlashSprite,
                bladeTrailSprite,
                windTrailSprite,
                durationSeconds,
                worldScale,
                facingSign,
                mainColor ?? MainSlashColor,
                trailColor ?? BladeTrailColor,
                windColor ?? WindSlashColor,
                sortingOrderOffset,
                string.IsNullOrEmpty(effectTag) ? "Hero" : effectTag);

            return effect;
        }

        private void Initialize(
            Sprite mainSlashSprite,
            Sprite bladeTrailSprite,
            Sprite windTrailSprite,
            float durationSeconds,
            float worldScale,
            float facingSign,
            Color mainColor,
            Color trailColor,
            Color windColor,
            int sortingOrderOffset,
            string effectTag)
        {
            _duration = Mathf.Max(MinDurationSeconds, durationSeconds);
            _worldScale = Mathf.Max(0.1f, worldScale);
            _elapsed = 0f;
            _facingSign = facingSign;
            _isFinished = false;
            EffectTag = effectTag;

            if (!_countedActive)
            {
                _activeCount++;
                _countedActive = true;
            }

            AddLayerIfPresent(LayerKind.WindTrail, "WindTrail", windTrailSprite, windColor, 100 + sortingOrderOffset);
            AddLayerIfPresent(LayerKind.BladeTrail, "BladeTrail", bladeTrailSprite, trailColor, 101 + sortingOrderOffset);
            AddLayerIfPresent(LayerKind.MainSlash, "MainSlash", mainSlashSprite, mainColor, 102 + sortingOrderOffset);

            EvaluateAtNormalizedTime(0f);
        }

        private void AddLayerIfPresent(LayerKind kind, string childName, Sprite sprite, Color baseColor, int sortingOrder)
        {
            if (sprite == null)
            {
                return;
            }

            GameObject child = new GameObject(childName);
            child.transform.SetParent(transform, false);

            SpriteRenderer sr = child.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = baseColor;
            sr.sortingOrder = sortingOrder;

            float maxExtent = Mathf.Max(0.01f, Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y));
            float unitScale = _worldScale / maxExtent;

            _layers.Add(new SlashLayer
            {
                Kind = kind,
                Renderer = sr,
                Transform = child.transform,
                BaseColor = baseColor,
                UnitScale = unitScale
            });
        }

        private void Update()
        {
            AdvanceTime(Time.deltaTime);
        }

        /// <summary>
        /// Advances the slash animation by deltaTime and destroys the runtime GameObject on completion.
        /// Exposed for deterministic EditMode lifecycle and leak testing.
        /// </summary>
        public void AdvanceTime(float deltaTime)
        {
            if (_isFinished)
            {
                return;
            }

            if (deltaTime > 0f)
            {
                _elapsed += deltaTime;
            }

            float t = Mathf.Clamp01(_elapsed / _duration);
            EvaluateAtNormalizedTime(t);

            if (_elapsed >= _duration)
            {
                _isFinished = true;
                DestroyRuntimeRoot();
            }
        }

        private void EvaluateAtNormalizedTime(float t)
        {
            for (int i = 0; i < _layers.Count; i++)
            {
                SlashLayer layer = _layers[i];
                if (layer.Renderer == null || layer.Transform == null)
                {
                    continue;
                }

                switch (layer.Kind)
                {
                    case LayerKind.MainSlash:
                        EvaluateMainSlash(layer, t);
                        break;
                    case LayerKind.BladeTrail:
                        EvaluateBladeTrail(layer, t);
                        break;
                    case LayerKind.WindTrail:
                        EvaluateWindTrail(layer, t);
                        break;
                }
            }
        }

        private static void EvaluateMainSlash(SlashLayer layer, float t)
        {
            float scaleMult = t < 0.35f
                ? Mathf.Lerp(0.55f, 1.18f, EaseOutCubic(t / 0.35f))
                : Mathf.Lerp(1.18f, 1.30f, (t - 0.35f) / 0.65f);

            float angleZ = Mathf.Lerp(28f, -22f, EaseOutCubic(t));
            float alpha = ComputeAlphaEnvelope(t, 0.10f, 0.35f, 0.85f);

            float s = layer.UnitScale * scaleMult;
            layer.Transform.localScale = new Vector3(s, s, 1f);
            layer.Transform.localRotation = Quaternion.Euler(0f, 0f, angleZ);
            SetLayerAlpha(layer, alpha);
        }

        private void EvaluateBladeTrail(SlashLayer layer, float t)
        {
            float ease = EaseOutCubic(t);
            float scaleX = 1.35f * layer.UnitScale * Mathf.Lerp(0.65f, 1.15f, ease);
            float scaleY = 0.68f * layer.UnitScale * Mathf.Lerp(1.0f, 0.55f, t);
            float posX = Mathf.Lerp(-0.18f * _worldScale, 0.22f * _worldScale, ease);
            float alpha = ComputeAlphaEnvelope(t, 0.08f, 0.22f, 0.65f);

            layer.Transform.localPosition = new Vector3(posX, 0f, 0f);
            layer.Transform.localScale = new Vector3(scaleX, scaleY, 1f);
            layer.Transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
            SetLayerAlpha(layer, alpha);
        }

        private static void EvaluateWindTrail(SlashLayer layer, float t)
        {
            float scaleMult = Mathf.Lerp(0.72f, 1.55f, EaseOutCubic(t));
            float angleZ = Mathf.Lerp(18f, -34f, EaseOutCubic(t));
            float alpha = ComputeAlphaEnvelope(t, 0.14f, 0.32f, 1.00f);

            float s = layer.UnitScale * scaleMult;
            layer.Transform.localScale = new Vector3(s, s, 1f);
            layer.Transform.localRotation = Quaternion.Euler(0f, 0f, angleZ);
            SetLayerAlpha(layer, alpha);
        }

        private static void SetLayerAlpha(SlashLayer layer, float envelopeAlpha)
        {
            Color c = layer.BaseColor;
            c.a = layer.BaseColor.a * Mathf.Clamp01(envelopeAlpha);
            layer.Renderer.color = c;
        }

        private static float ComputeAlphaEnvelope(float t, float fadeInEnd, float fadeOutStart, float fadeOutEnd)
        {
            if (t <= fadeInEnd)
            {
                return fadeInEnd > 0f ? Mathf.Clamp01(t / fadeInEnd) : 1f;
            }

            if (t <= fadeOutStart)
            {
                return 1f;
            }

            if (t >= fadeOutEnd)
            {
                return 0f;
            }

            return 1f - Mathf.Clamp01((t - fadeOutStart) / Mathf.Max(0.001f, fadeOutEnd - fadeOutStart));
        }

        private static float EaseOutCubic(float t)
        {
            float inv = 1f - Mathf.Clamp01(t);
            return 1f - inv * inv * inv;
        }

        private void DestroyRuntimeRoot()
        {
            ReleaseActiveCount();
            if (Application.isPlaying)
            {
                Destroy(gameObject);
            }
            else
            {
                DestroyImmediate(gameObject);
            }
        }

        private void OnDestroy()
        {
            ReleaseActiveCount();
        }

        private void ReleaseActiveCount()
        {
            if (_countedActive)
            {
                _activeCount = Mathf.Max(0, _activeCount - 1);
                _countedActive = false;
            }
        }
    }
}
