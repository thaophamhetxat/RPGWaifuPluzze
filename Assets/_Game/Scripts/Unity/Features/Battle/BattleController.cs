using System.Collections;
using RPGWaifuPluzze.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Wires the Battle screen (Prompt 34 / D07) to StageConfig, HeroConfig, and PlayerSaveData.
    /// </summary>
    public class BattleController : MonoBehaviour
    {
        private const string BattleStanceStateName = "Astand";
        private const string RunStateName = "Run";
        private static readonly string[] AttackStateNames = { "Attack1_1", "Attack1_2", "Attack1_3" };
        private static readonly string[] AttackClipNames =
        {
            "Hero_Clause_Traitor@Attack1_Attack1-1",
            "Hero_Clause_Traitor@Attack1_Attack1-2",
            "Hero_Clause_Traitor@Attack1_Attack1-3"
        };
        private static readonly int BaseColorPropertyId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorPropertyId = Shader.PropertyToID("_Color");

        [Header("Configs")]
        public StageConfig stageConfig;
        public HeroConfig heroConfig;
        public HeroConfig supportHeroConfig;
        public ItemDatabase itemDatabase;

        [Header("Battle Stage (3D)")]
        public Transform heroRoot;
        public Transform bossPlaceholder;
        public RuntimeAnimatorController heroAnimatorController;
        public RuntimeAnimatorController bossAnimatorController;
        public GameObject facialPrefab;
        public CostumeConfig[] costumes;

        [Header("Support Hero Stage (3D, Prompt 69)")]
        public RuntimeAnimatorController supportAnimatorController;
        public GameObject supportFacialPrefab;
        public CostumeConfig[] supportCostumes;
        public Vector3 supportHeroLocalOffset = new Vector3(1.05f, 0f, -0.55f);
        // Số chỉnh prototype — màu tối cho khối vuông placeholder boss trước khi thay bằng BossConfig.prefab.
        public Color bossPlaceholderColor = new Color(0.16f, 0.13f, 0.18f, 1f);
        // Số chỉnh prototype — tốc độ hero chạy tới boss (đo HeroRoot.x=1.65 -> BossPlaceholder.x=-1.65, quãng đường 2.10u / 2.1f ~ 1.0s).
        public float runSpeed = 2.1f;
        // Số chỉnh prototype — khoảng cách dừng trước tâm boss (đo nửa-rộng Thú Băng Tinh 0.9984 + 0.35 = 1.35).
        public float stopDistance = 1.35f;

        private GameObject currentHeroModel;
        private Transform runtimeSupportHeroRoot;
        private GameObject currentSupportHeroModel;
        private GameObject currentBossModel;
        private bool isAttacking;

        public GameObject CurrentSupportHeroModel => currentSupportHeroModel;

        [Header("Stage & Boss UI")]
        public TMP_Text stageTitleText;
        public TMP_Text bossTitleText;
        public Image bossHpFillImage;
        public Image progressFillImage;

        [Header("Skill Bar UI (Prompt 86 — 4 skill hero + 1 skill Isaiah)")]
        public Image[] skillIconImages;

        [Header("Normal Attack Effect (Prompt 51)")]
        public Sprite normalAttackSlashMainSprite;
        public Sprite normalAttackSlashTrailSprite;
        public Sprite normalAttackSlashWindSprite;
        public float normalAttackEffectScale = 2.4f;

        private void Start()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            CharacterPositionConfigStore.ApplyForScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().name,
                heroRoot,
                null,
                bossPlaceholder);
