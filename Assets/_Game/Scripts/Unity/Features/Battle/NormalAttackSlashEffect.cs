using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.VFX;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Hiệu ứng vệt chém runtime cho đòn đánh thường (Attack1).
    /// Dùng prefab VFX Graph của Adjustable Slash VFX Pack (nhát 1/2/3 và crit),
    /// đồng thời giữ nguyên nhánh ParticleSystem cũ cho Isaiah (effectTag == "Isaiah").
    /// </summary>
    public class NormalAttackSlashEffect : MonoBehaviour
    {
        public const float DefaultDurationSeconds = 0.20f;
        public const float DefaultWorldScale = 2.4f;
        public const float CritFallbackDurationSeconds = 0.80f;
        public const float CritFallbackWorldScale = 2.2f;
        private const float MinDurationSeconds = 0.05f;

        // Hệ số dời tâm spawn vào thân Thú Băng Tinh 2D (đo thực tế từ bounds.center và bbox sprite ở 1080x2400):
        // Match3Battle: bounds.center = (-2.12, 1.01, -5.00), halfWidth = 0.9984, đuôi ở px 31..160, thân ở px 180..400 (tâm thân px ~ 295).
        // Độ lệch dx từ bounds.center vào tâm thân = +0.152u theo hướng hero (+X). Với worldScale = 2.1: 0.152 / 2.1 ≈ 0.072f (thay cho 0.28f đuôi sói cũ).
        private const float BossTorsoOffsetFactor = 0.072f;

        // Quy đổi worldScale sang localScale của prefab VFX Graph (SlashMesh có bán kính hiển thị nhỏ ở scale=1 nên nhân hệ số chuẩn hoá).
        private const float VfxScalePerWorldUnit = 2.2f;
        private const float CritVfxScaleMultiplier = 1.45f;

        // Độ lệch tâm của vòng cung SlashMesh theo trục up cục bộ (khi dựng X=-90 độ, lưỡi chém nằm cách gốc ~0.125*scale về phía +Y).
        // Dời ngược theo hướng này + hạ thêm một chút về tâm ngực boss giúp vệt chém cắt ngang đúng thân Thú Băng Tinh thay vì bay trên đầu.
        private const float SlashArcRadiusLocalOffset = 0.125f;
        private const float BossTorsoVerticalDropWorld = 0.14f;

        // Độ dài vệt chém (SlashLength trong Blackboard VFX, khoảng [0..1]) theo từng nhát và crit.
        private const float Hit1SlashLength = 0.34f;
        private const float Hit2SlashLength = 0.55f;
        private const float Hit3SlashLength = 0.56f;
        private const float CritSlashLength = 0.65f;

        // Góc xoay quanh trục forward camera (độ) cho từng nhát: nhát 1 ngang, nhát 2 chéo lên, nhát 3 chéo xuống.
        private const float Hit1RollDeg = 0f;
        private const float Hit2RollDeg = 28f;
        private const float Hit3RollDeg = -65f;
        private const float CritRollDeg = -45f;

        // Tên prefab trong Assets/Adjustable Slash VFX Pack/Prefabs/Resources/ cho từng nhát.
        private const string Hit1PrefabName = "Slash_10";
        private const string Hit2PrefabName = "Slash_22";
        private const string Hit3PrefabName = "Slash_8";
        private const string CritPrefabName = "Slash_8";

        // Màu từng nhát đã đo từ video King's Raid (Prompt 67) — giữ nguyên chính xác.
        public static readonly Color Hit1SlashTint = new Color(0.95f, 0.98f, 1.00f, 1.00f);
        public static readonly Color Hit2SlashTint = new Color(0.38f, 0.34f, 0.76f, 1.00f);
        public static readonly Color Hit3SlashTint = new Color(0.40f, 0.38f, 0.62f, 1.00f);
        public static readonly Color SlashEdgeHighlightColor = Color.white;

        // Màu đỏ cho đòn chí mạng (Crit).
        public static readonly Color CritSlashColor = new Color(1.00f, 0.25f, 0.20f, 1.00f);

        // Bảng màu thánh quang của Isaiah (giữ nguyên nhánh ParticleSystem cũ, IsaiahAttackProjectile cũng mượn 3 hằng này).
        public static readonly Color IsaiahMainColor = new Color(1.00f, 0.99f, 0.90f, 1.00f);
        public static readonly Color IsaiahTrailColor = new Color(1.00f, 0.93f, 0.68f, 0.95f);
        public static readonly Color IsaiahWindColor = new Color(1.00f, 0.95f, 0.78f, 0.85f);

        /// <summary>
        /// Cấu hình đo cho từng nhát đánh trong combo 3 nhát (1..3).
        /// </summary>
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

        // Property ID của exposed properties đọc từ Blackboard của Slash_Basic_Additive_V1.vfx.
        private static readonly int FirstColorPropId = Shader.PropertyToID("FirstColor");
        private static readonly int SecondColorPropId = Shader.PropertyToID("SecondColor");
        private static readonly int ThirdColorPropId = Shader.PropertyToID("ThirdColor");
        private static readonly int FresnelColorPropId = Shader.PropertyToID("Fresnel Color");
        private static readonly int SlashLengthPropId = Shader.PropertyToID("SlashLength");
        private static readonly int SlashSpeedPropId = Shader.PropertyToID("SlashSpeed");
        private static readonly int ParticleBrightnessPropId = Shader.PropertyToID("ParticleBrightnessMultiplier");

        // Property ID dùng cho nhánh ParticleSystem cũ của Isaiah.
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

        private static readonly Dictionary<string, GameObject> PrefabCache = new Dictionary<string, GameObject>(4);

        private static int _activeCount;

        /// <summary>
        /// Số lượng hiệu ứng vệt chém đang hoạt động (dùng để kiểm tra không rò rỉ sau combo).
        /// </summary>
        public static int ActiveEffectCount => _activeCount;

        private readonly List<ParticleSystem> _systems = new List<ParticleSystem>(3);
        private readonly List<Material> _runtimeMaterials = new List<Material>(3);
        private VisualEffect _visualEffect;
        private Transform _vfxChildTransform;
        private float _duration = DefaultDurationSeconds;
        private float _worldScale = DefaultWorldScale;
        private float _elapsed;
        private float _facingSign = 1f;
        private bool _isFinished;
        private bool _countedActive;
        private bool _usesVfxGraph;
        private string _selectedPrefabName = string.Empty;

        public float Duration => _duration;
        public float Elapsed => _elapsed;
        public bool IsFinished => _isFinished;
        public int LayerCount => _usesVfxGraph ? (_visualEffect != null ? 1 : 0) : _systems.Count;
        public int ParticleSystemCount => _systems.Count;
        public float FacingSign => _facingSign;
        public string EffectTag { get; private set; } = "Hero";
        public bool IsCrit { get; private set; }
        public int HitIndex { get; private set; } = 1;
        public bool UsesSweepArc { get; private set; }
        public Transform SweepRigTransform => _vfxChildTransform;
        public SlashHitConfig ActiveHitConfig { get; private set; }
        public Color ResolvedMainColor { get; private set; }
        public Color ResolvedTrailColor { get; private set; }
        public Color ResolvedWindColor { get; private set; }

        /// <summary>
        /// Component VisualEffect đang chạy nếu dùng nhánh VFX Graph (null nếu là nhánh Isaiah ParticleSystem).
        /// </summary>
        public VisualEffect ActiveVisualEffect => _visualEffect;

        /// <summary>
        /// True nếu hiệu ứng đang dùng VFX Graph của Adjustable Slash VFX Pack.
        /// </summary>
        public bool UsesVfxGraph => _usesVfxGraph;

        /// <summary>
        /// Tên prefab VFX Graph đã chọn cho nhát chém hiện tại.
        /// </summary>
        public string SelectedPrefabName => _selectedPrefabName;

        /// <summary>
        /// Trả về cấu hình đo cho từng nhát trong combo 3 nhát đánh thường (1..3).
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
        /// Nội suy vị trí Bézier cục bộ theo tiến độ quét chuẩn hoá [0, 1] của cấu hình nhát hiện tại.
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
        /// Chiếu tâm RectTransform UI sang toạ độ world trên mặt phẳng phía trước targetPlaneZ.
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
        /// Spawn hiệu ứng vệt chém chiếu theo tâm một RectTransform UI.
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
        /// Spawn hiệu ứng vệt chém tại worldPosition hướng về camera.
        /// Nhát đánh thường (1/2/3) và crit dùng prefab VFX Graph (khởi tạo INACTIVE, gán đủ property rồi mới Active).
        /// Riêng nhánh Isaiah giữ nguyên ParticleSystem cũ.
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
            string resolvedTag = string.IsNullOrEmpty(effectTag) ? "Hero" : effectTag;
            int normalizedHitIndex = Mathf.Clamp(hitIndex, 1, 3);
            bool isIsaiah = string.Equals(resolvedTag, "Isaiah", StringComparison.OrdinalIgnoreCase);

            // Nhánh Isaiah vẫn dùng sprite ParticleSystem cũ nên kiểm tra sprite đầu vào.
            if (isIsaiah && mainSlashSprite == null && bladeTrailSprite == null && windTrailSprite == null)
            {
                Debug.LogWarning("[NormalAttackSlashEffect] All Isaiah sprites are null; skipping effect spawn.");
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
            if (!isIsaiah)
            {
                // Dời tâm spawn từ bounds.center về giữa thân Thú Băng Tinh 2D (tránh lệch sang đuôi và hạ xuống đúng tâm ngực).
                Vector3 screenRight = cam != null ? cam.transform.right : Vector3.right;
                Vector3 screenUp = cam != null ? cam.transform.up : Vector3.up;
                spawnPosition -= screenRight * (BossTorsoOffsetFactor * worldScale * facingSign);
                spawnPosition -= screenUp * BossTorsoVerticalDropWorld;
            }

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

            GameObject root = new GameObject("NormalAttackSlashEffect_Runtime");
            // Quy tắc VFX Graph: phải để INACTIVE trước khi gắn prefab con và gán toàn bộ exposed property.
            if (!isIsaiah)
            {
                root.SetActive(false);
            }

            root.transform.position = spawnPosition;
            root.transform.rotation = cam != null ? cam.transform.rotation : Quaternion.identity;
            root.transform.localScale = Vector3.one;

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

            // Nếu là VFX Graph mà không load được prefab hợp lệ thì huỷ root ngay, không để rò rỉ.
            if (!isIsaiah && effect._visualEffect == null)
            {
                effect.DestroyRuntimeRoot();
                return null;
            }

            // Chỉ bật Active sau khi đã gán xong toàn bộ màu, độ dài, tốc độ, hướng và sorting order.
            if (!isIsaiah)
            {
                root.SetActive(true);
            }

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
            ActiveHitConfig = GetHitConfig(HitIndex);
            ResolvedMainColor = mainColor;
            ResolvedTrailColor = trailColor;
            ResolvedWindColor = windColor;

            if (!_countedActive)
            {
                _activeCount++;
                _countedActive = true;
            }

            bool isIsaiah = string.Equals(effectTag, "Isaiah", StringComparison.OrdinalIgnoreCase);
            if (isIsaiah)
            {
                _usesVfxGraph = false;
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

                StartParticleSystems();
            }
            else
            {
                _usesVfxGraph = true;
                UsesSweepArc = false;
                InitializeVfxGraphSlash(mainColor, trailColor, sortingOrderOffset, isCrit, HitIndex);
            }
        }

        private void InitializeVfxGraphSlash(
            Color mainColor,
            Color trailColor,
            int sortingOrderOffset,
            bool isCrit,
            int hitIndex)
        {
            // Map nhát chém -> prefab VFX Graph:
            // - Nhát 1 (trắng, ngắn, mỏng, ngang): Slash_10
            // - Nhát 2 (tím-xanh, cung lớn chéo lên): Slash_22
            // - Nhát 3 (tím, cung lớn chéo xuống): Slash_8
            // - Crit (đỏ, lớn hơn, 0.80s): Slash_8
            string prefabName = ResolveVfxPrefabName(isCrit, hitIndex);
            _selectedPrefabName = prefabName;

            GameObject prefab = LoadSlashPrefab(prefabName);
            if (prefab == null)
            {
                Debug.LogError($"[NormalAttackSlashEffect] Khong tim thay prefab VFX '{prefabName}' trong Resources.");
                return;
            }

            // Parent đang INACTIVE nên instance con tạo ra cũng ở trạng thái INACTIVE trước khi set property.
            GameObject vfxGo = Instantiate(prefab, transform, false);
            vfxGo.name = $"SlashVfx_{prefabName}";
            _vfxChildTransform = vfxGo.transform;

            // Quy tắc xoay: SlashMesh mặc định nằm trên mặt phẳng XZ -> xoay X = -90 độ để dựng lên mặt phẳng XY hướng camera,
            // rồi xoay Z theo góc nhát đánh (nhát 1 ngang, nhát 2 chéo lên, nhát 3 chéo xuống).
            float rollDeg = ResolveHitRollDegrees(isCrit, hitIndex) * _facingSign;
            Quaternion rollRot = Quaternion.AngleAxis(rollDeg, Vector3.forward);
            _vfxChildTransform.localRotation = rollRot * Quaternion.Euler(-90f, 0f, 0f);

            // Quy tắc scale: quy đổi từ worldScale bằng một hệ số thống nhất; Crit nhân thêm hệ số để lớn hơn nhát thường.
            float scaleFactor = _worldScale * VfxScalePerWorldUnit * (isCrit ? CritVfxScaleMultiplier : 1f);
            _vfxChildTransform.localScale = new Vector3(
                scaleFactor * _facingSign,
                scaleFactor,
                scaleFactor);

            // Dời ngược tâm vòng cung SlashMesh theo hướng pháp tuyến đã xoay để lưỡi chém cắt trực tiếp qua tâm thân boss.
            _vfxChildTransform.localPosition = rollRot * new Vector3(0f, -SlashArcRadiusLocalOffset * scaleFactor, 0f);

            _visualEffect = vfxGo.GetComponent<VisualEffect>();
            if (_visualEffect == null)
            {
                Debug.LogError($"[NormalAttackSlashEffect] Prefab '{prefabName}' thieu component VisualEffect.");
                DestroyImmediateOrRuntime(vfxGo);
                _vfxChildTransform = null;
                return;
            }

            // Gán tốc độ để vòng đời khớp _duration (SlashSpeed ~ 1 / duration => 0.20s -> 5.0, Crit 0.80s -> 1.25).
            float slashSpeed = Mathf.Max(0.25f, 1f / _duration);
            float slashLength = ResolveSlashLength(isCrit, hitIndex);

            // Giữ đúng sắc độ màu đã đo từ King's Raid / Crit:
            // VisualEffect.SetVector4 nhận giá trị trong không gian Linear (trùng với cách Unity lưu HDR Color trong prefab).
            // Chuyển tint sRGB -> tint.linear trước khi nhân cường độ để kênh G/B không bị đẩy lên > 1.0 gây cháy trắng!
            Color hdrFirst;
            Color hdrSecond;
            Color hdrThird;
            Color hdrFresnel;
            if (isCrit)
            {
                // Crit đỏ rực: dùng CritSlashColor.linear (R=1.0, G=0.051, B=0.033) để giữ sắc đỏ thẫm rực trên nền xám.
                hdrFirst = BuildHdrColor(mainColor, 1.45f);
                hdrSecond = BuildHdrColor(mainColor, 2.00f);
                hdrThird = BuildHdrColor(mainColor, 2.50f);
                hdrFresnel = BuildHdrColor(mainColor, 1.80f);
            }
            else if (hitIndex == 1)
            {
                // Nhát 1 trắng: rõ nét trên nền rừng xám.
                hdrFirst = BuildHdrColor(mainColor, 1.40f);
                hdrSecond = BuildHdrColor(trailColor, 1.85f);
                hdrThird = BuildHdrColor(Color.white, 2.00f);
                hdrFresnel = BuildHdrColor(mainColor, 1.50f);
            }
            else
            {
                // Nhát 2 (tím-xanh) & Nhát 3 (tím): giữ sắc độ tím-xanh / tím chuẩn theo tint.linear.
                hdrFirst = BuildHdrColor(mainColor, 0.90f);
                hdrSecond = BuildHdrColor(mainColor, 1.30f);
                hdrThird = BuildHdrColor(mainColor, 1.65f);
                hdrFresnel = BuildHdrColor(mainColor, 1.15f);
            }

            _visualEffect.SetFloat(SlashSpeedPropId, slashSpeed);
            _visualEffect.SetFloat(SlashLengthPropId, slashLength);
            _visualEffect.SetFloat(ParticleBrightnessPropId, 1.15f);
            _visualEffect.SetVector4(FirstColorPropId, new Vector4(hdrFirst.r, hdrFirst.g, hdrFirst.b, 1f));
            _visualEffect.SetVector4(SecondColorPropId, new Vector4(hdrSecond.r, hdrSecond.g, hdrSecond.b, 1f));
            _visualEffect.SetVector4(ThirdColorPropId, new Vector4(hdrThird.r, hdrThird.g, hdrThird.b, 1f));
            _visualEffect.SetVector4(FresnelColorPropId, new Vector4(hdrFresnel.r, hdrFresnel.g, hdrFresnel.b, 1f));

            Renderer vfxRenderer = vfxGo.GetComponent<Renderer>();
            if (vfxRenderer != null)
            {
                // Giữ đúng thứ tự đè trên sprite boss như ParticleSystem cũ (102 + sortingOrderOffset).
                vfxRenderer.sortingOrder = 102 + sortingOrderOffset;
            }
        }

        private static string ResolveVfxPrefabName(bool isCrit, int hitIndex)
        {
            if (isCrit)
            {
                return CritPrefabName;
            }

            switch (Mathf.Clamp(hitIndex, 1, 3))
            {
                case 2:
                    return Hit2PrefabName;
                case 3:
                    return Hit3PrefabName;
                default:
                    return Hit1PrefabName;
            }
        }

        private static float ResolveSlashLength(bool isCrit, int hitIndex)
        {
            if (isCrit)
            {
                return CritSlashLength;
            }

            switch (Mathf.Clamp(hitIndex, 1, 3))
            {
                case 2:
                    return Hit2SlashLength;
                case 3:
                    return Hit3SlashLength;
                default:
                    return Hit1SlashLength;
            }
        }

        private static float ResolveHitRollDegrees(bool isCrit, int hitIndex)
        {
            if (isCrit)
            {
                return CritRollDeg;
            }

            switch (Mathf.Clamp(hitIndex, 1, 3))
            {
                case 2:
                    return Hit2RollDeg;
                case 3:
                    return Hit3RollDeg;
                default:
                    return Hit1RollDeg;
            }
        }

        private static Color BuildHdrColor(Color tint, float intensityMultiplier)
        {
            Color lin = tint.linear;
            return new Color(
                Mathf.Max(0f, lin.r) * intensityMultiplier,
                Mathf.Max(0f, lin.g) * intensityMultiplier,
                Mathf.Max(0f, lin.b) * intensityMultiplier,
                1f);
        }

        private static GameObject LoadSlashPrefab(string prefabName)
        {
            if (string.IsNullOrEmpty(prefabName))
            {
                return null;
            }

            if (PrefabCache.TryGetValue(prefabName, out GameObject cached) && cached != null)
            {
                return cached;
            }

            GameObject loaded = Resources.Load<GameObject>(prefabName);
            if (loaded != null)
            {
                PrefabCache[prefabName] = loaded;
            }

            return loaded;
        }

        private void StartParticleSystems()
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

        /// <summary>
        /// Cập nhật thời gian sống của hiệu ứng theo deltaTime, dừng VFX và huỷ GameObject khi hết hạn.
        /// Public để phục vụ test vòng đời và kiểm tra chống rò rỉ.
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

                if (!Application.isPlaying)
                {
                    if (_usesVfxGraph && _visualEffect != null)
                    {
                        _visualEffect.Simulate(deltaTime, 1);
                    }
                    else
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
            }

            if (_elapsed >= _duration)
            {
                _isFinished = true;
                if (_visualEffect != null)
                {
                    _visualEffect.Stop();
                }

                DestroyRuntimeRoot();
            }
        }

        private void DestroyRuntimeRoot()
        {
            ReleaseActiveCount();
            ReleaseMaterials();
            DestroyImmediateOrRuntime(gameObject);
        }

        private static void DestroyImmediateOrRuntime(UnityEngine.Object target)
        {
            if (target == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(target);
            }
            else
            {
                DestroyImmediate(target);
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

                DestroyImmediateOrRuntime(mat);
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
