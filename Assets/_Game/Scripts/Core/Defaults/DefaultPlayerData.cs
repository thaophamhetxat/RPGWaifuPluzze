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
        // Danh sách 26 vật phẩm mới của Prompt 80 kèm số lượng khởi tạo TẠM (Thao chỉnh sau Play-test)
        public static readonly (string itemId, int count)[] Prompt80StartingItemSeeds =
        {
            // 7 quặng nguyên liệu nâng cấp — TẠM 20 viên mỗi loại
            ("quang_01_xanh_duong_vang", 20),
            ("quang_02_do_dung_nham", 20),
            ("quang_03_xanh_la_vang", 20),
            ("quang_04_lua_bang", 20),
            ("quang_05_tim_xanh_la", 20),
            ("quang_06_tim_xanh_ngoc", 20),
            ("quang_07_tim", 20),
            // 7 trang bị Nữ Thần Tối Cao — TẠM 1 cái mỗi món
            ("nu_than_toi_cao_mu", 1),
            ("nu_than_toi_cao_ao", 1),
            ("nu_than_toi_cao_gang_tay", 1),
            ("nu_than_toi_cao_giay", 1),
            ("nu_than_toi_cao_that_lung", 1),
            ("nu_than_toi_cao_nhan", 1),
            ("nu_than_toi_cao_day_chuyen", 1),
            // 7 trang bị Kỵ Sỹ Bóng Đêm — TẠM 1 cái mỗi món
            ("ky_sy_bong_dem_mu", 1),
            ("ky_sy_bong_dem_giap", 1),
            ("ky_sy_bong_dem_gang_tay", 1),
            ("ky_sy_bong_dem_giay", 1),
            ("ky_sy_bong_dem_that_lung", 1),
            ("ky_sy_bong_dem_nhan", 1),
            ("ky_sy_bong_dem_day_chuyen", 1),
            // 3 tiêu hao + 2 tinh thể — TẠM: thuốc 5, sách 1, tinh thể 10
            ("binh_thuoc_do", 5),
            ("sach_ma_thuat_tim", 1),
            ("sach_ma_thuat_vang", 1),
            ("tinh_the_sao_cam", 10),
            ("tinh_the_tim", 10)
        };

        /// <summary>
        /// Migrate một lần cho save cũ: bổ sung 26 vật phẩm mới của Prompt 80 với số lượng TẠM nếu chưa có trong túi.
        /// Không reset level, không làm mất đồ hay hero hiện có.
        /// </summary>
        public static bool EnsurePrompt80ItemsSeeded(PlayerSaveData save)
        {
            if (save == null) return false;
            if (save.inventory == null) save.inventory = new InventoryData();
            if (save.inventory.items == null) save.inventory.items = new List<InventoryItemData>();

            bool modified = false;
            List<InventoryItemData> items = save.inventory.items;
            for (int i = 0; i < Prompt80StartingItemSeeds.Length; i++)
            {
                string targetId = Prompt80StartingItemSeeds[i].itemId;
                int startCount = Prompt80StartingItemSeeds[i].count;
                bool exists = false;
                for (int j = 0; j < items.Count; j++)
                {
                    if (items[j] != null && string.Equals(items[j].itemId, targetId, System.StringComparison.Ordinal))
                    {
                        exists = true;
                        break;
                    }
                }

                if (!exists)
                {
                    items.Add(new InventoryItemData
                    {
                        itemId = targetId,
                        count = startCount,
                        enhance = 0,
                        equipped = false
                    });
                    modified = true;
                }
            }

            return modified;
        }

        public static List<InventoryItemData> CreateStartingInventory()
        {
            var list = new List<InventoryItemData>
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

            // TẠM (Prompt 80): cấp thêm 26 vật phẩm mới vào túi đồ khởi tạo
            for (int i = 0; i < Prompt80StartingItemSeeds.Length; i++)
            {
                list.Add(new InventoryItemData
                {
                    itemId = Prompt80StartingItemSeeds[i].itemId,
                    count = Prompt80StartingItemSeeds[i].count,
                    enhance = 0,
                    equipped = false
                });
            }

            return list;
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
