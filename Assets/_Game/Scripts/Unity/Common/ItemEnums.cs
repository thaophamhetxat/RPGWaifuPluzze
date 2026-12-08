namespace RPGWaifuPluzze.Unity
{
    public enum BagItemCategory
    {
        All = 0,
        Equipment = 1,
        Consumable = 2,
        Material = 3
    }

    public enum BagItemRarity
    {
        Common = 0,
        Uncommon = 1,
        Rare = 2,
        Epic = 3,
        Legendary = 4
    }

    public enum BagEquipSlot
    {
        None = 0,
        Weapon = 1,
        Helm = 2,
        Chest = 3,
        Gloves = 4,
        Boots = 5,
        Ring = 6,
        // Thêm 2 ô trang bị sẵn có trên màn Túi đồ (Thắt lưng / Dây chuyền) cho Prompt 80
        Belt = 7,
        Amulet = 8
    }
}
