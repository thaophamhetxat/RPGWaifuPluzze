using System;
using System.Collections.Generic;
using System.Globalization;
using RPGWaifuPluzze.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Gom các thành phần UI của một ô nguyên liệu trong popup nâng cấp trang bị.
    /// </summary>
    [Serializable]
    public struct ItemUpgradeMaterialSlotUI
    {
        public BagProceduralGraphic borderGraphic;
        public Image iconImage;
        public TMP_Text countText;
    }

    /// <summary>
    /// Điều khiển popup Nâng cấp trang bị 2 tab (Cường hoá / Nâng sao) trên màn Túi đồ (Bag.unity).
    /// Mọi chỉ số hiển thị và xem trước đều đọc trực tiếp từ save (InventoryItemData) + ItemConfig gốc,
    /// không giữ bản sao chỉ số riêng để đảm bảo đồng bộ tuyệt đối giữa 2 tab và các UI khác.
    /// </summary>
    public class ItemUpgradePopupController : MonoBehaviour
    {
        // Màu xanh lá / đỏ lấy đồng bộ theo HeroController (SuccessFeedbackColor / InsufficientMaterialColor)
        private static readonly Color32 SuccessGreenColor = new Color32(0x4C, 0xE0, 0x7A, 255);        // #4CE07A
        private static readonly Color32 InsufficientRedColor = new Color32(0xF0, 0x78, 0x6E, 255);     // #F0786E
        private static readonly Color32 ActiveTabTextColor = new Color32(0x18, 0x11, 0x06, 255);
        private static readonly Color32 InactiveTabTextColor = new Color32(0x9E, 0x97, 0x8A, 255);
        private static readonly Color32 InactiveTabFillTop = new Color32(0x18, 0x15, 0x1E, 210);
        private static readonly Color32 InactiveTabFillBottom = new Color32(0x12, 0x10, 0x17, 210);
        private static readonly Color32 ActiveTabFillTop = new Color32(0xEC, 0xCA, 0x77, 255);
        private static readonly Color32 ActiveTabFillBottom = new Color32(0xD2, 0xA8, 0x52, 255);
        private static readonly Color32 ConfirmTopColor = new Color32(0xC8, 0x3C, 0x1E, 255);          // #C83C1E
        private static readonly Color32 ConfirmBottomColor = new Color32(0x96, 0x1E, 0x14, 255);       // #961E14
        private static readonly Color32 ConfirmBorderColor = new Color32(0xF0, 0xD6, 0x8A, 255);
        private static readonly Color32 DisabledBtnTopColor = new Color32(0x4A, 0x46, 0x4E, 255);
        private static readonly Color32 DisabledBtnBottomColor = new Color32(0x34, 0x31, 0x38, 255);
        private static readonly Color32 DisabledBtnBorderColor = new Color32(0x76, 0x70, 0x66, 255);
        private static readonly Color32 DisabledBtnLabelColor = new Color32(0xA6, 0xA0, 0x96, 255);
        private static readonly Color32 MaterialSlotFillTop = new Color32(0x12, 0x14, 0x1D, 235);
        private static readonly Color32 MaterialSlotFillBottom = new Color32(0x0B, 0x0D, 0x14, 240);
        private static readonly Color32 StarGoldColor = new Color32(0xFF, 0xCE, 0x45, 255);
        private static readonly Color32 StarGrayColor = new Color32(0x64, 0x62, 0x6C, 220);
        private static readonly Color32 GoldCoinColor = new Color32(0xF2, 0xC9, 0x4C, 255);

        private const string GoldHex = "#DEBA6A";
        private const string IvoryHex = "#F0EEE6";
        private const string GreenHex = "#4CE07A";

        [Header("Root & Controls")]
        [SerializeField] private BagGridController bagController;
        [SerializeField] private ItemDatabase itemDatabase;
        [SerializeField] private GameObject popupRoot;
        [SerializeField] private Button dimButton;
        [SerializeField] private RectTransform panelRect;
        [SerializeField] private Button closeButton;

        [Header("Tabs (Cường hoá / Nâng sao)")]
        [SerializeField] private Button tabEnhanceButton;
        [SerializeField] private BagProceduralGraphic tabEnhanceGraphic;
        [SerializeField] private Image tabEnhanceIcon;
        [SerializeField] private TMP_Text tabEnhanceLabel;
        [SerializeField] private Button tabStarUpButton;
        [SerializeField] private BagProceduralGraphic tabStarUpGraphic;
        [SerializeField] private Image tabStarUpIcon;
        [SerializeField] private TMP_Text tabStarUpLabel;

        [Header("Item Showcase & Rarity")]
        [SerializeField] private Image itemGlowImage;
        [SerializeField] private Image itemIconImage;
        [SerializeField] private Image itemRarityFrameImage;
        [SerializeField] private TMP_Text itemNameText;

        [Header("Star-Up Comparison (Tab Nâng sao)")]
        [SerializeField] private GameObject starUpRowRoot;
        [SerializeField] private Image[] leftStarImages = new Image[5];
        [SerializeField] private TMP_Text leftStarsLabel;
        [SerializeField] private Image[] rightStarImages = new Image[5];
        [SerializeField] private TMP_Text rightStarsLabel;
        [SerializeField] private Image leftDiamondImage;
        [SerializeField] private Image rightDiamondImage;

        [Header("Stat Preview Lines (Max 2)")]
        [SerializeField] private GameObject[] statRowObjects = new GameObject[2];
        [SerializeField] private TMP_Text[] statCurrentTexts = new TMP_Text[2];
        [SerializeField] private Image[] statArrowImages = new Image[2];
        [SerializeField] private TMP_Text[] statNextTexts = new TMP_Text[2];

        [Header("Materials Section")]
        [SerializeField] private Image materialsLeftDiamondImage;
        [SerializeField] private Image materialsRightDiamondImage;
        [SerializeField] private ItemUpgradeMaterialSlotUI[] materialSlots = new ItemUpgradeMaterialSlotUI[4];

        [Header("Rate, Confirm & Gold Cost")]
        [SerializeField] private TMP_Text successRateText;
        [SerializeField] private Button confirmButton;
        [SerializeField] private BagProceduralGraphic confirmButtonGraphic;
        [SerializeField] private TMP_Text confirmButtonLabel;
        [SerializeField] private Image goldCoinIconImage;
        [SerializeField] private TMP_Text goldCostText;

        private string _currentItemId;
        private bool _isStarUpTab;
        private bool _isProcessingUpgrade;
        private ItemUpgradePreview _lastPreview;

        private readonly List<Texture2D> _runtimeTextures = new List<Texture2D>();
        private readonly List<Sprite> _runtimeSprites = new List<Sprite>();
        private Sprite _swordSprite;
        private Sprite _starSprite;
        private Sprite _diamondSprite;
        private Sprite _arrowSprite;
        private Sprite _glowSprite;
        private Sprite _coinSprite;

        /// <summary>
        /// Seam test cho PlayMode: cho phép ép giá trị roll [0..100) mà không đổi tỷ lệ thật trong ItemUpgradeCalculator.
        /// Nếu null sẽ dùng UnityEngine.Random.Range(0f, 100f).
        /// </summary>
        public Func<float> RandomRollProvider { get; set; }

        /// <summary>Trạng thái popup nâng cấp đang mở hay đóng.</summary>
        public bool IsOpen => popupRoot != null && popupRoot.activeSelf;

        /// <summary>Đang đứng ở tab Nâng sao (true) hay tab Cường hoá (false).</summary>
        public bool IsStarUpTab => _isStarUpTab;

        /// <summary>Mã vật phẩm đang được mở trong popup nâng cấp.</summary>
        public string CurrentItemId => _currentItemId;

        /// <summary>Dữ liệu xem trước mới nhất đã tính trong lần Refresh gần nhất.</summary>
        public ItemUpgradePreview LastPreview => _lastPreview;

        /// <summary>Nút xác nhận Cường hoá / Nâng sao (phục vụ test và điều khiển).</summary>
        public Button ConfirmButton => confirmButton;

        /// <summary>Nhãn chữ của nút xác nhận.</summary>
        public TMP_Text ConfirmButtonLabel => confirmButtonLabel;

        /// <summary>Nút chuyển sang tab Cường hoá.</summary>
        public Button TabEnhanceButton => tabEnhanceButton;

        /// <summary>Nút chuyển sang tab Nâng sao.</summary>
        public Button TabStarUpButton => tabStarUpButton;

        /// <summary>Nút đóng X.</summary>
        public Button CloseButton => closeButton;

        /// <summary>Danh sách 5 Image sao bên trái (sao hiện tại).</summary>
        public Image[] LeftStarImages => leftStarImages;

        /// <summary>Danh sách 5 Image sao bên phải (sao sau khi nâng).</summary>
        public Image[] RightStarImages => rightStarImages;

        /// <summary>Nhãn số sao bên trái.</summary>
        public TMP_Text LeftStarsLabel => leftStarsLabel;

        /// <summary>Nhãn số sao bên phải.</summary>
        public TMP_Text RightStarsLabel => rightStarsLabel;

        /// <summary>Các dòng văn bản chỉ số hiện tại (tối đa 2 dòng).</summary>
        public TMP_Text[] StatCurrentTexts => statCurrentTexts;

        /// <summary>Các dòng văn bản chỉ số sau nâng (tối đa 2 dòng).</summary>
        public TMP_Text[] StatNextTexts => statNextTexts;

        /// <summary>Dòng hiển thị tỷ lệ thành công.</summary>
        public TMP_Text SuccessRateText => successRateText;

        /// <summary>Dòng hiển thị chi phí vàng.</summary>
        public TMP_Text GoldCostText => goldCostText;

        /// <summary>Màu vàng chuẩn của ngôi sao đã đạt.</summary>
        public static Color32 StarActiveColor => StarGoldColor;

        /// <summary>Màu xám chuẩn của ngôi sao mới sắp đạt.</summary>
        public static Color32 StarPendingColor => StarGrayColor;

        private void Awake()
        {
            WireButtons();
            EnsureProceduralSprites();
        }

        private void OnDestroy()
        {
            ReleaseProceduralSprites();
        }

        /// <summary>
        /// Mở popup nâng cấp cho trang bị đang chọn từ popup chi tiết item.
        /// Mặc định mở tab Cường hoá; nếu trang bị đã đạt +10 thì tự mở tab Nâng sao.
        /// </summary>
        public void Open(BagItemPlaceholderData item)
        {
            // Quy tắc validation: chỉ trang bị (Equipment) có itemId hợp lệ mới được mở popup nâng cấp
            if (item == null || string.IsNullOrEmpty(item.itemId) || item.category != BagItemCategory.Equipment)
            {
                return;
            }

            if (popupRoot == null)
            {
                return;
            }

            EnsureProceduralSprites();
            WireButtons();

            _currentItemId = item.itemId;
            _isProcessingUpgrade = false;

            // Đọc cấp cường hoá mới nhất trực tiếp từ save (không dùng cache cũ)
            int liveEnhance = item.plusLevel;
            InventoryItemData liveEntry = ResolveLiveSaveEntry(_currentItemId);
            if (liveEntry != null)
            {
                liveEnhance = Math.Max(0, liveEntry.enhance);
            }

            // Mặc định mở tab Cường hoá; nếu đã đạt giới hạn +10 thì mở tab Nâng sao
            _isStarUpTab = liveEnhance >= ItemUpgradeCalculator.MaxEnhanceLevel;

            popupRoot.SetActive(true);
            Refresh();
        }

        /// <summary>
        /// Đổi giữa tab Cường hoá (false) và tab Nâng sao (true), giữ nguyên item đang chọn và tính lại toàn bộ từ save.
        /// </summary>
        public void SwitchTab(bool isStarUp)
        {
            _isStarUpTab = isStarUp;
            Refresh();
        }

        /// <summary>
        /// Đóng popup nâng cấp và quay lại popup chi tiết item (vẫn đang mở phía sau với cùng item đang chọn).
        /// </summary>
        public void Close()
        {
            _isProcessingUpgrade = false;
            if (popupRoot != null)
            {
                popupRoot.SetActive(false);
            }
        }

        /// <summary>
        /// Đọc lại trạng thái enhance/stars mới nhất từ save, tính toán preview theo công thức Việc 2,
        /// cập nhật tab, sao, chỉ số, 4 ô nguyên liệu (xanh/đỏ), tỷ lệ, nút xác nhận và chi phí vàng.
        /// </summary>
        public void Refresh()
        {
            if (string.IsNullOrEmpty(_currentItemId))
            {
                return;
            }

            EnsureProceduralSprites();

            ItemDatabase db = ResolveItemDatabase();
            ItemConfig config = db != null ? db.GetItem(_currentItemId) : null;
            if (config == null || config.category != BagItemCategory.Equipment)
            {
                Close();
                return;
            }

            PlayerSaveData save = GameRoot.Instance != null ? GameRoot.Instance.SaveData : null;
            InventoryItemData liveEntry = ResolveLiveSaveEntry(_currentItemId);

            int baseStars = ItemUpgradeCalculator.BaseStarsFromRarity((int)config.rarity);
            int currentEnhance = liveEntry != null ? Math.Max(0, liveEntry.enhance) : 0;
            int currentStars = ItemUpgradeCalculator.ResolveStars(liveEntry != null ? liveEntry.stars : 0, baseStars);

            // 1. Cập nhật trạng thái giao diện 2 tab
            RefreshTabVisuals();

            // 2. Icon item + khung viền màu theo độ hiếm + tên item
            RefreshItemHeader(config);

            // 3. Luôn cập nhật cụm sao trái/phải theo số sao thật mới nhất (để khi đổi tab hiện đúng ngay, không bị stale)
            RefreshStarComparison(currentStars);
            if (starUpRowRoot != null)
            {
                starUpRowRoot.SetActive(_isStarUpTab);
            }

            // 4. Tính preview chỉ số trực tiếp từ ItemConfig gốc + (currentStars, currentEnhance)
            GearStatBonus baseBonus = config.ToGearStatBonus();
            _lastPreview = _isStarUpTab
                ? ItemUpgradeCalculator.PreviewAfterStarUp(baseBonus, currentStars, baseStars, currentEnhance)
                : ItemUpgradeCalculator.PreviewAfterEnhance(baseBonus, currentStars, baseStars, currentEnhance);

            bool isMaxed = _isStarUpTab
                ? currentStars >= ItemUpgradeCalculator.MaxStars
                : currentEnhance >= ItemUpgradeCalculator.MaxEnhanceLevel;

            RefreshStatPreviewRows(_lastPreview, isMaxed);

            // 5. Cập nhật 4 ô nguyên liệu (xanh lá khi đủ, đỏ khi thiếu)
            ItemUpgradeCost cost = _isStarUpTab ? ItemUpgradeCalculator.StarUpCost : ItemUpgradeCalculator.EnhanceCost;
            bool hasAllMaterials = RefreshMaterialSlots(save, db, cost);

            // 6. Tỷ lệ thành công
            if (successRateText != null)
            {
                if (isMaxed)
                {
                    successRateText.text = "—";
                    successRateText.color = GameConstants.Colors.NumberIvory;
                }
                else
                {
                    successRateText.text = $"Tỷ lệ thành công: {cost.successRate}%";
                    successRateText.color = SuccessGreenColor;
                }
            }

            // 7. Chi phí vàng
            int currentGold = save != null && save.player != null ? Math.Max(0, save.player.gold) : 0;
            bool hasEnoughGold = currentGold >= cost.goldCost;
            if (goldCostText != null)
            {
                string formattedGold = cost.goldCost.ToString("N0", CultureInfo.InvariantCulture).Replace(',', '.');
                goldCostText.text = $"Chi phí:  {formattedGold}";
                goldCostText.color = GameConstants.Colors.NumberIvory;
            }

            // 8. Nút xác nhận: bật khi chưa tối đa, đủ nguyên liệu, đủ vàng và không đang xử lý click
            bool canUpgrade = !isMaxed && hasAllMaterials && hasEnoughGold && !_isProcessingUpgrade;
            RefreshConfirmButton(isMaxed, canUpgrade);
        }

        /// <summary>
        /// Xử lý bấm nút CƯỜNG HÓA / NÂNG SAO:
        /// kiểm tra lại tài nguyên, chống bấm đúp, roll tỷ lệ thành công, trừ tài nguyên & lưu save,
        /// cập nhật đồng bộ popup hiện tại, tab còn lại, popup chi tiết, lưới túi và lực chiến hero.
        /// </summary>
        public void OnConfirmClicked()
        {
            // Quy tắc chống double-click: bỏ qua nếu đang xử lý giao dịch trước đó
            if (_isProcessingUpgrade || string.IsNullOrEmpty(_currentItemId))
            {
                return;
            }

            PlayerSaveData save = GameRoot.Instance != null ? GameRoot.Instance.SaveData : null;
            ItemDatabase db = ResolveItemDatabase();
            ItemConfig config = db != null ? db.GetItem(_currentItemId) : null;
            InventoryItemData liveEntry = ResolveLiveSaveEntry(_currentItemId);

            // Quy tắc validation: kiểm tra đầy đủ save, config trang bị và entry tồn tại
            if (save == null || config == null || config.category != BagItemCategory.Equipment || liveEntry == null)
            {
                Refresh();
                return;
            }

            int baseStars = ItemUpgradeCalculator.BaseStarsFromRarity((int)config.rarity);
            int currentEnhance = Math.Max(0, liveEntry.enhance);
            int currentStars = ItemUpgradeCalculator.ResolveStars(liveEntry.stars, baseStars);

            // Quy tắc validation: chặn nâng cấp nếu đã đạt mức tối đa của tab hiện tại
            bool isMaxed = _isStarUpTab
                ? currentStars >= ItemUpgradeCalculator.MaxStars
                : currentEnhance >= ItemUpgradeCalculator.MaxEnhanceLevel;
            if (isMaxed)
            {
                Refresh();
                return;
            }

            ItemUpgradeCost cost = _isStarUpTab ? ItemUpgradeCalculator.StarUpCost : ItemUpgradeCalculator.EnhanceCost;

            // Quy tắc validation: kiểm tra lại đủ vàng và đủ cả 4 nguyên liệu trước khi trừ
            if (!ItemUpgradeCalculator.CanAfford(save, cost))
            {
                Refresh();
                return;
            }

            _isProcessingUpgrade = true;
            if (confirmButton != null)
            {
                confirmButton.interactable = false;
            }

            bool succeeded = false;
            try
            {
                // Trừ vàng và 4 nguyên liệu (xoá entry khỏi save nếu count về 0)
                if (!ItemUpgradeCalculator.TryConsumeCost(save, cost))
                {
                    return;
                }

                // Roll tỷ lệ thành công [0..100) — hỗ trợ seam test RandomRollProvider
                float roll = RandomRollProvider != null
                    ? RandomRollProvider.Invoke()
                    : UnityEngine.Random.Range(0f, 100f);
                succeeded = roll < cost.successRate;

                if (succeeded)
                {
                    if (_isStarUpTab)
                    {
                        liveEntry.stars = Math.Min(ItemUpgradeCalculator.MaxStars, currentStars + 1);
                    }
                    else
                    {
                        // Đảm bảo stars đã được chuẩn hoá về sao gốc nếu save cũ chưa migrate
                        if (liveEntry.stars == 0)
                        {
                            liveEntry.stars = currentStars;
                        }
                        liveEntry.enhance = Math.Min(ItemUpgradeCalculator.MaxEnhanceLevel, currentEnhance + 1);
                    }
                }

                // Lưu save tập trung qua AutoSaveRunner / ISaveService (theo mẫu Prompt 75/79)
                PersistSaveNow(save);

                // Đồng bộ toàn bộ lưới túi, popup chi tiết phía sau và lực chiến hero (nếu item đang mặc)
                if (bagController != null)
                {
                    bagController.OnItemUpgraded(_currentItemId, succeeded);
                }
            }
            finally
            {
                _isProcessingUpgrade = false;
                Refresh();
            }

            // Nếu thất bại: nguyên liệu & vàng đã bị trừ, enhance/stars giữ nguyên, hiện thông báo qua NoticePopup sẵn có
            if (!succeeded && bagController != null)
            {
                bagController.OpenNoticeMessage(
                    "Nâng cấp thất bại",
                    "Nâng cấp thất bại. Nguyên liệu đã bị trừ.");
            }
        }

        private void WireButtons()
        {
            if (dimButton != null)
            {
                dimButton.onClick.RemoveAllListeners();
                dimButton.onClick.AddListener(Close);
            }

            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Close);
            }

            if (tabEnhanceButton != null)
            {
                tabEnhanceButton.onClick.RemoveAllListeners();
                tabEnhanceButton.onClick.AddListener(() => SwitchTab(false));
            }

            if (tabStarUpButton != null)
            {
                tabStarUpButton.onClick.RemoveAllListeners();
                tabStarUpButton.onClick.AddListener(() => SwitchTab(true));
            }

            if (confirmButton != null)
            {
                confirmButton.onClick.RemoveAllListeners();
                confirmButton.onClick.AddListener(OnConfirmClicked);
            }
        }

        private void RefreshTabVisuals()
        {
            bool enhanceActive = !_isStarUpTab;
            bool starActive = _isStarUpTab;

            if (tabEnhanceGraphic != null)
            {
                tabEnhanceGraphic.ConfigureRoundedPanel(
                    12f,
                    2f,
                    enhanceActive ? ActiveTabFillTop : InactiveTabFillTop,
                    enhanceActive ? ActiveTabFillBottom : InactiveTabFillBottom,
                    GameConstants.Colors.Gold);
            }

            if (tabEnhanceLabel != null)
            {
                tabEnhanceLabel.color = enhanceActive ? ActiveTabTextColor : InactiveTabTextColor;
            }

            if (tabEnhanceIcon != null)
            {
                tabEnhanceIcon.sprite = _swordSprite;
                tabEnhanceIcon.color = enhanceActive ? ActiveTabTextColor : InactiveTabTextColor;
            }

            if (tabStarUpGraphic != null)
            {
                tabStarUpGraphic.ConfigureRoundedPanel(
                    12f,
                    2f,
                    starActive ? ActiveTabFillTop : InactiveTabFillTop,
                    starActive ? ActiveTabFillBottom : InactiveTabFillBottom,
                    GameConstants.Colors.Gold);
            }

            if (tabStarUpLabel != null)
            {
                tabStarUpLabel.color = starActive ? ActiveTabTextColor : InactiveTabTextColor;
            }

            if (tabStarUpIcon != null)
            {
                tabStarUpIcon.sprite = _starSprite;
                tabStarUpIcon.color = starActive ? ActiveTabTextColor : InactiveTabTextColor;
            }
        }

        private void RefreshItemHeader(ItemConfig config)
        {
            if (itemGlowImage != null)
            {
                itemGlowImage.sprite = _glowSprite;
                itemGlowImage.color = new Color(0.95f, 0.78f, 0.36f, 0.48f);
            }

            if (itemIconImage != null)
            {
                itemIconImage.sprite = config.icon;
                itemIconImage.enabled = config.icon != null;
            }

            if (itemRarityFrameImage != null)
            {
                BagGridController.GetGradeLabelAndColor(config.rarity, out _, out Color32 rarityColor);
                var frameGraphic = itemRarityFrameImage.GetComponent<BagProceduralGraphic>();
                if (frameGraphic != null)
                {
                    frameGraphic.ConfigureRoundedPanel(
                        18f,
                        5f,
                        new Color32(0x0B, 0x0A, 0x10, 255),
                        new Color32(0x09, 0x08, 0x0D, 255),
                        rarityColor);
                }
                else
                {
                    itemRarityFrameImage.color = rarityColor;
                }
            }

            if (itemNameText != null)
            {
                itemNameText.text = config.displayName;
                itemNameText.color = GameConstants.Colors.Gold;
            }
        }

        private void RefreshStarComparison(int currentStars)
        {
            bool atMaxStars = currentStars >= ItemUpgradeCalculator.MaxStars;
            int nextStars = atMaxStars ? ItemUpgradeCalculator.MaxStars : currentStars + 1;

            // Bên trái: hiển thị ĐÚNG số sao thật hiện tại (màu vàng)
            if (leftStarImages != null)
            {
                for (int i = 0; i < leftStarImages.Length; i++)
                {
                    Image starImg = leftStarImages[i];
                    if (starImg == null) continue;
                    bool visible = i < currentStars;
                    starImg.gameObject.SetActive(visible);
                    if (visible)
                    {
                        starImg.sprite = _starSprite;
                        starImg.color = StarGoldColor;
                    }
                }
            }

            if (leftStarsLabel != null)
            {
                leftStarsLabel.text = $"{currentStars} sao";
            }

            // Bên phải: hiển thị số sao sau khi nâng (sao cũ vàng + ngôi sao mới tô xám)
            if (rightStarImages != null)
            {
                for (int i = 0; i < rightStarImages.Length; i++)
                {
                    Image starImg = rightStarImages[i];
                    if (starImg == null) continue;
                    bool visible = i < nextStars;
                    starImg.gameObject.SetActive(visible);
                    if (visible)
                    {
                        starImg.sprite = _starSprite;
                        bool isNewPendingStar = !atMaxStars && i == nextStars - 1;
                        starImg.color = isNewPendingStar ? StarGrayColor : StarGoldColor;
                    }
                }
            }

            if (rightStarsLabel != null)
            {
                rightStarsLabel.text = $"{nextStars} sao";
            }

            if (leftDiamondImage != null)
            {
                leftDiamondImage.sprite = _diamondSprite;
                leftDiamondImage.color = GameConstants.Colors.Gold;
            }

            if (rightDiamondImage != null)
            {
                rightDiamondImage.sprite = _diamondSprite;
                rightDiamondImage.color = GameConstants.Colors.Gold;
            }
        }

        private void RefreshStatPreviewRows(ItemUpgradePreview preview, bool isMaxed)
        {
            ItemStatPreviewLine[] lines = preview.lines ?? Array.Empty<ItemStatPreviewLine>();

            for (int i = 0; i < 2; i++)
            {
                bool hasLine = i < lines.Length;
                if (statRowObjects != null && i < statRowObjects.Length && statRowObjects[i] != null)
                {
                    statRowObjects[i].SetActive(hasLine);
                }

                if (!hasLine)
                {
                    continue;
                }

                ItemStatPreviewLine line = lines[i];
                string suffix = line.isPercent ? "%" : string.Empty;
                string curVal = ItemUpgradeCalculator.FormatNumber(line.currentValue);
                string nextVal = ItemUpgradeCalculator.FormatNumber(line.nextValue);

                // Nhãn trắng ngà (#F0EEE6), số hiện tại xanh lá (#4CE07A), mũi tên xanh lá, số mới vàng (#DEBA6A)
                if (statCurrentTexts != null && i < statCurrentTexts.Length && statCurrentTexts[i] != null)
                {
                    statCurrentTexts[i].text = $"<color={IvoryHex}>{line.label} </color><color={GreenHex}>+{curVal}{suffix}</color>";
                }

                if (statArrowImages != null && i < statArrowImages.Length && statArrowImages[i] != null)
                {
                    statArrowImages[i].sprite = _arrowSprite;
                    statArrowImages[i].color = SuccessGreenColor;
                    statArrowImages[i].gameObject.SetActive(!isMaxed);
                }

                if (statNextTexts != null && i < statNextTexts.Length && statNextTexts[i] != null)
                {
                    statNextTexts[i].gameObject.SetActive(!isMaxed);
                    if (!isMaxed)
                    {
                        statNextTexts[i].text = $"<color={IvoryHex}>{line.label} </color><color={GoldHex}>+{nextVal}{suffix}</color>";
                    }
                }
            }
        }

        private bool RefreshMaterialSlots(PlayerSaveData save, ItemDatabase db, ItemUpgradeCost cost)
        {
            if (materialsLeftDiamondImage != null)
            {
                materialsLeftDiamondImage.sprite = _diamondSprite;
                materialsLeftDiamondImage.color = GameConstants.Colors.Gold;
            }

            if (materialsRightDiamondImage != null)
            {
                materialsRightDiamondImage.sprite = _diamondSprite;
                materialsRightDiamondImage.color = GameConstants.Colors.Gold;
            }

            bool allEnough = true;
            List<InventoryItemData> saveItems = save != null && save.inventory != null ? save.inventory.items : null;

            for (int i = 0; i < materialSlots.Length; i++)
            {
                ItemUpgradeMaterialSlotUI slot = materialSlots[i];
                if (cost == null || i >= cost.materials.Length)
                {
                    continue;
                }

                ItemUpgradeMaterialRequirement req = cost.materials[i];
                int have = ItemUpgradeCalculator.GetMaterialCount(saveItems, req.itemId);
                bool enough = have >= req.count;
                if (!enough)
                {
                    allEnough = false;
                }

                Color32 stateColor = enough ? SuccessGreenColor : InsufficientRedColor;

                if (slot.borderGraphic != null)
                {
                    slot.borderGraphic.ConfigureRoundedPanel(
                        16f,
                        3f,
                        MaterialSlotFillTop,
                        MaterialSlotFillBottom,
                        stateColor);
                }

                if (slot.iconImage != null)
                {
                    ItemConfig matConfig = db != null ? db.GetItem(req.itemId) : null;
                    slot.iconImage.sprite = matConfig != null ? matConfig.icon : null;
                    slot.iconImage.enabled = slot.iconImage.sprite != null;
                }

                if (slot.countText != null)
                {
                    slot.countText.text = $"{have}/{req.count}";
                    slot.countText.color = stateColor;
                }
            }

            return allEnough;
        }

        private void RefreshConfirmButton(bool isMaxed, bool canUpgrade)
        {
            if (confirmButton != null)
            {
                confirmButton.interactable = canUpgrade;
            }

            if (confirmButtonLabel != null)
            {
                if (isMaxed)
                {
                    confirmButtonLabel.text = "ĐÃ TỐI ĐA";
                }
                else
                {
                    confirmButtonLabel.text = _isStarUpTab ? "NÂNG SAO" : "CƯỜNG HÓA";
                }
                confirmButtonLabel.color = canUpgrade ? GameConstants.Colors.NumberIvory : DisabledBtnLabelColor;
            }

            if (confirmButtonGraphic != null)
            {
                confirmButtonGraphic.ConfigureRoundedPanel(
                    16f,
                    3f,
                    canUpgrade ? ConfirmTopColor : DisabledBtnTopColor,
                    canUpgrade ? ConfirmBottomColor : DisabledBtnBottomColor,
                    canUpgrade ? ConfirmBorderColor : DisabledBtnBorderColor);
            }

            if (goldCoinIconImage != null)
            {
                goldCoinIconImage.sprite = _coinSprite;
                goldCoinIconImage.color = Color.white;
            }
        }

        private ItemDatabase ResolveItemDatabase()
        {
            if (itemDatabase != null)
            {
                return itemDatabase;
            }
            return bagController != null ? bagController.ItemDatabase : null;
        }

        private static InventoryItemData ResolveLiveSaveEntry(string itemId)
        {
            PlayerSaveData save = GameRoot.Instance != null ? GameRoot.Instance.SaveData : null;
            if (save == null || save.inventory == null || save.inventory.items == null)
            {
                return null;
            }

            return ItemUpgradeCalculator.FindItemEntry(save.inventory.items, itemId);
        }

        private static void PersistSaveNow(PlayerSaveData save)
        {
            if (GameRoot.Instance == null || save == null)
            {
                return;
            }

            if (GameRoot.Instance.AutoSaveRunner != null)
            {
                GameRoot.Instance.AutoSaveRunner.SaveNow();
            }
            else if (GameRoot.Instance.SaveService != null)
            {
                GameRoot.Instance.SaveService.Save(save);
            }
        }

        private void EnsureProceduralSprites()
        {
            if (_swordSprite == null) _swordSprite = CreateVerticalSwordSprite();
            if (_starSprite == null) _starSprite = CreateFivePointStarSprite();
            if (_diamondSprite == null) _diamondSprite = CreateDiamondSprite();
            if (_arrowSprite == null) _arrowSprite = CreateRightArrowSprite();
            if (_glowSprite == null) _glowSprite = CreateRadialGlowSprite();
            if (_coinSprite == null) _coinSprite = CreateGoldCoinSprite();
        }

        private Sprite CreateVerticalSwordSprite()
        {
            const int size = 64;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    // Kiếm thẳng đứng (lưỡi phía trên, chắn tay ngang, chuôi dưới) giống icon tab mẫu
                    float dBlade = SegmentDistance(p, new Vector2(32f, 24f), new Vector2(32f, 56f)) - 3.2f;
                    float dTip = TriangleDistance(p, new Vector2(32f, 60f), new Vector2(28.5f, 52f), new Vector2(35.5f, 52f));
                    float dGuard = SegmentDistance(p, new Vector2(21f, 24f), new Vector2(43f, 24f)) - 2.6f;
                    float dGrip = SegmentDistance(p, new Vector2(32f, 8f), new Vector2(32f, 24f)) - 2.2f;
                    float dPommel = Vector2.Distance(p, new Vector2(32f, 7f)) - 3.6f;
                    float d = Mathf.Min(Mathf.Min(dBlade, dTip), Mathf.Min(dGuard, Mathf.Min(dGrip, dPommel)));
                    float a = Mathf.Clamp01(0.8f - d);
                    pixels[y * size + x] = a > 0.001f ? (Color32)new Color(1f, 1f, 1f, a) : new Color32(0, 0, 0, 0);
                }
            }
            return BakeSprite(size, size, pixels);
        }

        private Sprite CreateFivePointStarSprite()
        {
            const int size = 96;
            var pixels = new Color32[size * size];
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
            float outerR = 40f;
            float innerR = 17f;

            var verts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float angle = (90f + i * 36f) * Mathf.Deg2Rad;
                float r = (i % 2 == 0) ? outerR : innerR;
                verts[i] = c + new Vector2(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r);
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float d = 999f;
                    for (int i = 0; i < 5; i++)
                    {
                        Vector2 tip = verts[i * 2];
                        Vector2 leftInner = verts[(i * 2 + 9) % 10];
                        Vector2 rightInner = verts[(i * 2 + 1) % 10];
                        d = Mathf.Min(d, TriangleDistance(p, c, tip, rightInner));
                        d = Mathf.Min(d, TriangleDistance(p, c, leftInner, tip));
                    }

                    float a = Mathf.Clamp01(0.85f - d);
                    pixels[y * size + x] = a > 0.001f ? (Color32)new Color(1f, 1f, 1f, a) : new Color32(0, 0, 0, 0);
                }
            }
            return BakeSprite(size, size, pixels);
        }

        private Sprite CreateDiamondSprite()
        {
            const int size = 32;
            var pixels = new Color32[size * size];
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
            float r = 12f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = (Mathf.Abs(x + 0.5f - c.x) + Mathf.Abs(y + 0.5f - c.y)) - r;
                    float a = Mathf.Clamp01(0.8f - d);
                    pixels[y * size + x] = a > 0.001f ? (Color32)new Color(1f, 1f, 1f, a) : new Color32(0, 0, 0, 0);
                }
            }
            return BakeSprite(size, size, pixels);
        }

        private Sprite CreateRightArrowSprite()
        {
            const int width = 72;
            const int height = 48;
            var pixels = new Color32[width * height];

            Vector2 tip = new Vector2(68f, 24f);
            Vector2 headTop = new Vector2(40f, 44f);
            Vector2 headBot = new Vector2(40f, 4f);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    // Thân mũi tên béo (x: 4..44, y: 15..33) + đầu mũi tên tam giác
                    float dShaft = Mathf.Max(Mathf.Abs(p.x - 24f) - 20f, Mathf.Abs(p.y - 24f) - 8.5f);
                    float dHead = TriangleDistance(p, tip, headTop, headBot);
                    float d = Mathf.Min(dShaft, dHead);
                    float a = Mathf.Clamp01(0.85f - d);
                    pixels[y * width + x] = a > 0.001f ? (Color32)new Color(1f, 1f, 1f, a) : new Color32(0, 0, 0, 0);
                }
            }
            return BakeSprite(width, height, pixels);
        }

        private Sprite CreateRadialGlowSprite()
        {
            const int size = 128;
            var pixels = new Color32[size * size];
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
            float maxR = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distNorm = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c) / maxR;
                    float falloff = Mathf.Clamp01(1f - distNorm);
                    float alpha = falloff * falloff * 0.85f;
                    pixels[y * size + x] = alpha > 0.001f ? (Color32)new Color(1f, 1f, 1f, alpha) : new Color32(0, 0, 0, 0);
                }
            }
            return BakeSprite(size, size, pixels);
        }

        private Sprite CreateGoldCoinSprite()
        {
            const int size = 64;
            var pixels = new Color32[size * size];
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
            float r = 28f;
            Color32 rim = new Color32(0x9E, 0x6F, 0x16, 255);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c) - r;
                    float alpha = Mathf.Clamp01(0.85f - dist);
                    if (alpha <= 0.001f)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float rimMix = Mathf.Clamp01(0.5f - (-3.5f - dist));
                    Color col = Color.Lerp(GoldCoinColor, rim, rimMix);
                    col.a *= alpha;
                    pixels[y * size + x] = col;
                }
            }
            return BakeSprite(size, size, pixels);
        }

        private Sprite BakeSprite(int width, int height, Color32[] pixels)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            tex.SetPixels32(pixels);
            tex.Apply(false, true);

            var sprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
            sprite.hideFlags = HideFlags.HideAndDontSave;

            _runtimeTextures.Add(tex);
            _runtimeSprites.Add(sprite);
            return sprite;
        }

        private void ReleaseProceduralSprites()
        {
            for (int i = 0; i < _runtimeSprites.Count; i++)
            {
                if (_runtimeSprites[i] != null)
                {
                    if (Application.isPlaying) Destroy(_runtimeSprites[i]);
                    else DestroyImmediate(_runtimeSprites[i]);
                }
            }
            _runtimeSprites.Clear();

            for (int i = 0; i < _runtimeTextures.Count; i++)
            {
                if (_runtimeTextures[i] != null)
                {
                    if (Application.isPlaying) Destroy(_runtimeTextures[i]);
                    else DestroyImmediate(_runtimeTextures[i]);
                }
            }
            _runtimeTextures.Clear();

            _swordSprite = null;
            _starSprite = null;
            _diamondSprite = null;
            _arrowSprite = null;
            _glowSprite = null;
            _coinSprite = null;
        }

        private static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(Vector2.Dot(ba, ba), 1e-5f));
            return (pa - ba * h).magnitude;
        }

        private static float TriangleDistance(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            Vector2 e0 = b - a, e1 = c - b, e2 = a - c;
            Vector2 v0 = p - a, v1 = p - b, v2 = p - c;

            Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Mathf.Max(Vector2.Dot(e0, e0), 1e-5f));
            Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Mathf.Max(Vector2.Dot(e1, e1), 1e-5f));
            Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Mathf.Max(Vector2.Dot(e2, e2), 1e-5f));

            float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
            Vector2 d = Vector2.Min(
                Vector2.Min(
                    new Vector2(Vector2.Dot(pq0, pq0), s * (v0.x * e0.y - v0.y * e0.x)),
                    new Vector2(Vector2.Dot(pq1, pq1), s * (v1.x * e1.y - v1.y * e1.x))),
                new Vector2(Vector2.Dot(pq2, pq2), s * (v2.x * e2.y - v2.y * e2.x)));

            return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
        }
    }
}
