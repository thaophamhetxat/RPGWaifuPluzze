using System;
using System.Collections.Generic;

namespace RPGWaifuPluzze.Core
{
    /// <summary>
    /// Pure C# helpers for owned heroes, 2-slot formation state, formation power,
    /// and per-hero costume persistence inside PlayerSaveData.
    /// </summary>
    public static class HeroFormationService
    {
        public const int MaxFormationSlots = 2;

        /// <summary>
        /// Ensures RebelClause (Lv 4) and Isaiah (Lv 1) exist in ownedHeroes,
        /// activeHeroId is valid, and formationHeroIds has Slot 1 seeded without
        /// overwriting an existing player formation. Returns true if save was modified.
        /// </summary>
        public static bool EnsureOwnedHeroesAndFormation(PlayerSaveData save)
        {
            if (save == null) return false;

            bool modified = false;
            if (save.heroes == null)
            {
                save.heroes = new HeroesData();
                modified = true;
            }

            HeroesData heroes = save.heroes;
            if (heroes.ownedHeroes == null)
            {
                heroes.ownedHeroes = new List<HeroSaveData>();
                modified = true;
            }

            if (!IsHeroOwned(heroes, HeroIds.RebelClause))
            {
                heroes.ownedHeroes.Add(new HeroSaveData { heroId = HeroIds.RebelClause, level = 4, exp = 0, stars = HeroStarProgression.DefaultStars });
                modified = true;
            }

            if (!IsHeroOwned(heroes, HeroIds.Isaiah))
            {
                heroes.ownedHeroes.Add(new HeroSaveData { heroId = HeroIds.Isaiah, level = 1, exp = 0, stars = HeroStarProgression.DefaultStars });
                modified = true;
            }

            // Migrate một lần cho save cũ chưa có field stars (không reset level hoặc mất hero)
            if (HeroStarProgression.MigrateHeroStars(save))
            {
                modified = true;
            }

            if (string.IsNullOrEmpty(heroes.activeHeroId) || !IsHeroOwned(heroes, heroes.activeHeroId))
            {
                heroes.activeHeroId = HeroIds.RebelClause;
                modified = true;
            }

            if (string.IsNullOrEmpty(heroes.hallHeroId) || !IsHeroOwned(heroes, heroes.hallHeroId))
            {
                heroes.hallHeroId = heroes.activeHeroId;
                modified = true;
            }

            if (heroes.formationHeroIds == null)
            {
                heroes.formationHeroIds = new List<string>();
                modified = true;
            }

            List<string> cleaned = new List<string>(MaxFormationSlots);
            for (int i = 0; i < heroes.formationHeroIds.Count && cleaned.Count < MaxFormationSlots; i++)
            {
                string id = heroes.formationHeroIds[i];
                if (string.IsNullOrEmpty(id) || !IsHeroOwned(heroes, id) || cleaned.Contains(id))
                {
                    modified = true;
                    continue;
                }
                cleaned.Add(id);
            }

            if (cleaned.Count != heroes.formationHeroIds.Count)
            {
                heroes.formationHeroIds = cleaned;
                modified = true;
            }

            if (heroes.formationHeroIds.Count == 0)
            {
                heroes.formationHeroIds.Add(heroes.activeHeroId);
                modified = true;
            }

            return modified;
        }

        public static bool IsHeroOwned(HeroesData heroes, string heroId)
        {
            return FindOwnedHero(heroes, heroId) != null;
        }

        public static HeroSaveData FindOwnedHero(HeroesData heroes, string heroId)
        {
            if (heroes == null || heroes.ownedHeroes == null || string.IsNullOrEmpty(heroId))
            {
                return null;
            }

            for (int i = 0; i < heroes.ownedHeroes.Count; i++)
            {
                HeroSaveData entry = heroes.ownedHeroes[i];
                if (entry != null && string.Equals(entry.heroId, heroId, StringComparison.Ordinal))
                {
                    return entry;
                }
            }

            return null;
        }

        public static string GetSlotHeroId(HeroesData heroes, int slotIndex)
        {
            if (heroes == null || slotIndex < 0 || slotIndex >= MaxFormationSlots)
            {
                return null;
            }

            if (heroes.formationHeroIds != null && slotIndex < heroes.formationHeroIds.Count)
            {
                string slotId = heroes.formationHeroIds[slotIndex];
                if (!string.IsNullOrEmpty(slotId))
                {
                    return slotId;
                }
            }

            if (slotIndex == 0 && !string.IsNullOrEmpty(heroes.activeHeroId))
            {
                return heroes.activeHeroId;
            }

            return null;
        }

        public static bool HasSupportHero(HeroesData heroes)
        {
            return !string.IsNullOrEmpty(GetSlotHeroId(heroes, 1));
        }

