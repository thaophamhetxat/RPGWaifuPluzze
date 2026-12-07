using RPGWaifuPluzze.Core;
using UnityEngine;

namespace RPGWaifuPluzze.Unity
{
    [CreateAssetMenu(fileName = "Item_", menuName = "RPGWaifuPluzze/ItemConfig")]
    public class ItemConfig : ScriptableObject
    {
        public string itemId;
        public string displayName;
        public Sprite icon;
        public BagItemRarity rarity;
        public BagItemCategory category;
        public BagEquipSlot equipSlot;
        public string statSummary;
        [TextArea(2, 4)] public string description;

        [Header("Gear Stat Bonuses (Prompt 70)")]
        public int bonusHp;
        public float bonusHpPercent;
        public int bonusAtk;
        public float bonusAtkPercent;
        public int bonusDef;
        public int bonusSpeed;
        public float bonusCritRate;
        public float bonusDodge;
        public int bonusPen;

        public GearStatBonus ToGearStatBonus()
        {
            return new GearStatBonus
            {
                bonusHp = bonusHp,
                bonusHpPercent = bonusHpPercent,
                bonusAtk = bonusAtk,
                bonusAtkPercent = bonusAtkPercent,
                bonusDef = bonusDef,
                bonusSpeed = bonusSpeed,
                bonusCritRate = bonusCritRate,
                bonusDodge = bonusDodge,
                bonusPen = bonusPen
            };
        }
    }
}
