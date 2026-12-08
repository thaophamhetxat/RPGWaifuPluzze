using System;
using System.Collections.Generic;
using System.Globalization;

namespace RPGWaifuPluzze.Core
{
    /// <summary>
    /// Yêu cầu một loại nguyên liệu nâng cấp trang bị (mã vật phẩm + số lượng cần).
    /// </summary>
    public readonly struct ItemUpgradeMaterialRequirement
    {
        public readonly string itemId;
        public readonly int count;

        /// <summary>
        /// Khởi tạo cặp nguyên liệu cần thiết và số lượng yêu cầu.
        /// </summary>
        public ItemUpgradeMaterialRequirement(string itemId, int count)
        {
            this.itemId = itemId;
            this.count = count;
        }
    }

    /// <summary>
    /// Cấu hình chi phí và tỷ lệ thành công cho một chế độ nâng cấp trang bị (Cường hoá hoặc Nâng sao).
    /// Toàn bộ số liệu kinh tế ở đây là số TẠM (Prompt 81) — Thao chỉnh sau Play-test.
    /// </summary>
    public sealed class ItemUpgradeCost
    {
        public readonly int successRate;
        public readonly int goldCost;
        public readonly ItemUpgradeMaterialRequirement[] materials;

        /// <summary>
        /// Khởi tạo bộ chi phí gồm tỷ lệ thành công (%), phí vàng và danh sách 4 nguyên liệu.
        /// </summary>
        public ItemUpgradeCost(int successRate, int goldCost, ItemUpgradeMaterialRequirement[] materials)
        {
            this.successRate = successRate;
            this.goldCost = goldCost;
            this.materials = materials ?? Array.Empty<ItemUpgradeMaterialRequirement>();
        }
    }

    /// <summary>
    /// Một dòng chỉ số xem trước (hiện tại -> sau khi nâng cấp thành công) hiển thị trong popup nâng cấp.
    /// </summary>
    public readonly struct ItemStatPreviewLine
    {
        public readonly string label;
        public readonly float currentValue;
        public readonly float nextValue;
        public readonly bool isPercent;

        /// <summary>
        /// Khởi tạo dòng xem trước cho một chỉ số (% hoặc cộng thẳng).
        /// </summary>
        public ItemStatPreviewLine(string label, float currentValue, float nextValue, bool isPercent)
        {
            this.label = label;
            this.currentValue = currentValue;
            this.nextValue = nextValue;
            this.isPercent = isPercent;
        }
    }

    /// <summary>
    /// Kết quả tính toán xem trước cho một thao tác Cường hoá +1 hoặc Nâng sao +1.
    /// </summary>
    public readonly struct ItemUpgradePreview
    {
        public readonly GearStatBonus currentBonus;
        public readonly GearStatBonus nextBonus;
        public readonly ItemStatPreviewLine[] lines;

        /// <summary>
        /// Khởi tạo gói dữ liệu xem trước gồm chỉ số hiện tại, chỉ số sau nâng và tối đa 2 dòng chính.
        /// </summary>
        public ItemUpgradePreview(GearStatBonus currentBonus, GearStatBonus nextBonus, ItemStatPreviewLine[] lines)
        {
            this.currentBonus = currentBonus;
            this.nextBonus = nextBonus;
            this.lines = lines ?? Array.Empty<ItemStatPreviewLine>();
        }
    }

    /// <summary>
    /// Bộ tính toán thuần C# (Game.Core, không phụ thuộc UnityEngine) cho nâng cấp trang bị:
    /// sao gốc theo độ hiếm, hệ số sao (+10%/sao), chỉ số cuối cùng sau Cường hoá/Nâng sao,
    /// dữ liệu xem trước 2 dòng chính, cấu hình kinh tế TẠM và trừ nguyên liệu/vàng an toàn.
    /// </summary>
    public static class ItemUpgradeCalculator
    {
        /// <summary>
        /// Giới hạn cường hoá tối đa (TẠM — Prompt 81).
        /// </summary>
        public const int MaxEnhanceLevel = 10; // TẠM (Prompt 81) — Thao chỉnh sau Play-test

        /// <summary>
        /// Giới hạn số sao tối đa của trang bị (luật đã chốt: 5 sao).
        /// </summary>
        public const int MaxStars = 5;

