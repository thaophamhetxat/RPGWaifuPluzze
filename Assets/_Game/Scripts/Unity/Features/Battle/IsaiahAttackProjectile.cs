using System;
using System.Collections.Generic;
using UnityEngine;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Runtime holy projectile spawned at Isaiah's hand during her ranged normal attack (Attack1).
    /// Flies along a gentle arc to the boss target, triggers onImpact once on arrival,
    /// auto-destroys cleanly, and never blocks UI input.
    /// </summary>
    public class IsaiahAttackProjectile : MonoBehaviour
    {
        public const float DefaultFlightSeconds = 0.4f;
        public const float DefaultWorldScale = 1.0f;
        public const float DefaultArcHeight = 0.35f;
        private const float MinFlightSeconds = 0.05f;

        private enum LayerKind
        {
            Aura = 0,
            Core = 1,
            Star = 2
        }

        private struct ProjectileLayer
        {
            public LayerKind Kind;
            public SpriteRenderer Renderer;
            public Transform Transform;
            public Color BaseColor;
            public float UnitScale;
        }

        private static int _activeCount;
        public static int ActiveProjectileCount => _activeCount;

        private readonly List<ProjectileLayer> _layers = new List<ProjectileLayer>(3);
        private Vector3 _startPosition;
        private Vector3 _targetPosition;
        private float _flightDuration = DefaultFlightSeconds;
        private float _worldScale = DefaultWorldScale;
        private float _arcHeight = DefaultArcHeight;
        private float _elapsed;
        private bool _isFinished;
        private bool _hasImpacted;
        private bool _countedActive;
        private Camera _camera;
        private Action _onImpact;

        public float FlightDuration => _flightDuration;
        public float Elapsed => _elapsed;
        public bool IsFinished => _isFinished;
        public bool HasImpacted => _hasImpacted;
        public Vector3 StartPosition => _startPosition;
        public Vector3 TargetPosition => _targetPosition;
        public int LayerCount => _layers.Count;

        /// <summary>
        /// Spawns a runtime holy projectile at startWorldPosition flying to targetWorldPosition.
        /// Returns null without creating a GameObject if all sprites are null.
        /// </summary>
        public static IsaiahAttackProjectile Spawn(
            Vector3 startWorldPosition,
            Vector3 targetWorldPosition,
            Sprite starSprite,
            Sprite lightSprite,
            Sprite waveSprite,
            Action onImpact = null,
            float flightDurationSeconds = DefaultFlightSeconds,
            float worldScale = DefaultWorldScale,
            float arcHeight = DefaultArcHeight,
            Camera referenceCamera = null)
        {
            if (starSprite == null && lightSprite == null && waveSprite == null)
            {
                Debug.LogWarning("[IsaiahAttackProjectile] All projectile sprites are null; skipping projectile spawn.");
                return null;
            }

            Camera cam = referenceCamera != null ? referenceCamera : Camera.main;

            GameObject root = new GameObject("IsaiahAttackProjectile_Runtime");
            root.transform.position = startWorldPosition;
            root.transform.rotation = cam != null ? cam.transform.rotation : Quaternion.identity;

            IsaiahAttackProjectile projectile = root.AddComponent<IsaiahAttackProjectile>();
            projectile.Initialize(
                startWorldPosition,
                targetWorldPosition,
                starSprite,
                lightSprite,
                waveSprite,
                onImpact,
                flightDurationSeconds,
                worldScale,
                arcHeight,
                cam);

            return projectile;
        }

        private void Initialize(
            Vector3 startWorldPosition,
            Vector3 targetWorldPosition,
            Sprite starSprite,
            Sprite lightSprite,
            Sprite waveSprite,
            Action onImpact,
            float flightDurationSeconds,
            float worldScale,
            float arcHeight,
            Camera cam)
        {
            _startPosition = startWorldPosition;
            _targetPosition = targetWorldPosition;
            _flightDuration = Mathf.Max(MinFlightSeconds, flightDurationSeconds);
            _worldScale = Mathf.Max(0.1f, worldScale);
            _arcHeight = Mathf.Max(0f, arcHeight);
            _elapsed = 0f;
            _isFinished = false;
            _hasImpacted = false;
            _camera = cam;
            _onImpact = onImpact;

            if (!_countedActive)
            {
                _activeCount++;
                _countedActive = true;
            }

            AddLayerIfPresent(LayerKind.Aura, "ProjectileAura", waveSprite, NormalAttackSlashEffect.IsaiahWindColor, 110);
            AddLayerIfPresent(LayerKind.Core, "ProjectileCore", lightSprite, NormalAttackSlashEffect.IsaiahTrailColor, 111);
            AddLayerIfPresent(LayerKind.Star, "ProjectileStar", starSprite, NormalAttackSlashEffect.IsaiahMainColor, 112);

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

            _layers.Add(new ProjectileLayer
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
        /// Advances projectile flight by deltaTime, triggers onImpact once on arrival,
        /// and destroys the runtime GameObject cleanly. Exposed for EditMode testing.
        /// </summary>
        public void AdvanceTime(float deltaTime)
        {
            if (_isFinished)
            {
                return;
            }

            _elapsed += Mathf.Max(0f, deltaTime);
            float t = Mathf.Clamp01(_elapsed / _flightDuration);
            EvaluateAtNormalizedTime(t);

            if (t >= 1f)
            {
                _isFinished = true;
                InvokeImpactOnce();
                DestroyRuntimeRoot();
            }
        }

        private void EvaluateAtNormalizedTime(float t)
        {
            Vector3 pos = Vector3.Lerp(_startPosition, _targetPosition, t);
            pos.y += Mathf.Sin(t * Mathf.PI) * _arcHeight;
            transform.position = pos;

            if (_camera != null)
            {
                transform.rotation = _camera.transform.rotation;
            }

            float alphaEnvelope = t < 0.12f ? Mathf.Clamp01(t / 0.12f) : 1f;
            float pulse = 1f + 0.15f * Mathf.Sin(t * Mathf.PI * 4f);

            for (int i = 0; i < _layers.Count; i++)
            {
                ProjectileLayer layer = _layers[i];
                if (layer.Transform == null || layer.Renderer == null)
                {
                    continue;
                }

                float scaleMult;
                float spinAngle;
                float alpha;

                switch (layer.Kind)
                {
                    case LayerKind.Aura:
                        scaleMult = 1.25f * pulse;
                        spinAngle = -240f * t;
                        alpha = 0.80f * alphaEnvelope;
                        break;

                    case LayerKind.Core:
                        scaleMult = 0.90f * (0.95f + 0.10f * pulse);
                        spinAngle = 120f * t;
                        alpha = 0.95f * alphaEnvelope;
                        break;

                    default: // Star
                        scaleMult = 0.85f * pulse;
                        spinAngle = 360f * t;
                        alpha = alphaEnvelope;
                        break;
                }

                layer.Transform.localRotation = Quaternion.Euler(0f, 0f, spinAngle);
                layer.Transform.localScale = Vector3.one * (layer.UnitScale * scaleMult);

                Color c = layer.BaseColor;
                c.a = layer.BaseColor.a * alpha;
                layer.Renderer.color = c;
            }
        }

        private void InvokeImpactOnce()
        {
            if (_hasImpacted)
            {
                return;
            }

            _hasImpacted = true;
            Action callback = _onImpact;
            _onImpact = null;
            callback?.Invoke();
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
