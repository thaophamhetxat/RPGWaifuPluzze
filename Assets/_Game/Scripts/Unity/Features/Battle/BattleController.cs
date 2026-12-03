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

        private GameObject currentHeroModel;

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
