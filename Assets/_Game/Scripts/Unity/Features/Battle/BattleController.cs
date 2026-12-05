using System.Collections;
using System.Globalization;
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

        [Header("Battle Stage (3D)")]
        public Transform heroRoot;
        public Transform bossPlaceholder;
        public RuntimeAnimatorController heroAnimatorController;
        public GameObject facialPrefab;
        public CostumeConfig[] costumes;
        // Số chỉnh prototype — màu tối cho khối vuông placeholder boss trước khi thay bằng BossConfig.prefab.
        public Color bossPlaceholderColor = new Color(0.16f, 0.13f, 0.18f, 1f);
        // Số chỉnh prototype — tốc độ hero chạy tới boss (đo HeroRoot.x=1.65 -> BossPlaceholder.x=-1.65, quãng đường 2.10u / 2.1f ~ 1.0s).
        public float runSpeed = 2.1f;
        // Số chỉnh prototype — khoảng cách dừng trước tâm boss (BossPlaceholder scale.x=1.15 -> bán kính 0.575, dừng cách mép ~0.625u để chém).
        public float stopDistance = 1.2f;

        private GameObject currentHeroModel;
        private bool isAttacking;

        [Header("Stage & Boss UI")]
        public TMP_Text stageTitleText;
        public TMP_Text bossTitleText;
        public Image bossHpFillImage;
        public Image progressFillImage;

        [Header("Hero Card UI")]
        public TMP_Text heroNameText;
        public TMP_Text heroClassLevelText;
        public TMP_Text powerValueText;
        public TMP_Text hpValueText;
        public TMP_Text mpValueText;
        public Image heroHpFillImage;
        public Image heroMpFillImage;

        [Header("Reward UI")]
        public TMP_Text coinRewardText;
        public TMP_Text gemRewardText;

        [Header("Normal Attack Effect (Prompt 51)")]
        public Sprite normalAttackSlashMainSprite;
        public Sprite normalAttackSlashTrailSprite;
        public Sprite normalAttackSlashWindSprite;
        public float normalAttackEffectScale = 2.4f;

        private void Start()
        {
            RefreshBattleFromConfig();
            SetupBattleStage();
        }

        public void SetupBattleStage()
        {
            ApplyBossPlaceholderTint();
            SpawnActiveHero();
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

                SpawnNormalAttackEffect(attackDuration);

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

        private void SpawnNormalAttackEffect(float attackDuration)
        {
            if (bossPlaceholder == null)
            {
                return;
            }

            Camera cam = Camera.main;
            Vector3 toCam = cam != null
                ? (cam.transform.position - bossPlaceholder.position).normalized
                : Vector3.forward;
            float offsetDistance = bossPlaceholder.lossyScale.z * 0.5f + 0.15f;
            Vector3 hitPos = bossPlaceholder.position + toCam * offsetDistance;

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
                attackDuration,
                normalAttackEffectScale,
                cam);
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

                if (coinRewardText != null)
                {
                    coinRewardText.text = FormatReward(stageConfig.goldReward);
                }

                if (gemRewardText != null)
                {
                    gemRewardText.text = FormatReward(stageConfig.gemReward);
                }
            }
            else
            {
                Debug.LogError("[BattleController] stageConfig is not assigned.", this);
            }

            // Boss HP is full on stage entry; progress bar starts empty (0 mini-bosses cleared).
            SetAnchorBarFill(bossHpFillImage, 1f);
            SetAnchorBarFill(progressFillImage, 0f);

            if (heroConfig != null)
            {
                int heroLevel = ResolveHeroLevelFromSave(heroConfig.heroId);

                if (heroNameText != null)
                {
                    heroNameText.text = heroConfig.displayName;
                }

                if (heroClassLevelText != null)
                {
                    heroClassLevelText.text = FormatHeroClassLevel(heroConfig.heroClass, heroLevel);
                }

                if (powerValueText != null)
                {
                    powerValueText.text = FormatPower(heroConfig.power);
                }

                if (hpValueText != null)
                {
                    hpValueText.text = FormatStatBar(heroConfig.hp, heroConfig.hp);
                }

                if (mpValueText != null)
                {
                    mpValueText.text = FormatStatBar(heroConfig.mana, heroConfig.mana);
                }

                SetWidthBarFill(heroHpFillImage, "Img_HPBarFrame", 1f);
                SetWidthBarFill(heroMpFillImage, "Img_MPBarFrame", 1f);
            }
            else
            {
                Debug.LogError("[BattleController] heroConfig is not assigned.", this);
            }
        }

        public static string FormatPower(int power)
        {
            return power.ToString("N0", CultureInfo.InvariantCulture);
        }

        public static string FormatBossTitle(string bossDisplayName)
        {
            return "<color=#E84545>BOSS:</color> <color=#F5F3EE>" + bossDisplayName + "</color>";
        }

        public static string FormatHeroClassLevel(string heroClass, int level)
        {
            return heroClass + " • Cấp " + level;
        }

        public static string FormatStatBar(int current, int max)
        {
            return current + " / " + max;
        }

        public static string FormatReward(int amount)
        {
            return "+" + amount;
        }

        private static int ResolveHeroLevelFromSave(string heroId)
        {
            int level = 1;
            PlayerSaveData save = GameRoot.Instance != null ? GameRoot.Instance.SaveData : null;
            if (save == null || save.heroes == null || save.heroes.ownedHeroes == null)
            {
                return level;
            }

            HeroSaveData found = null;
            for (int i = 0; i < save.heroes.ownedHeroes.Count; i++)
            {
                if (save.heroes.ownedHeroes[i] != null && save.heroes.ownedHeroes[i].heroId == heroId)
                {
                    found = save.heroes.ownedHeroes[i];
                    break;
                }
            }

            if (found == null && !string.IsNullOrEmpty(save.heroes.activeHeroId))
            {
                for (int i = 0; i < save.heroes.ownedHeroes.Count; i++)
                {
                    if (save.heroes.ownedHeroes[i] != null && save.heroes.ownedHeroes[i].heroId == save.heroes.activeHeroId)
                    {
                        found = save.heroes.ownedHeroes[i];
                        break;
                    }
                }
            }

            if (found != null)
            {
                level = found.level;
            }

            return level;
        }

        private static void SetAnchorBarFill(Image fillImage, float normalized)
        {
            if (fillImage == null) return;
            float clamped = Mathf.Clamp01(normalized);
            RectTransform rt = fillImage.rectTransform;
            rt.anchorMax = new Vector2(clamped, rt.anchorMax.y);
            fillImage.enabled = clamped > 0f;
        }

        private static void SetWidthBarFill(Image fillImage, string frameSiblingName, float normalized)
        {
            if (fillImage == null) return;
            float clamped = Mathf.Clamp01(normalized);
            RectTransform rt = fillImage.rectTransform;
            Transform frameTf = rt.parent != null ? rt.parent.Find(frameSiblingName) : null;
            float fullWidth = frameTf is RectTransform frameRt && frameRt.sizeDelta.x > 0f
                ? frameRt.sizeDelta.x
                : rt.sizeDelta.x;
            rt.sizeDelta = new Vector2(fullWidth * clamped, rt.sizeDelta.y);
            fillImage.enabled = clamped > 0f;
        }
    }
}