        /// <summary>
        /// Mức tăng tất cả chỉ số cho mỗi sao thành công (+10%/sao theo luật đã chốt).
        /// </summary>
        public const float StarBonusPerStar = 0.10f;

        /// <summary>
        /// Chi phí và tỷ lệ Cường hoá trang bị — tập trung duy nhất tại đây để chỉnh sau Play-test.
        /// </summary>
        public static readonly ItemUpgradeCost EnhanceCost = new ItemUpgradeCost(
            successRate: 80,   // TẠM (Prompt 81) — Thao chỉnh sau Play-test
            goldCost: 15000,   // TẠM (Prompt 81) — Thao chỉnh sau Play-test
            materials: new[]
            {
                new ItemUpgradeMaterialRequirement("quang_01_xanh_duong_vang", 100),   // TẠM (Prompt 81) — Thao chỉnh sau Play-test
                new ItemUpgradeMaterialRequirement("quang_04_lua_bang", 5),            // TẠM (Prompt 81) — Thao chỉnh sau Play-test
                new ItemUpgradeMaterialRequirement("linh_thach_thuong_pham_256", 20),  // TẠM (Prompt 81) — Thao chỉnh sau Play-test
                new ItemUpgradeMaterialRequirement("quang_02_do_dung_nham", 30)        // TẠM (Prompt 81) — Thao chỉnh sau Play-test
            });

        /// <summary>
        /// Chi phí và tỷ lệ Nâng sao trang bị — tập trung duy nhất tại đây để chỉnh sau Play-test.
        /// </summary>
        public static readonly ItemUpgradeCost StarUpCost = new ItemUpgradeCost(
            successRate: 30,   // TẠM (Prompt 81) — Thao chỉnh sau Play-test
            goldCost: 40000,   // TẠM (Prompt 81) — Thao chỉnh sau Play-test
            materials: new[]
            {
                new ItemUpgradeMaterialRequirement("quang_01_xanh_duong_vang", 150),   // TẠM (Prompt 81) — Thao chỉnh sau Play-test
                new ItemUpgradeMaterialRequirement("quang_07_tim", 10),                // TẠM (Prompt 81) — Thao chỉnh sau Play-test
                new ItemUpgradeMaterialRequirement("linh_thach_thuong_pham_256", 5),   // TẠM (Prompt 81) — Thao chỉnh sau Play-test
                new ItemUpgradeMaterialRequirement("quang_02_do_dung_nham", 40)        // TẠM (Prompt 81) — Thao chỉnh sau Play-test
            });

        /// <summary>
        /// Quy đổi độ hiếm (Common=0, Uncommon=1, Rare=2, Epic=3, Legendary=4) sang số sao gốc:
        /// Hạ = 1*, Trung = 2*, Thượng = 3*, Cực (Epic/Legendary) = 4*.
        /// </summary>
        public static int BaseStarsFromRarity(int rarityValue)
        {
            switch (rarityValue)
            {
                case 0: return 1; // Common (Hạ)
                case 1: return 2; // Uncommon (Trung)
                case 2: return 3; // Rare (Thượng)
                case 3: return 4; // Epic (Cực)
                case 4: return 4; // Legendary (Cực)
                default: return 1;
            }
        }

        /// <summary>
        /// Chuẩn hoá số sao từ save: nếu sao = 0 (save cũ chưa migrate) thì dùng sao gốc theo độ hiếm,
        /// đồng thời chặn không vượt quá giới hạn tối đa 5 sao.
        /// </summary>
        public static int ResolveStars(int savedStars, int baseStars)
        {
            // Kiểm tra hợp lệ sao gốc trong khoảng [1..MaxStars]
            int safeBase = baseStars < 1 ? 1 : (baseStars > MaxStars ? MaxStars : baseStars);
            if (savedStars <= 0)
            {
                return safeBase;
            }
            if (savedStars < safeBase)
            {
                return safeBase;
            }
            return savedStars > MaxStars ? MaxStars : savedStars;
        }

        /// <summary>
        /// Tính hệ số nhân theo sao: 1 + 0.10 * (stars - baseStars).
        /// Không giảm dưới 1.0 nếu dữ liệu sao bị thấp hơn sao gốc.
        /// </summary>
        public static float StarMultiplier(int stars, int baseStars)
        {
            int effectiveStars = ResolveStars(stars, baseStars);
            int safeBase = baseStars < 1 ? 1 : (baseStars > MaxStars ? MaxStars : baseStars);
            int delta = Math.Max(0, effectiveStars - safeBase);
            return (float)(1.0 + 0.10 * delta);
        }

