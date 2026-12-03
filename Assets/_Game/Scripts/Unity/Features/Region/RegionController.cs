using RPGWaifuPluzze.Core;
using TMPro;
using UnityEngine;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Controls the Region screen (Prompt 35): spawns the active hero via HeroFactory.Create
    /// on the left side of the 3D stage (Idle clip) and binds the stage title from StageConfig.
    /// </summary>
    public class RegionController : MonoBehaviour
    {
        private const string IdleStateName = "Idle";

        [Header("Configs")]
        [SerializeField] private StageConfig stageConfig;
        [SerializeField] private HeroConfig heroConfig;

        [Header("UI")]
        [SerializeField] private TMP_Text stageTitleText;

        [Header("Hero Stage (3D)")]
        [SerializeField] private Transform heroRoot;
        [SerializeField] private GameObject currentHeroModel;
        [SerializeField] private RuntimeAnimatorController heroAnimatorController;
        [SerializeField] private GameObject facialPrefab;
        [SerializeField] private CostumeConfig[] costumes;

        [Header("Boss Placeholder (3D)")]
        [SerializeField] private Renderer bossPlaceholderRenderer;

        private static readonly Color BossPlaceholderColor = new Color(0.16f, 0.13f, 0.18f, 1f);
        private static readonly int BaseColorPropertyId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorPropertyId = Shader.PropertyToID("_Color");

        public StageConfig StageConfig => stageConfig;
        public HeroConfig HeroConfig => heroConfig;
        public TMP_Text StageTitleText => stageTitleText;
        public Transform HeroRoot => heroRoot;
        public GameObject CurrentHeroModel => currentHeroModel;

        private void Start()
        {
            RefreshStageFromConfig();
            ApplyBossPlaceholderTint();
            SpawnActiveHero();
        }

        private void ApplyBossPlaceholderTint()
        {
            if (bossPlaceholderRenderer == null)
            {
                return;
            }

            MaterialPropertyBlock block = new MaterialPropertyBlock();
            bossPlaceholderRenderer.GetPropertyBlock(block);
            block.SetColor(BaseColorPropertyId, BossPlaceholderColor);
            block.SetColor(ColorPropertyId, BossPlaceholderColor);
            bossPlaceholderRenderer.SetPropertyBlock(block);
        }

        public void RefreshStageFromConfig()
        {
            if (stageConfig != null)
            {
                if (stageTitleText != null)
                {
                    stageTitleText.text = stageConfig.displayName;
                }
            }
            else
            {
                Debug.LogError("[RegionController] stageConfig is not assigned.", this);
            }

            if (heroConfig == null)
            {
                Debug.LogError("[RegionController] heroConfig is not assigned.", this);
            }
        }

        private void SpawnActiveHero()
        {
            if (heroRoot == null || costumes == null || costumes.Length == 0)
            {
                Debug.LogError("[RegionController] heroRoot or costumes are not assigned.", this);
                return;
            }

            if (GameRoot.Instance == null || GameRoot.Instance.HeroFactory == null)
            {
                Debug.LogError("[RegionController] GameRoot/HeroFactory is missing; hero was not created.", this);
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
                ResetHeroAnimatorToIdle();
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

        private void ResetHeroAnimatorToIdle()
        {
            if (heroRoot == null)
            {
                return;
            }

            Animator animator = heroRoot.GetComponent<Animator>();
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.Play(IdleStateName, 0, 0f);
                animator.Update(0f);
            }
        }
    }
}
