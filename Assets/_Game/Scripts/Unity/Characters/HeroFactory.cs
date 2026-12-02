using UnityEngine;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Single creation point for heroes (ARCHITECTURE.md §3.3).
    /// Scenes keep their pre-placed hero root; the factory configures/swaps the
    /// costume on that root via IHeroAssembler. Per-scene Instantiate/Animator
    /// fiddling is forbidden — all of it goes through here.
    /// </summary>
    public class HeroFactory
    {
        public const string RebelClauseId = "RebelClause";

        private readonly IHeroAssembler rebelClauseAssembler;

        public HeroFactory(IHeroAssembler rebelClauseAssembler)
        {
            this.rebelClauseAssembler = rebelClauseAssembler;
        }

        /// <summary>Swaps the hero on heroRoot to the given costume index. Returns the new model, or null on failure (caller keeps the current model).</summary>
        public GameObject Create(string heroId, int costumeIndex, Transform heroRoot, GameObject currentHeroModel, RuntimeAnimatorController animatorController, GameObject facialPrefab, CostumeConfig[] costumes)
        {
            if (heroId != RebelClauseId)
            {
                Debug.LogError($"[HeroFactory] Unknown heroId '{heroId}'. Only '{RebelClauseId}' exists.");
                return null;
            }
            if (rebelClauseAssembler.SwapCostume(heroRoot, currentHeroModel, costumeIndex, animatorController, facialPrefab, costumes, out GameObject newHeroModel))
            {
                return newHeroModel;
            }
            return null;
        }

        /// <summary>Applies the persisted worn costume (PlayerPrefs) to the hero on heroRoot. Returns the active model.</summary>
        public GameObject CreateWorn(string heroId, Transform heroRoot, GameObject currentHeroModel, RuntimeAnimatorController animatorController, GameObject facialPrefab, CostumeConfig[] costumes)
        {
            if (heroId != RebelClauseId)
            {
                Debug.LogError($"[HeroFactory] Unknown heroId '{heroId}'. Only '{RebelClauseId}' exists.");
                return currentHeroModel;
            }
            return rebelClauseAssembler.ApplyWornCostume(heroRoot, currentHeroModel, animatorController, facialPrefab, costumes);
        }
    }
}
