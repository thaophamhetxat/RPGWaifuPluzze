using System;
using System.Collections.Generic;

namespace RPGWaifuPluzze.Core
{
    public enum HeroUpgradeMode
    {
        NormalUpgrade = 0,
        NeedStarForBreakthrough = 1,
        ReadyForBreakthrough = 2,
        MaxLevelReached = 3
    }

    public struct StarUpgradeCost
    {
        public int starStone;
        public int highSoulStone;
        public int gold;
    }

    public struct BreakthroughCost
    {
        public int breakthroughStone;
        public int swordsmanEmblem;
        public int breakthroughBook;
        public int gold;
    }

    /// <summary>
    /// Quy tắc nâng sao, đột phá và giới hạn cấp theo sao (thuần C#).
    /// 3 sao = Lv 30, 4 sao = Lv 50, 5 sao = Lv 70, 6 sao = Lv 90.
    /// Mọi số liệu phí hiện tại là SỐ LIỆU TẠM để Thao Play-test và chỉnh sau.
    /// </summary>
    public static class HeroStarProgression
    {
        public const int MinStars = 3;
        public const int MaxStars = 6;
        public const int DefaultStars = 3;
        public const int BaseMaxLevelAt3Stars = 30;
        public const int LevelsPerStar = 20;

        // Mã vật phẩm nguyên liệu nâng sao / đột phá (khớp tên file ảnh trong Assets/_Game/Art/Images/Items/)
        public const string ItemIdStarStone = "da_thang_tinh_256";
        public const string ItemIdHighSoulStone = "hon_thach_cao_cap_256";
        public const string ItemIdBreakthroughStone = "da_dot_pha_256";
        public const string ItemIdSwordsmanEmblem = "huy_hieu_kiem_si_256";
        public const string ItemIdBreakthroughBook = "thuoc_dot_pha_256";

        // TẠM: Số lượng khởi tạo mỗi nguyên liệu mới để test nâng sao + đột phá 1 lần
        public const int StartingMaterialCount = 10;

        public static readonly string[] AllNewMaterialItemIds =
        {
            ItemIdStarStone,
            ItemIdHighSoulStone,
            ItemIdBreakthroughStone,
            ItemIdSwordsmanEmblem,
            ItemIdBreakthroughBook
        };

        /// <summary>
        /// Giới hạn sao trong khoảng hợp lệ 3..6 để save lỗi (0, 1, 2, 7+) không làm vỡ giới hạn cấp.
        /// </summary>
        public static int ClampStars(int stars)
        {
            if (stars < MinStars) return MinStars;
            if (stars > MaxStars) return MaxStars;
            return stars;
        }

        /// <summary>
        /// Hàm duy nhất tính giới hạn cấp theo sao: 3* -> 30, 4* -> 50, 5* -> 70, 6* -> 90.
        /// </summary>
        public static int GetMaxLevelForStars(int stars)
        {
            int clamped = ClampStars(stars);
            return BaseMaxLevelAt3Stars + (clamped - MinStars) * LevelsPerStar;
        }

        /// <summary>
        /// Kiểm tra cấp hiện tại có phải mốc cổng đột phá (30, 50, 70) hay không.
        /// </summary>
        public static bool IsBreakthroughGateLevel(int level)
        {
            return level == 30 || level == 50 || level == 70;
        }

        /// <summary>
        /// Số sao tối thiểu cần có để đột phá qua mốc cấp (30 -> 4*, 50 -> 5*, 70 -> 6*).
        /// </summary>
        public static int GetRequiredStarsForGate(int gateLevel)
        {
            switch (gateLevel)
            {
                case 30: return 4;
                case 50: return 5;
                case 70: return 6;
                default: return MinStars;
            }
        }

        /// <summary>
        /// Mốc cổng đột phá kế tiếp ở phía trên cấp hiện tại (dưới 30 -> 30, 31..49 -> 50, 51..69 -> 70, >= 70 -> 90).
        /// </summary>
        public static int GetNextBreakthroughGateAbove(int level)
        {
            if (level < 30) return 30;
            if (level < 50) return 50;
            if (level < 70) return 70;
            return GetMaxLevelForStars(MaxStars);
        }

        /// <summary>
        /// Xác định chế độ hiển thị và thao tác cho tab Nâng cấp dựa trên (level, stars).
        /// </summary>
        public static HeroUpgradeMode GetUpgradeMode(int level, int stars)
        {
            int clampedStars = ClampStars(stars);
            int safeLevel = Math.Max(1, level);
            int absoluteMax = GetMaxLevelForStars(MaxStars);

            if (safeLevel >= absoluteMax)
            {
                return HeroUpgradeMode.MaxLevelReached;
            }

            if (IsBreakthroughGateLevel(safeLevel))
            {
                int requiredStars = GetRequiredStarsForGate(safeLevel);
                return clampedStars >= requiredStars
                    ? HeroUpgradeMode.ReadyForBreakthrough
                    : HeroUpgradeMode.NeedStarForBreakthrough;
            }

            return HeroUpgradeMode.NormalUpgrade;
        }

