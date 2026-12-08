using System;
using System.Collections.Generic;

namespace RPGWaifuPluzze.Core
{
    public struct HeroBaseStats
    {
        public int hp;
        public int mana;
        public int attack;
        public int defense;
        public int speed;
        public float critRate;
        public int critDamage;
        public float dodge;
        public int accuracy;
        public int pen;
    }

    public struct GearStatBonus
    {
        public int bonusHp;
        public float bonusHpPercent;
        public int bonusAtk;
        public float bonusAtkPercent;
        public int bonusDef;
        // Các chỉ số mở rộng cho 2 bộ trang bị mới (Prompt 80 — mặc định 0, không ảnh hưởng đồ cũ)
        public float bonusDefPercent;
        public int bonusMana;
        public int bonusCritDamage;
        public int bonusSpeed;
        public float bonusCritRate;
        public float bonusDodge;
        public int bonusPen;
    }

    public struct ComputedHeroStats
    {
        public int hp;
        public int mana;
        public int attack;
        public int defense;
        public int speed;
        public float critRate;
        public int critDamage;
        public float dodge;
        public int accuracy;
        public int pen;
        public int power;
    }

    /// <summary>
    /// Pure C# hero stat & power calculator and per-hero equipment save helpers.
    /// Base(Lv) = baseLv1 + (level - 1) * (+50 Atk / +100 HP / +25 Def / +1 Speed / +0.5% Crit / +0.5% Dodge).
    /// Gear % bonuses apply to Base(Lv) (non-compounding, RoundToInt) then add flat gear bonuses.
    /// Power = Atk*10 + HP*1 + Def*10 + Speed*10 + Crit%*10 + Dodge%*10 + Pen*10.
    /// </summary>
    public static class HeroStatCalculator
    {
        public const int AtkPerLevel = 50;
        public const int HpPerLevel = 100;
        public const int DefPerLevel = 25;
        public const int SpeedPerLevel = 1;
        public const float CritRatePerLevel = 0.5f;
        public const float DodgePerLevel = 0.5f;

        public static ComputedHeroStats Calculate(
            HeroBaseStats baseLv1,
            int level,
            IReadOnlyList<GearStatBonus> equippedGear)
        {
            int delta = Math.Max(0, level - 1);
            int baseHp = baseLv1.hp + delta * HpPerLevel;
            int baseAtk = baseLv1.attack + delta * AtkPerLevel;
            int baseDef = baseLv1.defense + delta * DefPerLevel;
            int baseSpeed = baseLv1.speed + delta * SpeedPerLevel;
            float baseCrit = baseLv1.critRate + delta * CritRatePerLevel;
            float baseDodge = baseLv1.dodge + delta * DodgePerLevel;

            int sumFlatHp = 0;
            float sumHpPct = 0f;
            int sumFlatAtk = 0;
            float sumAtkPct = 0f;
            int sumFlatDef = 0;
            float sumDefPct = 0f;
            int sumFlatMana = 0;
            int sumFlatCritDamage = 0;
            int sumFlatSpeed = 0;
            float sumFlatCrit = 0f;
            float sumFlatDodge = 0f;
            int sumFlatPen = 0;

            if (equippedGear != null)
            {
                for (int i = 0; i < equippedGear.Count; i++)
                {
                    GearStatBonus g = equippedGear[i];
                    sumFlatHp += g.bonusHp;
                    sumHpPct += g.bonusHpPercent;
                    sumFlatAtk += g.bonusAtk;
                    sumAtkPct += g.bonusAtkPercent;
                    sumFlatDef += g.bonusDef;
                    sumDefPct += g.bonusDefPercent;
                    sumFlatMana += g.bonusMana;
                    sumFlatCritDamage += g.bonusCritDamage;
                    sumFlatSpeed += g.bonusSpeed;
                    sumFlatCrit += g.bonusCritRate;
                    sumFlatDodge += g.bonusDodge;
                    sumFlatPen += g.bonusPen;
                }
            }

            int pctHp = (int)Math.Round(baseHp * (sumHpPct / 100.0), MidpointRounding.AwayFromZero);
            int pctAtk = (int)Math.Round(baseAtk * (sumAtkPct / 100.0), MidpointRounding.AwayFromZero);
            // Tính % Thủ theo đúng quy tắc base-theo-level, RoundToInt, không cộng dồn
            int pctDef = (int)Math.Round(baseDef * (sumDefPct / 100.0), MidpointRounding.AwayFromZero);

            int finalHp = Math.Max(0, baseHp + sumFlatHp + pctHp);
            int finalAtk = Math.Max(0, baseAtk + sumFlatAtk + pctAtk);
            int finalDef = Math.Max(0, baseDef + sumFlatDef + pctDef);
            int finalMana = Math.Max(0, baseLv1.mana + sumFlatMana);
            int finalCritDamage = Math.Max(0, baseLv1.critDamage + sumFlatCritDamage);
            int finalSpeed = Math.Max(0, baseSpeed + sumFlatSpeed);
            float finalCrit = Math.Max(0f, baseCrit + sumFlatCrit);
            float finalDodge = Math.Max(0f, baseDodge + sumFlatDodge);
            int finalPen = Math.Max(0, baseLv1.pen + sumFlatPen);

            int power = CalculatePower(finalHp, finalAtk, finalDef, finalSpeed, finalCrit, finalDodge, finalPen);

            return new ComputedHeroStats
            {
                hp = finalHp,
                mana = finalMana,
                attack = finalAtk,
                defense = finalDef,
                speed = finalSpeed,
                critRate = finalCrit,
                critDamage = finalCritDamage,
                dodge = finalDodge,
                accuracy = baseLv1.accuracy,
                pen = finalPen,
                power = power
            };
        }

