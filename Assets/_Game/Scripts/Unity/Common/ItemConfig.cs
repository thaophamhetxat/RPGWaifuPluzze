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
    }
}
