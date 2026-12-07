using System.Collections.Generic;
using RPGWaifuPluzze.Core;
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
        public const string RebelClauseId = HeroIds.RebelClause;
        public const string IsaiahId = HeroIds.Isaiah;

        private readonly Dictionary<string, IHeroAssembler> assemblers = new Dictionary<string, IHeroAssembler>();

        public HeroFactory(IHeroAssembler rebelClauseAssembler, IHeroAssembler isaiahAssembler = null)
        {
            if (rebelClauseAssembler != null)
            {
                assemblers[RebelClauseId] = rebelClauseAssembler;
            }
            if (isaiahAssembler != null)
            {
                assemblers[IsaiahId] = isaiahAssembler;
            }
        }

        /// <summary>Swaps the hero on heroRoot to the given costume index. Returns the new model, or null on failure (caller keeps the current model).</summary>
        public GameObject Create(string heroId, int costumeIndex, Transform heroRoot, GameObject currentHeroModel, RuntimeAnimatorController animatorController, GameObject facialPrefab, CostumeConfig[] costumes)
        {
            if (string.IsNullOrEmpty(heroId) || !assemblers.TryGetValue(heroId, out IHeroAssembler assembler))
            {
                Debug.LogError($"[HeroFactory] Unknown heroId '{heroId}'.");
                return null;
            }
            if (assembler.SwapCostume(heroRoot, currentHeroModel, costumeIndex, animatorController, facialPrefab, costumes, out GameObject newHeroModel))
            {
                return newHeroModel;
            }
            return null;
        }

        /// <summary>Applies the persisted worn costume (save) to the hero on heroRoot. Returns the active model.</summary>
        public GameObject CreateWorn(string heroId, Transform heroRoot, GameObject currentHeroModel, RuntimeAnimatorController animatorController, GameObject facialPrefab, CostumeConfig[] costumes)
        {
            if (string.IsNullOrEmpty(heroId) || !assemblers.TryGetValue(heroId, out IHeroAssembler assembler))
            {
                Debug.LogError($"[HeroFactory] Unknown heroId '{heroId}'.");
                return currentHeroModel;
            }
            return assembler.ApplyWornCostume(heroRoot, currentHeroModel, animatorController, facialPrefab, costumes);
        }
    }
}