        /// <summary>
        /// Giới hạn cấp kế tiếp khi nâng cấp thường (dừng đúng ở mốc đột phá hoặc giới hạn sao).
        /// </summary>
        public static int GetNextNormalCap(int level, int stars)
        {
            int starCap = GetMaxLevelForStars(stars);
            int nextGate = GetNextBreakthroughGateAbove(Math.Max(1, level));
            return Math.Min(starCap, nextGate);
        }

        /// <summary>
        /// Phí TẠM cho nâng sao (lấy theo mẫu demo; 4*->5* và 5*->6* tạm gấp đôi bậc trước).
        /// </summary>
        public static StarUpgradeCost GetStarUpgradeCost(int currentStars)
        {
            switch (currentStars)
            {
                // TẠM: 3* -> 4* = 10 Đá Thăng Tinh + 5 Hồn Thạch Cao Cấp + 50.000 Vàng
                case 3:
                    return new StarUpgradeCost { starStone = 10, highSoulStone = 5, gold = 50000 };
                // TẠM: 4* -> 5* gấp đôi bậc trước
                case 4:
                    return new StarUpgradeCost { starStone = 20, highSoulStone = 10, gold = 100000 };
                // TẠM: 5* -> 6* gấp đôi bậc trước
                case 5:
                    return new StarUpgradeCost { starStone = 40, highSoulStone = 20, gold = 200000 };
                default:
                    return default;
            }
        }

        /// <summary>
        /// Phí TẠM cho đột phá tại mốc giới hạn (Lv 30->31 theo mẫu demo; bậc cao tạm gấp đôi bậc trước).
        /// </summary>
        public static BreakthroughCost GetBreakthroughCost(int gateLevel)
        {
            switch (gateLevel)
            {
                // TẠM: Lv 30 -> 31 = 10 Đá Đột Phá + 5 Huy Hiệu Kiếm Sĩ + 2 Thuốc Đột Phá + 15.000 Vàng
                case 30:
                    return new BreakthroughCost { breakthroughStone = 10, swordsmanEmblem = 5, breakthroughBook = 2, gold = 15000 };
                // TẠM: Lv 50 -> 51 gấp đôi bậc trước
                case 50:
                    return new BreakthroughCost { breakthroughStone = 20, swordsmanEmblem = 10, breakthroughBook = 4, gold = 30000 };
                // TẠM: Lv 70 -> 71 gấp đôi bậc trước
                case 70:
                    return new BreakthroughCost { breakthroughStone = 40, swordsmanEmblem = 20, breakthroughBook = 8, gold = 60000 };
                default:
                    return default;
            }
        }

        /// <summary>
        /// Migrate một lần cho save cũ chưa có field stars (hoặc giá trị ngoài 3..6):
        /// gán về khoảng 3..6 (mặc định 3 sao), tuyệt đối không reset level, không mất đồ, không mất hero.
        /// </summary>
        public static bool MigrateHeroStars(PlayerSaveData save)
        {
            if (save == null || save.heroes == null || save.heroes.ownedHeroes == null)
            {
                return false;
            }

            bool modified = false;
            List<HeroSaveData> heroes = save.heroes.ownedHeroes;
            for (int i = 0; i < heroes.Count; i++)
            {
                HeroSaveData hero = heroes[i];
                if (hero == null) continue;

                int clamped = ClampStars(hero.stars);
                if (hero.stars != clamped)
                {
                    hero.stars = clamped;
                    modified = true;
                }
            }

            return modified;
        }

        /// <summary>
        /// Migrate một lần cho save cũ: bổ sung 5 nguyên liệu nâng sao/đột phá (TẠM mỗi loại 10) nếu chưa có trong túi;
        /// khi người chơi tiêu hết thì giữ entry count = 0 nên không cấp lại.
        /// </summary>
        public static bool EnsureStarBreakthroughMaterialsSeeded(PlayerSaveData save)
        {
            if (save == null)
            {
                return false;
            }

            if (save.inventory == null)
            {
                save.inventory = new InventoryData();
            }
            if (save.inventory.items == null)
            {
                save.inventory.items = new List<InventoryItemData>();
            }

            bool modified = false;
            List<InventoryItemData> items = save.inventory.items;
            for (int i = 0; i < AllNewMaterialItemIds.Length; i++)
            {
                string itemId = AllNewMaterialItemIds[i];
                bool exists = false;
                for (int j = 0; j < items.Count; j++)
                {
                    InventoryItemData entry = items[j];
                    if (entry != null && string.Equals(entry.itemId, itemId, StringComparison.Ordinal))
                    {
                        exists = true;
                        break;
                    }
                }

                if (!exists)
                {
                    items.Add(new InventoryItemData
                    {
                        itemId = itemId,
                        count = StartingMaterialCount,
                        enhance = 0,
                        equipped = false
                    });
                    modified = true;
                }
            }

            return modified;
        }
    }
}
