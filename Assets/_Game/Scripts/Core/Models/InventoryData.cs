using System;
using System.Collections.Generic;

namespace RPGWaifuPluzze.Core
{
    [Serializable]
    public class InventoryItemData
    {
        public string itemId;
        public int count;
        public int enhance;
        // Số sao của trang bị (0 = save cũ chưa migrate, sẽ gán sao gốc theo độ hiếm).
        public int stars;
        public bool equipped;
        public string equippedHeroId;
    }

    [Serializable]
    public class InventoryData
    {
        public List<InventoryItemData> items = new List<InventoryItemData>();
    }
}
