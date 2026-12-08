using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using RPGWaifuPluzze.Core;
using RPGWaifuPluzze.Unity;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace RPGWaifuPluzze.Tests.PlayMode
{
    /// <summary>
    /// Bộ test PlayMode kiểm chứng toàn diện Popup Nâng cấp Item 2 tab trên màn Bag.unity (Việc 8).
    /// </summary>
    public class ItemUpgradePopupPlayModeTests
    {
        private const string QuyenTruongId = "quyen_truong_bang_gia";

        private string _savedJsonBackup;
        private BagGridController _bagController;
        private ItemUpgradePopupController _upgradePopup;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            if (GameRoot.Instance != null && GameRoot.Instance.SaveData != null)
            {
                _savedJsonBackup = JsonUtility.ToJson(GameRoot.Instance.SaveData);
            }

            AsyncOperation op = SceneManager.LoadSceneAsync(GameConstants.Scenes.Bag, LoadSceneMode.Single);
            while (op != null && !op.isDone)
            {
                yield return null;
            }

            yield return null;
            yield return null;

            _bagController = UnityEngine.Object.FindAnyObjectByType<BagGridController>(FindObjectsInactive.Include);
            Assert.IsNotNull(_bagController, "BagGridController must exist in Bag.unity.");

            _upgradePopup = _bagController.UpgradePopupController;
            Assert.IsNotNull(_upgradePopup, "ItemUpgradePopupController must be wired on BagGridController.");

            if (string.IsNullOrEmpty(_savedJsonBackup) && GameRoot.Instance != null && GameRoot.Instance.SaveData != null)
            {
                _savedJsonBackup = JsonUtility.ToJson(GameRoot.Instance.SaveData);
            }
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_upgradePopup != null)
            {
                _upgradePopup.RandomRollProvider = null;
            }

            if (!string.IsNullOrEmpty(_savedJsonBackup) && GameRoot.Instance != null)
            {
                PlayerSaveData restored = JsonUtility.FromJson<PlayerSaveData>(_savedJsonBackup);
                if (restored != null)
                {
                    CopySaveState(restored, GameRoot.Instance.SaveData);
                    if (GameRoot.Instance.SaveService != null)
                    {
                        GameRoot.Instance.SaveService.Save(GameRoot.Instance.SaveData);
                    }
                }
            }

            yield return null;
        }

        /// <summary>
        /// Test 2 (Việc 8): mở popup từ nút Nâng cấp của Quyền Trượng Băng Giá -> tab Nâng sao hiện đúng
        /// 4 sao trái (vàng) / 5 sao phải (4 vàng + 1 xám), nút xác nhận enable khi đủ nguyên liệu/vàng, disable khi thiếu vàng.
        /// </summary>
        [UnityTest]
        public IEnumerator OpenUpgradePopup_StarTabShowsTrueStars_AndConfirmToggleByGold()
        {
            PrepareTestSave(gold: 100000, enhance: 0, stars: 4,
                matCounts: new Dictionary<string, int>
                {
                    { "quang_01_xanh_duong_vang", 300 },
                    { "quang_04_lua_bang", 50 },
                    { "quang_07_tim", 50 },
                    { "linh_thach_thuong_pham_256", 50 },
                    { "quang_02_do_dung_nham", 100 }
                });

            OpenQuyenTruongUpgradePopupViaDetailButton();
            yield return null;

            Assert.IsTrue(_upgradePopup.IsOpen, "Popup nâng cấp phải mở sau khi bấm Btn_UpgradeAction.");
            Assert.IsFalse(_upgradePopup.IsStarUpTab, "Mặc định phải mở tab Cường hoá khi enhance < 10.");

            // Chuyển sang tab Nâng sao
            _upgradePopup.TabStarUpButton.onClick.Invoke();
            yield return null;

            Assert.IsTrue(_upgradePopup.IsStarUpTab, "Phải đang ở tab Nâng sao.");
            Assert.AreEqual("4 sao", _upgradePopup.LeftStarsLabel.text);
            Assert.AreEqual("5 sao", _upgradePopup.RightStarsLabel.text);

            // Kiểm tra số sao thật bên trái: đúng 4 sao active màu vàng
            int leftActive = CountActiveStars(_upgradePopup.LeftStarImages);
            Assert.AreEqual(4, leftActive, "Bên trái phải vẽ đúng 4 sao thật (không copy lỗi 3 sao của ảnh mẫu).");
            for (int i = 0; i < 4; i++)
            {
                AssertColorClose(ItemUpgradePopupController.StarActiveColor, _upgradePopup.LeftStarImages[i].color);
            }

            // Kiểm tra số sao thật bên phải: đúng 5 sao (4 vàng + 1 xám)
            int rightActive = CountActiveStars(_upgradePopup.RightStarImages);
            Assert.AreEqual(5, rightActive, "Bên phải phải vẽ đúng 5 sao.");
            for (int i = 0; i < 4; i++)
            {
                AssertColorClose(ItemUpgradePopupController.StarActiveColor, _upgradePopup.RightStarImages[i].color);
            }
            AssertColorClose(ItemUpgradePopupController.StarPendingColor, _upgradePopup.RightStarImages[4].color);

            // Đủ nguyên liệu và đủ vàng (100.000 >= 40.000) -> nút xác nhận enable
            Assert.IsTrue(_upgradePopup.ConfirmButton.interactable, "Nút xác nhận phải enable khi đủ nguyên liệu và vàng.");

            // Thiếu vàng (10.000 < 40.000) -> nút xác nhận disable
            GameRoot.Instance.SaveData.player.gold = 10000;
            _upgradePopup.Refresh();
            yield return null;

            Assert.IsFalse(_upgradePopup.ConfirmButton.interactable, "Nút xác nhận phải disable khi thiếu vàng.");
        }

        /// <summary>
        /// Test 3 (Việc 8): nâng cấp thành công (ép tỷ lệ 100% qua seam test, không đổi tỷ lệ thật) ->
        /// enhance/stars tăng đúng 1 trong save, vàng + 4 nguyên liệu trừ đúng số TẠM Việc 3, popup chi tiết refresh hiện +N mới.
        /// </summary>
        [UnityTest]
        public IEnumerator UpgradeSuccess_DeductsCostAndGold_IncrementsSave_AndRefreshesDetailPopup()
        {
            // Kiểm tra tỷ lệ thật không bị chỉnh sửa
            Assert.AreEqual(80, ItemUpgradeCalculator.EnhanceCost.successRate);
            Assert.AreEqual(30, ItemUpgradeCalculator.StarUpCost.successRate);

            PrepareTestSave(gold: 100000, enhance: 0, stars: 4,
                matCounts: new Dictionary<string, int>
                {
                    { "quang_01_xanh_duong_vang", 300 },
                    { "quang_04_lua_bang", 10 },
                    { "quang_07_tim", 20 },
                    { "linh_thach_thuong_pham_256", 30 },
                    { "quang_02_do_dung_nham", 100 }
                });

            OpenQuyenTruongUpgradePopupViaDetailButton();
            _upgradePopup.RandomRollProvider = () => 0f; // Ép thành công 100% qua seam test
            yield return null;

            // 1. Cường hoá +1 thành công
            _upgradePopup.ConfirmButton.onClick.Invoke();
            yield return null;

            PlayerSaveData save = GameRoot.Instance.SaveData;
            InventoryItemData qtEntry = ItemUpgradeCalculator.FindItemEntry(save.inventory.items, QuyenTruongId);
            Assert.IsNotNull(qtEntry);
            Assert.AreEqual(1, qtEntry.enhance, "enhance phải tăng lên 1.");
            Assert.AreEqual(100000 - 15000, save.player.gold, "Vàng phải trừ đúng 15.000.");
            Assert.AreEqual(300 - 100, ItemUpgradeCalculator.GetMaterialCount(save.inventory.items, "quang_01_xanh_duong_vang"));
            Assert.AreEqual(10 - 5, ItemUpgradeCalculator.GetMaterialCount(save.inventory.items, "quang_04_lua_bang"));
            Assert.AreEqual(30 - 20, ItemUpgradeCalculator.GetMaterialCount(save.inventory.items, "linh_thach_thuong_pham_256"));
            Assert.AreEqual(100 - 30, ItemUpgradeCalculator.GetMaterialCount(save.inventory.items, "quang_02_do_dung_nham"));

            // Popup chi tiết phía sau phải refresh hiện "Cường hóa +1"
            Assert.IsTrue(_bagController.IsPopupOpen, "Popup chi tiết vẫn mở phía sau.");
            Assert.AreEqual("Cường hóa +1", _bagController.PopupSubLineText.text);

            // 2. Chuyển sang tab Nâng sao và nâng từ 4* lên 5* thành công
            _upgradePopup.TabStarUpButton.onClick.Invoke();
            yield return null;
            _upgradePopup.ConfirmButton.onClick.Invoke();
            yield return null;

            Assert.AreEqual(5, qtEntry.stars, "stars phải tăng lên 5.");
            Assert.AreEqual(100000 - 15000 - 40000, save.player.gold, "Vàng phải trừ thêm đúng 40.000.");
            Assert.AreEqual(300 - 100 - 150, ItemUpgradeCalculator.GetMaterialCount(save.inventory.items, "quang_01_xanh_duong_vang"));
            Assert.AreEqual(20 - 10, ItemUpgradeCalculator.GetMaterialCount(save.inventory.items, "quang_07_tim"));
            Assert.AreEqual(30 - 20 - 5, ItemUpgradeCalculator.GetMaterialCount(save.inventory.items, "linh_thach_thuong_pham_256"));
            Assert.AreEqual(100 - 30 - 40, ItemUpgradeCalculator.GetMaterialCount(save.inventory.items, "quang_02_do_dung_nham"));

            // Khi đạt tối đa 5*: nhãn nút "ĐÃ TỐI ĐA", disable, tỷ lệ "—"
            Assert.AreEqual("ĐÃ TỐI ĐA", _upgradePopup.ConfirmButtonLabel.text);
            Assert.IsFalse(_upgradePopup.ConfirmButton.interactable);
            Assert.AreEqual("—", _upgradePopup.SuccessRateText.text);
        }

        /// <summary>
        /// Test 4 (Đồng bộ Việc 7): Cường hoá +1 ở tab CH -> chuyển tab NS thấy hiện tại ATK 31% / HP 11%;
        /// rồi Nâng sao +1 ở tab NS -> chuyển về tab CH thấy hiện tại ATK 34% / HP 12% (và lực chiến hero tăng khi item đang mặc).
        /// </summary>
        [UnityTest]
        public IEnumerator CrossTabSync_EnhanceThenStarUp_ReflectsLiveStatsImmediately_AndUpdatesHeroPower()
        {
            PrepareTestSave(gold: 200000, enhance: 0, stars: 4,
                matCounts: new Dictionary<string, int>
                {
                    { "quang_01_xanh_duong_vang", 400 },
                    { "quang_04_lua_bang", 20 },
                    { "quang_07_tim", 20 },
                    { "linh_thach_thuong_pham_256", 50 },
                    { "quang_02_do_dung_nham", 150 }
                });

            // Trang bị Quyền Trượng Băng Giá cho hero hiện tại để kiểm tra đồng bộ lực chiến (Việc 5 & 7)
            BagItemPlaceholderData qtItem = FindBagItem(QuyenTruongId);
            Assert.IsNotNull(qtItem);
            _bagController.EquipItem(qtItem);
            yield return null;

            int powerBeforeUpgrade = _bagController.CurrentHeroStats.power;
            Assert.Greater(powerBeforeUpgrade, 0);

            OpenQuyenTruongUpgradePopupViaDetailButton();
            _upgradePopup.RandomRollProvider = () => 0f;
            yield return null;

            // Bước 1: Cường hoá +1 thành công ở tab CH
            Assert.IsFalse(_upgradePopup.IsStarUpTab);
            _upgradePopup.ConfirmButton.onClick.Invoke();
            yield return null;

            int powerAfterEnhance = _bagController.CurrentHeroStats.power;
            Assert.Greater(powerAfterEnhance, powerBeforeUpgrade, "Lực chiến hero phải tăng sau khi Cường hoá trang bị đang mặc.");

            // Bước 2: Chuyển sang tab NS -> kiểm tra dòng hiện tại phải là ATK 31% / HP 11% (preview 34% / 12%)
            _upgradePopup.TabStarUpButton.onClick.Invoke();
            yield return null;

            Assert.AreEqual(31f, _upgradePopup.LastPreview.lines[0].currentValue, 0.001f);
            Assert.AreEqual(11f, _upgradePopup.LastPreview.lines[1].currentValue, 0.001f);
            Assert.AreEqual(34f, _upgradePopup.LastPreview.lines[0].nextValue, 0.001f);
            Assert.AreEqual(12f, _upgradePopup.LastPreview.lines[1].nextValue, 0.001f);
            StringAssert.Contains("+31%", _upgradePopup.StatCurrentTexts[0].text);
            StringAssert.Contains("+11%", _upgradePopup.StatCurrentTexts[1].text);

            // Bước 3: Nâng sao +1 thành công ở tab NS (lên 5*)
            _upgradePopup.ConfirmButton.onClick.Invoke();
            yield return null;

            int powerAfterStarUp = _bagController.CurrentHeroStats.power;
            Assert.Greater(powerAfterStarUp, powerAfterEnhance, "Lực chiến hero phải tiếp tục tăng sau khi Nâng sao trang bị đang mặc.");

            // Bước 4: Chuyển về tab CH -> kiểm tra dòng hiện tại phải là ATK 34% / HP 12%
            _upgradePopup.TabEnhanceButton.onClick.Invoke();
            yield return null;

            Assert.AreEqual(34f, _upgradePopup.LastPreview.lines[0].currentValue, 0.001f);
            Assert.AreEqual(12f, _upgradePopup.LastPreview.lines[1].currentValue, 0.001f);
            StringAssert.Contains("+34%", _upgradePopup.StatCurrentTexts[0].text);
            StringAssert.Contains("+12%", _upgradePopup.StatCurrentTexts[1].text);
        }

        private void PrepareTestSave(int gold, int enhance, int stars, Dictionary<string, int> matCounts)
        {
            Assert.IsNotNull(GameRoot.Instance, "GameRoot.Instance must be initialized.");
            PlayerSaveData save = GameRoot.Instance.SaveData;
            Assert.IsNotNull(save);

            save.player.gold = gold;

            InventoryItemData qt = ItemUpgradeCalculator.FindItemEntry(save.inventory.items, QuyenTruongId);
            if (qt == null)
            {
                qt = new InventoryItemData { itemId = QuyenTruongId, count = 1 };
                save.inventory.items.Add(qt);
            }
            qt.enhance = enhance;
            qt.stars = stars;

            foreach (KeyValuePair<string, int> kv in matCounts)
            {
                InventoryItemData mat = ItemUpgradeCalculator.FindItemEntry(save.inventory.items, kv.Key);
                if (mat == null)
                {
                    mat = new InventoryItemData { itemId = kv.Key, count = kv.Value };
                    save.inventory.items.Add(mat);
                }
                else
                {
                    mat.count = kv.Value;
                }
            }

            _bagController.OnItemUpgraded(QuyenTruongId, true);
        }

        private void OpenQuyenTruongUpgradePopupViaDetailButton()
        {
            BagItemPlaceholderData qtItem = FindBagItem(QuyenTruongId);
            Assert.IsNotNull(qtItem, "Quyền Trượng Băng Giá phải có trong danh sách item màn Túi.");

            _bagController.OpenItemDetail(qtItem);
            Assert.IsTrue(_bagController.IsPopupOpen);
            Assert.IsNotNull(_bagController.PopupUpgradeButton, "PopupUpgradeButton phải được nối.");
            Assert.IsTrue(_bagController.PopupUpgradeButton.gameObject.activeSelf, "Nút Nâng cấp phải hiện với trang bị.");

            _bagController.PopupUpgradeButton.onClick.Invoke();
        }

        private BagItemPlaceholderData FindBagItem(string itemId)
        {
            IReadOnlyList<BagItemPlaceholderData> all = _bagController.Items;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] != null && string.Equals(all[i].itemId, itemId, StringComparison.Ordinal))
                {
                    return all[i];
                }
            }
            return null;
        }

        private static int CountActiveStars(Image[] stars)
        {
            int count = 0;
            for (int i = 0; i < stars.Length; i++)
            {
                if (stars[i] != null && stars[i].gameObject.activeSelf)
                {
                    count++;
                }
            }
            return count;
        }

        private static void AssertColorClose(Color32 expected, Color actual)
        {
            Color32 actual32 = actual;
            Assert.LessOrEqual(Mathf.Abs(expected.r - actual32.r), 2, $"Red mismatch: expected {expected.r}, actual {actual32.r}");
            Assert.LessOrEqual(Mathf.Abs(expected.g - actual32.g), 2, $"Green mismatch: expected {expected.g}, actual {actual32.g}");
            Assert.LessOrEqual(Mathf.Abs(expected.b - actual32.b), 2, $"Blue mismatch: expected {expected.b}, actual {actual32.b}");
        }

        private static void CopySaveState(PlayerSaveData src, PlayerSaveData dst)
        {
            if (src == null || dst == null) return;
            dst.version = src.version;
            dst.player = src.player;
            dst.heroes = src.heroes;
            dst.inventory = src.inventory;
            dst.costumes = src.costumes;
            dst.progress = src.progress;
            dst.settings = src.settings;
        }
    }
}
