using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Runtime two-phase ParticleSystem effect for Rebel Clause Skill 3 — Ho The (Prompt 66).
    /// Phase A (0.0s .. 0.7s, around hero):
    ///   1. LightRain       — golden light rays pouring down from above around the hero
    ///   2. LightMotes      — radiant golden light particles drifting down around the hero
    /// Phase B (0.7s .. 1.2s, at hero's feet — shield activates on this slam):
    ///   3. GroundSlamCrack — glowing golden ground fracture where the sword slams down
    ///   4. SlamShockwave   — expanding golden shockwave burst radiating from the slam
    /// Auto-destroys after total duration completes and never blocks UI input.
    /// </summary>
    public class HoTheSkillEffect : MonoBehaviour
    {
        public const float DefaultDurationSeconds = 1.2f;
        public const float RainPhaseSeconds = 0.7f;
        public const float DefaultWorldScale = 2.3f;
        private const float MinDurationSeconds = 0.1f;

        // Radiant gold palette (distinct from ice-blue normal slash, red crit, purple-black Kiem Vu, and fiery orange Trong Kich).
        public static readonly Color LightRainColor = new Color(1.00f, 0.86f, 0.40f, 0.96f);
        public static readonly Color LightMotesColor = new Color(1.00f, 0.92f, 0.52f, 0.90f);
        public static readonly Color GroundCrackColor = new Color(1.00f, 0.88f, 0.44f, 0.98f);
        public static readonly Color SlamShockwaveColor = new Color(1.00f, 0.85f, 0.38f, 0.96f);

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
        private float _rainSeconds = RainPhaseSeconds;
        private float _worldScale = DefaultWorldScale;
        private float _elapsed;
        private bool _isFinished;
        private bool _countedActive;

        public float Duration => _duration;
        public float RainSeconds => _rainSeconds;
        public float Elapsed => _elapsed;
        public bool IsFinished => _isFinished;
        public int LayerCount => _systems.Count;
        public int ParticleSystemCount => _systems.Count;
        public Color ResolvedLightRainColor { get; private set; }
        public Color ResolvedLightMotesColor { get; private set; }
        public Color ResolvedGroundCrackColor { get; private set; }
        public Color ResolvedSlamShockwaveColor { get; private set; }

        /// <summary>
        /// Spawns a runtime two-phase HoTheSkillEffect with Phase A pouring down around heroWorldPosition
        /// and Phase B slamming at heroGroundWorldPosition. Returns null if all sprites are null.
        /// </summary>
        public static HoTheSkillEffect Spawn(
            Vector3 heroWorldPosition,
            Vector3 heroGroundWorldPosition,
            Sprite lightRainSprite,
            Sprite lightMotesSprite,
            Sprite groundCrackSprite,
            Sprite shockwaveSprite,
            float durationSeconds = DefaultDurationSeconds,
            float rainPhaseSeconds = RainPhaseSeconds,
            float worldScale = DefaultWorldScale,
            Camera referenceCamera = null)
        {
            if (lightRainSprite == null && lightMotesSprite == null && groundCrackSprite == null && shockwaveSprite == null)
            {
                Debug.LogWarning("[HoTheSkillEffect] All Skill3 sprites are null; skipping effect spawn.");
                return null;
            }

            Camera cam = referenceCamera != null ? referenceCamera : Camera.main;
            Quaternion camRot = cam != null ? cam.transform.rotation : Quaternion.identity;

            GameObject root = new GameObject("HoTheSkillEffect_Runtime");
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            HoTheSkillEffect effect = root.AddComponent<HoTheSkillEffect>();
            effect.Initialize(
                heroWorldPosition,
                heroGroundWorldPosition,
                camRot,
                lightRainSprite,
                lightMotesSprite,
                groundCrackSprite,
                shockwaveSprite,
                durationSeconds,
                rainPhaseSeconds,
                worldScale,
                LightRainColor,
                LightMotesColor,
                GroundCrackColor,
                SlamShockwaveColor);

            return effect;
        }

        private void Initialize(
            Vector3 heroWorldPosition,
            Vector3 heroGroundWorldPosition,
            Quaternion camRotation,
            Sprite lightRainSprite,
            Sprite lightMotesSprite,
            Sprite groundCrackSprite,
            Sprite shockwaveSprite,
            float durationSeconds,
            float rainPhaseSeconds,
            float worldScale,
            Color lightRainColor,
            Color lightMotesColor,
            Color groundCrackColor,
            Color slamShockwaveColor)
        {
            _duration = Mathf.Max(MinDurationSeconds, durationSeconds);
            _rainSeconds = Mathf.Clamp(rainPhaseSeconds, 0f, _duration * 0.78f);
            _worldScale = Mathf.Max(0.1f, worldScale);
            _elapsed = 0f;
            _isFinished = false;

            ResolvedLightRainColor = lightRainColor;
            ResolvedLightMotesColor = lightMotesColor;
            ResolvedGroundCrackColor = groundCrackColor;
            ResolvedSlamShockwaveColor = slamShockwaveColor;

            if (!_countedActive)
            {
                _activeCount++;
                _countedActive = true;
            }

            Sprite fallback = lightRainSprite != null ? lightRainSprite
                : (lightMotesSprite != null ? lightMotesSprite
                : (groundCrackSprite != null ? groundCrackSprite : shockwaveSprite));
            Sprite resRain = lightRainSprite != null ? lightRainSprite : fallback;
            Sprite resMotes = lightMotesSprite != null ? lightMotesSprite : fallback;
            Sprite resCrack = groundCrackSprite != null ? groundCrackSprite : fallback;
            Sprite resWave = shockwaveSprite != null ? shockwaveSprite : fallback;

            if (resRain != null)
            {
                CreateLightRainSystem(resRain.texture, heroWorldPosition, camRotation, lightRainColor, 100);
            }

            if (resMotes != null)
            {
                CreateLightMotesSystem(resMotes.texture, heroWorldPosition, camRotation, lightMotesColor, 101);
            }

            if (resCrack != null)
            {
                CreateGroundCrackSystem(resCrack.texture, heroGroundWorldPosition, camRotation, groundCrackColor, 102);
            }

            if (resWave != null)
            {
                CreateSlamShockwaveSystem(resWave.texture, heroGroundWorldPosition, camRotation, slamShockwaveColor, 103);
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

        private void CreateLightRainSystem(Texture2D tex, Vector3 heroWorldPos, Quaternion camRot, Color color, int sortingOrder)
        {
            Vector3 skyOffset = camRot * new Vector3(0f, 0.96f * _worldScale, 0f);
            ParticleSystem ps = CreateChildParticleSystem("LightRain", heroWorldPos + skyOffset, camRot);

            Color rainCol = color;
            rainCol.a *= 0.96f;

            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = _duration;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = Mathf.Max(0.28f, _rainSeconds * 0.72f);
            main.startSpeed = 2.65f * _worldScale;
            main.startSize = 0.48f * _worldScale;
            main.startColor = rainCol;
            main.maxParticles = 36;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.rateOverDistance = 0f;
            emission.SetBursts(new[]
            {
                new ParticleSystem.Burst(0.00f, 12),
                new ParticleSystem.Burst(0.16f, 10),
                new ParticleSystem.Burst(0.32f, 10)
            });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 3f;
            shape.radius = 0.46f * _worldScale;
            shape.radiusThickness = 0.85f;
            shape.rotation = new Vector3(90f, 0f, 0f);

            ConfigureSizeCurve(ps, new[]
            {
                new Keyframe(0.00f, 0.55f),
                new Keyframe(0.26f, 1.24f),
                new Keyframe(0.82f, 0.98f),
                new Keyframe(1.00f, 0.00f)
            });

            ConfigureFadeGradient(ps, rainCol, 0.05f, 0.58f);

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
                new Keyframe(0.0f, 0.35f),
                new Keyframe(0.35f, 1.00f),
                new Keyframe(1.0f, 0.00f)));
            trails.colorOverTrail = BuildAlphaGradient(rainCol, 0.04f, 0.52f);

            Material mat = CreateAdditiveParticleMaterial(tex);
            ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 2.8f;
            renderer.velocityScale = 0.24f;
            renderer.sharedMaterial = mat;
            renderer.trailMaterial = mat;
            renderer.sortingOrder = sortingOrder;

            _systems.Add(ps);
        }

        private void CreateLightMotesSystem(Texture2D tex, Vector3 heroWorldPos, Quaternion camRot, Color color, int sortingOrder)
        {
            Vector3 canopyOffset = camRot * new Vector3(0f, 0.72f * _worldScale, 0f);
            ParticleSystem ps = CreateChildParticleSystem("LightMotes", heroWorldPos + canopyOffset, camRot);

            Color moteCol = color;
            moteCol.a *= 0.92f;

            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = _duration;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = Mathf.Max(0.26f, _rainSeconds * 0.74f);
            main.startSpeed = 1.25f * _worldScale;
            main.startSize = 0.28f * _worldScale;
            main.startColor = moteCol;
            main.maxParticles = 24;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.rateOverDistance = 0f;
            emission.SetBursts(new[]
            {
                new ParticleSystem.Burst(0.03f, 8),
                new ParticleSystem.Burst(0.24f, 8)
            });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 0.44f * _worldScale;
            shape.radiusThickness = 0.75f;
            shape.rotation = new Vector3(90f, 0f, 0f);

            ConfigureSizeCurve(ps, new[]
            {
                new Keyframe(0.00f, 0.42f),
                new Keyframe(0.32f, 1.24f),
                new Keyframe(0.78f, 0.92f),
                new Keyframe(1.00f, 0.00f)
            });

            ConfigureFadeGradient(ps, moteCol, 0.06f, 0.56f);
            ConfigureRotationOverLifetime(ps, 95f);

            Material mat = CreateAdditiveParticleMaterial(tex);
            ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = mat;
            renderer.sortingOrder = sortingOrder;

            _systems.Add(ps);
        }

        private void CreateGroundCrackSystem(Texture2D tex, Vector3 heroGroundPos, Quaternion camRot, Color color, int sortingOrder)
        {
            Vector3 groundOffset = camRot * new Vector3(0f, 0.06f * _worldScale, 0f);
            ParticleSystem ps = CreateChildParticleSystem("GroundSlamCrack", heroGroundPos + groundOffset, camRot);

            Color crackCol = color;
            crackCol.a *= 0.94f;

            float slamDuration = Mathf.Max(0.25f, _duration - _rainSeconds);
            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = _duration;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = slamDuration * 0.94f;
            main.startSpeed = 0.06f * _worldScale;
            main.startSize = 0.78f * _worldScale;
            main.startColor = crackCol;
            main.maxParticles = 12;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.rateOverDistance = 0f;
            emission.SetBursts(new[]
            {
                new ParticleSystem.Burst(_rainSeconds, 4)
            });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.08f * _worldScale;
            shape.radiusThickness = 0.35f;

            ConfigureSizeCurve(ps, new[]
            {
                new Keyframe(0.00f, 0.45f),
                new Keyframe(0.18f, 1.24f),
                new Keyframe(0.76f, 1.04f),
                new Keyframe(1.00f, 0.00f)
            });

            ConfigureFadeGradient(ps, crackCol, 0.04f, 0.48f);

            Material mat = CreateAdditiveParticleMaterial(tex);
            ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = mat;
            renderer.sortingOrder = sortingOrder;

            _systems.Add(ps);
        }

        private void CreateSlamShockwaveSystem(Texture2D tex, Vector3 heroGroundPos, Quaternion camRot, Color color, int sortingOrder)
        {
            Vector3 waveOffset = camRot * new Vector3(0f, 0.10f * _worldScale, 0f);
            ParticleSystem ps = CreateChildParticleSystem("SlamShockwave", heroGroundPos + waveOffset, camRot);

            Color waveCol = color;
            waveCol.a *= 0.90f;

            float slamDuration = Mathf.Max(0.25f, _duration - _rainSeconds);
            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = _duration;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = slamDuration * 0.88f;
            main.startSpeed = 0.12f * _worldScale;
            main.startSize = 0.56f * _worldScale;
            main.startColor = waveCol;
            main.maxParticles = 16;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.rateOverDistance = 0f;
            emission.SetBursts(new[]
            {
                new ParticleSystem.Burst(_rainSeconds, 8)
            });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.18f * _worldScale;
            shape.radiusThickness = 0.40f;
            shape.arc = 360f;
            shape.arcMode = ParticleSystemShapeMultiModeValue.BurstSpread;

            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(0f);
            vel.y = new ParticleSystem.MinMaxCurve(0.28f * _worldScale);
            vel.z = new ParticleSystem.MinMaxCurve(0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f);
            vel.radial = new ParticleSystem.MinMaxCurve(1.65f * _worldScale);

            ConfigureSizeCurve(ps, new[]
            {
                new Keyframe(0.00f, 0.36f),
                new Keyframe(0.24f, 1.32f),
                new Keyframe(0.84f, 1.12f),
                new Keyframe(1.00f, 0.00f)
            });

            ConfigureFadeGradient(ps, waveCol, 0.04f, 0.42f);
            ConfigureRotationOverLifetime(ps, -85f);

            Material mat = CreateAdditiveParticleMaterial(tex);
            ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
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
                    new GradientColorKey(new Color(0.55f, 0.42f, 0.12f, 1f), 1f)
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
                Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (shader == null)
                {
                    shader = Shader.Find("Particles/Standard Unlit");
                }
                if (shader == null)
                {
                    shader = Shader.Find("Sprites/Default");
                }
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
