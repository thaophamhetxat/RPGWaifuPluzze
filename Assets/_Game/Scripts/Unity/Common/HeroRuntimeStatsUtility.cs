using System.Collections.Generic;
using System.Globalization;
using RPGWaifuPluzze.Core;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Shared bridge from Unity configs/save (HeroConfig, PlayerSaveData, ItemDatabase)
    /// to pure C# HeroStatCalculator so Bag and Hero/Formation compute identical stats & power.
    /// </summary>
    public static class HeroRuntimeStatsUtility
    {
        public static HeroBaseStats ToBaseStats(HeroConfig heroConfig)
        {
            if (heroConfig == null)
            {
                return default;
            }

            return new HeroBaseStats
            {
                hp = heroConfig.hp,
                mana = heroConfig.mana,
                attack = heroConfig.attack,
                defense = heroConfig.defense,
                speed = heroConfig.speed,
                critRate = heroConfig.critRate,
                critDamage = heroConfig.critDamage,
                dodge = heroConfig.dodge,
                accuracy = heroConfig.accuracy,
                pen = heroConfig.pen
            };
        }

        public static ComputedHeroStats CalculateHeroStats(
            HeroConfig heroConfig,
            PlayerSaveData save,
            ItemDatabase itemDatabase)
        {
            if (heroConfig == null)
            {
                return default;
            }

            int level = 1;
            if (save != null && save.heroes != null)
            {
                HeroSaveData owned = HeroFormationService.FindOwnedHero(save.heroes, heroConfig.heroId);
                if (owned != null && owned.level > 0)
                {
                    level = owned.level;
                }
            }

            List<GearStatBonus> bonuses = null;
            if (save != null && save.inventory != null && save.inventory.items != null && itemDatabase != null)
            {
                List<InventoryItemData> inv = save.inventory.items;
                for (int i = 0; i < inv.Count; i++)
                {
                    InventoryItemData entry = inv[i];
                    if (!HeroStatCalculator.IsEquippedByHero(entry, heroConfig.heroId))
                    {
                        continue;
                    }

                    ItemConfig cfg = itemDatabase.GetItem(entry.itemId);
                    if (cfg == null || cfg.category != BagItemCategory.Equipment)
                    {
                        continue;
                    }

                    if (bonuses == null)
                    {
                        bonuses = new List<GearStatBonus>(6);
                    }
                    bonuses.Add(ItemUpgradeCalculator.ApplyToGearBonus(cfg.ToGearStatBonus(), entry.stars, ItemUpgradeCalculator.BaseStarsFromRarity((int)cfg.rarity), entry.enhance));
                }
            }

            return HeroStatCalculator.Calculate(ToBaseStats(heroConfig), level, bonuses);
        }

        public static string FormatPercentStat(float value)
        {
            return value.ToString("0.#", CultureInfo.InvariantCulture) + "%";
        }

        public static string FormatStatRowValue(int rowIndex, ComputedHeroStats stats)
        {
            return rowIndex switch
            {
                0 => $"{stats.hp}",
                1 => $"{stats.mana}",
                2 => $"{stats.attack}",
                3 => $"{stats.defense}",
                4 => $"{stats.speed}",
                5 => FormatPercentStat(stats.critRate),
                6 => $"{stats.critDamage}%",
                7 => FormatPercentStat(stats.dodge),
                8 => $"{stats.accuracy}%",
                _ => ""
            };
        }
    }
}
