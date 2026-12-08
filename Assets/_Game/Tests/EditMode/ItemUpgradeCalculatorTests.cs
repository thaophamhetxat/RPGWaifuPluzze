using NUnit.Framework;
using RPGWaifuPluzze.Core;

namespace RPGWaifuPluzze.Tests.EditMode
{
    /// <summary>
    /// Unit test EditMode cho công thức nâng cấp trang bị (ItemUpgradeCalculator — Việc 2 & Việc 8).
    /// </summary>
    public class ItemUpgradeCalculatorTests
    {
        /// <summary>
        /// Kiểm tra công thức Cường hoá & Nâng sao cho Quyền Trượng Băng Giá (ATK 30%, HP 10%, sao gốc 4, enhance 0)
        /// và trang bị sao gốc 1 lên 2* (base 10% -> 11%).
        /// </summary>
        [Test]
        public void Formula_QuyenTruongBangGia_And_Base1Star_ComputeExpectedStats()
        {
            // Kiểm tra quy đổi sao gốc theo độ hiếm (Common 1, Uncommon 2, Rare 3, Epic 4, Legendary 4)
            Assert.AreEqual(1, ItemUpgradeCalculator.BaseStarsFromRarity(0));
            Assert.AreEqual(2, ItemUpgradeCalculator.BaseStarsFromRarity(1));
            Assert.AreEqual(3, ItemUpgradeCalculator.BaseStarsFromRarity(2));
            Assert.AreEqual(4, ItemUpgradeCalculator.BaseStarsFromRarity(3));
            Assert.AreEqual(4, ItemUpgradeCalculator.BaseStarsFromRarity(4));

            var quyenTruongBase = new GearStatBonus
            {
                bonusAtkPercent = 30f,
                bonusHpPercent = 10f
            };

            // Quyền Trượng Băng Giá: base ATK 30%, HP 10%, sao gốc 4, enhance 0 -> sau Nâng sao lên 5*: ATK 33%, HP 11%
            ItemUpgradePreview starPreview = ItemUpgradeCalculator.PreviewAfterStarUp(quyenTruongBase, stars: 4, baseStars: 4, enhance: 0);
            Assert.AreEqual(30f, starPreview.currentBonus.bonusAtkPercent, 0.001f);
            Assert.AreEqual(10f, starPreview.currentBonus.bonusHpPercent, 0.001f);
            Assert.AreEqual(33f, starPreview.nextBonus.bonusAtkPercent, 0.001f);
            Assert.AreEqual(11f, starPreview.nextBonus.bonusHpPercent, 0.001f);
            Assert.AreEqual(2, starPreview.lines.Length);
            Assert.AreEqual("ATK", starPreview.lines[0].label);
            Assert.AreEqual(30f, starPreview.lines[0].currentValue, 0.001f);
            Assert.AreEqual(33f, starPreview.lines[0].nextValue, 0.001f);
            Assert.AreEqual("HP", starPreview.lines[1].label);
            Assert.AreEqual(10f, starPreview.lines[1].currentValue, 0.001f);
            Assert.AreEqual(11f, starPreview.lines[1].nextValue, 0.001f);

            // Sau Cường hoá +1 từ (4*, +0): ATK 31%, HP 11%; chỉ số gốc bằng 0 vẫn giữ nguyên 0
            ItemUpgradePreview enhancePreview = ItemUpgradeCalculator.PreviewAfterEnhance(quyenTruongBase, stars: 4, baseStars: 4, enhance: 0);
            Assert.AreEqual(31f, enhancePreview.nextBonus.bonusAtkPercent, 0.001f);
            Assert.AreEqual(11f, enhancePreview.nextBonus.bonusHpPercent, 0.001f);
            Assert.AreEqual(0f, enhancePreview.nextBonus.bonusDefPercent, 0.001f);

            // Trang bị sao gốc 1 lên 2*: base 10% -> 11%
            Assert.AreEqual(11f, ItemUpgradeCalculator.FinalPercent(10f, stars: 2, baseStars: 1, enhance: 0), 0.001f);
            Assert.AreEqual(11, ItemUpgradeCalculator.FinalFlat(10, stars: 2, baseStars: 1));

            // Kiểm tra kết hợp cả CH +1 và NS lên 5*: ATK = Round(30 * 1.10) + 1 = 34%, HP = Round(10 * 1.10) + 1 = 12%
            GearStatBonus combined = ItemUpgradeCalculator.ApplyToGearBonus(quyenTruongBase, stars: 5, baseStars: 4, enhance: 1);
            Assert.AreEqual(34f, combined.bonusAtkPercent, 0.001f);
            Assert.AreEqual(12f, combined.bonusHpPercent, 0.001f);
        }
    }
}