        public static bool IsHeroInFormation(HeroesData heroes, string heroId)
        {
            if (heroes == null || string.IsNullOrEmpty(heroId)) return false;

            for (int i = 0; i < MaxFormationSlots; i++)
            {
                if (string.Equals(GetSlotHeroId(heroes, i), heroId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Lists owned hero IDs that are not yet assigned to any formation slot.
        /// For Slot 2 when Clause is in Slot 1, returns ["Isaiah"] if Slot 2 is empty.
        /// </summary>
        public static List<string> GetAvailableHeroesForSlot(HeroesData heroes, int slotIndex)
        {
            List<string> result = new List<string>();
            if (heroes == null || heroes.ownedHeroes == null || slotIndex < 0 || slotIndex >= MaxFormationSlots)
            {
                return result;
            }

            for (int i = 0; i < heroes.ownedHeroes.Count; i++)
            {
                HeroSaveData entry = heroes.ownedHeroes[i];
                if (entry == null || string.IsNullOrEmpty(entry.heroId)) continue;
                if (IsHeroInFormation(heroes, entry.heroId)) continue;
                if (!result.Contains(entry.heroId))
                {
                    result.Add(entry.heroId);
                }
            }

            return result;
        }

        public static bool SetSupportHero(HeroesData heroes, string heroId)
        {
            if (heroes == null || string.IsNullOrEmpty(heroId) || !IsHeroOwned(heroes, heroId))
            {
                return false;
            }

            if (heroes.formationHeroIds == null)
            {
                heroes.formationHeroIds = new List<string>();
            }

            string slot0 = GetSlotHeroId(heroes, 0);
            if (string.IsNullOrEmpty(slot0))
            {
                slot0 = !string.IsNullOrEmpty(heroes.activeHeroId) ? heroes.activeHeroId : HeroIds.RebelClause;
            }

            if (string.Equals(slot0, heroId, StringComparison.Ordinal))
            {
                return false;
            }

            if (heroes.formationHeroIds.Count == 0)
            {
                heroes.formationHeroIds.Add(slot0);
            }
            else
            {
                heroes.formationHeroIds[0] = slot0;
            }

            if (heroes.formationHeroIds.Count == 1)
            {
                heroes.formationHeroIds.Add(heroId);
            }
            else
            {
                heroes.formationHeroIds[1] = heroId;
            }

            return true;
        }

        public static bool RemoveSupportHero(HeroesData heroes)
        {
            if (heroes == null || heroes.formationHeroIds == null || heroes.formationHeroIds.Count <= 1)
            {
                return false;
            }

            heroes.formationHeroIds.RemoveRange(1, heroes.formationHeroIds.Count - 1);
            return true;
        }

        public static string ResolveHallHeroId(HeroesData heroes)
        {
            if (heroes != null)
            {
                if (!string.IsNullOrEmpty(heroes.hallHeroId) && IsHeroOwned(heroes, heroes.hallHeroId))
                {
                    return heroes.hallHeroId;
                }
                if (!string.IsNullOrEmpty(heroes.activeHeroId) && IsHeroOwned(heroes, heroes.activeHeroId))
                {
                    return heroes.activeHeroId;
                }
            }
            return HeroIds.RebelClause;
        }

        public static bool SetHallHero(HeroesData heroes, string heroId)
        {
            if (heroes == null || string.IsNullOrEmpty(heroId) || !IsHeroOwned(heroes, heroId))
            {
                return false;
            }
            heroes.hallHeroId = heroId;
            return true;
        }

        public static int CalculateFormationPower(HeroesData heroes, Func<string, int> resolveHeroPower)
        {
            if (heroes == null || resolveHeroPower == null) return 0;

            int total = 0;
            for (int i = 0; i < MaxFormationSlots; i++)
            {
                string heroId = GetSlotHeroId(heroes, i);
                if (string.IsNullOrEmpty(heroId)) continue;
                total += Math.Max(0, resolveHeroPower(heroId));
            }

            return total;
        }

        public static int GetWornCostumeIndex(CostumesData costumes, string heroId, int costumeCount)
        {
            int maxIndex = Math.Max(0, costumeCount - 1);
            if (costumes == null || maxIndex == 0)
            {
                return 0;
            }

            if (string.IsNullOrEmpty(heroId) || string.Equals(heroId, HeroIds.RebelClause, StringComparison.Ordinal))
            {
                return Clamp(costumes.wornIndex, 0, maxIndex);
            }

            if (costumes.heroCostumes != null)
            {
                for (int i = 0; i < costumes.heroCostumes.Count; i++)
                {
                    HeroCostumeSaveData entry = costumes.heroCostumes[i];
                    if (entry != null && string.Equals(entry.heroId, heroId, StringComparison.Ordinal))
                    {
                        return Clamp(entry.wornIndex, 0, maxIndex);
                    }
                }
            }

            return 0;
        }

        public static void SetWornCostumeIndex(CostumesData costumes, string heroId, int index, int costumeCount)
        {
            if (costumes == null) return;

            int clamped = Clamp(index, 0, Math.Max(0, costumeCount - 1));
            if (string.IsNullOrEmpty(heroId) || string.Equals(heroId, HeroIds.RebelClause, StringComparison.Ordinal))
            {
                costumes.wornIndex = clamped;
                return;
            }

            if (costumes.heroCostumes == null)
            {
                costumes.heroCostumes = new List<HeroCostumeSaveData>();
            }

            for (int i = 0; i < costumes.heroCostumes.Count; i++)
            {
                HeroCostumeSaveData entry = costumes.heroCostumes[i];
                if (entry != null && string.Equals(entry.heroId, heroId, StringComparison.Ordinal))
                {
                    entry.wornIndex = clamped;
                    return;
                }
            }

            costumes.heroCostumes.Add(new HeroCostumeSaveData
            {
                heroId = heroId,
                wornIndex = clamped,
                unlockedIndices = new List<int> { 0 }
            });
        }

        private static int Clamp(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}