        public static int CalculatePower(
            int hp,
            int attack,
            int defense,
            int speed,
            float critRate,
            float dodge,
            int pen)
        {
            double total = attack * 10.0
                + hp * 1.0
                + defense * 10.0
                + speed * 10.0
                + critRate * 10.0
                + dodge * 10.0
                + pen * 10.0;
            return (int)Math.Round(total, MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// Migrates legacy saves where equipped == true had empty equippedHeroId to RebelClause,
        /// and clears stale equippedHeroId when equipped == false.
        /// </summary>
        public static bool MigrateEquippedHeroIds(PlayerSaveData save)
        {
            if (save == null || save.inventory == null || save.inventory.items == null)
            {
                return false;
            }

            bool modified = false;
            List<InventoryItemData> items = save.inventory.items;
            for (int i = 0; i < items.Count; i++)
            {
                InventoryItemData entry = items[i];
                if (entry == null) continue;

                if (entry.equipped && string.IsNullOrEmpty(entry.equippedHeroId))
                {
                    entry.equippedHeroId = HeroIds.RebelClause;
                    modified = true;
                }
                else if (!entry.equipped && !string.IsNullOrEmpty(entry.equippedHeroId))
                {
                    entry.equippedHeroId = null;
                    modified = true;
                }
            }

            return modified;
        }

        public static bool IsEquippedByHero(InventoryItemData entry, string heroId)
        {
            if (entry == null || !entry.equipped || string.IsNullOrEmpty(heroId))
            {
                return false;
            }

            return string.Equals(entry.equippedHeroId, heroId, StringComparison.Ordinal);
        }

        /// <summary>
        /// Equips itemId onto heroId. Unequips any existing item in the same slot for heroId.
        /// If itemId was currently equipped on another hero, it transfers cleanly to heroId.
        /// </summary>
        public static bool EquipItemForHero(
            List<InventoryItemData> saveItems,
            string itemId,
            string heroId,
            Func<string, int> resolveSlot,
            Func<string, bool> isEquipment)
        {
            if (saveItems == null || string.IsNullOrEmpty(itemId) || string.IsNullOrEmpty(heroId) ||
                resolveSlot == null || isEquipment == null)
            {
                return false;
            }

            if (!isEquipment(itemId))
            {
                return false;
            }

            int targetSlot = resolveSlot(itemId);
            if (targetSlot == 0)
            {
                return false;
            }

            InventoryItemData targetEntry = null;
            for (int i = 0; i < saveItems.Count; i++)
            {
                if (saveItems[i] != null && string.Equals(saveItems[i].itemId, itemId, StringComparison.Ordinal))
                {
                    targetEntry = saveItems[i];
                    break;
                }
            }

            if (targetEntry == null)
            {
                return false;
            }

            for (int i = 0; i < saveItems.Count; i++)
            {
                InventoryItemData other = saveItems[i];
                if (other == null || other == targetEntry) continue;
                if (!IsEquippedByHero(other, heroId)) continue;
                if (resolveSlot(other.itemId) == targetSlot)
                {
                    other.equipped = false;
                    other.equippedHeroId = null;
                }
            }

            targetEntry.equipped = true;
            targetEntry.equippedHeroId = heroId;
            return true;
        }

        public static bool UnequipItemForHero(
            List<InventoryItemData> saveItems,
            string itemId,
            string heroId)
        {
            if (saveItems == null || string.IsNullOrEmpty(itemId) || string.IsNullOrEmpty(heroId))
            {
                return false;
            }

            for (int i = 0; i < saveItems.Count; i++)
            {
                InventoryItemData entry = saveItems[i];
                if (entry != null && string.Equals(entry.itemId, itemId, StringComparison.Ordinal) && IsEquippedByHero(entry, heroId))
                {
                    entry.equipped = false;
                    entry.equippedHeroId = null;
                    return true;
                }
            }

            return false;
        }
    }
}