#endif
            RefreshBattleFromConfig();
            SetupBattleStage();
        }

        public void SetupBattleStage()
        {
            SpawnActiveBoss();
            SpawnActiveHero();
            SpawnSupportHeroIfInFormation();
        }

        public void OnAttackButton()
        {
            if (isAttacking)
            {
                return;
            }

            if (heroRoot == null || bossPlaceholder == null)
            {
                Debug.LogError("[BattleController] heroRoot or bossPlaceholder is missing; cannot run attack sequence.", this);
                return;
            }

            isAttacking = true;
            StartCoroutine(RunSlashAndOpenMatch3Routine());
        }

        public static float MoveTowards(float current, float target, float maxDelta)
        {
            if (maxDelta <= 0f)
            {
                return current;
            }

            float delta = target - current;
            if (Mathf.Abs(delta) <= maxDelta)
            {
                return target;
            }

            return current + Mathf.Sign(delta) * maxDelta;
        }

        private IEnumerator RunSlashAndOpenMatch3Routine()
        {
            Animator animator = heroRoot.GetComponent<Animator>();
            float bossX = bossPlaceholder.position.x;
            float directionToHero = heroRoot.position.x >= bossX ? 1f : -1f;
            float stopX = bossX + directionToHero * stopDistance;

            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.Play(RunStateName, 0, 0f);
                animator.Update(0f);
            }

            float speed = Mathf.Max(0.01f, runSpeed);
            while (Mathf.Abs(heroRoot.position.x - bossX) > stopDistance)
            {
                Vector3 pos = heroRoot.position;
                float nextX = MoveTowards(pos.x, stopX, speed * Time.deltaTime);
                heroRoot.position = new Vector3(nextX, pos.y, pos.z);
                if (Mathf.Approximately(nextX, stopX))
                {
                    break;
                }

                yield return null;
            }

            for (int slashIndex = 0; slashIndex < AttackStateNames.Length; slashIndex++)
            {
                float attackDuration = 0f;
                if (animator != null && animator.runtimeAnimatorController != null)
                {
                    animator.Play(AttackStateNames[slashIndex], 0, 0f);
                    animator.Update(0f);
                    attackDuration = ResolveClipLength(animator, AttackClipNames[slashIndex]);
                }

                if (attackDuration <= 0f)
                {
                    attackDuration = NormalAttackSlashEffect.DefaultDurationSeconds;
                }

                float hitDelay = attackDuration * 0.45f;
                if (hitDelay > 0f)
                {
                    yield return new WaitForSeconds(hitDelay);
                }

                SpawnNormalAttackEffect(NormalAttackSlashEffect.DefaultDurationSeconds, slashIndex + 1);

                float remaining = Mathf.Max(0f, attackDuration - hitDelay);
                if (remaining > 0f)
                {
                    yield return new WaitForSeconds(remaining);
                }
            }

            SceneNavigator navigator = GetComponent<SceneNavigator>();
            if (navigator == null)
            {
                navigator = FindAnyObjectByType<SceneNavigator>();
            }

            if (navigator != null)
            {
                navigator.OpenMatch3Battle();
            }
            else
            {
                Debug.LogError("[BattleController] SceneNavigator is missing; cannot open Match3Battle.", this);
                isAttacking = false;
            }
        }

        private void SpawnNormalAttackEffect(float effectDuration, int hitIndex = 1)
        {
            if (bossPlaceholder == null)
            {
                return;
            }

            Camera cam = Camera.main;
            Renderer bossRenderer = bossPlaceholder.GetComponentInChildren<Renderer>();
            Vector3 bossCenter = bossRenderer != null
                ? bossRenderer.bounds.center
                : bossPlaceholder.position + Vector3.up * 0.9f;
            Vector3 toCam = cam != null
                ? (cam.transform.position - bossCenter).normalized
                : Vector3.forward;
            float offsetDistance = bossRenderer != null
                ? Mathf.Max(0.45f, bossRenderer.bounds.extents.z * 0.5f + 0.15f)
                : bossPlaceholder.lossyScale.z * 0.5f + 0.15f;
            Vector3 hitPos = bossCenter + toCam * offsetDistance;

            Vector3 attackDir = heroRoot != null
                ? bossPlaceholder.position - heroRoot.position
                : Vector3.left;
            attackDir.y = 0f;
            attackDir.z = 0f;

            NormalAttackSlashEffect.Spawn(
                hitPos,
                attackDir,
                normalAttackSlashMainSprite,
                normalAttackSlashTrailSprite,
                normalAttackSlashWindSprite,
                effectDuration,
                normalAttackEffectScale,
                cam,
                hitIndex: hitIndex);
        }

        private static float ResolveClipLength(Animator animator, string clipName)
        {
            if (animator == null || animator.runtimeAnimatorController == null)
            {
                return 0f;
            }

            AnimationClip[] clips = animator.runtimeAnimatorController.animationClips;
            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i] != null && clips[i].name == clipName)
                {
                    return clips[i].length;
                }
            }

            return 0f;
        }

        private void SpawnActiveBoss()
        {
            if (bossPlaceholder == null)
            {
                return;
            }

            BossConfig boss = stageConfig != null ? stageConfig.boss : null;
            if (boss == null || boss.prefab == null)
            {
                ApplyBossPlaceholderTint();
                return;
            }

            for (int i = bossPlaceholder.childCount - 1; i >= 0; i--)
            {
                Transform existing = bossPlaceholder.GetChild(i);
                existing.SetParent(null, false);
                Destroy(existing.gameObject);
            }

            GameObject spawned = GameRoot.Instance != null && GameRoot.Instance.BossFactory != null
                ? GameRoot.Instance.BossFactory.Create(boss.bossId, bossPlaceholder, new[] { boss })
                : Instantiate(boss.prefab, bossPlaceholder);

            if (spawned == null)
            {
                ApplyBossPlaceholderTint();
                return;
            }

            currentBossModel = spawned;
            spawned.transform.localPosition = Vector3.zero;
            spawned.transform.localRotation = Quaternion.identity;
            spawned.transform.localScale = Vector3.one;

            AlignBossModelToParentGround(bossPlaceholder, spawned);

            if (bossAnimatorController != null)
            {
                Animator bossAnim = spawned.GetComponentInChildren<Animator>(true) ?? spawned.AddComponent<Animator>();
                bossAnim.runtimeAnimatorController = bossAnimatorController;
            }
        }

        private static void AlignBossModelToParentGround(Transform root, GameObject model)
        {
            if (root == null || model == null)
            {
                return;
            }

            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                return;
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            float worldDeltaY = root.position.y - bounds.min.y;
            float scaleY = Mathf.Max(0.001f, root.lossyScale.y);
            Vector3 localPos = model.transform.localPosition;
            localPos.y += worldDeltaY / scaleY;
            model.transform.localPosition = localPos;
        }

        private void ApplyBossPlaceholderTint()
        {
            if (bossPlaceholder == null)
            {
                return;
            }

            Renderer bossRenderer = bossPlaceholder.GetComponent<Renderer>();
            if (bossRenderer == null)
            {
                return;
            }

            MaterialPropertyBlock block = new MaterialPropertyBlock();
            bossRenderer.GetPropertyBlock(block);
            block.SetColor(BaseColorPropertyId, bossPlaceholderColor);
            block.SetColor(ColorPropertyId, bossPlaceholderColor);
            bossRenderer.SetPropertyBlock(block);
        }

        private void SpawnActiveHero()
        {
            if (heroRoot == null || costumes == null || costumes.Length == 0)
            {
                Debug.LogError("[BattleController] heroRoot or costumes are not assigned.", this);
                return;
            }

            if (GameRoot.Instance == null || GameRoot.Instance.HeroFactory == null)
            {
                Debug.LogError("[BattleController] GameRoot/HeroFactory is missing; hero was not created.", this);
                return;
            }

            string activeHeroId = ResolveActiveHeroId();
            int wornCostumeIndex = RebelClauseAssembler.GetWornCostumeIndex();

            GameObject createdModel = GameRoot.Instance.HeroFactory.Create(
                activeHeroId,
                wornCostumeIndex,
                heroRoot,
                currentHeroModel,
                heroAnimatorController,
                facialPrefab,
                costumes);

            if (createdModel != null)
            {
                currentHeroModel = createdModel;
                ResetHeroAnimatorToBattleStance();
            }
        }

        public void SpawnSupportHeroIfInFormation()
        {
            string expectedSupportId = supportHeroConfig != null && !string.IsNullOrEmpty(supportHeroConfig.heroId)
                ? supportHeroConfig.heroId
                : HeroIds.Isaiah;

            PlayerSaveData save = GameRoot.Instance != null ? GameRoot.Instance.SaveData : null;
            string slot2HeroId = save != null ? HeroFormationService.GetSlotHeroId(save.heroes, 1) : null;
            if (!string.Equals(slot2HeroId, expectedSupportId, System.StringComparison.Ordinal))
            {
                if (runtimeSupportHeroRoot != null)
                {
                    if (Application.isPlaying) Destroy(runtimeSupportHeroRoot.gameObject);
                    else DestroyImmediate(runtimeSupportHeroRoot.gameObject);
                    runtimeSupportHeroRoot = null;
                }
                currentSupportHeroModel = null;
                return;
            }

            if (heroRoot == null || supportCostumes == null || supportCostumes.Length == 0 ||
                GameRoot.Instance == null || GameRoot.Instance.HeroFactory == null)
            {
                return;
            }

            if (runtimeSupportHeroRoot == null)
            {
                GameObject supportGo = new GameObject("SupportHeroRoot");
                runtimeSupportHeroRoot = supportGo.transform;
            }

            runtimeSupportHeroRoot.position = heroRoot.position + supportHeroLocalOffset;
            runtimeSupportHeroRoot.rotation = heroRoot.rotation;
            runtimeSupportHeroRoot.localScale = heroRoot.localScale;

            GameObject createdSupport = GameRoot.Instance.HeroFactory.CreateWorn(
                expectedSupportId,
                runtimeSupportHeroRoot,
                currentSupportHeroModel,
                supportAnimatorController,
                supportFacialPrefab,
                supportCostumes);

            if (createdSupport != null)
            {
                currentSupportHeroModel = createdSupport;
                Animator supportAnim = createdSupport.GetComponent<Animator>();
                if (supportAnim != null && supportAnim.runtimeAnimatorController != null)
                {
                    supportAnim.Play(BattleStanceStateName, 0, 0f);
                    supportAnim.Update(0f);
                }
            }
        }

        private string ResolveActiveHeroId()
        {
            PlayerSaveData save = GameRoot.Instance != null ? GameRoot.Instance.SaveData : null;
            if (save != null && save.heroes != null && !string.IsNullOrEmpty(save.heroes.activeHeroId))
            {
                return save.heroes.activeHeroId;
            }

            if (heroConfig != null && !string.IsNullOrEmpty(heroConfig.heroId))
            {
                return heroConfig.heroId;
            }

            return HeroFactory.RebelClauseId;
        }

        private void ResetHeroAnimatorToBattleStance()
        {
            if (heroRoot == null)
            {
                return;
            }

            Animator animator = heroRoot.GetComponent<Animator>();
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.Play(BattleStanceStateName, 0, 0f);
                animator.Update(0f);
            }
        }

        public void RefreshBattleFromConfig()
        {
            if (stageConfig != null)
            {
                if (stageTitleText != null)
                {
                    stageTitleText.text = stageConfig.displayName;
                }

                if (bossTitleText != null && stageConfig.boss != null)
                {
                    bossTitleText.text = FormatBossTitle(stageConfig.boss.displayName);
                }
            }
            else
            {
                Debug.LogError("[BattleController] stageConfig is not assigned.", this);
            }

            // Máu boss đầy khi vào ải; thanh tiến độ mini-boss bắt đầu ở mức 0.
            SetAnchorBarFill(bossHpFillImage, 1f);
            SetAnchorBarFill(progressFillImage, 0f);

            if (heroConfig == null)
            {
                Debug.LogError("[BattleController] heroConfig is not assigned.", this);
            }
            else
            {
                RefreshSkillIconsFromConfig();
            }
        }

        /// <summary>
        /// Đồng bộ icon 5 nút kỹ năng quanh nút ATK từ SkillConfig (ô 1..4 của hero chính + ô 5 của Isaiah).
        /// </summary>
        private void RefreshSkillIconsFromConfig()
        {
            if (skillIconImages == null || skillIconImages.Length == 0)
            {
                return;
            }

            int heroSkillCount = heroConfig != null && heroConfig.skills != null ? heroConfig.skills.Count : 0;
            for (int i = 0; i < skillIconImages.Length; i++)
            {
                Image img = skillIconImages[i];
                if (img == null)
                {
                    continue;
                }

                SkillConfig sk = null;
                if (i < heroSkillCount)
                {
                    sk = heroConfig.skills[i];
                }
                else if (i == heroSkillCount && supportHeroConfig != null && supportHeroConfig.skills != null && supportHeroConfig.skills.Count > 0)
                {
                    sk = supportHeroConfig.skills[0];
                }

                if (sk != null && sk.icon != null)
                {
                    img.sprite = sk.icon;
                }
            }
        }

        public static string FormatBossTitle(string bossDisplayName)
        {
            return "<color=#E84545>BOSS:</color> <color=#F5F3EE>" + bossDisplayName + "</color>";
        }

        private static void SetAnchorBarFill(Image fillImage, float normalized)
        {
            if (fillImage == null) return;
            float clamped = Mathf.Clamp01(normalized);
            RectTransform rt = fillImage.rectTransform;
            rt.anchorMax = new Vector2(clamped, rt.anchorMax.y);
            fillImage.enabled = clamped > 0f;
        }
    }
}
