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
        public bool equipped;
    }

    [Serializable]
    public class InventoryData
    {
        public List<InventoryItemData> items = new List<InventoryItemData>();
    }
}
