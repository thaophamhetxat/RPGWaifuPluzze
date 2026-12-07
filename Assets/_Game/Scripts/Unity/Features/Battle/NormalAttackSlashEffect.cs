using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Shared runtime ParticleSystem slash effect for Hero Normal Attack (Attack1).
    /// Supports Rebel Clause's 3-hit sweeping combo (Hit 1/2/3 measured from KR reference video, ~0.20s per hit)
    /// while preserving the legacy 3-layer burst behavior for critical hits and Isaiah.
    /// </summary>
    public class NormalAttackSlashEffect : MonoBehaviour
    {
        public const float DefaultDurationSeconds = 0.20f;
        public const float DefaultWorldScale = 2.4f;
        public const float CritFallbackDurationSeconds = 0.80f;
        public const float CritFallbackWorldScale = 2.2f;
        private const float MinDurationSeconds = 0.05f;
        private const float SweepActiveFraction = 0.68f;

        // Measured KR video tints on Attack1_1 white-on-black mask textures (Hit 1/2/3).
        public static readonly Color Hit1SlashTint = new Color(0.95f, 0.98f, 1.00f, 1.00f);
        public static readonly Color Hit2SlashTint = new Color(0.38f, 0.34f, 0.76f, 1.00f);
        public static readonly Color Hit3SlashTint = new Color(0.40f, 0.38f, 0.62f, 1.00f);
        public static readonly Color SlashEdgeHighlightColor = Color.white;

        // Bright red palette for critical hits (untouched legacy behavior).
        public static readonly Color CritSlashColor = new Color(1.00f, 0.25f, 0.20f, 1.00f);

        // Holy white / pale gold palette for Isaiah (untouched legacy behavior).
        public static readonly Color IsaiahMainColor = new Color(1.00f, 0.99f, 0.90f, 1.00f);
        public static readonly Color IsaiahTrailColor = new Color(1.00f, 0.93f, 0.68f, 0.95f);
        public static readonly Color IsaiahWindColor = new Color(1.00f, 0.95f, 0.78f, 0.85f);

        public readonly struct SlashHitConfig
        {
            public readonly int HitIndex;
            public readonly Color BodyTint;
            public readonly Color EdgeTint;
            public readonly Vector3 P0;
            public readonly Vector3 P1;
            public readonly Vector3 P2;
            public readonly float StartAngleDeg;
            public readonly float EndAngleDeg;
            public readonly float ArcRadiusFactor;
            public readonly float ArcDegrees;
            public readonly float BodyWidthFactor;
            public readonly float EdgeWidthFactor;
            public readonly Vector3 SparkleOffsetNormalized;

            public SlashHitConfig(
                int hitIndex,
                Color bodyTint,
                Color edgeTint,
                Vector3 p0,
                Vector3 p1,
                Vector3 p2,
                float startAngleDeg,
                float endAngleDeg,
                float arcRadiusFactor,
                float arcDegrees,
                float bodyWidthFactor,
                float edgeWidthFactor,
                Vector3 sparkleOffsetNormalized)
            {
                HitIndex = hitIndex;
                BodyTint = bodyTint;
                EdgeTint = edgeTint;
                P0 = p0;
                P1 = p1;
                P2 = p2;
                StartAngleDeg = startAngleDeg;
                EndAngleDeg = endAngleDeg;
                ArcRadiusFactor = arcRadiusFactor;
                ArcDegrees = arcDegrees;
                BodyWidthFactor = bodyWidthFactor;
                EdgeWidthFactor = edgeWidthFactor;
                SparkleOffsetNormalized = sparkleOffsetNormalized;
            }
        }

        private static readonly SlashHitConfig Hit1Config = new SlashHitConfig(
            hitIndex: 1,
            bodyTint: Hit1SlashTint,
            edgeTint: Hit1SlashTint,
            p0: new Vector3(-0.48f, 0.02f, 0f),
            p1: new Vector3(-0.08f, 0.05f, 0f),
            p2: new Vector3(0.28f, -0.02f, 0f),
            startAngleDeg: -6f,
            endAngleDeg: 4f,
            arcRadiusFactor: 0.36f,
            arcDegrees: 68f,
            bodyWidthFactor: 0.18f,
            edgeWidthFactor: 0.10f,
            sparkleOffsetNormalized: new Vector3(0.02f, 0.02f, 0f));

        private static readonly SlashHitConfig Hit2Config = new SlashHitConfig(
            hitIndex: 2,
            bodyTint: Hit2SlashTint,
            edgeTint: SlashEdgeHighlightColor,
            p0: new Vector3(-0.44f, 0.42f, 0f),
            p1: new Vector3(0.06f, 0.48f, 0f),
            p2: new Vector3(0.26f, -0.16f, 0f),
            startAngleDeg: 52f,
            endAngleDeg: -48f,
            arcRadiusFactor: 0.52f,
            arcDegrees: 132f,
            bodyWidthFactor: 0.30f,
            edgeWidthFactor: 0.12f,
            sparkleOffsetNormalized: new Vector3(0.04f, 0.04f, 0f));

        private static readonly SlashHitConfig Hit3Config = new SlashHitConfig(
            hitIndex: 3,
            bodyTint: Hit3SlashTint,
            edgeTint: SlashEdgeHighlightColor,
            p0: new Vector3(-0.46f, -0.32f, 0f),
            p1: new Vector3(-0.02f, -0.38f, 0f),
            p2: new Vector3(0.30f, -0.10f, 0f),
            startAngleDeg: -54f,
            endAngleDeg: 38f,
            arcRadiusFactor: 0.54f,
            arcDegrees: 138f,
            bodyWidthFactor: 0.32f,
            edgeWidthFactor: 0.13f,
            sparkleOffsetNormalized: new Vector3(0.05f, -0.14f, 0f));

        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int SurfaceId = Shader.PropertyToID("_Surface");
        private static readonly int BlendId = Shader.PropertyToID("_Blend");
        private static readonly int BlendOpId = Shader.PropertyToID("_BlendOp");
        private static readonly int SrcBlendId = Shader.PropertyToID("_SrcBlend");
        private static readonly int DstBlendId = Shader.PropertyToID("_DstBlend");
        private static readonly int SrcBlendAlphaId = Shader.PropertyToID("_SrcBlendAlpha");
        private static readonly int DstBlendAlphaId = Shader.PropertyToID("_DstBlendAlpha");
        private static readonly int ZWriteId = Shader.PropertyToID("_ZWrite");
        private static readonly int CullId = Shader.PropertyToID("_Cull");

        private static int _activeCount;
        public static int ActiveEffectCount => _activeCount;

        private readonly List<ParticleSystem> _systems = new List<ParticleSystem>(3);
        private readonly List<Material> _runtimeMaterials = new List<Material>(3);
        private Transform _sweepRig;
        private float _duration = DefaultDurationSeconds;
        private float _worldScale = DefaultWorldScale;
        private float _elapsed;
        private float _facingSign = 1f;
        private bool _isFinished;
        private bool _countedActive;

        public float Duration => _duration;
        public float Elapsed => _elapsed;
        public bool IsFinished => _isFinished;
        public int LayerCount => _systems.Count;
        public int ParticleSystemCount => _systems.Count;
        public float FacingSign => _facingSign;
        public string EffectTag { get; private set; } = "Hero";
        public bool IsCrit { get; private set; }
        public int HitIndex { get; private set; } = 1;
        public bool UsesSweepArc { get; private set; }
        public Transform SweepRigTransform => _sweepRig;
        public SlashHitConfig ActiveHitConfig { get; private set; }
        public Color ResolvedMainColor { get; private set; }
        public Color ResolvedTrailColor { get; private set; }
        public Color ResolvedWindColor { get; private set; }

        /// <summary>
        /// Returns the measured per-hit configuration for Rebel Clause's 3-hit normal attack combo (1..3).
        /// </summary>
        public static SlashHitConfig GetHitConfig(int hitIndex)
        {
            switch (Mathf.Clamp(hitIndex, 1, 3))
            {
                case 2:
                    return Hit2Config;
                case 3:
                    return Hit3Config;
                default:
                    return Hit1Config;
            }
        }

        /// <summary>
        /// Evaluates the local-space Bézier sweep position along the active hit trajectory for normalizedSweepT in [0, 1].
        /// </summary>
        public Vector3 EvaluateSweepLocalPosition(float normalizedSweepT)
        {
            float u = Mathf.Clamp01(normalizedSweepT);
            float oneMinusU = 1f - u;
            Vector3 raw = (oneMinusU * oneMinusU) * ActiveHitConfig.P0
                + (2f * oneMinusU * u) * ActiveHitConfig.P1
                + (u * u) * ActiveHitConfig.P2;
            return ScaleHitVector(raw);
        }

        /// <summary>
        /// Projects a UI RectTransform center into world space on a plane slightly in front of targetPlaneZ.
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
            float towardsCameraOffset = 0.35f,
            bool isCrit = false,
            int hitIndex = 1)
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
                referenceCamera,
                isCrit: isCrit,
                hitIndex: hitIndex);
        }

        /// <summary>
        /// Spawns a runtime ParticleSystem NormalAttackSlashEffect at worldPosition oriented to face the camera.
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
            string effectTag = "Hero",
            bool isCrit = false,
            int hitIndex = 1)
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

            string resolvedTag = string.IsNullOrEmpty(effectTag) ? "Hero" : effectTag;
            int normalizedHitIndex = Mathf.Clamp(hitIndex, 1, 3);
            bool isIsaiah = string.Equals(resolvedTag, "Isaiah", StringComparison.OrdinalIgnoreCase);

            if (isCrit)
            {
                if (Mathf.Approximately(durationSeconds, DefaultDurationSeconds))
                {
                    durationSeconds = CritFallbackDurationSeconds;
                }

                if (Mathf.Approximately(worldScale, DefaultWorldScale))
                {
                    worldScale = CritFallbackWorldScale;
                }
            }

            Vector3 spawnPosition = worldPosition;
            if (!isCrit && !isIsaiah)
            {
                // Shift toward hero-facing torso so bossRenderer.bounds.center (skewed toward wolf tail) lands on torso inside 1080x2400 view.
                Vector3 screenRight = cam != null ? cam.transform.right : Vector3.right;
                spawnPosition -= screenRight * (0.28f * worldScale * facingSign);
            }

            GameObject root = new GameObject("NormalAttackSlashEffect_Runtime");
            root.transform.position = spawnPosition;
            root.transform.rotation = cam != null ? cam.transform.rotation : Quaternion.identity;
            root.transform.localScale = Vector3.one;

            Color defaultMain;
            Color defaultTrail;
            Color defaultWind;

            if (isCrit)
            {
                defaultMain = CritSlashColor;
                defaultTrail = CritSlashColor;
                defaultWind = CritSlashColor;
            }
            else if (isIsaiah)
            {
                defaultMain = IsaiahMainColor;
                defaultTrail = IsaiahTrailColor;
                defaultWind = IsaiahWindColor;
            }
            else
            {
                SlashHitConfig cfg = GetHitConfig(normalizedHitIndex);
                defaultMain = cfg.BodyTint;
                defaultTrail = cfg.EdgeTint;
                defaultWind = SlashEdgeHighlightColor;
            }

            NormalAttackSlashEffect effect = root.AddComponent<NormalAttackSlashEffect>();
            effect.Initialize(
                mainSlashSprite,
                bladeTrailSprite,
                windTrailSprite,
                durationSeconds,
                worldScale,
                facingSign,
                mainColor ?? defaultMain,
                trailColor ?? defaultTrail,
                windColor ?? defaultWind,
                sortingOrderOffset,
                resolvedTag,
                isCrit,
                normalizedHitIndex);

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
            string effectTag,
            bool isCrit,
            int hitIndex = 1)
        {
            _duration = Mathf.Max(MinDurationSeconds, durationSeconds);
            _worldScale = Mathf.Max(0.1f, worldScale);
            _elapsed = 0f;
            _facingSign = facingSign;
            _isFinished = false;
            EffectTag = effectTag;
            IsCrit = isCrit;
            HitIndex = Mathf.Clamp(hitIndex, 1, 3);
            ResolvedMainColor = mainColor;
            ResolvedTrailColor = trailColor;
            ResolvedWindColor = windColor;

            if (!_countedActive)
            {
                _activeCount++;
                _countedActive = true;
            }

            bool useLegacyEffect = isCrit || string.Equals(effectTag, "Isaiah", StringComparison.OrdinalIgnoreCase);
            if (useLegacyEffect)
            {
                UsesSweepArc = false;

                if (windTrailSprite != null)
                {
                    CreateWindTrailSystem(windTrailSprite.texture, windColor, 100 + sortingOrderOffset);
                }

                Sprite trailSource = bladeTrailSprite != null ? bladeTrailSprite : mainSlashSprite;
                if (trailSource != null)
                {
                    CreateBladeTrailSystem(trailSource.texture, trailColor, 101 + sortingOrderOffset);
                }

                Sprite mainSource = mainSlashSprite != null ? mainSlashSprite : bladeTrailSprite;
                if (mainSource != null)
                {
                    CreateMainSlashSystem(mainSource.texture, mainColor, 102 + sortingOrderOffset);
                }
            }
            else
            {
                UsesSweepArc = true;
                ActiveHitConfig = GetHitConfig(HitIndex);

                GameObject rigGo = new GameObject("SlashSweepRig");
                rigGo.transform.SetParent(transform, false);
                _sweepRig = rigGo.transform;
                UpdateSweepRig(0f);

                Sprite bodySource = bladeTrailSprite != null
                    ? bladeTrailSprite
                    : (mainSlashSprite != null ? mainSlashSprite : windTrailSprite);
                if (bodySource != null)
                {
                    CreateSlashBodyArcSystem(bodySource.texture, mainColor, ActiveHitConfig, 101 + sortingOrderOffset);
                }

                Sprite edgeSource = mainSlashSprite != null
                    ? mainSlashSprite
                    : (bladeTrailSprite != null ? bladeTrailSprite : windTrailSprite);
                if (edgeSource != null)
                {
                    CreateSlashEdgeArcSystem(edgeSource.texture, trailColor, ActiveHitConfig, 102 + sortingOrderOffset);
                }

                Sprite sparkleSource = windTrailSprite != null
                    ? windTrailSprite
                    : (mainSlashSprite != null ? mainSlashSprite : bladeTrailSprite);
                if (sparkleSource != null)
                {
                    CreateImpactSparkleSystem(sparkleSource.texture, windColor, ActiveHitConfig, 103 + sortingOrderOffset);
                }
            }

            StartSystems();
        }

        private void StartSystems()
        {
            for (int i = 0; i < _systems.Count; i++)
            {
                ParticleSystem ps = _systems[i];
                if (ps == null)
                {
                    continue;
                }

                if (Application.isPlaying)
                {
                    ps.Play(false);
                }
                else
                {
                    ps.Simulate(0.001f, false, true, false);
                }
            }
        }

        private Vector3 ScaleHitVector(Vector3 normalized)
        {
            return new Vector3(
                normalized.x * _facingSign * _worldScale,
                normalized.y * _worldScale,
                normalized.z * _worldScale);
        }

        private void UpdateSweepRig(float elapsed)
        {
            if (_sweepRig == null)
            {
                return;
            }

            float sweepDuration = Mathf.Max(0.03f, _duration * SweepActiveFraction);
            float t = Mathf.Clamp01(elapsed / sweepDuration);
            float eased = 1f - (1f - t) * (1f - t);

            _sweepRig.localPosition = EvaluateSweepLocalPosition(eased);
            float zAngle = Mathf.Lerp(ActiveHitConfig.StartAngleDeg, ActiveHitConfig.EndAngleDeg, eased) * _facingSign;
            _sweepRig.localRotation = Quaternion.Euler(0f, 0f, zAngle);
        }

        private void CreateSlashBodyArcSystem(Texture2D tex, Color color, SlashHitConfig cfg, int sortingOrder)
        {
            // Center the circle backward inside the sweep rig so the leading crescent blade lands across the boss torso inside the viewport.
            Vector3 arcCenterOffset = new Vector3(-cfg.ArcRadiusFactor * _worldScale * _facingSign * 0.78f, 0f, 0f);
            ParticleSystem ps = CreateChildParticleSystem("SlashBodyArc", arcCenterOffset, _sweepRig);

            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = _duration;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = _duration * 0.96f;
            main.startSpeed = 0.20f * _worldScale;
            main.startSize = cfg.BodyWidthFactor * _worldScale;
            main.startColor = color;
            main.maxParticles = 44;

            ConfigureSingleBurst(ps, 36);

            float forwardCenterDeg = _facingSign >= 0f ? 0f : 180f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = cfg.ArcRadiusFactor * _worldScale;
            shape.radiusThickness = 0.06f;
            shape.arc = cfg.ArcDegrees;
            shape.arcMode = ParticleSystemShapeMultiModeValue.BurstSpread;
            shape.alignToDirection = true;
            shape.rotation = new Vector3(0f, 0f, forwardCenterDeg - cfg.ArcDegrees * 0.5f);

            ConfigureSizeCurve(ps, new[]
            {
                new Keyframe(0.00f, 0.88f),
                new Keyframe(0.25f, 1.15f),
                new Keyframe(0.72f, 1.00f),
                new Keyframe(1.00f, 0.00f)
            });

            ConfigureSlashFadeGradient(ps, color, 0.02f, 0.66f);

            Material mat = CreateAlphaBlendParticleMaterial(tex);
            ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.alignment = ParticleSystemRenderSpace.Local;
            renderer.sharedMaterial = mat;
            renderer.sortingOrder = sortingOrder;

            _systems.Add(ps);
        }

        private void CreateSlashEdgeArcSystem(Texture2D tex, Color color, SlashHitConfig cfg, int sortingOrder)
        {
            Vector3 arcCenterOffset = new Vector3(-cfg.ArcRadiusFactor * _worldScale * _facingSign * 0.78f, 0f, 0f);
            ParticleSystem ps = CreateChildParticleSystem("SlashEdgeArc", arcCenterOffset, _sweepRig);

            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = _duration;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = _duration * 0.94f;
            main.startSpeed = 0.16f * _worldScale;
            main.startSize = cfg.EdgeWidthFactor * _worldScale;
            main.startColor = color;
            main.maxParticles = 40;

            ConfigureSingleBurst(ps, 32);

            float forwardCenterDeg = _facingSign >= 0f ? 0f : 180f;
            float edgeArc = cfg.ArcDegrees * 0.96f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = (cfg.ArcRadiusFactor + cfg.BodyWidthFactor * 0.30f) * _worldScale;
            shape.radiusThickness = 0.03f;
            shape.arc = edgeArc;
            shape.arcMode = ParticleSystemShapeMultiModeValue.BurstSpread;
            shape.alignToDirection = true;
            shape.rotation = new Vector3(0f, 0f, forwardCenterDeg - edgeArc * 0.5f);

            ConfigureSizeCurve(ps, new[]
            {
                new Keyframe(0.00f, 0.90f),
                new Keyframe(0.22f, 1.10f),
                new Keyframe(0.68f, 0.92f),
                new Keyframe(1.00f, 0.00f)
            });

            ConfigureSlashFadeGradient(ps, color, 0.02f, 0.62f);

            Material mat = CreateAdditiveParticleMaterial(tex);
            ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.alignment = ParticleSystemRenderSpace.Local;
            renderer.sharedMaterial = mat;
            renderer.sortingOrder = sortingOrder;

            _systems.Add(ps);
        }

        private void CreateImpactSparkleSystem(Texture2D tex, Color color, SlashHitConfig cfg, int sortingOrder)
        {
            ParticleSystem ps = CreateChildParticleSystem("ImpactSparkle", ScaleHitVector(cfg.SparkleOffsetNormalized));

            Color sparkleCol = color;
            sparkleCol.a *= 0.92f;

            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = _duration;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = _duration * 0.78f;
            main.startSpeed = 1.45f * _worldScale;
            main.startSize = 0.16f * _worldScale;
            main.startColor = sparkleCol;
            main.maxParticles = 14;

            ConfigureSingleBurst(ps, 7);

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 36f;
            shape.radius = 0.06f * _worldScale;
            shape.rotation = new Vector3(0f, _facingSign >= 0f ? 90f : -90f, 0f);

            ConfigureSizeCurve(ps, new[]
            {
                new Keyframe(0.00f, 0.85f),
                new Keyframe(0.24f, 1.18f),
                new Keyframe(1.00f, 0.00f)
            });

            ConfigureSlashFadeGradient(ps, sparkleCol, 0.02f, 0.50f);

            Material mat = CreateAdditiveParticleMaterial(tex);
            ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 1.9f;
            renderer.velocityScale = 0.18f;
            renderer.sharedMaterial = mat;
            renderer.sortingOrder = sortingOrder;

            _systems.Add(ps);
        }

        private void CreateBladeTrailSystem(Texture2D tex, Color color, int sortingOrder)
        {
            ParticleSystem ps = CreateChildParticleSystem("BladeTrail", new Vector3(-0.14f * _worldScale * _facingSign, -0.22f * _worldScale, 0f));

            Color bladeColor = color;
            bladeColor.a *= 0.72f;

            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = _duration;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = _duration * 0.52f;
            main.startSpeed = 0.12f * _worldScale;
            main.startSize = 0.12f * _worldScale;
            main.startColor = bladeColor;
            main.maxParticles = 12;

            ConfigureSingleBurst(ps, 3);

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.44f * _worldScale;
            shape.radiusThickness = 0.18f;
            shape.arc = 45f;
            shape.arcMode = ParticleSystemShapeMultiModeValue.BurstSpread;
            shape.rotation = new Vector3(0f, 0f, _facingSign >= 0f ? 115f : 20f);

            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(0.12f * _worldScale * _facingSign);
            vel.y = new ParticleSystem.MinMaxCurve(0f);
            vel.z = new ParticleSystem.MinMaxCurve(0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(-7.5f * _facingSign);
            vel.radial = new ParticleSystem.MinMaxCurve(0.08f * _worldScale);

            ConfigureSizeCurve(ps, new[]
            {
                new Keyframe(0.00f, 0.55f),
                new Keyframe(0.25f, 1.00f),
                new Keyframe(0.75f, 0.60f),
                new Keyframe(1.00f, 0.00f)
            });

            ConfigureFadeGradient(ps, bladeColor, 0.05f, 0.42f);
            ConfigureRotationOverLifetime(ps, -160f * _facingSign);

            ParticleSystem.TrailModule trails = ps.trails;
            trails.enabled = true;
            trails.mode = ParticleSystemTrailMode.PerParticle;
            trails.ratio = 1.0f;
            trails.lifetime = 0.26f;
            trails.minVertexDistance = 0.02f;
            trails.worldSpace = false;
            trails.dieWithParticles = true;
            trails.sizeAffectsWidth = true;
            trails.inheritParticleColor = true;
            trails.widthOverTrail = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0.0f, 0.20f),
                new Keyframe(0.35f, 1.00f),
                new Keyframe(1.0f, 0.00f)));
            trails.colorOverTrail = BuildAlphaGradient(bladeColor, 0.04f, 0.45f);

            Material mat = CreateAdditiveParticleMaterial(tex);
            ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = mat;
            renderer.trailMaterial = mat;
            renderer.sortingOrder = sortingOrder;

            _systems.Add(ps);
        }

        private void CreateWindTrailSystem(Texture2D tex, Color color, int sortingOrder)
        {
            ParticleSystem ps = CreateChildParticleSystem("WindTrail", Vector3.zero);

            Color windCol = color;
            windCol.a *= 0.42f;

            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = _duration;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = _duration * 0.85f;
            main.startSpeed = 0.45f * _worldScale;
            main.startSize = 0.34f * _worldScale;
            main.startColor = windCol;
            main.maxParticles = 12;

            ConfigureSingleBurst(ps, 6);

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.22f * _worldScale;
            shape.radiusThickness = 0.35f;
            shape.arc = 360f;
            shape.arcMode = ParticleSystemShapeMultiModeValue.BurstSpread;

            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(0.15f * _worldScale * _facingSign);
            vel.y = new ParticleSystem.MinMaxCurve(0f);
            vel.z = new ParticleSystem.MinMaxCurve(0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(-3.6f * _facingSign);
            vel.radial = new ParticleSystem.MinMaxCurve(0.35f * _worldScale);

            ConfigureSizeCurve(ps, new[]
            {
                new Keyframe(0.00f, 0.45f),
                new Keyframe(0.30f, 1.10f),
                new Keyframe(1.00f, 0.15f)
            });

            ConfigureFadeGradient(ps, windCol, 0.08f, 0.35f);
            ConfigureRotationOverLifetime(ps, -240f * _facingSign);

            Material mat = CreateAdditiveParticleMaterial(tex);
            ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = mat;
            renderer.sortingOrder = sortingOrder;

            _systems.Add(ps);
        }

        private void CreateMainSlashSystem(Texture2D tex, Color color, int sortingOrder)
        {
            ParticleSystem ps = CreateChildParticleSystem("MainSlash", Vector3.zero);

            Color sparkCol = color;
            sparkCol.a *= 0.62f;

            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = _duration;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = _duration * 0.60f;
            main.startSpeed = 1.15f * _worldScale;
            main.startSize = 0.14f * _worldScale;
            main.startColor = sparkCol;
            main.maxParticles = 12;

            ConfigureSingleBurst(ps, 6);

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 32f;
            shape.radius = 0.10f * _worldScale;
            shape.rotation = new Vector3(0f, _facingSign >= 0f ? 90f : -90f, 0f);

            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(0.25f * _worldScale * _facingSign);
            vel.y = new ParticleSystem.MinMaxCurve(0f);
            vel.z = new ParticleSystem.MinMaxCurve(0f);
            vel.speedModifier = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0.0f, 1.15f),
                new Keyframe(1.0f, 0.15f)));

            ConfigureSizeCurve(ps, new[]
            {
                new Keyframe(0.00f, 0.55f),
                new Keyframe(0.18f, 1.15f),
                new Keyframe(1.00f, 0.00f)
            });

            ConfigureFadeGradient(ps, sparkCol, 0.04f, 0.30f);
            ConfigureRotationOverLifetime(ps, -180f * _facingSign);

            Material mat = CreateAdditiveParticleMaterial(tex);
            ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 2.2f;
            renderer.velocityScale = 0.25f;
            renderer.sharedMaterial = mat;
            renderer.sortingOrder = sortingOrder;

            _systems.Add(ps);
        }

        private ParticleSystem CreateChildParticleSystem(string childName, Vector3 localPosition, Transform parent = null)
        {
            GameObject child = new GameObject(childName);
            child.transform.SetParent(parent != null ? parent : transform, false);
            child.transform.localPosition = localPosition;
            child.transform.localRotation = Quaternion.identity;
            child.transform.localScale = Vector3.one;

            ParticleSystem ps = child.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        private static void ConfigureSingleBurst(ParticleSystem ps, short count)
        {
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.rateOverDistance = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });
        }

        private static void ConfigureSizeCurve(ParticleSystem ps, Keyframe[] keys)
        {
            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(keys));
        }

        private static void ConfigureSlashFadeGradient(ParticleSystem ps, Color baseColor, float fadeInEnd, float fadeOutStart)
        {
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(BuildSlashAlphaGradient(baseColor, fadeInEnd, fadeOutStart));
        }

        private static Gradient BuildSlashAlphaGradient(Color baseColor, float fadeInEnd, float fadeOutStart)
        {
            Gradient grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(baseColor, 0f),
                    new GradientColorKey(baseColor, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.55f * baseColor.a, 0f),
                    new GradientAlphaKey(baseColor.a, Mathf.Max(0.02f, fadeInEnd)),
                    new GradientAlphaKey(baseColor.a, fadeOutStart),
                    new GradientAlphaKey(0f, 1f)
                });
            return grad;
        }

        private static void ConfigureFadeGradient(ParticleSystem ps, Color baseColor, float fadeInEnd, float fadeOutStart)
        {
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(BuildAlphaGradient(baseColor, fadeInEnd, fadeOutStart));
        }

        private static Gradient BuildAlphaGradient(Color baseColor, float fadeInEnd, float fadeOutStart)
        {
            Gradient grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(baseColor, 0f),
                    new GradientColorKey(baseColor, fadeOutStart),
                    new GradientColorKey(Color.black, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(fadeInEnd <= 0f ? baseColor.a : 0.25f * baseColor.a, 0f),
                    new GradientAlphaKey(baseColor.a, Mathf.Max(0.02f, fadeInEnd)),
                    new GradientAlphaKey(0.95f * baseColor.a, fadeOutStart),
                    new GradientAlphaKey(0f, 1f)
                });
            return grad;
        }

        private static void ConfigureRotationOverLifetime(ParticleSystem ps, float degreesPerSecond)
        {
            ParticleSystem.RotationOverLifetimeModule rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(degreesPerSecond * Mathf.Deg2Rad);
        }

        private Material CreateAdditiveParticleMaterial(Texture tex)
        {
            return CreateParticleMaterial(tex, additive: true);
        }

        private Material CreateAlphaBlendParticleMaterial(Texture tex)
        {
            return CreateParticleMaterial(tex, additive: false);
        }

        private Material CreateParticleMaterial(Texture tex, bool additive)
        {
            Material mat = null;
            RenderPipelineAsset rp = GraphicsSettings.currentRenderPipeline;
            if (rp != null && rp.defaultParticleMaterial != null)
            {
                mat = new Material(rp.defaultParticleMaterial);
            }
            else
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                    ?? Shader.Find("Particles/Standard Unlit")
                    ?? Shader.Find("Sprites/Default");
                mat = new Material(shader);
            }

            if (tex != null)
            {
                if (mat.HasProperty(BaseMapId)) mat.SetTexture(BaseMapId, tex);
                if (mat.HasProperty(MainTexId)) mat.SetTexture(MainTexId, tex);
            }

            if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, Color.white);
            if (mat.HasProperty(ColorId)) mat.SetColor(ColorId, Color.white);

            // Body arc uses Premultiplied AlphaBlend (Src=One, Dst=OneMinusSrcAlpha) because grayscale-to-alpha KR textures
            // already store luminance*alpha in RGB; SrcAlpha would square the falloff into dark halos on grey stone.
            if (mat.HasProperty(SurfaceId)) mat.SetFloat(SurfaceId, 1f);
            if (mat.HasProperty(BlendId)) mat.SetFloat(BlendId, additive ? 2f : 0f);
            if (mat.HasProperty(BlendOpId)) mat.SetFloat(BlendOpId, (float)BlendOp.Add);
            if (mat.HasProperty(SrcBlendId)) mat.SetFloat(SrcBlendId, (float)(additive ? BlendMode.SrcAlpha : BlendMode.One));
            if (mat.HasProperty(DstBlendId))
            {
                mat.SetFloat(DstBlendId, (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            }
            if (mat.HasProperty(SrcBlendAlphaId)) mat.SetFloat(SrcBlendAlphaId, (float)BlendMode.One);
            if (mat.HasProperty(DstBlendAlphaId))
            {
                mat.SetFloat(DstBlendAlphaId, (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            }
            if (mat.HasProperty(ZWriteId)) mat.SetFloat(ZWriteId, 0f);
            if (mat.HasProperty(CullId)) mat.SetFloat(CullId, 0f);

            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.DisableKeyword("_ALPHAMODULATE_ON");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent;

            _runtimeMaterials.Add(mat);
            return mat;
        }

        private void Update()
        {
            AdvanceTime(Time.deltaTime);
        }

        /// <summary>
        /// Advances the slash particle effect by deltaTime, sweeps the crescent rig, and destroys the runtime GameObject on completion.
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
                if (UsesSweepArc)
                {
                    UpdateSweepRig(_elapsed);
                }

                if (!Application.isPlaying)
                {
                    for (int i = 0; i < _systems.Count; i++)
                    {
                        ParticleSystem ps = _systems[i];
                        if (ps != null)
                        {
                            ps.Simulate(deltaTime, false, false, false);
                        }
                    }
                }
            }

            if (_elapsed >= _duration)
            {
                _isFinished = true;
                DestroyRuntimeRoot();
            }
        }

        private void DestroyRuntimeRoot()
        {
            ReleaseActiveCount();
            ReleaseMaterials();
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
            ReleaseMaterials();
        }

        private void ReleaseMaterials()
        {
            for (int i = 0; i < _runtimeMaterials.Count; i++)
            {
                Material mat = _runtimeMaterials[i];
                if (mat == null)
                {
                    continue;
                }

                if (Application.isPlaying)
                {
                    Destroy(mat);
                }
                else
                {
                    DestroyImmediate(mat);
                }
            }
            _runtimeMaterials.Clear();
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
