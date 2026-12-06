using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Runtime ParticleSystem effect for Rebel Clause Skill 1 — Kiem Vu (Prompt 64).
    /// Spawns 3 built-in Unity ParticleSystem layers at the boss position:
    ///   1. DarkVortex   — abyssal dark purple-black vortex swirling at the boss's feet (Alpha Blend so dark tones stand out on grey stone)
    ///   2. EnergyPillar — rising royal-purple energy column erupting from the ground (Additive)
    ///   3. SwordRain    — multi-wave rain of violet sword-qi blades plunging down onto the boss with trails (Additive)
    /// Auto-destroys after duration completes and never blocks UI input.
    /// </summary>
    public class KiemVuSkillEffect : MonoBehaviour
    {
        public const float DefaultDurationSeconds = 1.2f;
        public const float DefaultWorldScale = 2.3f;
        private const float MinDurationSeconds = 0.1f;

        // Dark purple-black palette (KR reference: dark abyssal vortex + violet sword-qi rain; distinct from ice-blue normal slash & red crit).
        public static readonly Color DarkVortexColor = new Color(0.14f, 0.03f, 0.24f, 0.92f);
        public static readonly Color EnergyPillarColor = new Color(0.56f, 0.16f, 0.92f, 0.88f);
        public static readonly Color SwordRainColor = new Color(0.72f, 0.28f, 1.00f, 0.96f);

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
        private float _duration = DefaultDurationSeconds;
        private float _worldScale = DefaultWorldScale;
        private float _elapsed;
        private bool _isFinished;
        private bool _countedActive;

        public float Duration => _duration;
        public float Elapsed => _elapsed;
        public bool IsFinished => _isFinished;
        public int LayerCount => _systems.Count;
        public int ParticleSystemCount => _systems.Count;
        public Color ResolvedVortexColor { get; private set; }
        public Color ResolvedPillarColor { get; private set; }
        public Color ResolvedSwordRainColor { get; private set; }

        /// <summary>
        /// Spawns a runtime KiemVuSkillEffect at worldPosition oriented to face the camera.
        /// Returns null without creating a GameObject if all sprites are null.
        /// </summary>
        public static KiemVuSkillEffect Spawn(
            Vector3 worldPosition,
            Sprite swordRainSprite,
            Sprite vortexSprite,
            Sprite pillarSprite,
            float durationSeconds = DefaultDurationSeconds,
            float worldScale = DefaultWorldScale,
            Camera referenceCamera = null)
        {
            if (swordRainSprite == null && vortexSprite == null && pillarSprite == null)
            {
                Debug.LogWarning("[KiemVuSkillEffect] All Skill1 sprites are null; skipping effect spawn.");
                return null;
            }

            Camera cam = referenceCamera != null ? referenceCamera : Camera.main;
            GameObject root = new GameObject("KiemVuSkillEffect_Runtime");
            root.transform.position = worldPosition;
            root.transform.rotation = cam != null ? cam.transform.rotation : Quaternion.identity;
            root.transform.localScale = Vector3.one;

            KiemVuSkillEffect effect = root.AddComponent<KiemVuSkillEffect>();
            effect.Initialize(
                swordRainSprite,
                vortexSprite,
                pillarSprite,
                durationSeconds,
                worldScale,
                DarkVortexColor,
                EnergyPillarColor,
                SwordRainColor);

            return effect;
        }

        private void Initialize(
            Sprite swordRainSprite,
            Sprite vortexSprite,
            Sprite pillarSprite,
            float durationSeconds,
            float worldScale,
            Color vortexColor,
            Color pillarColor,
            Color swordRainColor)
        {
            _duration = Mathf.Max(MinDurationSeconds, durationSeconds);
            _worldScale = Mathf.Max(0.1f, worldScale);
            _elapsed = 0f;
            _isFinished = false;
            ResolvedVortexColor = vortexColor;
            ResolvedPillarColor = pillarColor;
            ResolvedSwordRainColor = swordRainColor;

            if (!_countedActive)
            {
                _activeCount++;
                _countedActive = true;
            }

            Sprite resolvedVortex = vortexSprite != null ? vortexSprite : (pillarSprite != null ? pillarSprite : swordRainSprite);
            if (resolvedVortex != null)
            {
                CreateDarkVortexSystem(resolvedVortex.texture, vortexColor, 100);
            }

            Sprite resolvedPillar = pillarSprite != null ? pillarSprite : (vortexSprite != null ? vortexSprite : swordRainSprite);
            if (resolvedPillar != null)
            {
                CreateEnergyPillarSystem(resolvedPillar.texture, pillarColor, 101);
            }

            Sprite resolvedRain = swordRainSprite != null ? swordRainSprite : (pillarSprite != null ? pillarSprite : vortexSprite);
            if (resolvedRain != null)
            {
                CreateSwordRainSystem(resolvedRain.texture, swordRainColor, 102);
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

        private void CreateDarkVortexSystem(Texture2D tex, Color color, int sortingOrder)
        {
            ParticleSystem ps = CreateChildParticleSystem("DarkVortex", new Vector3(0f, -0.06f * _worldScale, 0f));

            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = _duration;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = _duration * 0.88f;
            main.startSpeed = 0.08f * _worldScale;
            main.startSize = 0.82f * _worldScale;
            main.startColor = color;
            main.maxParticles = 16;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.rateOverDistance = 0f;
            emission.SetBursts(new[]
            {
                new ParticleSystem.Burst(0.00f, 5),
                new ParticleSystem.Burst(0.18f, 4)
            });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.28f * _worldScale;
            shape.radiusThickness = 0.55f;
            shape.arc = 360f;
            shape.arcMode = ParticleSystemShapeMultiModeValue.BurstSpread;

            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(0f);
            vel.y = new ParticleSystem.MinMaxCurve(0.26f * _worldScale);
            vel.z = new ParticleSystem.MinMaxCurve(0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(3.8f);
            vel.radial = new ParticleSystem.MinMaxCurve(-0.08f * _worldScale);

            ConfigureSizeCurve(ps, new[]
            {
                new Keyframe(0.00f, 0.50f),
                new Keyframe(0.28f, 1.15f),
                new Keyframe(0.75f, 1.05f),
                new Keyframe(1.00f, 0.35f)
            });

            Gradient vortexGrad = new Gradient();
            vortexGrad.SetKeys(
                new[]
                {
                    new GradientColorKey(color, 0f),
                    new GradientColorKey(new Color(0.08f, 0.01f, 0.14f, 1f), 0.60f),
                    new GradientColorKey(new Color(0.02f, 0.00f, 0.04f, 1f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(color.a, 0.12f),
                    new GradientAlphaKey(color.a * 0.90f, 0.65f),
                    new GradientAlphaKey(0f, 1f)
                });
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(vortexGrad);

            ConfigureRotationOverLifetime(ps, 210f);

            // Alpha-blended so dark purple-black genuinely darkens the grey gothic arena background.
            Material mat = CreateParticleMaterial(tex, additive: false);
            ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = mat;
            renderer.sortingOrder = sortingOrder;

            _systems.Add(ps);
        }

        private void CreateEnergyPillarSystem(Texture2D tex, Color color, int sortingOrder)
        {
            ParticleSystem ps = CreateChildParticleSystem("EnergyPillar", new Vector3(0f, 0.06f * _worldScale, 0f));

            Color pillarCol = color;
            pillarCol.a *= 0.82f;

            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = _duration;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = _duration * 0.70f;
            main.startSpeed = 0.85f * _worldScale;
            main.startSize = 0.36f * _worldScale;
            main.startColor = pillarCol;
            main.maxParticles = 16;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.rateOverDistance = 0f;
            emission.SetBursts(new[]
            {
                new ParticleSystem.Burst(0.02f, 5),
                new ParticleSystem.Burst(0.22f, 5)
            });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 0.24f * _worldScale;
            shape.rotation = new Vector3(-90f, 0f, 0f); // Emit straight up (+Y)

            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(0f);
            vel.y = new ParticleSystem.MinMaxCurve(0.45f * _worldScale);
            vel.z = new ParticleSystem.MinMaxCurve(0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(2.2f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f);

            ConfigureSizeCurve(ps, new[]
            {
                new Keyframe(0.00f, 0.45f),
                new Keyframe(0.25f, 1.15f),
                new Keyframe(0.75f, 0.85f),
                new Keyframe(1.00f, 0.00f)
            });

            ConfigureFadeGradient(ps, pillarCol, 0.08f, 0.45f);

            Material mat = CreateParticleMaterial(tex, additive: true);
            ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 1.65f;
            renderer.velocityScale = 0.14f;
            renderer.sharedMaterial = mat;
            renderer.sortingOrder = sortingOrder;

            _systems.Add(ps);
        }

        private void CreateSwordRainSystem(Texture2D tex, Color color, int sortingOrder)
        {
            ParticleSystem ps = CreateChildParticleSystem("SwordRain", new Vector3(0.12f * _worldScale, 0.76f * _worldScale, 0f));

            Color bladeCol = color;
            bladeCol.a *= 0.90f;

            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = _duration;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = 0.36f;
            main.startSpeed = 3.10f * _worldScale;
            main.startSize = 0.15f * _worldScale;
            main.startColor = bladeCol;
            main.maxParticles = 24;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.rateOverDistance = 0f;
            emission.SetBursts(new[]
            {
                new ParticleSystem.Burst(0.00f, 6),
                new ParticleSystem.Burst(0.18f, 6),
                new ParticleSystem.Burst(0.36f, 6)
            });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.95f * _worldScale, 0.18f * _worldScale, 0.10f);
            // Point steeply downward and slightly left onto the boss (~-98 deg from +X -> rotation X=82, Y=-90)
            shape.rotation = new Vector3(82f, -90f, 0f);

            ConfigureSizeCurve(ps, new[]
            {
                new Keyframe(0.00f, 0.60f),
                new Keyframe(0.20f, 1.10f),
                new Keyframe(0.85f, 0.90f),
                new Keyframe(1.00f, 0.00f)
            });

            ConfigureFadeGradient(ps, bladeCol, 0.04f, 0.55f);

            ParticleSystem.TrailModule trails = ps.trails;
            trails.enabled = true;
            trails.mode = ParticleSystemTrailMode.PerParticle;
            trails.ratio = 1.0f;
            trails.lifetime = 0.18f;
            trails.minVertexDistance = 0.02f;
            trails.worldSpace = false;
            trails.dieWithParticles = true;
            trails.sizeAffectsWidth = true;
            trails.inheritParticleColor = true;
            trails.widthOverTrail = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0.0f, 1.00f),
                new Keyframe(0.5f, 0.55f),
                new Keyframe(1.0f, 0.00f)));
            trails.colorOverTrail = BuildAlphaGradient(new Color(0.45f, 0.10f, 0.82f, 0.85f), 0.02f, 0.40f);

            Material mat = CreateParticleMaterial(tex, additive: true);
            ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 2.4f;
            renderer.velocityScale = 0.18f;
            renderer.sharedMaterial = mat;
            renderer.trailMaterial = mat;
            renderer.sortingOrder = sortingOrder;

            _systems.Add(ps);
        }

        private ParticleSystem CreateChildParticleSystem(string childName, Vector3 localPosition)
        {
            GameObject child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            child.transform.localPosition = localPosition;
            child.transform.localRotation = Quaternion.identity;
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
                    new GradientColorKey(new Color(0.12f, 0.02f, 0.22f, 1f), 1f)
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

        private Material CreateParticleMaterial(Texture tex, bool additive)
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
            if (mat.HasProperty(BlendId)) mat.SetFloat(BlendId, additive ? 2f : 0f);
            if (mat.HasProperty(BlendOpId)) mat.SetFloat(BlendOpId, (float)BlendOp.Add);
            if (mat.HasProperty(SrcBlendId)) mat.SetFloat(SrcBlendId, (float)BlendMode.SrcAlpha);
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
