using RPGWaifuPluzze.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Controls the Match-3 battle arena stage and HUD (Prompt 39).
    /// Spawns the active 3D hero via HeroFactory.Create in battle stance (Astand)
    /// and binds all HUD values from StageConfig, HeroConfig, and PlayerSaveData.
    /// </summary>
    public class Match3ArenaController : MonoBehaviour
    {
        private const string BattleStanceStateName = "Astand";

        [Header("Configs")]
        public StageConfig stageConfig;
        public HeroConfig heroConfig;

        [Header("Arena Stage (3D)")]
        public Transform heroRoot;
        public RuntimeAnimatorController heroAnimatorController;
        public GameObject facialPrefab;
        public CostumeConfig[] costumes;

        [Header("Header UI")]
        public TMP_Text stageTitleText;

        [Header("Hero HUD")]
        public TMP_Text heroHpValueText;
        public Image heroHpFillImage;
        public Image[] heroManaSegments;
        public TMP_Text heroRageValueText;
        public Image heroRageFillImage;

        [Header("Boss HUD")]
        public TMP_Text bossNameText;
        public TMP_Text bossHpValueText;
        public Image bossHpFillImage;
        public Image[] bossManaSegments;
        public TMP_Text bossRageValueText;
        public Image bossRageFillImage;

        [Header("Turn Strip UI")]
        public TMP_Text turnCountText;
        public TMP_Text bossCountdownText;

        [Header("Skill Bar UI")]
        public Image[] skillIconImages;

        [Header("Overlays")]
        public GameObject winPanel;

        [Header("Rage Placeholder (TAM)")]
        // Thao chốt 2026-12-04: Nộ bắt đầu = 0, max 100
        public int heroRagePlaceholder = 0;
        // Thao chốt 2026-12-04: Nộ bắt đầu = 0, max 100
        public int bossRagePlaceholder = 0;
        // TAM: gia tri No toi da cho thanh fill — cho so that (Q2).
        public int rageMaxPlaceholder = 100;

        [Header("Battle Mana")]
        // Thao chốt 2026-12-04: 5 đốt × 50 Mana = 250 tối đa
        public int battleManaMax = 250;

        private GameObject currentHeroModel;

        private void Start()
        {
            if (winPanel != null)
            {
                winPanel.SetActive(false);
            }

            RefreshHudFromConfig();
            SpawnActiveHero();
        }

        public void SpawnActiveHero()
        {
            if (heroRoot == null || costumes == null || costumes.Length == 0)
            {
                Debug.LogError("[Match3ArenaController] heroRoot or costumes are not assigned.", this);
                return;
            }

            if (GameRoot.Instance == null || GameRoot.Instance.HeroFactory == null)
            {
                Debug.LogError("[Match3ArenaController] GameRoot/HeroFactory is missing; hero was not created.", this);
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

        public void RefreshHudFromConfig()
        {
            if (stageConfig != null)
            {
                if (stageTitleText != null)
                {
                    stageTitleText.text = FormatStageTitle(stageConfig.stageId);
                }

                BossConfig boss = stageConfig.boss;
                if (boss != null)
                {
                    if (bossNameText != null)
                    {
                        bossNameText.text = boss.displayName;
                    }

                    if (bossHpValueText != null)
                    {
                        bossHpValueText.text = FormatStatBar(boss.hp, boss.hp);
                    }

                    SetAnchorBarFill(bossHpFillImage, boss.hp > 0 ? 1f : 0f);
                    SetSegmentedBarFill(bossManaSegments, boss.mana, boss.mana);
                }
                else
                {
                    Debug.LogError("[Match3ArenaController] stageConfig.boss is not assigned.", this);
                }
            }
            else
            {
                Debug.LogError("[Match3ArenaController] stageConfig is not assigned.", this);
            }

            if (heroConfig != null)
            {
                if (heroHpValueText != null)
                {
                    heroHpValueText.text = FormatStatBar(heroConfig.hp, heroConfig.hp);
                }

                SetAnchorBarFill(heroHpFillImage, heroConfig.hp > 0 ? 1f : 0f);
                // Mana mac dinh moi vao tran la 0 (5 doan deu trong, moi doan = battleManaMax / 5 = 50).
                SetSegmentedBarFill(heroManaSegments, 0, battleManaMax);

                if (skillIconImages != null && heroConfig.skills != null)
                {
                    int count = Mathf.Min(skillIconImages.Length, heroConfig.skills.Count);
                    for (int i = 0; i < count; i++)
                    {
                        if (skillIconImages[i] != null && heroConfig.skills[i] != null && heroConfig.skills[i].icon != null)
                        {
                            skillIconImages[i].sprite = heroConfig.skills[i].icon;
                        }
                    }
                }
            }
            else
            {
                Debug.LogError("[Match3ArenaController] heroConfig is not assigned.", this);
            }

            float rageMax = rageMaxPlaceholder > 0 ? rageMaxPlaceholder : 100f;

            if (heroRageValueText != null)
            {
                heroRageValueText.text = heroRagePlaceholder.ToString();
            }
            SetAnchorBarFill(heroRageFillImage, heroRagePlaceholder / rageMax);

            if (bossRageValueText != null)
            {
                bossRageValueText.text = bossRagePlaceholder.ToString();
            }
            SetAnchorBarFill(bossRageFillImage, bossRagePlaceholder / rageMax);

            if (turnCountText != null)
            {
                turnCountText.text = "Lượt 1 • Lượt của bạn";
            }

            if (bossCountdownText != null)
            {
                bossCountdownText.text = "Boss đánh sau: 2 lượt";
            }
        }

        public static string FormatStageTitle(string stageId)
        {
            return "VƯỢT ẢI " + stageId;
        }

        public static string FormatStatBar(int current, int max)
        {
            return current + " / " + max;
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

        private static void SetAnchorBarFill(Image fillImage, float normalized)
        {
            if (fillImage == null)
            {
                return;
            }

            float clamped = Mathf.Clamp01(normalized);
            RectTransform rt = fillImage.rectTransform;
            rt.anchorMax = new Vector2(clamped, rt.anchorMax.y);
            fillImage.enabled = clamped > 0f;
        }

        public static void SetSegmentedBarFill(Image[] segments, int currentValue, int maxValue)
        {
            if (segments == null || segments.Length == 0)
            {
                return;
            }

            if (maxValue <= 0 || currentValue <= 0)
            {
                for (int i = 0; i < segments.Length; i++)
                {
                    SetAnchorBarFill(segments[i], 0f);
                }
                return;
            }

            float segmentCapacity = (float)maxValue / segments.Length;
            for (int i = 0; i < segments.Length; i++)
            {
                float segStart = i * segmentCapacity;
                float segFill = Mathf.Clamp01((currentValue - segStart) / segmentCapacity);
                SetAnchorBarFill(segments[i], segFill);
            }
        }
    }
}
