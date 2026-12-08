using System;
using RPGWaifuPluzze.Core;
using UnityEngine;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Displays the player's chosen hall hero (HeroesData.hallHeroId, fallback activeHeroId -> RebelClause)
    /// on MainHall's HeroStageRoot using HeroFactory.CreateWorn and preserves the worn costume and Sit intro.
    /// </summary>
    [DisallowMultipleComponent]
    public class MainHallHeroStageController : MonoBehaviour
    {
        [SerializeField] private Transform heroStageRoot;
        [SerializeField] private GameObject currentHeroModel;
        [SerializeField] private bool playSitIntroOnStart = true;
        [SerializeField] private HeroPresentationEntry[] heroCatalog;

        private const string SitStateName = "Sit";
        private static bool sitIntroPlayed;

        private string _displayedHeroId;

        public Transform HeroStageRoot => heroStageRoot;
        public GameObject CurrentHeroModel => currentHeroModel;
        public string DisplayedHeroId => _displayedHeroId;
        public HeroPresentationEntry[] HeroCatalog => heroCatalog;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSitIntroFlag()
        {
            sitIntroPlayed = false;
        }

        private void Start()
        {
            RefreshHallHero();
        }

        /// <summary>
        /// Spawns or swaps the hall hero model on HeroStageRoot from SaveData.heroes.hallHeroId.
        /// Falls back to activeHeroId, then RebelClause, if hallHeroId is missing/invalid/unowned.
        /// </summary>
        public GameObject RefreshHallHero()
        {
            if (heroStageRoot == null)
            {
                heroStageRoot = transform;
            }

            if (currentHeroModel == null && heroStageRoot.childCount > 0)
            {
                currentHeroModel = heroStageRoot.GetChild(0).gameObject;
            }

            PlayerSaveData save = GameRoot.Instance != null ? GameRoot.Instance.SaveData : null;
            if (save != null)
            {
                HeroFormationService.EnsureOwnedHeroesAndFormation(save);
            }

            string targetHeroId = HeroFormationService.ResolveHallHeroId(save != null ? save.heroes : null);
            HeroPresentationEntry entry = FindCatalogEntry(targetHeroId);
            if (!IsValidEntry(entry) && save != null && save.heroes != null && !string.IsNullOrEmpty(save.heroes.activeHeroId))
            {
                targetHeroId = save.heroes.activeHeroId;
                entry = FindCatalogEntry(targetHeroId);
            }
            if (!IsValidEntry(entry))
            {
                targetHeroId = HeroIds.RebelClause;
                entry = FindCatalogEntry(targetHeroId);
            }
            if (!IsValidEntry(entry))
            {
                entry = FindFirstValidEntry();
                if (entry != null && entry.heroConfig != null && !string.IsNullOrEmpty(entry.heroConfig.heroId))
                {
                    targetHeroId = entry.heroConfig.heroId;
                }
            }

            if (!IsValidEntry(entry))
            {
                Debug.LogError("[MainHallHeroStageController] No valid HeroPresentationEntry found in heroCatalog.", this);
                return currentHeroModel;
            }

            if (GameRoot.Instance == null || GameRoot.Instance.HeroFactory == null)
            {
                Debug.LogError("[MainHallHeroStageController] GameRoot/HeroFactory is missing; hall hero was not spawned.", this);
                return currentHeroModel;
            }

            GameObject spawned = GameRoot.Instance.HeroFactory.CreateWorn(
                targetHeroId,
                heroStageRoot,
                currentHeroModel,
                entry.animatorController,
                entry.facialPrefab,
                entry.costumes);
            if (spawned != null)
            {
                currentHeroModel = spawned;
                _displayedHeroId = targetHeroId;
            }

            if (playSitIntroOnStart && !sitIntroPlayed && string.Equals(targetHeroId, HeroIds.RebelClause, StringComparison.Ordinal))
            {
                Animator rootAnimator = heroStageRoot.GetComponent<Animator>();
                if (rootAnimator != null && rootAnimator.runtimeAnimatorController != null)
                {
                    sitIntroPlayed = true;
                    rootAnimator.Play(SitStateName, 0, 0f);
                    rootAnimator.Update(0f);
                }
            }

            return currentHeroModel;
        }

        private HeroPresentationEntry FindCatalogEntry(string heroId)
        {
            if (heroCatalog == null || string.IsNullOrEmpty(heroId))
            {
                return null;
            }

            for (int i = 0; i < heroCatalog.Length; i++)
            {
                HeroPresentationEntry entry = heroCatalog[i];
                if (entry != null && entry.heroConfig != null &&
                    string.Equals(entry.heroConfig.heroId, heroId, StringComparison.Ordinal))
                {
                    return entry;
                }
            }

            return null;
        }

        private HeroPresentationEntry FindFirstValidEntry()
        {
            if (heroCatalog == null)
            {
                return null;
            }

            for (int i = 0; i < heroCatalog.Length; i++)
            {
                if (IsValidEntry(heroCatalog[i]))
                {
                    return heroCatalog[i];
                }
            }

            return null;
        }

        private static bool IsValidEntry(HeroPresentationEntry entry)
        {
            return entry != null && entry.costumes != null && entry.costumes.Length > 0;
        }
    }
}
