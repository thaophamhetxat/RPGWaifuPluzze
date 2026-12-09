using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Hiệu ứng ParticleSystem 2 pha cho kỹ năng ô 1 — Trọng Kích (Prompt 65, cập nhật Prompt 86: chém từ trên xuống).
    /// Pha A (0.0s .. 0.5s, tại hero): HeroAura + SwordGlow vàng-cam.
    /// Pha B (0.5s .. 1.0s, tại boss): HeavySlash bổ mạnh từ trên xuống + ImpactFlash.
    /// </summary>
    public class TrongKichSkillEffect : MonoBehaviour
    {
        public const float DefaultDurationSeconds = 1.0f;
        public const float ChargePhaseSeconds = 0.5f;
        public const float DefaultWorldScale = 2.3f;
        /// <summary>Góc hướng chém mặc định (độ trong mặt phẳng camera): -90° = chém thẳng từ trên xuống (Prompt 86).</summary>
        public const float DefaultTopDownSlashAngleDegrees = -90f;
        private const float MinDurationSeconds = 0.1f;

        // Golden-orange palette (distinct from ice-blue normal slash, red crit, and purple-black Kiem Vu).
        public static readonly Color AuraColor = new Color(1.00f, 0.66f, 0.16f, 0.90f);
        public static readonly Color SwordGlowColor = new Color(1.00f, 0.84f, 0.34f, 0.98f);
        public static readonly Color HeavySlashColor = new Color(1.00f, 0.75f, 0.30f, 0.98f);
        public static readonly Color ImpactFlashColor = new Color(1.00f, 0.58f, 0.14f, 0.95f);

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

        private readonly List<ParticleSystem> _systems = new List<ParticleSystem>(4);
        private readonly List<Material> _runtimeMaterials = new List<Material>(4);
        private float _duration = DefaultDurationSeconds;
        private float _chargeSeconds = ChargePhaseSeconds;
        private float _worldScale = DefaultWorldScale;
        private float _elapsed;
        private float _facingSign = 1f;
        private float _slashAngleDegrees = DefaultTopDownSlashAngleDegrees;
        private bool _isFinished;
        private bool _countedActive;

        public float Duration => _duration;
        public float ChargeSeconds => _chargeSeconds;
        public float Elapsed => _elapsed;
        public bool IsFinished => _isFinished;
        public int LayerCount => _systems.Count;
        public int ParticleSystemCount => _systems.Count;
        /// <summary>Góc hướng nhát chém đã áp dụng (độ; mặc định -90° = từ trên xuống).</summary>
        public float SlashAngleDegrees => _slashAngleDegrees;
        public Color ResolvedAuraColor { get; private set; }
        public Color ResolvedSwordGlowColor { get; private set; }
        public Color ResolvedHeavySlashColor { get; private set; }
        public Color ResolvedImpactFlashColor { get; private set; }

        /// <summary>
        /// Spawns a runtime two-phase TrongKichSkillEffect with Phase A anchored at heroWorldPosition
        /// and Phase B anchored at bossWorldPosition. Returns null if all sprites are null.
        /// </summary>
        public static TrongKichSkillEffect Spawn(
            Vector3 heroWorldPosition,
            Vector3 bossWorldPosition,
            Sprite auraSprite,
            Sprite swordGlowSprite,
            Sprite heavySlashSprite,
            Sprite impactFlashSprite,
            float durationSeconds = DefaultDurationSeconds,
            float chargePhaseSeconds = ChargePhaseSeconds,
            float worldScale = DefaultWorldScale,
            Camera referenceCamera = null,
            float slashAngleDegrees = DefaultTopDownSlashAngleDegrees)
        {
            if (auraSprite == null && swordGlowSprite == null && heavySlashSprite == null && impactFlashSprite == null)
            {
                Debug.LogWarning("[TrongKichSkillEffect] All Skill2 sprites are null; skipping effect spawn.");
                return null;
            }

            Camera cam = referenceCamera != null ? referenceCamera : Camera.main;
            Quaternion camRot = cam != null ? cam.transform.rotation : Quaternion.identity;
            Vector3 attackDir = bossWorldPosition - heroWorldPosition;
            float facingSign;
            if (cam != null)
            {
                float dot = Vector3.Dot(attackDir, cam.transform.right);
                facingSign = dot < -0.001f ? -1f : 1f;
            }
            else
            {
                facingSign = attackDir.x < -0.001f ? -1f : 1f;
            }

            GameObject root = new GameObject("TrongKichSkillEffect_Runtime");
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            TrongKichSkillEffect effect = root.AddComponent<TrongKichSkillEffect>();
            effect.Initialize(
                heroWorldPosition,
                bossWorldPosition,
                camRot,
                facingSign,
                slashAngleDegrees,
                auraSprite,
                swordGlowSprite,
                heavySlashSprite,
                impactFlashSprite,
                durationSeconds,
                chargePhaseSeconds,
                worldScale,
                AuraColor,
                SwordGlowColor,
                HeavySlashColor,
                ImpactFlashColor);

            return effect;
        }

        private void Initialize(
            Vector3 heroWorldPosition,
            Vector3 bossWorldPosition,
            Quaternion camRotation,
            float facingSign,
            float slashAngleDegrees,
            Sprite auraSprite,
            Sprite swordGlowSprite,
            Sprite heavySlashSprite,
            Sprite impactFlashSprite,
            float durationSeconds,
            float chargePhaseSeconds,
            float worldScale,
            Color auraColor,
            Color swordGlowColor,
            Color heavySlashColor,
            Color impactFlashColor)
        {
            _duration = Mathf.Max(MinDurationSeconds, durationSeconds);
            _chargeSeconds = Mathf.Clamp(chargePhaseSeconds, 0f, _duration * 0.75f);
            _worldScale = Mathf.Max(0.1f, worldScale);
            _elapsed = 0f;
            _facingSign = facingSign;
            _slashAngleDegrees = slashAngleDegrees;
            _isFinished = false;

            ResolvedAuraColor = auraColor;
            ResolvedSwordGlowColor = swordGlowColor;
            ResolvedHeavySlashColor = heavySlashColor;
            ResolvedImpactFlashColor = impactFlashColor;

            if (!_countedActive)
            {
                _activeCount++;
                _countedActive = true;
            }

            Sprite fallback = auraSprite != null ? auraSprite
                : (swordGlowSprite != null ? swordGlowSprite
                : (heavySlashSprite != null ? heavySlashSprite : impactFlashSprite));
            Sprite resAura = auraSprite != null ? auraSprite : fallback;
            Sprite resSword = swordGlowSprite != null ? swordGlowSprite : fallback;
            Sprite resSlash = heavySlashSprite != null ? heavySlashSprite : fallback;
            Sprite resImpact = impactFlashSprite != null ? impactFlashSprite : fallback;

            if (resAura != null)
            {
                CreateHeroAuraSystem(resAura.texture, heroWorldPosition, camRotation, auraColor, 100);
            }

            if (resSword != null)
            {
                CreateSwordGlowSystem(resSword.texture, heroWorldPosition, camRotation, swordGlowColor, 101);
            }

            if (resSlash != null)
            {
                CreateHeavySlashSystem(resSlash.texture, bossWorldPosition, camRotation, heavySlashColor, 102);
            }

            if (resImpact != null)
            {
                CreateImpactFlashSystem(resImpact.texture, bossWorldPosition, camRotation, impactFlashColor, 103);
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
                    ps.Simulate(0.05f, false, true, false);
                }
            }
        }

        private void CreateHeroAuraSystem(Texture2D tex, Vector3 heroWorldPos, Quaternion camRot, Color color, int sortingOrder)
        {
            Vector3 offset = camRot * new Vector3(0f, 0.08f * _worldScale, 0f);
            ParticleSystem ps = CreateChildParticleSystem("HeroAura", heroWorldPos + offset, camRot);

            Color auraCol = color;
            auraCol.a *= 0.85f;

            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = _duration;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = Mathf.Max(0.20f, _chargeSeconds * 1.05f);
            main.startSpeed = 0.25f * _worldScale;
            main.startSize = 0.66f * _worldScale;
            main.startColor = auraCol;
            main.maxParticles = 16;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.rateOverDistance = 0f;
            emission.SetBursts(new[]
            {
                new ParticleSystem.Burst(0.00f, 6),
                new ParticleSystem.Burst(0.16f, 5)
            });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.24f * _worldScale;
            shape.radiusThickness = 0.50f;
            shape.arc = 360f;
            shape.arcMode = ParticleSystemShapeMultiModeValue.BurstSpread;

            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(0f);
            vel.y = new ParticleSystem.MinMaxCurve(0.32f * _worldScale);
            vel.z = new ParticleSystem.MinMaxCurve(0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(2.8f * _facingSign);
            vel.radial = new ParticleSystem.MinMaxCurve(0.28f * _worldScale);

            ConfigureSizeCurve(ps, new[]
            {
                new Keyframe(0.00f, 0.45f),
                new Keyframe(0.35f, 1.18f),
                new Keyframe(0.80f, 1.00f),
                new Keyframe(1.00f, 0.20f)
            });

            ConfigureFadeGradient(ps, auraCol, 0.08f, 0.55f);
            ConfigureRotationOverLifetime(ps, -150f * _facingSign);

            Material mat = CreateAdditiveParticleMaterial(tex);
            ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = mat;
            renderer.sortingOrder = sortingOrder;

            _systems.Add(ps);
        }

        private void CreateSwordGlowSystem(Texture2D tex, Vector3 heroWorldPos, Quaternion camRot, Color color, int sortingOrder)
        {
            Vector3 swordOffset = camRot * new Vector3(0.18f * _worldScale * _facingSign, 0.16f * _worldScale, 0f);
            ParticleSystem ps = CreateChildParticleSystem("SwordGlow", heroWorldPos + swordOffset, camRot);

            Color glowCol = color;
            glowCol.a *= 0.92f;

            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = _duration;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = Mathf.Max(0.18f, _chargeSeconds * 0.92f);
            main.startSpeed = 0.55f * _worldScale;
            main.startSize = 0.22f * _worldScale;
            main.startColor = glowCol;
            main.maxParticles = 16;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.rateOverDistance = 0f;
            emission.SetBursts(new[]
            {
                new ParticleSystem.Burst(0.03f, 5),
                new ParticleSystem.Burst(0.18f, 5)
            });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 18f;
            shape.radius = 0.08f * _worldScale;
            shape.rotation = new Vector3(-55f, _facingSign >= 0f ? 45f : -45f, 0f);

            ConfigureSizeCurve(ps, new[]
            {
                new Keyframe(0.00f, 0.40f),
                new Keyframe(0.30f, 1.25f),
                new Keyframe(0.75f, 0.90f),
                new Keyframe(1.00f, 0.00f)
            });

            ConfigureFadeGradient(ps, glowCol, 0.06f, 0.50f);

            Material mat = CreateAdditiveParticleMaterial(tex);
            ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 2.6f;
            renderer.velocityScale = 0.20f;
            renderer.sharedMaterial = mat;
            renderer.sortingOrder = sortingOrder;

            _systems.Add(ps);
        }

        private void CreateHeavySlashSystem(Texture2D tex, Vector3 bossWorldPos, Quaternion camRot, Color color, int sortingOrder)
        {
            // Prompt 86: nhát chém Trọng Kích bổ theo hướng _slashAngleDegrees (mặc định -90° = thẳng từ trên xuống thân boss).
            float rad = _slashAngleDegrees * Mathf.Deg2Rad;
            Vector2 slashDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)).normalized;
            Vector3 startOffsetLocal = new Vector3(-slashDir.x * 0.46f * _worldScale, -slashDir.y * 0.46f * _worldScale, 0f);
            Vector3 slashOffset = camRot * startOffsetLocal;
            ParticleSystem ps = CreateChildParticleSystem("HeavySlash", bossWorldPos + slashOffset, camRot);

            Color slashCol = color;
            slashCol.a *= 0.90f;

            float strikeDuration = Mathf.Max(0.25f, _duration - _chargeSeconds);
            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = _duration;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = strikeDuration * 0.88f;
            main.startSpeed = 0.15f * _worldScale;
            main.startSize = 0.46f * _worldScale;
            main.startColor = slashCol;
            main.maxParticles = 16;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.rateOverDistance = 0f;
            emission.SetBursts(new[]
            {
                new ParticleSystem.Burst(_chargeSeconds, 5)
            });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.16f * _worldScale;
            shape.radiusThickness = 0.35f;
            shape.arc = 50f;
            shape.arcMode = ParticleSystemShapeMultiModeValue.BurstSpread;
            shape.rotation = new Vector3(0f, 0f, _slashAngleDegrees + 90f);

            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(slashDir.x * 2.40f * _worldScale);
            vel.y = new ParticleSystem.MinMaxCurve(slashDir.y * 2.40f * _worldScale);
            vel.z = new ParticleSystem.MinMaxCurve(0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(-1.4f * _facingSign);
            vel.radial = new ParticleSystem.MinMaxCurve(0.06f * _worldScale);

            ConfigureSizeCurve(ps, new[]
            {
                new Keyframe(0.00f, 0.55f),
                new Keyframe(0.22f, 1.22f),
                new Keyframe(0.75f, 0.78f),
                new Keyframe(1.00f, 0.00f)
            });

            ConfigureFadeGradient(ps, slashCol, 0.04f, 0.48f);
            ConfigureRotationOverLifetime(ps, -190f * _facingSign);

            ParticleSystem.TrailModule trails = ps.trails;
            trails.enabled = true;
            trails.mode = ParticleSystemTrailMode.PerParticle;
            trails.ratio = 1.0f;
            trails.lifetime = 0.28f;
            trails.minVertexDistance = 0.02f;
            trails.worldSpace = false;
            trails.dieWithParticles = true;
            trails.sizeAffectsWidth = true;
            trails.inheritParticleColor = true;
            trails.widthOverTrail = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0.0f, 0.30f),
                new Keyframe(0.35f, 1.00f),
                new Keyframe(1.0f, 0.00f)));
            trails.colorOverTrail = BuildAlphaGradient(slashCol, 0.03f, 0.45f);

            Material mat = CreateAdditiveParticleMaterial(tex);
            ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = mat;
            renderer.trailMaterial = mat;
            renderer.sortingOrder = sortingOrder;

            _systems.Add(ps);
        }

        private void CreateImpactFlashSystem(Texture2D tex, Vector3 bossWorldPos, Quaternion camRot, Color color, int sortingOrder)
        {
            ParticleSystem ps = CreateChildParticleSystem("ImpactFlash", bossWorldPos, camRot);

            Color flashCol = color;
            flashCol.a *= 0.88f;

            float strikeDuration = Mathf.Max(0.25f, _duration - _chargeSeconds);
            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = _duration;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = strikeDuration * 0.82f;
            main.startSpeed = 1.35f * _worldScale;
            main.startSize = 0.28f * _worldScale;
            main.startColor = flashCol;
            main.maxParticles = 16;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.rateOverDistance = 0f;
            emission.SetBursts(new[]
            {
                new ParticleSystem.Burst(_chargeSeconds, 8)
            });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 38f;
            shape.radius = 0.14f * _worldScale;
            shape.rotation = new Vector3(0f, _facingSign >= 0f ? 90f : -90f, 0f);

            ConfigureSizeCurve(ps, new[]
            {
                new Keyframe(0.00f, 0.65f),
                new Keyframe(0.20f, 1.25f),
                new Keyframe(1.00f, 0.00f)
            });

            ConfigureFadeGradient(ps, flashCol, 0.04f, 0.35f);

            Material mat = CreateAdditiveParticleMaterial(tex);
            ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 2.4f;
            renderer.velocityScale = 0.24f;
            renderer.sharedMaterial = mat;
            renderer.sortingOrder = sortingOrder;

            _systems.Add(ps);
        }

        private ParticleSystem CreateChildParticleSystem(string childName, Vector3 worldPosition, Quaternion worldRotation)
        {
            GameObject child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            child.transform.position = worldPosition;
            child.transform.rotation = worldRotation;
            child.transform.localScale = Vector3.one;

            // Mandatory Prompt 60 pattern: disable playOnAwake and stop/clear immediately before setting duration.
            ParticleSystem ps = child.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        private static void ConfigureSizeCurve(ParticleSystem ps, Keyframe[] keys)
        {
            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(keys));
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
                    new GradientColorKey(new Color(0.35f, 0.14f, 0.02f, 1f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(fadeInEnd <= 0f ? baseColor.a : 0.25f * baseColor.a, 0f),
                    new GradientAlphaKey(baseColor.a, Mathf.Max(0.02f, fadeInEnd)),
                    new GradientAlphaKey(0.92f * baseColor.a, fadeOutStart),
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
            Material mat;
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

            if (mat.HasProperty(SurfaceId)) mat.SetFloat(SurfaceId, 1f);
            if (mat.HasProperty(BlendId)) mat.SetFloat(BlendId, 2f);
            if (mat.HasProperty(BlendOpId)) mat.SetFloat(BlendOpId, (float)BlendOp.Add);
            if (mat.HasProperty(SrcBlendId)) mat.SetFloat(SrcBlendId, (float)BlendMode.SrcAlpha);
            if (mat.HasProperty(DstBlendId)) mat.SetFloat(DstBlendId, (float)BlendMode.One);
            if (mat.HasProperty(SrcBlendAlphaId)) mat.SetFloat(SrcBlendAlphaId, (float)BlendMode.One);
            if (mat.HasProperty(DstBlendAlphaId)) mat.SetFloat(DstBlendAlphaId, (float)BlendMode.One);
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

        public void AdvanceTime(float deltaTime)
        {
            if (_isFinished)
            {
                return;
            }

            if (deltaTime > 0f)
            {
                _elapsed += deltaTime;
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
                FinishAndDestroy();
            }
        }

        private void FinishAndDestroy()
        {
            if (_isFinished)
            {
                return;
            }

            _isFinished = true;
            for (int i = 0; i < _systems.Count; i++)
            {
                if (_systems[i] != null)
                {
                    _systems[i].Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }

            ReleaseResourcesAndDecrement();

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
            ReleaseResourcesAndDecrement();
        }

        private void ReleaseResourcesAndDecrement()
        {
            if (_countedActive)
            {
                _activeCount = Mathf.Max(0, _activeCount - 1);
                _countedActive = false;
            }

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
    }
}