        /// <summary>
        /// Tính giá trị cuối cùng cho chỉ số dạng %: Round(basePercent * StarMultiplier) + enhance.
        /// Chỉ áp dụng cho chỉ số khác 0 của trang bị (chỉ số gốc = 0 luôn giữ 0).
        /// </summary>
        public static float FinalPercent(float basePercent, int stars, int baseStars, int enhance)
        {
            // Quy tắc validation: chỉ số không có trên trang bị (<= 0) không được cộng cường hoá
            if (basePercent <= 0f)
            {
                return 0f;
            }

            int safeEnhance = Math.Max(0, enhance);
            double multiplier = ComputeStarMultiplierDouble(stars, baseStars);
            double scaled = Math.Round(basePercent * multiplier, MidpointRounding.AwayFromZero);
            return (float)(scaled + safeEnhance);
        }

        /// <summary>
        /// Tính giá trị cuối cùng cho chỉ số dạng cộng thẳng (flat): Round(baseFlat * StarMultiplier).
        /// Cường hoá không cộng thêm vào chỉ số flat.
        /// </summary>
        public static int FinalFlat(int baseFlat, int stars, int baseStars)
        {
            // Quy tắc validation: chỉ số flat gốc <= 0 luôn trả về 0
            if (baseFlat <= 0)
            {
                return 0;
            }

            double multiplier = ComputeStarMultiplierDouble(stars, baseStars);
            return (int)Math.Round(baseFlat * multiplier, MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// Áp dụng số sao và cấp cường hoá lên bộ chỉ số gốc GearStatBonus, trả về struct mới (không sửa struct gốc).
        /// Dùng chung cho preview nâng cấp và đường tính lực chiến HeroRuntimeStatsUtility.
        /// </summary>
        public static GearStatBonus ApplyToGearBonus(GearStatBonus baseBonus, int stars, int baseStars, int enhance)
        {
            int effectiveStars = ResolveStars(stars, baseStars);
            int safeEnhance = Math.Max(0, enhance);

            return new GearStatBonus
            {
                bonusHp = FinalFlat(baseBonus.bonusHp, effectiveStars, baseStars),
                bonusHpPercent = FinalPercent(baseBonus.bonusHpPercent, effectiveStars, baseStars, safeEnhance),
                bonusAtk = FinalFlat(baseBonus.bonusAtk, effectiveStars, baseStars),
                bonusAtkPercent = FinalPercent(baseBonus.bonusAtkPercent, effectiveStars, baseStars, safeEnhance),
                bonusDef = FinalFlat(baseBonus.bonusDef, effectiveStars, baseStars),
                bonusDefPercent = FinalPercent(baseBonus.bonusDefPercent, effectiveStars, baseStars, safeEnhance),
                bonusMana = FinalFlat(baseBonus.bonusMana, effectiveStars, baseStars),
                bonusCritDamage = FinalFlat(baseBonus.bonusCritDamage, effectiveStars, baseStars),
                bonusSpeed = FinalFlat(baseBonus.bonusSpeed, effectiveStars, baseStars),
                bonusCritRate = FinalPercent(baseBonus.bonusCritRate, effectiveStars, baseStars, safeEnhance),
                bonusDodge = FinalPercent(baseBonus.bonusDodge, effectiveStars, baseStars, safeEnhance),
                bonusPen = FinalFlat(baseBonus.bonusPen, effectiveStars, baseStars)
            };
        }

        /// <summary>
        /// Tính cặp chỉ số (hiện tại -> sau khi Cường hoá +1 thành công):
        /// mỗi chỉ số % tăng +1 điểm, chỉ số flat giữ nguyên.
        /// </summary>
        public static ItemUpgradePreview PreviewAfterEnhance(GearStatBonus baseBonus, int stars, int baseStars, int enhance)
        {
            int effectiveStars = ResolveStars(stars, baseStars);
            int safeEnhance = Math.Max(0, enhance);
            int nextEnhance = safeEnhance >= MaxEnhanceLevel ? MaxEnhanceLevel : safeEnhance + 1;

            GearStatBonus current = ApplyToGearBonus(baseBonus, effectiveStars, baseStars, safeEnhance);
            GearStatBonus next = ApplyToGearBonus(baseBonus, effectiveStars, baseStars, nextEnhance);
            ItemStatPreviewLine[] lines = BuildPrimaryPreviewLines(baseBonus, current, next);

            return new ItemUpgradePreview(current, next, lines);
        }

        /// <summary>
        /// Tính cặp chỉ số (hiện tại -> sau khi Nâng sao +1 thành công):
        /// áp dụng StarMultiplier với stars + 1 và giữ nguyên cộng enhance hiện tại.
        /// </summary>
        public static ItemUpgradePreview PreviewAfterStarUp(GearStatBonus baseBonus, int stars, int baseStars, int enhance)
        {
            int effectiveStars = ResolveStars(stars, baseStars);
            int safeEnhance = Math.Max(0, enhance);
            int nextStars = effectiveStars >= MaxStars ? MaxStars : effectiveStars + 1;

            GearStatBonus current = ApplyToGearBonus(baseBonus, effectiveStars, baseStars, safeEnhance);
            GearStatBonus next = ApplyToGearBonus(baseBonus, nextStars, baseStars, safeEnhance);
            ItemStatPreviewLine[] lines = BuildPrimaryPreviewLines(baseBonus, current, next);

            return new ItemUpgradePreview(current, next, lines);
        }

        /// <summary>
        /// Tạo chuỗi tóm tắt chỉ số (statSummary) đã cập nhật theo sao và cấp cường hoá cho popup chi tiết item.
        /// Nếu item chưa nâng cấp so với gốc thì giữ nguyên chuỗi fallbackSummary từ ItemConfig.
        /// </summary>
        public static string BuildUpgradedStatSummary(
            GearStatBonus baseBonus,
            int stars,
            int baseStars,
            int enhance,
            string fallbackSummary)
        {
            int effectiveStars = ResolveStars(stars, baseStars);
            int safeBase = baseStars < 1 ? 1 : (baseStars > MaxStars ? MaxStars : baseStars);
            int safeEnhance = Math.Max(0, enhance);

            if (safeEnhance == 0 && effectiveStars <= safeBase && !string.IsNullOrEmpty(fallbackSummary))
            {
                return fallbackSummary;
            }

            GearStatBonus finalBonus = ApplyToGearBonus(baseBonus, effectiveStars, safeBase, safeEnhance);
            var parts = new List<string>(4);

            if (finalBonus.bonusAtkPercent > 0f) parts.Add($"ATK +{FormatNumber(finalBonus.bonusAtkPercent)}%");
            if (finalBonus.bonusHpPercent > 0f) parts.Add($"HP +{FormatNumber(finalBonus.bonusHpPercent)}%");
            if (finalBonus.bonusDefPercent > 0f) parts.Add($"DEF +{FormatNumber(finalBonus.bonusDefPercent)}%");
            if (finalBonus.bonusCritRate > 0f) parts.Add($"CRIT +{FormatNumber(finalBonus.bonusCritRate)}%");
            if (finalBonus.bonusDodge > 0f) parts.Add($"Né +{FormatNumber(finalBonus.bonusDodge)}%");

            if (finalBonus.bonusAtk > 0) parts.Add($"Công +{finalBonus.bonusAtk}");
            if (finalBonus.bonusHp > 0) parts.Add($"HP +{finalBonus.bonusHp}");
            if (finalBonus.bonusDef > 0) parts.Add($"Thủ +{finalBonus.bonusDef}");
            if (finalBonus.bonusMana > 0) parts.Add($"Mana +{finalBonus.bonusMana}");
            if (finalBonus.bonusSpeed > 0) parts.Add($"Tốc độ +{finalBonus.bonusSpeed}");
            if (finalBonus.bonusCritDamage > 0) parts.Add($"ST Chí mạng +{finalBonus.bonusCritDamage}%");
            if (finalBonus.bonusPen > 0) parts.Add($"Xuyên giáp +{finalBonus.bonusPen}");

            return parts.Count > 0 ? string.Join(" • ", parts) : (fallbackSummary ?? string.Empty);
        }

        /// <summary>
        /// Định dạng số chỉ số gọn (không hiện .0 thừa) để hiển thị nhất quán trên UI.
        /// </summary>
        public static string FormatNumber(float value)
        {
            return value.ToString("0.#", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Lấy số lượng nguyên liệu đang có trong danh sách inventory của save (thiếu trong save trả về 0).
        /// </summary>
        public static int GetMaterialCount(IReadOnlyList<InventoryItemData> items, string itemId)
        {
            if (items == null || string.IsNullOrEmpty(itemId))
            {
                return 0;
            }

            int total = 0;
            for (int i = 0; i < items.Count; i++)
            {
                InventoryItemData entry = items[i];
                if (entry != null && string.Equals(entry.itemId, itemId, StringComparison.Ordinal) && entry.count > 0)
                {
                    total += entry.count;
                }
            }

            return total;
        }

        /// <summary>
        /// Tìm entry vật phẩm đầu tiên khớp itemId trong danh sách inventory của save.
        /// </summary>
        public static InventoryItemData FindItemEntry(List<InventoryItemData> items, string itemId)
        {
            if (items == null || string.IsNullOrEmpty(itemId))
            {
                return null;
            }

            for (int i = 0; i < items.Count; i++)
            {
                InventoryItemData entry = items[i];
                if (entry != null && string.Equals(entry.itemId, itemId, StringComparison.Ordinal))
                {
                    return entry;
                }
            }

            return null;
        }

        /// <summary>
        /// Kiểm tra người chơi có đủ vàng và đủ cả 4 loại nguyên liệu cho bộ chi phí yêu cầu hay không.
        /// </summary>
        public static bool CanAfford(PlayerSaveData save, ItemUpgradeCost cost)
        {
            // Quy tắc validation: thiếu dữ liệu save hoặc cost -> không cho phép nâng cấp
            if (save == null || save.player == null || save.inventory == null || save.inventory.items == null || cost == null)
            {
                return false;
            }

            if (save.player.gold < cost.goldCost)
            {
                return false;
            }

            for (int i = 0; i < cost.materials.Length; i++)
            {
                ItemUpgradeMaterialRequirement req = cost.materials[i];
                if (GetMaterialCount(save.inventory.items, req.itemId) < req.count)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Kiểm tra và trừ vàng + toàn bộ nguyên liệu trong save.
        /// Nếu nguyên liệu giảm về 0 thì xoá entry đó khỏi danh sách inventory (theo yêu cầu Việc 5).
        /// </summary>
        public static bool TryConsumeCost(PlayerSaveData save, ItemUpgradeCost cost)
        {
            // Quy tắc validation: kiểm tra lại đủ tài nguyên trước khi trừ để tránh dữ liệu âm
            if (!CanAfford(save, cost))
            {
                return false;
            }

            save.player.gold = Math.Max(0, save.player.gold - cost.goldCost);
            List<InventoryItemData> invItems = save.inventory.items;

            for (int i = 0; i < cost.materials.Length; i++)
            {
                ItemUpgradeMaterialRequirement req = cost.materials[i];
                int remaining = req.count;

                for (int j = invItems.Count - 1; j >= 0 && remaining > 0; j--)
                {
                    InventoryItemData entry = invItems[j];
                    if (entry == null || !string.Equals(entry.itemId, req.itemId, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    int take = Math.Min(entry.count, remaining);
                    entry.count -= take;
                    remaining -= take;

                    // Xoá entry nguyên liệu khỏi save khi count về 0
                    if (entry.count <= 0)
                    {
                        invItems.RemoveAt(j);
                    }
                }
            }

            return true;
        }

        private static double ComputeStarMultiplierDouble(int stars, int baseStars)
        {
            int effectiveStars = ResolveStars(stars, baseStars);
            int safeBase = baseStars < 1 ? 1 : (baseStars > MaxStars ? MaxStars : baseStars);
            int delta = Math.Max(0, effectiveStars - safeBase);
            return 1.0 + 0.10 * delta;
        }

        private static ItemStatPreviewLine[] BuildPrimaryPreviewLines(
            GearStatBonus baseBonus,
            GearStatBonus currentBonus,
            GearStatBonus nextBonus)
        {
            // Ưu tiên lấy tối đa 2 chỉ số % lớn nhất khác 0 của trang bị (theo đúng yêu cầu Việc 2)
            var percentCandidates = new List<(float baseVal, int order, ItemStatPreviewLine line)>(5);
            if (baseBonus.bonusAtkPercent > 0f)
            {
                percentCandidates.Add((baseBonus.bonusAtkPercent, 0,
                    new ItemStatPreviewLine("ATK", currentBonus.bonusAtkPercent, nextBonus.bonusAtkPercent, true)));
            }
            if (baseBonus.bonusHpPercent > 0f)
            {
                percentCandidates.Add((baseBonus.bonusHpPercent, 1,
                    new ItemStatPreviewLine("HP", currentBonus.bonusHpPercent, nextBonus.bonusHpPercent, true)));
            }
            if (baseBonus.bonusDefPercent > 0f)
            {
                percentCandidates.Add((baseBonus.bonusDefPercent, 2,
                    new ItemStatPreviewLine("DEF", currentBonus.bonusDefPercent, nextBonus.bonusDefPercent, true)));
            }
            if (baseBonus.bonusCritRate > 0f)
            {
                percentCandidates.Add((baseBonus.bonusCritRate, 3,
                    new ItemStatPreviewLine("CRIT", currentBonus.bonusCritRate, nextBonus.bonusCritRate, true)));
            }
            if (baseBonus.bonusDodge > 0f)
            {
                percentCandidates.Add((baseBonus.bonusDodge, 4,
                    new ItemStatPreviewLine("Né", currentBonus.bonusDodge, nextBonus.bonusDodge, true)));
            }

            percentCandidates.Sort((a, b) =>
            {
                int cmp = b.baseVal.CompareTo(a.baseVal);
                return cmp != 0 ? cmp : a.order.CompareTo(b.order);
            });

            var selected = new List<ItemStatPreviewLine>(2);
            for (int i = 0; i < percentCandidates.Count && selected.Count < 2; i++)
            {
                selected.Add(percentCandidates[i].line);
            }

            // Nếu trang bị có ít hơn 2 chỉ số % (ví dụ đồ chỉ có chỉ số cộng thẳng như Thủ +10), bổ sung thêm từ chỉ số flat
            if (selected.Count < 2)
            {
                var flatCandidates = new List<(int baseVal, int order, ItemStatPreviewLine line)>(7);
                if (baseBonus.bonusAtk > 0)
                {
                    flatCandidates.Add((baseBonus.bonusAtk, 0,
                        new ItemStatPreviewLine("ATK", currentBonus.bonusAtk, nextBonus.bonusAtk, false)));
                }
                if (baseBonus.bonusHp > 0)
                {
                    flatCandidates.Add((baseBonus.bonusHp, 1,
                        new ItemStatPreviewLine("HP", currentBonus.bonusHp, nextBonus.bonusHp, false)));
                }
                if (baseBonus.bonusDef > 0)
                {
                    flatCandidates.Add((baseBonus.bonusDef, 2,
                        new ItemStatPreviewLine("Thủ", currentBonus.bonusDef, nextBonus.bonusDef, false)));
                }
                if (baseBonus.bonusMana > 0)
                {
                    flatCandidates.Add((baseBonus.bonusMana, 3,
                        new ItemStatPreviewLine("Mana", currentBonus.bonusMana, nextBonus.bonusMana, false)));
                }
                if (baseBonus.bonusSpeed > 0)
                {
                    flatCandidates.Add((baseBonus.bonusSpeed, 4,
                        new ItemStatPreviewLine("Tốc độ", currentBonus.bonusSpeed, nextBonus.bonusSpeed, false)));
                }
                if (baseBonus.bonusCritDamage > 0)
                {
                    flatCandidates.Add((baseBonus.bonusCritDamage, 5,
                        new ItemStatPreviewLine("ST CM", currentBonus.bonusCritDamage, nextBonus.bonusCritDamage, false)));
                }
                if (baseBonus.bonusPen > 0)
                {
                    flatCandidates.Add((baseBonus.bonusPen, 6,
                        new ItemStatPreviewLine("Xuyên", currentBonus.bonusPen, nextBonus.bonusPen, false)));
                }

                flatCandidates.Sort((a, b) =>
                {
                    int cmp = b.baseVal.CompareTo(a.baseVal);
                    return cmp != 0 ? cmp : a.order.CompareTo(b.order);
                });

                for (int i = 0; i < flatCandidates.Count && selected.Count < 2; i++)
                {
                    selected.Add(flatCandidates[i].line);
                }
            }

            return selected.ToArray();
        }
    }
}
