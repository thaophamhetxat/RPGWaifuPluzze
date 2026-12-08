using System.Collections.Generic;

namespace RPGWaifuPluzze.Core
{
    /// <summary>
    /// Canonical starting numbers for a new game (ARCHITECTURE.md §3.4). Single source of defaults.
    /// Numbers below are the CURRENT placeholders consolidated from the Hero screen (B22–B28: gold 1480, gems 168, stamina 120/120, level 4, power 12500) — the MainHall screen still shows its own placeholders (12.5K / 2.853) until Phase 3 unifies the UI on the save.
    /// Hero id literal "RebelClause" duplicates HeroFactory.RebelClauseId (Unity side); Core cannot reference it (asmdef). If a second hero is added, move the id to a Core constant.
    /// Inventory starts with the 26 starting items (D03 seed, same order as the D01 item table).
    /// NOTE (C04): the UI still shows its own placeholders; these defaults only feed NEW save files for now. No controller changes its displayed numbers in C04.
    /// </summary>
    public static class DefaultPlayerData
    {
        public static List<InventoryItemData> CreateStartingInventory()
        {
            return new List<InventoryItemData>
            {
                new InventoryItemData { itemId = "thai_duong_than_kiem", count = 1, enhance = 9, equipped = false },
                new InventoryItemData { itemId = "thanh_kiem", count = 1, enhance = 6, equipped = false },
                new InventoryItemData { itemId = "ma_kiem_hong_ngoc", count = 1, enhance = 0, equipped = false },
                new InventoryItemData { itemId = "quyen_truong_bang_gia", count = 1, enhance = 0, equipped = false },
                new InventoryItemData { itemId = "bao_kiem_bang_pha_le", count = 1, enhance = 0, equipped = false },
                new InventoryItemData { itemId = "dao_gam_ma_thuat", count = 1, enhance = 0, equipped = false },
                new InventoryItemData { itemId = "ma_kiem_nguyet_bac", count = 1, enhance = 0, equipped = false },
                new InventoryItemData { itemId = "thuong_ba_kich_bong_dem", count = 1, enhance = 0, equipped = false },
                new InventoryItemData { itemId = "cap_song_dao_nguyet_anh", count = 1, enhance = 0, equipped = false },
                new InventoryItemData { itemId = "quat_xep_ma_thuat", count = 1, enhance = 0, equipped = false },
                new InventoryItemData { itemId = "than_kiem_long_vu", count = 1, enhance = 0, equipped = false },
                new InventoryItemData { itemId = "cu_kiem_thiet_giap", count = 1, enhance = 0, equipped = false },
                new InventoryItemData { itemId = "linh_thach_ha_pham_256", count = 200, enhance = 0, equipped = false },
                new InventoryItemData { itemId = "linh_thach_trung_pham_256", count = 86, enhance = 0, equipped = false },
                new InventoryItemData { itemId = "linh_thach_thuong_pham_256", count = 12, enhance = 0, equipped = false },
                new InventoryItemData { itemId = "linh_thach_cuc_pham_256", count = 3, enhance = 0, equipped = false },
                new InventoryItemData { itemId = "sword_256", count = 1, enhance = 0, equipped = true, equippedHeroId = HeroIds.RebelClause },
                new InventoryItemData { itemId = "helmet_256", count = 1, enhance = 0, equipped = true, equippedHeroId = HeroIds.RebelClause },
                new InventoryItemData { itemId = "armor_256", count = 1, enhance = 0, equipped = true, equippedHeroId = HeroIds.RebelClause },
                new InventoryItemData { itemId = "ring_256", count = 1, enhance = 0, equipped = true, equippedHeroId = HeroIds.RebelClause },
                new InventoryItemData { itemId = "gauntlet_256", count = 1, enhance = 0, equipped = true, equippedHeroId = HeroIds.RebelClause },
                new InventoryItemData { itemId = "boots_256", count = 1, enhance = 0, equipped = true, equippedHeroId = HeroIds.RebelClause },
                new InventoryItemData { itemId = "dao_ban_rong_uon_cong", count = 1, enhance = 0, equipped = false },
                new InventoryItemData { itemId = "quyen_truong_hac_am", count = 1, enhance = 0, equipped = false },
                new InventoryItemData { itemId = "potion_mana", count = 5, enhance = 0, equipped = false },
                new InventoryItemData { itemId = "peach_hp", count = 3, enhance = 0, equipped = false },
                // TẠM: 5 nguyên liệu nâng sao / đột phá khởi tạo mỗi loại 10 để test
                new InventoryItemData { itemId = HeroStarProgression.ItemIdStarStone, count = HeroStarProgression.StartingMaterialCount, enhance = 0, equipped = false },
                new InventoryItemData { itemId = HeroStarProgression.ItemIdHighSoulStone, count = HeroStarProgression.StartingMaterialCount, enhance = 0, equipped = false },
                new InventoryItemData { itemId = HeroStarProgression.ItemIdBreakthroughStone, count = HeroStarProgression.StartingMaterialCount, enhance = 0, equipped = false },
                new InventoryItemData { itemId = HeroStarProgression.ItemIdSwordsmanEmblem, count = HeroStarProgression.StartingMaterialCount, enhance = 0, equipped = false },
                new InventoryItemData { itemId = HeroStarProgression.ItemIdBreakthroughBook, count = HeroStarProgression.StartingMaterialCount, enhance = 0, equipped = false }
            };
        }

        public static PlayerSaveData CreateNew()
        {
            return new PlayerSaveData
            {
                version = 1,
                player = new PlayerData
                {
                    gold = 1480,
                    gems = 168,
                    stamina = 120,
                    staminaMax = 120,
                    level = 4,
                    power = 12500
                },
                heroes = new HeroesData
                {
                    activeHeroId = HeroIds.RebelClause,
                    hallHeroId = HeroIds.RebelClause,
                    ownedHeroes = new List<HeroSaveData>
                    {
                        new HeroSaveData { heroId = HeroIds.RebelClause, level = 4, exp = 0, stars = HeroStarProgression.DefaultStars },
                        new HeroSaveData { heroId = HeroIds.Isaiah, level = 1, exp = 0, stars = HeroStarProgression.DefaultStars }
                    },
                    formationHeroIds = new List<string>
                    {
                        HeroIds.RebelClause
                    }
                },
                inventory = new InventoryData
                {
                    items = CreateStartingInventory()
                },
                costumes = new CostumesData
                {
                    wornIndex = 0,
                    unlockedIndices = new List<int> { 0 }
                },
                progress = new ProgressData
                {
                    clearedStageIds = new List<int>()
                },
                settings = new SettingsData
                {
                    music = true,
                    sfx = true,
                    graphics = 1
                }
            };
        }
    }
}
