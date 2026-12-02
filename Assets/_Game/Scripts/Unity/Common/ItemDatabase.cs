using System.Collections.Generic;
using UnityEngine;

namespace RPGWaifuPluzze.Unity
{
    [CreateAssetMenu(fileName = "ItemDatabase", menuName = "RPGWaifuPluzze/ItemDatabase")]
    public class ItemDatabase : ScriptableObject
    {
        public List<ItemConfig> items = new List<ItemConfig>();

        public ItemConfig GetItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return null;
            if (items == null) return null;
            foreach (ItemConfig item in items)
            {
                if (item != null && item.itemId == itemId) return item;
            }
            Debug.LogError("[ItemDatabase] Item not found: " + itemId);
            return null;
        }
    }
}
