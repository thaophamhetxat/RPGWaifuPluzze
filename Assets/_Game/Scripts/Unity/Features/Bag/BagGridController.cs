using System;
using System.Collections.Generic;
using System.Globalization;
using RPGWaifuPluzze.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RPGWaifuPluzze.Unity
{
    [Serializable]
    public struct EquipSlotBinding
    {
        public BagEquipSlot slot;
        public Button slotButton;
        public Image iconImage;
        public Image rarityFrameImage;
    }

    [Serializable]
    public class BagItemPlaceholderData
    {
        public string itemId;
        public string displayName;
        public string iconFileName;
        public Sprite iconSprite;
        public BagItemRarity rarity;
        public BagItemCategory category;
        public BagEquipSlot equipSlot;
        public bool equipped;
        public string equippedHeroId;
        /// <summary>
        /// Đánh dấu trang bị đang được mặc bởi bất kỳ anh hùng nào (đồng bộ từ entry.equipped trong save).
        /// Dùng để ẩn đồ đang mặc khỏi lưới túi đồ ở mọi tab và khi đổi chấm anh hùng.
        /// </summary>
        public bool equippedByAnyHero;
        public int plusLevel;
        // Số sao hiện tại của trang bị (map từ entry.stars sau migration).
        public int stars;
        public int quantity;
        public string statSummary;
        [TextArea(2, 4)] public string description;
    }

    /// <summary>
    /// Manages the 4 category tabs, 5-column ScrollView item grid, item detail popup,
    /// and equip/unequip synchronization (B16) — inventory bound to ItemConfig + save (D03).
    /// Real HeroData binding happens in Phase 3 (D04).
    /// Popup Upgrade/Use buttons and Quick Equip remain display-only in B16.
    /// </summary>
    public class BagGridController : MonoBehaviour
    {
        private const float CellSize = 176f;
        private const float CellSpacing = 18f;
        private const int Columns = 5;
        private const float EquippedBodyOffsetY = -30f;
        /// <summary>Sức chứa tối đa của túi đồ hiển thị ở footer (X/60 ô).</summary>
        public const int BagCapacity = 60;

        private static readonly Color32 ActiveTabTextColor = new Color32(0xDE, 0xBA, 0x6A, 255);
        private static readonly Color32 InactiveTabTextColor = new Color32(0xB8, 0xAF, 0x9E, 255);
        private static readonly Color32 IvoryColor = new Color32(0xF0, 0xE6, 0xD2, 255);
        private static readonly Color32 EquippedGoldColor = new Color32(0xE8, 0xBF, 0x5A, 255);
        private static readonly Color32 EquippedBorderColor = new Color32(0x3A, 0x26, 0x0A, 255);
        private static readonly Color32 QtyBgColor = new Color32(0x0E, 0x0D, 0x12, 232);

        private static readonly Color32 GradeCommonColor = new Color32(148, 156, 168, 255);
        private static readonly Color32 GradeUncommonColor = new Color32(52, 198, 88, 255);
        private static readonly Color32 GradeRareColor = new Color32(56, 138, 245, 255);
        private static readonly Color32 GradeEpicColor = new Color32(176, 78, 242, 255);
        private static readonly Color32 GradeLegendaryColor = new Color32(245, 166, 35, 255);
        private static readonly Color32 ActiveHeroDotColor = new Color32(0xDE, 0xBA, 0x6A, 255);
        private static readonly Color32 InactiveHeroDotColor = new Color32(100, 94, 112, 210);

        [Header("Tabs (Order: All, Equipment, Consumable, Material)")]
        [SerializeField] private Button[] tabButtons = new Button[4];
        [SerializeField] private Image[] tabBackgrounds = new Image[4];
        [SerializeField] private TextMeshProUGUI[] tabLabels = new TextMeshProUGUI[4];
        [SerializeField] private Sprite tabActiveSprite;
        [SerializeField] private Sprite tabInactiveSprite;

        [Header("ScrollView & Grid")]
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private RectTransform gridContent;
        [SerializeField] private TMP_Text footerCountText;

        [Header("Slot & Rarity Sprites")]
        [SerializeField] private Sprite slotNormalSprite;
        [SerializeField] private Sprite rarityCommonSprite;
        [SerializeField] private Sprite rarityUncommonSprite;
        [SerializeField] private Sprite rarityRareSprite;
        [SerializeField] private Sprite rarityEpicSprite;
        [SerializeField] private Sprite rarityLegendarySprite;
        [SerializeField] private TMP_FontAsset crimsonFont;

        [Header("Item Detail Popup (B15)")]
        [SerializeField] private GameObject popupRoot;
        [SerializeField] private Button popupDimButton;
        [SerializeField] private Button popupCloseButton;
        [SerializeField] private TextMeshProUGUI popupTitleText;
        [SerializeField] private TextMeshProUGUI popupGradeText;
        [SerializeField] private TextMeshProUGUI popupEquippedStatusText;
        [SerializeField] private RectTransform popupBodyGroup;
        [SerializeField] private Image popupBigIconImage;
        [SerializeField] private Image popupBigRarityFrameImage;
        [SerializeField] private GameObject popupBadgeEObject;
        [SerializeField] private Image popupBadgeEBackground;
        [SerializeField] private GameObject popupBadgeCountObject;
        [SerializeField] private Image popupBadgeCountBackground;
        [SerializeField] private TextMeshProUGUI popupBadgeCountText;
        [SerializeField] private TextMeshProUGUI popupStatLineText;
        [SerializeField] private TextMeshProUGUI popupSubLineText;
        [SerializeField] private TextMeshProUGUI popupDescriptionText;
        [SerializeField] private Button popupLeftButton;
        [SerializeField] private TextMeshProUGUI popupLeftButtonLabel;
        [SerializeField] private Button popupUpgradeButton;
        [SerializeField] private ItemUpgradePopupController upgradePopupController;

        [Header("Equipment Slots (B16 — 6 active slots; Belt & Amulet untouched)")]
        [SerializeField] private EquipSlotBinding[] equipSlotBindings = Array.Empty<EquipSlotBinding>();

        [Header("Stats Panel (B17)")]
        [SerializeField] private Button expandStatsButton;
        [SerializeField] private RectTransform expandStatsChevron;
        [SerializeField] private GameObject statsPanelRoot;
        [SerializeField] private GameObject[] hideWhenStatsExpanded = Array.Empty<GameObject>();

        [Header("Notice Popup (B17)")]
        [SerializeField] private Button infoButton;
        [SerializeField] private GameObject noticePopupRoot;
        [SerializeField] private Button noticeDimButton;
        [SerializeField] private Button noticeCloseButton;
        [SerializeField] private Button noticeUnderstandButton;
        [SerializeField] private TMP_Text noticeTitleText;
        [SerializeField] private TMP_Text noticeCustomMessageText;
        [SerializeField] private GameObject[] noticeDefaultRows = Array.Empty<GameObject>();

        [Header("Hero Zoom (B21)")]
        [SerializeField] private Button zoomButton;
        [SerializeField] private Camera bagCamera;
        [SerializeField] private Image stageDaisImage;
        [SerializeField] private Sprite stageNormalSprite;
        [SerializeField] private Sprite stageZoomSprite;
        [SerializeField] private GameObject zoomLowerBackdrop;
        [SerializeField] private Vector3 normalCameraPosition = new Vector3(0f, 0.35f, 8.03f);
        [SerializeField] private Vector3 normalCameraEulerAngles = new Vector3(12f, 180f, 0f);
        [SerializeField] private Vector3 zoomCameraPosition = new Vector3(-0.06f, 1.23f, 2.80f);
        [SerializeField] private Vector3 zoomCameraEulerAngles = new Vector3(9.5f, 180f, 0f);
        [SerializeField] private float cameraFieldOfView = 55f;

        [Header("Hero Switching (Prompt 70)")]
        [SerializeField] private Transform heroRoot;
        [SerializeField] private HeroPresentationEntry[] heroCatalog = Array.Empty<HeroPresentationEntry>();
        [SerializeField] private GameObject heroSwitchDotsRoot;
        [SerializeField] private Button[] heroDotButtons = Array.Empty<Button>();
        [SerializeField] private Image[] heroDotVisuals = Array.Empty<Image>();

        [Header("Hero Stats UI (Prompt 70)")]
        [SerializeField] private TMP_Text statHpText;
        [SerializeField] private TMP_Text statManaText;
        [SerializeField] private TMP_Text statAtkText;
        [SerializeField] private TMP_Text statDefText;
        [SerializeField] private TMP_Text statsCombatPowerText;
        [SerializeField] private TMP_Text[] statsPanelValueTexts = Array.Empty<TMP_Text>();

        [Header("Inventory Data (D03: ItemDatabase + Save)")]
        [SerializeField] private ItemDatabase itemDatabase;
        [SerializeField] private List<BagItemPlaceholderData> items = new List<BagItemPlaceholderData>();

        private BagItemCategory _currentCategory = BagItemCategory.All;
        private int _currentVisibleCount;
        private BagItemPlaceholderData _selectedItem;
        private bool _isStatsExpanded;
        private bool _isHeroZoomed;
        private float _savedScrollPosition = 1f;
        private Vector2 _savedContentPosition;

        private string _selectedHeroId = HeroIds.RebelClause;
        private int _selectedDotIndex;
        private GameObject _currentHeroModel;
        private GameObject _stageHeroModel;
        private ComputedHeroStats _currentHeroStats;
        private string _defaultNoticeTitle;

        private Texture2D _circleTex;
        private Sprite _circleSprite;
        private Texture2D _pillTex;
        private Sprite _pillSprite;
        private Texture2D _dotTex;
        private Sprite _dotSprite;

        public BagItemCategory CurrentCategory => _currentCategory;
        public int CurrentVisibleCount => _currentVisibleCount;
        public IReadOnlyList<BagItemPlaceholderData> Items => items;
        public bool IsPopupOpen => popupRoot != null && popupRoot.activeSelf;
        public bool IsStatsExpanded => _isStatsExpanded;
        public bool IsNoticePopupOpen => noticePopupRoot != null && noticePopupRoot.activeSelf;
        public bool IsHeroZoomed => _isHeroZoomed;
        public BagItemPlaceholderData SelectedItem => _selectedItem;
        public string SelectedHeroId => _selectedHeroId;
        public int SelectedDotIndex => _selectedDotIndex;
        public bool IsSelectedSlotEmpty => string.IsNullOrEmpty(_selectedHeroId);
        public GameObject CurrentHeroModel => _currentHeroModel;
        public ComputedHeroStats CurrentHeroStats => _currentHeroStats;
        public int VisibleHeroDotCount { get; private set; }
        /// <summary>Cơ sở dữ liệu vật phẩm đang gắn trên màn Túi đồ.</summary>
        public ItemDatabase ItemDatabase => itemDatabase;
        /// <summary>Nút Nâng cấp trong popup chi tiết item (Btn_UpgradeAction).</summary>
        public Button PopupUpgradeButton => popupUpgradeButton;
        /// <summary>Controller điều khiển popup nâng cấp item 2 tab.</summary>
        public ItemUpgradePopupController UpgradePopupController => upgradePopupController;
        /// <summary>Dòng chỉ số chính trong popup chi tiết item.</summary>
        public TextMeshProUGUI PopupStatLineText => popupStatLineText;
        /// <summary>Dòng phụ (Cường hóa +N / Số lượng) trong popup chi tiết item.</summary>
        public TextMeshProUGUI PopupSubLineText => popupSubLineText;
        /// <summary>Nhãn footer hiển thị số ô hiện tại trong lưới túi đồ (X/60 ô • Kéo để xem thêm).</summary>
        public TMP_Text FooterCountText => footerCountText;
        /// <summary>Container chứa các ô item trong ScrollView của lưới túi đồ.</summary>
        public RectTransform GridContent => gridContent;
        /// <summary>Nút hành động bên trái trong popup chi tiết item (Trang bị / Tháo / Dùng).</summary>
        public Button PopupLeftButton => popupLeftButton;
        /// <summary>Nút phóng to anh hùng trên sân khấu túi đồ (Btn_Zoom).</summary>
        public Button ZoomButton => zoomButton;

        public static List<BagItemPlaceholderData> BuildItemsFromSave(
            List<InventoryItemData> saveItems,
            ItemDatabase database,
            string heroId = HeroIds.RebelClause)
        {
            return BuildItemsFromSave(saveItems, database, heroId, out _);
        }

        /// <summary>
        /// Chuyển danh sách InventoryItemData từ save sang dữ liệu hiển thị cho màn Túi đồ.
        /// Tự động migrate số sao (entry.stars == 0 -> gán sao gốc theo độ hiếm) và báo cờ migrated để lưu lại save.
        /// </summary>
        public static List<BagItemPlaceholderData> BuildItemsFromSave(
            List<InventoryItemData> saveItems,
            ItemDatabase database,
            string heroId,
            out bool migrated)
        {
            migrated = false;
            var result = new List<BagItemPlaceholderData>();
            if (database == null || saveItems == null)
            {
                Debug.LogError("[Bag] Cannot build items: database or saveItems is null.");
                return result;
            }

            var seenIds = new HashSet<string>();
            for (int i = 0; i < saveItems.Count; i++)
            {
                InventoryItemData entry = saveItems[i];
                if (entry == null || string.IsNullOrEmpty(entry.itemId))
                {
                    Debug.LogError($"[Bag] Null or empty itemId in save at index {i}; skipping.");
                    continue;
                }

                if (!seenIds.Add(entry.itemId))
                {
                    Debug.LogWarning($"[Bag] Duplicate itemId '{entry.itemId}' in save; keeping first entry.");
                    continue;
                }

                ItemConfig config = database.GetItem(entry.itemId);
                if (config == null)
                {
                    Debug.LogError($"[Bag] ItemId '{entry.itemId}' not found in ItemDatabase; skipping.");
                    continue;
                }

                bool isEquipment = config.category == BagItemCategory.Equipment;
                int resolvedStars = entry.stars;
                string resolvedSummary = config.statSummary;
                if (isEquipment)
                {
                    int baseStars = ItemUpgradeCalculator.BaseStarsFromRarity((int)config.rarity);
                    // Migration 1 lần cho save cũ chưa có sao: gán sao gốc theo độ hiếm
                    if (entry.stars == 0)
                    {
                        entry.stars = baseStars;
                        migrated = true;
                    }

                    resolvedStars = ItemUpgradeCalculator.ResolveStars(entry.stars, baseStars);
                    resolvedSummary = ItemUpgradeCalculator.BuildUpgradedStatSummary(
                        config.ToGearStatBonus(),
                        resolvedStars,
                        baseStars,
                        entry.enhance,
                        config.statSummary);
                }

                bool isEquippedByAnyHero = isEquipment && entry.equipped;
                string resolvedEquippedHeroId = isEquippedByAnyHero
                    ? (string.IsNullOrEmpty(entry.equippedHeroId) ? HeroIds.RebelClause : entry.equippedHeroId)
                    : null;

                result.Add(new BagItemPlaceholderData
                {
                    itemId = entry.itemId,
                    displayName = config.displayName,
                    iconFileName = entry.itemId + ".png",
                    iconSprite = config.icon,
                    rarity = config.rarity,
                    category = config.category,
                    equipSlot = config.equipSlot,
                    equipped = isEquipment && HeroStatCalculator.IsEquippedByHero(entry, heroId),
                    equippedHeroId = resolvedEquippedHeroId,
                    equippedByAnyHero = isEquippedByAnyHero,
                    plusLevel = entry.enhance,
                    stars = resolvedStars,
                    quantity = isEquipment ? 0 : entry.count,
                    statSummary = resolvedSummary,
                    description = config.description
                });
            }

            return result;
        }

        public static void SetEquippedInSave(
            List<InventoryItemData> saveItems,
            ItemDatabase database,
            string itemId,
            bool equipped,
            string heroId = HeroIds.RebelClause)
        {
            if (saveItems == null || database == null || string.IsNullOrEmpty(itemId))
            {
                Debug.LogError("[Bag] SetEquippedInSave called with null saveItems, database, or empty itemId.");
                return;
            }

            if (string.IsNullOrEmpty(heroId))
            {
                heroId = HeroIds.RebelClause;
            }

            ItemConfig targetConfig = database.GetItem(itemId);
            if (targetConfig == null)
            {
                Debug.LogError($"[Bag] SetEquippedInSave: itemId '{itemId}' not found in ItemDatabase.");
                return;
            }

            if (targetConfig.category != BagItemCategory.Equipment)
            {
                Debug.LogWarning($"[Bag] SetEquippedInSave: item '{itemId}' is not Equipment; ignoring.");
                return;
            }

            if (equipped)
            {
                HeroStatCalculator.EquipItemForHero(
                    saveItems,
                    itemId,
                    heroId,
                    id =>
                    {
                        ItemConfig cfg = database.GetItem(id);
                        return cfg != null ? (int)cfg.equipSlot : 0;
                    },
                    id =>
                    {
                        ItemConfig cfg = database.GetItem(id);
                        return cfg != null && cfg.category == BagItemCategory.Equipment;
                    });
            }
            else
            {
                HeroStatCalculator.UnequipItemForHero(saveItems, itemId, heroId);
            }
        }

        private void RebuildItemsFromSave()
        {
            if (itemDatabase == null)
            {
                Debug.LogError("[Bag] ItemDatabase is not assigned on BagGridController.");
                return;
            }
            if (GameRoot.Instance == null || GameRoot.Instance.SaveData == null || GameRoot.Instance.SaveData.inventory == null)
            {
                Debug.LogError("[Bag] GameRoot save is not available.");
                return;
            }
            items = BuildItemsFromSave(GameRoot.Instance.SaveData.inventory.items, itemDatabase, _selectedHeroId ?? string.Empty, out bool migrated);
            if (migrated)
            {
                if (GameRoot.Instance.AutoSaveRunner != null)
                {
                    GameRoot.Instance.AutoSaveRunner.SaveNow();
                }
                else if (GameRoot.Instance.SaveService != null)
                {
                    GameRoot.Instance.SaveService.Save(GameRoot.Instance.SaveData);
                }
            }
        }

        public static BagEquipSlot ResolveDefaultEquipSlot(string iconFileName, BagItemCategory category)
        {
            if (category != BagItemCategory.Equipment)
            {
                return BagEquipSlot.None;
            }

            if (string.IsNullOrEmpty(iconFileName))
            {
                return BagEquipSlot.Weapon;
            }

            // Hỗ trợ nhận diện ô mặc định cho cả đồ cũ lẫn 2 bộ trang bị mới (Thắt lưng / Dây chuyền)
            string lower = iconFileName.ToLowerInvariant();
            if (lower.Contains("that_lung") || lower.Contains("belt")) return BagEquipSlot.Belt;
            if (lower.Contains("day_chuyen") || lower.Contains("amulet")) return BagEquipSlot.Amulet;
            if (lower.Contains("helmet") || lower.Contains("_mu")) return BagEquipSlot.Helm;
            if (lower.Contains("armor") || lower.Contains("_ao") || lower.Contains("_giap")) return BagEquipSlot.Chest;
            if (lower.Contains("gauntlet") || lower.Contains("gang_tay")) return BagEquipSlot.Gloves;
            if (lower.Contains("boots") || lower.Contains("_giay")) return BagEquipSlot.Boots;
            if (lower.Contains("ring") || lower.Contains("_nhan")) return BagEquipSlot.Ring;
            return BagEquipSlot.Weapon;
        }

        private void Awake()
        {
            if (heroRoot != null && heroRoot.childCount > 0)
            {
                _currentHeroModel = heroRoot.GetChild(0).gameObject;
                _stageHeroModel = _currentHeroModel;
            }
            // Bảo đảm save cũ mở trực tiếp màn Bag vẫn nhận đủ 26 vật phẩm mới của Prompt 80
            if (GameRoot.Instance != null && GameRoot.Instance.SaveData != null &&
                DefaultPlayerData.EnsurePrompt80ItemsSeeded(GameRoot.Instance.SaveData))
            {
                if (GameRoot.Instance.AutoSaveRunner != null) GameRoot.Instance.AutoSaveRunner.SaveNow();
                else if (GameRoot.Instance.SaveService != null) GameRoot.Instance.SaveService.Save(GameRoot.Instance.SaveData);
            }
            RebuildItemsFromSave();
            EnsureEquipSlotsAssigned();
            WireTabButtons();
            WirePopupButtons();
            WireStatsAndNoticeButtons();
            WireEquipSlotButtons();
            WireZoomButton();
            WireHeroDotButtons();
            CloseItemDetail();
            CloseNoticePopup();
            SetStatsExpanded(false);
            SetHeroZoomed(false);
        }

        private void Start()
        {
            SelectCategory(BagItemCategory.All);
            SelectBagHeroByDotIndex(0);
        }

        public void WireHeroDotButtons()
        {
            if (heroDotButtons == null) return;
            for (int i = 0; i < heroDotButtons.Length; i++)
            {
                Button btn = heroDotButtons[i];
                if (btn == null) continue;
                int capturedIdx = i;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => SelectBagHeroByDotIndex(capturedIdx));
            }
        }

        public void SelectBagHeroByDotIndex(int dotIndex)
        {
            int clamped = dotIndex == 1 ? 1 : 0;
            _selectedDotIndex = clamped;
            ApplySelectedHeroState(ResolveFormationHeroId(clamped));
        }

        public void SelectBagHero(string heroId)
        {
            if (string.IsNullOrEmpty(heroId))
            {
                _selectedDotIndex = 1;
                ApplySelectedHeroState(null);
                return;
            }

            string slot0 = ResolveFormationHeroId(0);
            if (string.Equals(heroId, slot0, StringComparison.Ordinal))
            {
                _selectedDotIndex = 0;
                ApplySelectedHeroState(slot0);
                return;
            }

            string slot1 = ResolveFormationHeroId(1);
            if (!string.IsNullOrEmpty(slot1) && string.Equals(heroId, slot1, StringComparison.Ordinal))
            {
                _selectedDotIndex = 1;
                ApplySelectedHeroState(slot1);
                return;
            }

            _selectedDotIndex = 0;
            ApplySelectedHeroState(slot0);
        }

        private void ApplySelectedHeroState(string heroId)
        {
            _selectedHeroId = string.IsNullOrEmpty(heroId) ? null : heroId;
            CloseItemDetail();

            if (string.IsNullOrEmpty(_selectedHeroId))
            {
                HideStageHeroModel();
            }
            else
            {
                ShowStageHeroModel(_selectedHeroId);
            }

            RebuildItemsFromSave();
            EnsureEquipSlotsAssigned();
            RefreshAllEquipSlotVisuals();
            RebuildGridPreservingScroll();
            RefreshHeroStatsUI();
            RefreshHeroDots();
        }

        private void HideStageHeroModel()
        {
            if (_currentHeroModel != null)
            {
                _stageHeroModel = _currentHeroModel;
            }
            _currentHeroModel = null;

            if (heroRoot == null) return;
            for (int i = 0; i < heroRoot.childCount; i++)
            {
                GameObject child = heroRoot.GetChild(i).gameObject;
                if (_stageHeroModel == null)
                {
                    _stageHeroModel = child;
                }
                child.SetActive(false);
            }
        }

        private void ShowStageHeroModel(string heroId)
        {
            HeroPresentationEntry entry = FindHeroCatalogEntry(heroId);
            if (heroRoot == null || entry == null || entry.costumes == null || entry.costumes.Length == 0)
            {
                return;
            }

            heroRoot.gameObject.SetActive(true);
            GameObject existing = _currentHeroModel != null
                ? _currentHeroModel
                : (_stageHeroModel != null
                    ? _stageHeroModel
                    : (heroRoot.childCount > 0 ? heroRoot.GetChild(0).gameObject : null));

            if (GameRoot.Instance != null && GameRoot.Instance.HeroFactory != null)
            {
                if (existing != null)
                {
                    existing.SetActive(true);
                }

                GameObject spawned = GameRoot.Instance.HeroFactory.CreateWorn(
                    heroId,
                    heroRoot,
                    existing,
                    entry.animatorController,
                    entry.facialPrefab,
                    entry.costumes);
                if (spawned != null)
                {
                    spawned.SetActive(true);
                    _currentHeroModel = spawned;
                    _stageHeroModel = spawned;
                }
            }
            else if (existing != null)
            {
                existing.SetActive(true);
                _currentHeroModel = existing;
                _stageHeroModel = existing;
            }

            heroRoot.localRotation = Quaternion.identity;
        }

        public void RefreshHeroDots()
        {
            EnsureBadgeSprites();

            int dotCount = heroDotButtons != null
                ? Mathf.Min(heroDotButtons.Length, HeroFormationService.MaxFormationSlots)
                : 0;
            VisibleHeroDotCount = dotCount;

            if (heroSwitchDotsRoot != null)
            {
                heroSwitchDotsRoot.SetActive(!_isHeroZoomed);
            }

            if (heroDotButtons != null)
            {
                for (int i = 0; i < heroDotButtons.Length; i++)
                {
                    Button btn = heroDotButtons[i];
                    if (btn == null) continue;

                    bool visible = i < HeroFormationService.MaxFormationSlots;
                    btn.gameObject.SetActive(visible);
                    if (!visible) continue;

                    RectTransform btnRt = btn.GetComponent<RectTransform>();
                    if (btnRt != null)
                    {
                        float posX = VisibleHeroDotCount == 1 ? 0f : (i == 0 ? -26f : 26f);
                        btnRt.anchoredPosition = new Vector2(posX, 0f);
                    }
                }
            }

            if (heroDotVisuals != null)
            {
                for (int i = 0; i < heroDotVisuals.Length; i++)
                {
                    Image dotImg = heroDotVisuals[i];
                    if (dotImg == null) continue;

                    bool isSelected = i == _selectedDotIndex;

                    if (_dotSprite != null)
                    {
                        dotImg.sprite = _dotSprite;
                        dotImg.type = Image.Type.Simple;
                    }
                    dotImg.color = isSelected ? ActiveHeroDotColor : InactiveHeroDotColor;

                    RectTransform dotRt = dotImg.rectTransform;
                    if (dotRt != null)
                    {
                        float size = isSelected ? 22f : 16f;
                        dotRt.sizeDelta = new Vector2(size, size);
                    }
                }
            }
        }

        public void RefreshHeroStatsUI()
        {
            if (string.IsNullOrEmpty(_selectedHeroId))
            {
                ClearHeroStatsUI();
                return;
            }

            HeroPresentationEntry entry = FindHeroCatalogEntry(_selectedHeroId);
            if (entry == null || entry.heroConfig == null)
            {
                ClearHeroStatsUI();
                return;
            }

            PlayerSaveData save = GameRoot.Instance != null ? GameRoot.Instance.SaveData : null;
            _currentHeroStats = HeroRuntimeStatsUtility.CalculateHeroStats(entry.heroConfig, save, itemDatabase);

            if (statHpText != null) statHpText.text = $"HP {_currentHeroStats.hp}";
            if (statManaText != null) statManaText.text = $"Mana {_currentHeroStats.mana}";
            if (statAtkText != null) statAtkText.text = $"Công {_currentHeroStats.attack}";
            if (statDefText != null) statDefText.text = $"Thủ {_currentHeroStats.defense}";
            if (statsCombatPowerText != null)
            {
                statsCombatPowerText.text = $"Lực chiến: {_currentHeroStats.power.ToString("N0", CultureInfo.InvariantCulture)}";
            }

            if (statsPanelValueTexts != null)
            {
                for (int i = 0; i < statsPanelValueTexts.Length; i++)
                {
                    if (statsPanelValueTexts[i] != null)
                    {
                        statsPanelValueTexts[i].text = HeroRuntimeStatsUtility.FormatStatRowValue(i, _currentHeroStats);
                    }
                }
            }
        }

        private void ClearHeroStatsUI()
        {
            _currentHeroStats = default;

            if (statHpText != null) statHpText.text = string.Empty;
            if (statManaText != null) statManaText.text = string.Empty;
            if (statAtkText != null) statAtkText.text = string.Empty;
            if (statDefText != null) statDefText.text = string.Empty;
            if (statsCombatPowerText != null) statsCombatPowerText.text = string.Empty;

            if (statsPanelValueTexts != null)
            {
                for (int i = 0; i < statsPanelValueTexts.Length; i++)
                {
                    if (statsPanelValueTexts[i] != null)
                    {
                        statsPanelValueTexts[i].text = string.Empty;
                    }
                }
            }
        }

        private string ResolveFormationHeroId(int slotIndex)
        {
            PlayerSaveData save = GameRoot.Instance != null ? GameRoot.Instance.SaveData : null;
            HeroesData heroes = save != null ? save.heroes : null;

            if (slotIndex == 0)
            {
                string slot0 = HeroFormationService.GetSlotHeroId(heroes, 0);
                if (!string.IsNullOrEmpty(slot0) && FindHeroCatalogEntry(slot0) != null)
                {
                    return slot0;
                }

                if (heroCatalog != null && heroCatalog.Length > 0 &&
                    heroCatalog[0] != null && heroCatalog[0].heroConfig != null)
                {
                    return heroCatalog[0].heroConfig.heroId;
                }

                return HeroIds.RebelClause;
            }

            if (slotIndex == 1)
            {
                string slot1 = HeroFormationService.GetSlotHeroId(heroes, 1);
                if (!string.IsNullOrEmpty(slot1) && FindHeroCatalogEntry(slot1) != null)
                {
                    return slot1;
                }
            }

            return null;
        }

        private HeroPresentationEntry FindHeroCatalogEntry(string heroId)
        {
            if (heroCatalog == null || string.IsNullOrEmpty(heroId)) return null;
            for (int i = 0; i < heroCatalog.Length; i++)
            {
                HeroPresentationEntry entry = heroCatalog[i];
                if (entry != null && entry.heroConfig != null &&
                    string.Equals(entry.heroConfig.heroId, heroId, StringComparison.Ordinal))
                {
                    return entry;
                }
            }
            return null;
        }

        private void LateUpdate()
        {
            if (IsPopupOpen)
            {
                AlignOverlayInFrontOfHero(popupRoot);
            }

            if (IsNoticePopupOpen)
            {
                AlignOverlayInFrontOfHero(noticePopupRoot);
            }
        }

        private void EnsureEquipSlotsAssigned()
        {
            if (items == null) return;
            for (int i = 0; i < items.Count; i++)
            {
                BagItemPlaceholderData item = items[i];
                if (item == null) continue;
                if (item.category != BagItemCategory.Equipment)
                {
                    item.equipSlot = BagEquipSlot.None;
                    item.equipped = false;
                    item.equippedHeroId = null;
                    item.equippedByAnyHero = false;
                }
                else if (item.equipSlot == BagEquipSlot.None)
                {
                    item.equipSlot = ResolveDefaultEquipSlot(item.iconFileName, item.category);
                }
            }
        }

        private void OnDestroy()
        {
            ReleaseBadgeSprites();
        }

        private void WireTabButtons()
        {
            if (tabButtons == null) return;
            for (int i = 0; i < tabButtons.Length && i < 4; i++)
            {
                Button btn = tabButtons[i];
                if (btn == null) continue;
                BagItemCategory cat = (BagItemCategory)i;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => SelectCategory(cat));
            }
        }

        private void WirePopupButtons()
        {
            if (popupDimButton != null)
            {
                popupDimButton.onClick.RemoveAllListeners();
                popupDimButton.onClick.AddListener(CloseItemDetail);
            }

            if (popupCloseButton != null)
            {
                popupCloseButton.onClick.RemoveAllListeners();
                popupCloseButton.onClick.AddListener(CloseItemDetail);
            }

            if (popupLeftButton != null)
            {
                popupLeftButton.onClick.RemoveAllListeners();
                popupLeftButton.onClick.AddListener(OnPopupLeftButtonClicked);
            }

            if (popupUpgradeButton != null)
            {
                popupUpgradeButton.onClick.RemoveAllListeners();
                popupUpgradeButton.onClick.AddListener(OnPopupUpgradeButtonClicked);
            }
        }

        private void WireStatsAndNoticeButtons()
        {
            if (expandStatsButton != null)
            {
                expandStatsButton.onClick.RemoveAllListeners();
                expandStatsButton.onClick.AddListener(ToggleStatsPanel);
            }

            if (infoButton != null)
            {
                infoButton.onClick.RemoveAllListeners();
                infoButton.onClick.AddListener(OpenNoticePopup);
            }

            if (noticeDimButton != null)
            {
                noticeDimButton.onClick.RemoveAllListeners();
                noticeDimButton.onClick.AddListener(CloseNoticePopup);
            }

            if (noticeCloseButton != null)
            {
                noticeCloseButton.onClick.RemoveAllListeners();
                noticeCloseButton.onClick.AddListener(CloseNoticePopup);
            }

            if (noticeUnderstandButton != null)
            {
                noticeUnderstandButton.onClick.RemoveAllListeners();
                noticeUnderstandButton.onClick.AddListener(CloseNoticePopup);
            }
        }

        private void WireEquipSlotButtons()
        {
            if (equipSlotBindings == null) return;
            for (int i = 0; i < equipSlotBindings.Length; i++)
            {
                Button btn = equipSlotBindings[i].slotButton;
                BagEquipSlot slot = equipSlotBindings[i].slot;
                if (btn == null || slot == BagEquipSlot.None) continue;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => OnEquipSlotClicked(slot));
            }
        }

        private void WireZoomButton()
        {
            if (zoomButton != null)
            {
                zoomButton.onClick.RemoveAllListeners();
                zoomButton.onClick.AddListener(ToggleHeroZoom);
            }
        }

        public void ToggleHeroZoom()
        {
            SetHeroZoomed(!_isHeroZoomed);
        }

        public void SetHeroZoomed(bool zoomed)
        {
            _isHeroZoomed = zoomed;

            if (stageDaisImage != null)
            {
                Sprite targetSprite = zoomed ? stageZoomSprite : stageNormalSprite;
                if (targetSprite != null)
                {
                    stageDaisImage.sprite = targetSprite;
                }
            }

            if (bagCamera != null)
            {
                bagCamera.transform.position = zoomed ? zoomCameraPosition : normalCameraPosition;
                bagCamera.transform.eulerAngles = zoomed ? zoomCameraEulerAngles : normalCameraEulerAngles;
                bagCamera.fieldOfView = cameraFieldOfView;
            }

            if (heroSwitchDotsRoot != null)
            {
                heroSwitchDotsRoot.SetActive(!zoomed);
            }

            if (zoomLowerBackdrop != null)
            {
                zoomLowerBackdrop.SetActive(zoomed);
            }
        }

        public void OnEquipSlotClicked(BagEquipSlot slot)
        {
            if (slot == BagEquipSlot.None) return;
            BagItemPlaceholderData equippedItem = FindEquippedItemForSlot(slot);
            if (equippedItem == null)
            {
                return;
            }

            OpenItemDetail(equippedItem);
        }

        public void ToggleStatsPanel()
        {
            SetStatsExpanded(!_isStatsExpanded);
        }

        public void SetStatsExpanded(bool expanded)
        {
            if (expanded && !_isStatsExpanded)
            {
                if (scrollRect != null)
                {
                    _savedScrollPosition = scrollRect.verticalNormalizedPosition;
                }
                if (gridContent != null)
                {
                    _savedContentPosition = gridContent.anchoredPosition;
                }
            }

            _isStatsExpanded = expanded;

            if (statsPanelRoot != null)
            {
                statsPanelRoot.SetActive(expanded);
            }

            if (hideWhenStatsExpanded != null)
            {
                for (int i = 0; i < hideWhenStatsExpanded.Length; i++)
                {
                    if (hideWhenStatsExpanded[i] != null)
                    {
                        hideWhenStatsExpanded[i].SetActive(!expanded);
                    }
                }
            }

            if (expandStatsChevron != null)
            {
                expandStatsChevron.localEulerAngles = new Vector3(0f, 0f, expanded ? 180f : 0f);
            }

            if (!expanded && scrollRect != null)
            {
                Canvas.ForceUpdateCanvases();
                if (gridContent != null)
                {
                    gridContent.anchoredPosition = _savedContentPosition;
                }
                scrollRect.verticalNormalizedPosition = _savedScrollPosition;
            }
        }

        public void OpenNoticePopup()
        {
            if (noticePopupRoot == null) return;
            CacheDefaultNoticeTitle();
            if (noticeTitleText != null && !string.IsNullOrEmpty(_defaultNoticeTitle))
            {
                noticeTitleText.text = _defaultNoticeTitle;
            }
            if (noticeCustomMessageText != null)
            {
                noticeCustomMessageText.gameObject.SetActive(false);
            }
            if (noticeDefaultRows != null)
            {
                for (int i = 0; i < noticeDefaultRows.Length; i++)
                {
                    if (noticeDefaultRows[i] != null)
                    {
                        noticeDefaultRows[i].SetActive(true);
                    }
                }
            }

            noticePopupRoot.SetActive(true);
            Canvas.ForceUpdateCanvases();
            AlignOverlayInFrontOfHero(noticePopupRoot);
        }

        /// <summary>
        /// Mở NoticePopup sẵn có với tiêu đề và nội dung thông báo đơn (dùng cho thông báo nâng cấp thất bại).
        /// </summary>
        public void OpenNoticeMessage(string title, string message)
        {
            if (noticePopupRoot == null) return;
            CacheDefaultNoticeTitle();
            if (noticeTitleText != null && !string.IsNullOrEmpty(title))
            {
                noticeTitleText.text = title;
            }
            if (noticeDefaultRows != null)
            {
                for (int i = 0; i < noticeDefaultRows.Length; i++)
                {
                    if (noticeDefaultRows[i] != null)
                    {
                        noticeDefaultRows[i].SetActive(false);
                    }
                }
            }
            if (noticeCustomMessageText != null)
            {
                noticeCustomMessageText.text = message ?? string.Empty;
                noticeCustomMessageText.gameObject.SetActive(true);
            }

            noticePopupRoot.transform.SetAsLastSibling();
            noticePopupRoot.SetActive(true);
            Canvas.ForceUpdateCanvases();
            AlignOverlayInFrontOfHero(noticePopupRoot);
        }

        private void CacheDefaultNoticeTitle()
        {
            if (string.IsNullOrEmpty(_defaultNoticeTitle) && noticeTitleText != null)
            {
                _defaultNoticeTitle = noticeTitleText.text;
            }
        }

        public void CloseNoticePopup()
        {
            if (noticePopupRoot != null)
            {
                noticePopupRoot.SetActive(false);
            }
        }

        public void OpenItemDetail(BagItemPlaceholderData item)
        {
            if (item == null || popupRoot == null) return;

            EnsureBadgeSprites();
            _selectedItem = item;
            RefreshPopupContent(item);
            popupRoot.SetActive(true);
            Canvas.ForceUpdateCanvases();
            AlignOverlayInFrontOfHero(popupRoot);
        }

        private void RefreshPopupContent(BagItemPlaceholderData item)
        {
            if (item == null) return;

            if (popupTitleText != null)
            {
                popupTitleText.text = item.displayName;
            }

            if (popupGradeText != null)
            {
                GetGradeLabelAndColor(item.rarity, out string gradeLabel, out Color32 gradeColor);
                popupGradeText.text = gradeLabel;
                popupGradeText.color = gradeColor;
            }

            if (popupEquippedStatusText != null)
            {
                popupEquippedStatusText.gameObject.SetActive(item.equipped);
            }

            if (popupBodyGroup != null)
            {
                popupBodyGroup.anchoredPosition = new Vector2(0f, item.equipped ? EquippedBodyOffsetY : 0f);
            }

            if (popupBigIconImage != null)
            {
                popupBigIconImage.sprite = item.iconSprite;
                popupBigIconImage.enabled = item.iconSprite != null;
            }

            if (popupBigRarityFrameImage != null)
            {
                popupBigRarityFrameImage.sprite = GetRaritySprite(item.rarity);
                popupBigRarityFrameImage.type = Image.Type.Sliced;
            }

            if (popupBadgeEObject != null)
            {
                popupBadgeEObject.SetActive(item.equipped);
                if (item.equipped && popupBadgeEBackground != null)
                {
                    popupBadgeEBackground.sprite = _circleSprite;
                }
            }

            string numText = GetNumericBadgeText(item);
            bool hasCount = !string.IsNullOrEmpty(numText);
            if (popupBadgeCountObject != null)
            {
                popupBadgeCountObject.SetActive(hasCount);
                if (hasCount)
                {
                    if (popupBadgeCountBackground != null)
                    {
                        popupBadgeCountBackground.sprite = _pillSprite;
                        popupBadgeCountBackground.type = Image.Type.Sliced;
                    }

                    if (popupBadgeCountText != null)
                    {
                        popupBadgeCountText.text = numText;
                    }

                    var badgeRt = popupBadgeCountObject.transform as RectTransform;
                    if (badgeRt != null)
                    {
                        float badgeW = numText.Length >= 4 ? 88f : (numText.Length == 3 ? 72f : 56f);
                        badgeRt.sizeDelta = new Vector2(badgeW, 40f);
                    }
                }
            }

            if (popupStatLineText != null)
            {
                popupStatLineText.text = GetStatSummary(item);
            }

            if (popupSubLineText != null)
            {
                if (item.plusLevel > 0)
                {
                    popupSubLineText.text = $"Cường hóa +{item.plusLevel}";
                    popupSubLineText.gameObject.SetActive(true);
                }
                else if (item.quantity > 0)
                {
                    popupSubLineText.text = $"Số lượng ×{item.quantity}";
                    popupSubLineText.gameObject.SetActive(true);
                }
                else
                {
                    popupSubLineText.text = string.Empty;
                    popupSubLineText.gameObject.SetActive(false);
                }
            }

            if (popupDescriptionText != null)
            {
                popupDescriptionText.text = GetDescription(item);
            }

            if (popupLeftButton != null)
            {
                popupLeftButton.interactable = (item.equipSlot == BagEquipSlot.None) || !string.IsNullOrEmpty(_selectedHeroId);
            }

            if (popupLeftButtonLabel != null)
            {
                if (item.equipSlot == BagEquipSlot.None)
                {
                    popupLeftButtonLabel.text = "Dùng";
                }
                else
                {
                    popupLeftButtonLabel.text = item.equipped ? "Tháo" : "Trang bị";
                }
            }

            // Chỉ hiện nút Nâng cấp với Trang bị; ẩn với Tiêu hao / Nguyên liệu
            if (popupUpgradeButton != null)
            {
                popupUpgradeButton.gameObject.SetActive(item.category == BagItemCategory.Equipment);
            }
        }

        private void OnPopupUpgradeButtonClicked()
        {
            if (_selectedItem == null || _selectedItem.category != BagItemCategory.Equipment)
            {
                return;
            }

            if (upgradePopupController != null)
            {
                upgradePopupController.Open(_selectedItem);
            }
        }

        /// <summary>
        /// Callback từ ItemUpgradePopupController sau mỗi lần nâng cấp (thành công hoặc thất bại):
        /// đồng bộ lại danh sách vật phẩm từ save, lưới túi, popup chi tiết và lực chiến hero.
        /// </summary>
        public void OnItemUpgraded(string upgradedItemId, bool statsChanged)
        {
            string selectedId = !string.IsNullOrEmpty(upgradedItemId)
                ? upgradedItemId
                : (_selectedItem != null ? _selectedItem.itemId : null);

            RebuildItemsFromSave();
            EnsureEquipSlotsAssigned();
            RebuildGridPreservingScroll();

            if (!string.IsNullOrEmpty(selectedId))
            {
                BagItemPlaceholderData refreshedItem = null;
                for (int i = 0; i < items.Count; i++)
                {
                    if (items[i] != null && string.Equals(items[i].itemId, selectedId, StringComparison.Ordinal))
                    {
                        refreshedItem = items[i];
                        break;
                    }
                }

                if (refreshedItem != null)
                {
                    _selectedItem = refreshedItem;
                    if (IsPopupOpen)
                    {
                        RefreshPopupContent(refreshedItem);
                    }
                }
            }

            if (statsChanged)
            {
                RefreshAllEquipSlotVisuals();
                RefreshHeroStatsUI();
            }
        }

        private void OnPopupLeftButtonClicked()
        {
            if (_selectedItem == null || _selectedItem.equipSlot == BagEquipSlot.None)
            {
                // Materials & consumables show "Dùng" (display-only in B16)
                return;
            }

            if (string.IsNullOrEmpty(_selectedHeroId))
            {
                return;
            }

            if (_selectedItem.equipped)
            {
                UnequipItem(_selectedItem);
            }
            else
            {
                EquipItem(_selectedItem);
            }
        }

        public void EquipItem(BagItemPlaceholderData item)
        {
            if (item == null || item.equipSlot == BagEquipSlot.None || string.IsNullOrEmpty(_selectedHeroId)) return;

            // 1. Unequip any other item currently occupying the same equipment slot for this hero
            for (int i = 0; i < items.Count; i++)
            {
                BagItemPlaceholderData other = items[i];
                if (other != null && other != item && other.equipSlot == item.equipSlot && other.equipped)
                {
                    other.equipped = false;
                    other.equippedHeroId = null;
                    other.equippedByAnyHero = false;
                }
            }

            // 2. Mark new item equipped for the active Bag hero (auto-transfers if worn by another hero)
            item.equipped = true;
            item.equippedHeroId = _selectedHeroId;
            item.equippedByAnyHero = true;

            if (GameRoot.Instance != null && GameRoot.Instance.SaveData != null && GameRoot.Instance.SaveData.inventory != null)
            {
                SetEquippedInSave(GameRoot.Instance.SaveData.inventory.items, itemDatabase, item.itemId, true, _selectedHeroId);
            }
            if (GameRoot.Instance != null && GameRoot.Instance.AutoSaveRunner != null)
            {
                GameRoot.Instance.AutoSaveRunner.SaveNow();
            }
            else if (GameRoot.Instance != null && GameRoot.Instance.SaveService != null && GameRoot.Instance.SaveData != null)
            {
                GameRoot.Instance.SaveService.Save(GameRoot.Instance.SaveData);
            }

            // 3. Sync target equipment slot visual, grid E badges, and live hero stats/power
            RefreshEquipSlotVisual(item.equipSlot);
            RebuildGridPreservingScroll();
            RefreshHeroStatsUI();

            // 4. Keep popup open and update in-place to equipped layout
            if (_selectedItem == item && IsPopupOpen)
            {
                RefreshPopupContent(item);
            }
        }

        public void UnequipItem(BagItemPlaceholderData item)
        {
            if (item == null || item.equipSlot == BagEquipSlot.None || !item.equipped || string.IsNullOrEmpty(_selectedHeroId)) return;

            // 1. Mark item unequipped for the active Bag hero
            item.equipped = false;
            item.equippedHeroId = null;
            item.equippedByAnyHero = false;

            if (GameRoot.Instance != null && GameRoot.Instance.SaveData != null && GameRoot.Instance.SaveData.inventory != null)
            {
                SetEquippedInSave(GameRoot.Instance.SaveData.inventory.items, itemDatabase, item.itemId, false, _selectedHeroId);
            }
            if (GameRoot.Instance != null && GameRoot.Instance.AutoSaveRunner != null)
            {
                GameRoot.Instance.AutoSaveRunner.SaveNow();
            }
            else if (GameRoot.Instance != null && GameRoot.Instance.SaveService != null && GameRoot.Instance.SaveData != null)
            {
                GameRoot.Instance.SaveService.Save(GameRoot.Instance.SaveData);
            }

            // 2. Empty target equipment slot, remove grid E badge, and refresh live hero stats/power
            RefreshEquipSlotVisual(item.equipSlot);
            RebuildGridPreservingScroll();
            RefreshHeroStatsUI();

            // 3. Keep popup open and update in-place to unequipped layout
            if (_selectedItem == item && IsPopupOpen)
            {
                RefreshPopupContent(item);
            }
        }

        public void RefreshAllEquipSlotVisuals()
        {
            if (equipSlotBindings == null) return;
            for (int i = 0; i < equipSlotBindings.Length; i++)
            {
                RefreshEquipSlotVisual(equipSlotBindings[i].slot);
            }
        }

        private void RefreshEquipSlotVisual(BagEquipSlot slot)
        {
            if (slot == BagEquipSlot.None || equipSlotBindings == null) return;

            BagItemPlaceholderData equippedItem = FindEquippedItemForSlot(slot);

            for (int i = 0; i < equipSlotBindings.Length; i++)
            {
                if (equipSlotBindings[i].slot != slot) continue;

                Image iconImg = equipSlotBindings[i].iconImage;
                Image rarityImg = equipSlotBindings[i].rarityFrameImage;

                if (equippedItem != null)
                {
                    if (iconImg != null)
                    {
                        iconImg.sprite = equippedItem.iconSprite;
                        iconImg.enabled = equippedItem.iconSprite != null;
                    }
                    if (rarityImg != null)
                    {
                        rarityImg.sprite = GetRaritySprite(equippedItem.rarity);
                        rarityImg.type = Image.Type.Sliced;
                        rarityImg.enabled = rarityImg.sprite != null;
                    }
                }
                else
                {
                    // Empty slot: only slot_normal.png background remains visible
                    if (iconImg != null)
                    {
                        iconImg.sprite = null;
                        iconImg.enabled = false;
                    }
                    if (rarityImg != null)
                    {
                        rarityImg.sprite = null;
                        rarityImg.enabled = false;
                    }
                }
            }
        }

        public BagItemPlaceholderData FindEquippedItemForSlot(BagEquipSlot slot)
        {
            if (slot == BagEquipSlot.None || items == null || string.IsNullOrEmpty(_selectedHeroId)) return null;
            for (int i = 0; i < items.Count; i++)
            {
                BagItemPlaceholderData item = items[i];
                if (item != null && item.equipSlot == slot && item.equipped)
                {
                    return item;
                }
            }
            return null;
        }

        private void RebuildGridPreservingScroll()
        {
            float savedScroll = scrollRect != null ? scrollRect.verticalNormalizedPosition : 1f;
            RebuildGrid();
            if (scrollRect != null)
            {
                scrollRect.verticalNormalizedPosition = _currentVisibleCount > 0 ? savedScroll : 1f;
            }
        }

        private void AlignOverlayInFrontOfHero(GameObject overlayRoot)
        {
            if (overlayRoot == null) return;
            var rt = overlayRoot.transform as RectTransform;
            if (rt == null) return;

            Canvas parentCanvas = overlayRoot.GetComponentInParent<Canvas>();
            Canvas rootCanvas = parentCanvas != null ? parentCanvas.rootCanvas : null;
            if (rootCanvas == null || rootCanvas.renderMode != RenderMode.ScreenSpaceCamera || rootCanvas.worldCamera == null)
            {
                return;
            }

            Camera cam = rootCanvas.worldCamera;
            float planeDist = rootCanvas.planeDistance;
            if (planeDist <= 2.0f) return;

            float targetDist = Mathf.Max(cam.nearClipPlane + 0.5f, 1.5f);
            if (targetDist >= planeDist) return;

            float ratio = targetDist / planeDist;
            rt.position = cam.transform.position + cam.transform.forward * targetDist;
            rt.localScale = new Vector3(ratio, ratio, ratio);
        }

        public void CloseItemDetail()
        {
            _selectedItem = null;
            if (popupRoot != null)
            {
                popupRoot.SetActive(false);
            }
        }

        public static void GetGradeLabelAndColor(BagItemRarity rarity, out string label, out Color32 color)
        {
            switch (rarity)
            {
                case BagItemRarity.Common:
                    label = "Hạ - Pháp khí";
                    color = GradeCommonColor;
                    break;
                case BagItemRarity.Uncommon:
                    label = "Trung - Pháp khí";
                    color = GradeUncommonColor;
                    break;
                case BagItemRarity.Rare:
                    label = "Thượng - Bảo khí";
                    color = GradeRareColor;
                    break;
                case BagItemRarity.Epic:
                    label = "Cực - Linh khí";
                    color = GradeEpicColor;
                    break;
                case BagItemRarity.Legendary:
                    label = "Cực - Đạo khí";
                    color = GradeLegendaryColor;
                    break;
                default:
                    label = "Hạ - Pháp khí";
                    color = GradeCommonColor;
                    break;
            }
        }

        private static string GetNumericBadgeText(BagItemPlaceholderData item)
        {
            if (item.plusLevel > 0) return $"+{item.plusLevel}";
            if (item.quantity > 0) return $"×{item.quantity}";
            return null;
        }

        private static string GetStatSummary(BagItemPlaceholderData item)
        {
            if (!string.IsNullOrEmpty(item.statSummary)) return item.statSummary;
            if (item.category == BagItemCategory.Material) return "Nguyên liệu đột phá";
            if (item.category == BagItemCategory.Consumable) return "Hồi phục";
            return item.equipped ? "Thủ +10" : "ATK +10%";
        }

        private static string GetDescription(BagItemPlaceholderData item)
        {
            if (!string.IsNullOrEmpty(item.description)) return item.description;
            return "Vật phẩm trưng bày giai đoạn thử nghiệm.\nChi tiết chỉ số thật sẽ được cập nhật\ntrong giai đoạn tiếp theo.";
        }

        public void SelectCategory(BagItemCategory category)
        {
            _currentCategory = category;
            UpdateTabVisuals();
            RebuildGrid();

            if (scrollRect != null)
            {
                scrollRect.StopMovement();
                scrollRect.verticalNormalizedPosition = 1f;
            }
        }

        /// <summary>
        /// Kiểm tra vật phẩm có đang được mặc bởi bất kỳ anh hùng nào hay không (theo trạng thái save).
        /// Quy tắc validation: vật phẩm null hoặc không phải Trang bị luôn trả về false.
        /// </summary>
        public static bool IsEquippedByAnyHero(BagItemPlaceholderData item)
        {
            if (item == null || item.category != BagItemCategory.Equipment)
            {
                return false;
            }

            return item.equippedByAnyHero || item.equipped || !string.IsNullOrEmpty(item.equippedHeroId);
        }

        /// <summary>
        /// Định dạng chuỗi footer đếm số ô đang hiển thị trên lưới túi đồ (không tính đồ đang mặc).
        /// Quy tắc validation: số âm được kẹp về 0; sức chứa túi giữ nguyên 60 và hậu tố kéo xem thêm không đổi.
        /// </summary>
        public static string FormatFooterCountText(int visibleCount)
        {
            int clampedCount = Mathf.Max(0, visibleCount);
            return $"{clampedCount}/{BagCapacity} ô • Kéo để xem thêm";
        }

        /// <summary>
        /// Cập nhật nhãn footer túi đồ đồng bộ với số ô hiện tại trên lưới sau mỗi lần RebuildGrid.
        /// </summary>
        private void UpdateFooterCountText()
        {
            if (footerCountText == null && transform.root != null)
            {
                Transform found = FindDescendantByName(transform.root, "FooterCountText");
                if (found != null)
                {
                    footerCountText = found.GetComponent<TMP_Text>();
                }
            }

            if (footerCountText != null)
            {
                footerCountText.text = FormatFooterCountText(_currentVisibleCount);
            }
        }

        /// <summary>
        /// Tìm đệ quy Transform con theo tên (kể cả đang ẩn) làm phương án dự phòng khi chưa gán serialized reference.
        /// </summary>
        private static Transform FindDescendantByName(Transform parent, string targetName)
        {
            if (parent == null || string.IsNullOrEmpty(targetName)) return null;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (string.Equals(child.name, targetName, StringComparison.Ordinal))
                {
                    return child;
                }

                Transform nested = FindDescendantByName(child, targetName);
                if (nested != null)
                {
                    return nested;
                }
            }

            return null;
        }

        public void RebuildGrid()
        {
            if (gridContent == null) return;
            EnsureBadgeSprites();

            for (int i = gridContent.childCount - 1; i >= 0; i--)
            {
                Transform child = gridContent.GetChild(i);
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }

            int count = 0;
            for (int i = 0; i < items.Count; i++)
            {
                BagItemPlaceholderData item = items[i];
                if (item == null) continue;
                // Quy tắc lọc lưới túi đồ: ẩn mọi trang bị đang được mặc bởi bất kỳ anh hùng nào trên tất cả các tab.
                if (IsEquippedByAnyHero(item))
                {
                    continue;
                }
                if (_currentCategory != BagItemCategory.All && item.category != _currentCategory)
                {
                    continue;
                }

                CreateCell(item, count);
                count++;
            }

            _currentVisibleCount = count;
            UpdateFooterCountText();

            int rows = count > 0 ? (count + Columns - 1) / Columns : 0;
            float contentHeight = rows > 0 ? rows * CellSize + (rows - 1) * CellSpacing : 0f;
            float contentWidth = Columns * CellSize + (Columns - 1) * CellSpacing;
            gridContent.sizeDelta = new Vector2(contentWidth, contentHeight);
        }

        private void UpdateTabVisuals()
        {
            int activeIdx = (int)_currentCategory;
            for (int i = 0; i < 4; i++)
            {
                bool isActive = i == activeIdx;
                if (tabBackgrounds != null && i < tabBackgrounds.Length && tabBackgrounds[i] != null)
                {
                    tabBackgrounds[i].sprite = isActive ? tabActiveSprite : tabInactiveSprite;
                    tabBackgrounds[i].type = Image.Type.Sliced;
                    tabBackgrounds[i].color = Color.white;
                }

                if (tabLabels != null && i < tabLabels.Length && tabLabels[i] != null)
                {
                    tabLabels[i].color = isActive ? ActiveTabTextColor : InactiveTabTextColor;
                }
            }
        }

        private void CreateCell(BagItemPlaceholderData item, int index)
        {
            var cellGo = new GameObject($"ItemCell_{index:00}_{item.iconFileName}", typeof(RectTransform));
            cellGo.layer = 5;
            cellGo.transform.SetParent(gridContent, false);

            var cellRt = cellGo.GetComponent<RectTransform>();
            cellRt.sizeDelta = new Vector2(CellSize, CellSize);

            // 1. Slot background (slot_normal) + click Button (B15)
            var bgImg = cellGo.AddComponent<Image>();
            bgImg.sprite = slotNormalSprite;
            bgImg.type = Image.Type.Sliced;
            bgImg.raycastTarget = true;

            var cellBtn = cellGo.AddComponent<Button>();
            cellBtn.targetGraphic = bgImg;
            cellBtn.transition = Selectable.Transition.ColorTint;
            var colors = cellBtn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.05f;
            cellBtn.colors = colors;
            BagItemPlaceholderData capturedItem = item;
            cellBtn.onClick.AddListener(() => OpenItemDetail(capturedItem));

            // 2. Item icon (14% padding each side)
            var iconGo = new GameObject("Icon", typeof(RectTransform));
            iconGo.layer = 5;
            iconGo.transform.SetParent(cellGo.transform, false);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.14f, 0.14f);
            iconRt.anchorMax = new Vector2(0.86f, 0.86f);
            iconRt.offsetMin = Vector2.zero;
            iconRt.offsetMax = Vector2.zero;
            var iconImg = iconGo.AddComponent<Image>();
            iconImg.sprite = item.iconSprite;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            // 3. Rarity border frame
            var rarityGo = new GameObject("RarityFrame", typeof(RectTransform));
            rarityGo.layer = 5;
            rarityGo.transform.SetParent(cellGo.transform, false);
            var rarityRt = rarityGo.GetComponent<RectTransform>();
            rarityRt.anchorMin = Vector2.zero;
            rarityRt.anchorMax = Vector2.one;
            rarityRt.offsetMin = Vector2.zero;
            rarityRt.offsetMax = Vector2.zero;
            var rarityImg = rarityGo.AddComponent<Image>();
            rarityImg.sprite = GetRaritySprite(item.rarity);
            rarityImg.type = Image.Type.Sliced;
            rarityImg.raycastTarget = false;

            // 4. Numeric badge (+N or ×N) at bottom-right (Badge_E đã bỏ vì lưới chỉ hiện đồ chưa mặc)
            string numText = null;
            if (item.plusLevel > 0)
            {
                numText = $"+{item.plusLevel}";
            }
            else if (item.quantity > 0)
            {
                numText = $"×{item.quantity}";
            }

            if (!string.IsNullOrEmpty(numText))
            {
                var badgeGo = new GameObject("Badge_Count", typeof(RectTransform));
                badgeGo.layer = 5;
                badgeGo.transform.SetParent(cellGo.transform, false);
                var badgeRt = badgeGo.GetComponent<RectTransform>();
                badgeRt.anchorMin = new Vector2(1f, 0f);
                badgeRt.anchorMax = new Vector2(1f, 0f);
                badgeRt.pivot = new Vector2(1f, 0f);
                badgeRt.anchoredPosition = new Vector2(-6f, 6f);

                float badgeW = numText.Length >= 4 ? 76f : (numText.Length == 3 ? 62f : 48f);
                badgeRt.sizeDelta = new Vector2(badgeW, 34f);

                var badgeBg = badgeGo.AddComponent<Image>();
                badgeBg.sprite = _pillSprite;
                badgeBg.type = Image.Type.Sliced;
                badgeBg.color = Color.white;
                badgeBg.raycastTarget = false;

                var txtGo = new GameObject("Text", typeof(RectTransform));
                txtGo.layer = 5;
                txtGo.transform.SetParent(badgeGo.transform, false);
                var txtRt = txtGo.GetComponent<RectTransform>();
                txtRt.anchorMin = Vector2.zero;
                txtRt.anchorMax = Vector2.one;
                txtRt.offsetMin = new Vector2(4f, 0f);
                txtRt.offsetMax = new Vector2(-4f, 0f);

                var tmp = txtGo.AddComponent<TextMeshProUGUI>();
                tmp.font = crimsonFont;
                tmp.text = numText;
                tmp.fontSize = 26f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.color = IvoryColor;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.raycastTarget = false;
            }
        }

        private Sprite GetRaritySprite(BagItemRarity rarity)
        {
            switch (rarity)
            {
                case BagItemRarity.Common: return rarityCommonSprite;
                case BagItemRarity.Uncommon: return rarityUncommonSprite;
                case BagItemRarity.Rare: return rarityRareSprite;
                case BagItemRarity.Epic: return rarityEpicSprite;
                case BagItemRarity.Legendary: return rarityLegendarySprite;
                default: return rarityCommonSprite;
            }
        }

        private void EnsureBadgeSprites()
        {
            if (_circleSprite == null)
            {
                const int size = 64;
                _circleTex = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                    hideFlags = HideFlags.HideAndDontSave
                };
                var pixels = new Color32[size * size];
                float half = size * 0.5f;
                float r = half - 1.5f;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) - r;
                        float a = Mathf.Clamp01(0.8f - d);
                        if (a <= 0f)
                        {
                            pixels[y * size + x] = new Color32(0, 0, 0, 0);
                            continue;
                        }
                        float borderMix = Mathf.Clamp01(0.5f - (-2.5f - d));
                        Color col = Color.Lerp(EquippedGoldColor, EquippedBorderColor, borderMix);
                        col.a *= a;
                        pixels[y * size + x] = col;
                    }
                }
                _circleTex.SetPixels32(pixels);
                _circleTex.Apply(false, true);
                _circleSprite = Sprite.Create(_circleTex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
                _circleSprite.hideFlags = HideFlags.HideAndDontSave;
            }

            if (_pillSprite == null)
            {
                const int size = 32;
                _pillTex = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                    hideFlags = HideFlags.HideAndDontSave
                };
                var pixels = new Color32[size * size];
                float half = size * 0.5f;
                float r = 7f;
                float inner = half - r;
                for (int y = 0; y < size; y++)
                {
                    float py = Mathf.Abs((y + 0.5f) - half) - inner;
                    float qy = Mathf.Max(py, 0f);
                    for (int x = 0; x < size; x++)
                    {
                        float px = Mathf.Abs((x + 0.5f) - half) - inner;
                        float qx = Mathf.Max(px, 0f);
                        float dist = Mathf.Sqrt(qx * qx + qy * qy) + Mathf.Min(Mathf.Max(px, py), 0f) - r;
                        float a = Mathf.Clamp01(0.5f - dist);
                        Color col = QtyBgColor;
                        col.a *= a;
                        pixels[y * size + x] = col;
                    }
                }
                _pillTex.SetPixels32(pixels);
                _pillTex.Apply(false, true);
                _pillSprite = Sprite.Create(
                    _pillTex,
                    new Rect(0, 0, size, size),
                    new Vector2(0.5f, 0.5f),
                    100f,
                    0,
                    SpriteMeshType.FullRect,
                    new Vector4(10f, 10f, 10f, 10f));
                _pillSprite.hideFlags = HideFlags.HideAndDontSave;
            }

            if (_dotSprite == null)
            {
                const int size = 64;
                _dotTex = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                    hideFlags = HideFlags.HideAndDontSave
                };
                var pixels = new Color32[size * size];
                float half = size * 0.5f;
                float r = half - 1.5f;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) - r;
                        float a = Mathf.Clamp01(0.75f - d);
                        pixels[y * size + x] = a > 0f
                            ? (Color32)new Color(1f, 1f, 1f, a)
                            : new Color32(0, 0, 0, 0);
                    }
                }
                _dotTex.SetPixels32(pixels);
                _dotTex.Apply(false, true);
                _dotSprite = Sprite.Create(_dotTex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
                _dotSprite.hideFlags = HideFlags.HideAndDontSave;
            }
        }

        private void ReleaseBadgeSprites()
        {
            if (_circleSprite != null)
            {
                if (Application.isPlaying) Destroy(_circleSprite);
                else DestroyImmediate(_circleSprite);
                _circleSprite = null;
            }
            if (_circleTex != null)
            {
                if (Application.isPlaying) Destroy(_circleTex);
                else DestroyImmediate(_circleTex);
                _circleTex = null;
            }
            if (_pillSprite != null)
            {
                if (Application.isPlaying) Destroy(_pillSprite);
                else DestroyImmediate(_pillSprite);
                _pillSprite = null;
            }
            if (_pillTex != null)
            {
                if (Application.isPlaying) Destroy(_pillTex);
                else DestroyImmediate(_pillTex);
                _pillTex = null;
            }
            if (_dotSprite != null)
            {
                if (Application.isPlaying) Destroy(_dotSprite);
                else DestroyImmediate(_dotSprite);
                _dotSprite = null;
            }
            if (_dotTex != null)
            {
                if (Application.isPlaying) Destroy(_dotTex);
                else DestroyImmediate(_dotTex);
                _dotTex = null;
            }
        }
    }
}
