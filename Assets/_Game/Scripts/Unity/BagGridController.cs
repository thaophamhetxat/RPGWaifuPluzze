using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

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
        Ring = 6
    }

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
        public string displayName;
        public string iconFileName;
        public Sprite iconSprite;
        public BagItemRarity rarity;
        public BagItemCategory category;
        public BagEquipSlot equipSlot;
        public bool equipped;
        public int plusLevel;
        public int quantity;
        public string statSummary;
        [TextArea(2, 4)] public string description;
    }

    /// <summary>
    /// Manages the 4 category tabs, 5-column ScrollView item grid, item detail popup,
    /// and placeholder equip/unequip synchronization (B16) in Bag.unity.
    /// Real HeroData/Inventory binding happens in Phase 3.
    /// Popup Upgrade/Use buttons and Quick Equip remain display-only in B16.
    /// </summary>
    public class BagGridController : MonoBehaviour
    {
        private const float CellSize = 176f;
        private const float CellSpacing = 18f;
        private const int Columns = 5;
        private const float EquippedBodyOffsetY = -30f;

        private static readonly Color32 ActiveTabTextColor = new Color32(0xDE, 0xBA, 0x6A, 255);
        private static readonly Color32 InactiveTabTextColor = new Color32(0xB8, 0xAF, 0x9E, 255);
        private static readonly Color32 IvoryColor = new Color32(0xF0, 0xE6, 0xD2, 255);
        private static readonly Color32 BadgeDarkTextColor = new Color32(0x18, 0x11, 0x06, 255);
        private static readonly Color32 EquippedGoldColor = new Color32(0xE8, 0xBF, 0x5A, 255);
        private static readonly Color32 EquippedBorderColor = new Color32(0x3A, 0x26, 0x0A, 255);
        private static readonly Color32 QtyBgColor = new Color32(0x0E, 0x0D, 0x12, 232);

        private static readonly Color32 GradeCommonColor = new Color32(148, 156, 168, 255);
        private static readonly Color32 GradeUncommonColor = new Color32(52, 198, 88, 255);
        private static readonly Color32 GradeRareColor = new Color32(56, 138, 245, 255);
        private static readonly Color32 GradeEpicColor = new Color32(176, 78, 242, 255);
        private static readonly Color32 GradeLegendaryColor = new Color32(245, 166, 35, 255);

        [Header("Tabs (Order: All, Equipment, Consumable, Material)")]
        [SerializeField] private Button[] tabButtons = new Button[4];
        [SerializeField] private Image[] tabBackgrounds = new Image[4];
        [SerializeField] private TextMeshProUGUI[] tabLabels = new TextMeshProUGUI[4];
        [SerializeField] private Sprite tabActiveSprite;
        [SerializeField] private Sprite tabInactiveSprite;

        [Header("ScrollView & Grid")]
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private RectTransform gridContent;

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

        [Header("Hero Zoom (B21)")]
        [SerializeField] private Button zoomButton;
        [SerializeField] private Camera bagCamera;
        [SerializeField] private Image stageDaisImage;
        [SerializeField] private Sprite stageNormalSprite;
        [SerializeField] private Sprite stageZoomSprite;
        [SerializeField] private GameObject rotate360Indicator;
        [SerializeField] private GameObject zoomLowerBackdrop;
        [SerializeField] private Vector3 normalCameraPosition = new Vector3(0f, 0.35f, 8.03f);
        [SerializeField] private Vector3 normalCameraEulerAngles = new Vector3(12f, 180f, 0f);
        [SerializeField] private Vector3 zoomCameraPosition = new Vector3(-0.06f, 1.23f, 2.80f);
        [SerializeField] private Vector3 zoomCameraEulerAngles = new Vector3(9.5f, 180f, 0f);
        [SerializeField] private float cameraFieldOfView = 55f;

        [Header("Placeholder Items (26 items, Phase 2 demo data)")]
        [SerializeField] private List<BagItemPlaceholderData> items = new List<BagItemPlaceholderData>();

        private BagItemCategory _currentCategory = BagItemCategory.All;
        private int _currentVisibleCount;
        private BagItemPlaceholderData _selectedItem;
        private bool _isStatsExpanded;
        private bool _isHeroZoomed;
        private float _savedScrollPosition = 1f;
        private Vector2 _savedContentPosition;

        private Texture2D _circleTex;
        private Sprite _circleSprite;
        private Texture2D _pillTex;
        private Sprite _pillSprite;

        public BagItemCategory CurrentCategory => _currentCategory;
        public int CurrentVisibleCount => _currentVisibleCount;
        public IReadOnlyList<BagItemPlaceholderData> Items => items;
        public bool IsPopupOpen => popupRoot != null && popupRoot.activeSelf;
        public bool IsStatsExpanded => _isStatsExpanded;
        public bool IsNoticePopupOpen => noticePopupRoot != null && noticePopupRoot.activeSelf;
        public bool IsHeroZoomed => _isHeroZoomed;
        public BagItemPlaceholderData SelectedItem => _selectedItem;

        public static List<BagItemPlaceholderData> CreateDefaultPlaceholderItems()
        {
            return new List<BagItemPlaceholderData>
            {
                // 1-12: Weapons (Trang bị) — Note: Thái Dương Thần Kiếm has +9, NO E badge (Luật cứng 6)
                MakeItem("Thái Dương Thần Kiếm", "thai_duong_than_kiem.png", BagItemRarity.Legendary, BagItemCategory.Equipment, false, 9, 0,
                    "ATK +60%",
                    "Thần kiếm rèn từ tinh hoa mặt trời.\nLưỡi kiếm luôn rực sáng, thiêu đốt kẻ địch\nbằng ánh sáng chói lòa."),
                MakeItem("Thánh Kiếm", "thanh_kiem.png", BagItemRarity.Rare, BagItemCategory.Equipment, false, 6, 0,
                    "ATK +10% • HP +30%",
                    "Thanh bảo kiếm mang theo thánh quang cổ xưa.\nGia tăng sức tấn công và bảo hộ sinh lực\ncho người cầm kiếm."),
                MakeItem("Ma Kiếm Hồng Ngọc", "ma_kiem_hong_ngoc.png", BagItemRarity.Rare, BagItemCategory.Equipment, false, 0, 0,
                    "ATK +10%",
                    "Thân kiếm khảm hồng ngọc rực cháy.\nMỗi nhát chém đều bùng lên luồng hỏa khí\nsắc bén khó lường."),
                MakeItem("Quyền Trượng Băng Giá", "quyen_truong_bang_gia.png", BagItemRarity.Epic, BagItemCategory.Equipment, false, 0, 0,
                    "ATK +30% • HP +10%",
                    "Pháp trượng kết tinh từ băng tuyết ngàn năm.\nĐóng băng khí thế kẻ thù và gia cố nguyên lực\ncho chủ nhân."),
                MakeItem("Bảo Kiếm Băng Pha Lê", "bao_kiem_bang_pha_le.png", BagItemRarity.Epic, BagItemCategory.Equipment, false, 0, 0,
                    "ATK +10%",
                    "Lưỡi kiếm trong suốt như pha lê băng giá.\nKhi vung lên sẽ để lại vệt hàn quang lạnh buốt\nxuyên thấu giáp trụ."),
                MakeItem("Dao Găm Ma Thuật", "dao_gam_ma_thuat.png", BagItemRarity.Legendary, BagItemCategory.Equipment, false, 0, 0,
                    "ATK +10%",
                    "Đoản đao khắc phù văn ẩn giấu ma lực.\nNhẹ nhàng, chuẩn xác và đặc biệt nguy hiểm\ntrong những đòn tập kích."),
                MakeItem("Ma Kiếm Nguyệt Bạc", "ma_kiem_nguyet_bac.png", BagItemRarity.Legendary, BagItemCategory.Equipment, false, 0, 0,
                    "ATK +10%",
                    "Kiếm báu rèn dưới ánh trăng bạc huyền bí.\nHấp thu tinh hoa đêm tối để tung ra những\nđường kiếm lạnh lẽo."),
                MakeItem("Thương Ba Kích Bóng Đêm", "thuong_ba_kich_bong_dem.png", BagItemRarity.Rare, BagItemCategory.Equipment, false, 0, 0,
                    "ATK +10%",
                    "Trường thương phủ màn sương u tối.\nĐầu thương sắc nhọn có thể phá vỡ hàng phòng\nthủ dày đặc của đối phương."),
                MakeItem("Song Đao Nguyệt Ánh", "cap_song_dao_nguyet_anh.png", BagItemRarity.Rare, BagItemCategory.Equipment, false, 0, 0,
                    "ATK +10%",
                    "Cặp song đao đồng bộ nhẹ như cánh én.\nCho phép người sử dụng liên hoàn công kích\nvới tốc độ chớp nhoáng."),
                MakeItem("Quạt Xếp Ma Thuật", "quat_xep_ma_thuat.png", BagItemRarity.Uncommon, BagItemCategory.Equipment, false, 0, 0,
                    "ATK +10%",
                    "Chiếc quạt xếp ẩn chứa linh trận gió lốc.\nMỗi cái phẩy tay đều cuốn theo luồng linh khí\nđẩy lùi kẻ địch."),
                MakeItem("Thần Kiếm Lông Vũ", "than_kiem_long_vu.png", BagItemRarity.Uncommon, BagItemCategory.Equipment, false, 0, 0,
                    "ATK +10%",
                    "Thanh kiếm nhẹ tựa lông hồng nhưng sắc bén.\nThích hợp cho những chiêu thức linh hoạt\nvà biến hóa khôn lường."),
                MakeItem("Cự Kiếm Thiết Giáp", "cu_kiem_thiet_giap.png", BagItemRarity.Epic, BagItemCategory.Equipment, false, 0, 0,
                    "ATK +10%",
                    "Đại kiếm rèn từ huyền thiết nặng trịch.\nMỗi cú bổ xuống mang theo uy lực nghiền nát\nmọi chướng ngại."),

                // 13-16: Spirit Stones (Nguyên liệu)
                MakeItem("Linh Thạch Hạ Phẩm", "linh_thach_ha_pham_256.png", BagItemRarity.Common, BagItemCategory.Material, false, 0, 200,
                    "Nguyên liệu đột phá",
                    "Viên linh thạch chứa linh khí thuần khiết cơ bản.\nThường dùng để rèn luyện và đột phá\ncảnh giới sơ kỳ."),
                MakeItem("Linh Thạch Trung Phẩm", "linh_thach_trung_pham_256.png", BagItemRarity.Uncommon, BagItemCategory.Material, false, 0, 86,
                    "Nguyên liệu đột phá",
                    "Linh thạch ngưng tụ linh khí dày đặc hơn.\nNguyên liệu quan trọng cho quá trình cường hóa\nvà đột phá trung cấp."),
                MakeItem("Linh Thạch Thượng Phẩm", "linh_thach_thuong_pham_256.png", BagItemRarity.Rare, BagItemCategory.Material, false, 0, 12,
                    "Nguyên liệu đột phá",
                    "Bảo thạch tỏa ánh sáng xanh biếc hiếm gặp.\nCung cấp nguồn linh lực dồi dào cho các bước\nđột phá cao cấp."),
                MakeItem("Linh Thạch Cực Phẩm", "linh_thach_cuc_pham_256.png", BagItemRarity.Epic, BagItemCategory.Material, false, 0, 3,
                    "Nguyên liệu đột phá",
                    "Tinh hoa linh mạch kết tụ qua hàng nghìn năm.\nVật phẩm quý hiếm giúp khai mở sức mạnh\nđỉnh cao của trang bị."),

                // 17-22: 6 Black Dragon Equipped Items (Trang bị, equipped = true -> E badge)
                MakeItem("Kiếm Hắc Long", "sword_256.png", BagItemRarity.Epic, BagItemCategory.Equipment, true, 0, 0,
                    "ATK +10%",
                    "Chiến kiếm mang khí tức Hắc Long cổ đại.\nTỏa ra uy áp trầm nặng, nâng cao sức chiến đấu\ncho người sở hữu."),
                MakeItem("Mũ Hắc Long", "helmet_256.png", BagItemRarity.Epic, BagItemCategory.Equipment, true, 0, 0,
                    "Thủ +10",
                    "Chiến khôi rèn từ vảy Hắc Long cứng cáp.\nBảo vệ vững chắc trước những đòn công kích\nchí mạng."),
                MakeItem("Áo Hắc Long", "armor_256.png", BagItemRarity.Epic, BagItemCategory.Equipment, true, 0, 0,
                    "Thủ +10",
                    "Bộ giáp trụ đen tuyền phủ ánh kim huyền bí.\nGiảm đáng kể sát thương và tăng độ bền bỉ\ntrong giao chiến."),
                MakeItem("Nhẫn Hắc Long", "ring_256.png", BagItemRarity.Epic, BagItemCategory.Equipment, true, 0, 0,
                    "Thủ +10",
                    "Chiếc nhẫn chạm khắc long văn tinh xảo.\nKhơi dậy nguồn hộ thể linh lực tiềm ẩn\nbên trong chủ nhân."),
                MakeItem("Găng Hắc Long", "gauntlet_256.png", BagItemRarity.Rare, BagItemCategory.Equipment, true, 0, 0,
                    "Thủ +10",
                    "Đôi hộ thủ bọc thép nhẹ mà kiên cố.\nGiúp đôi tay vững vàng khi đỡ đòn và tung\nnhững đòn đánh mạnh."),
                MakeItem("Giày Hắc Long", "boots_256.png", BagItemRarity.Rare, BagItemCategory.Equipment, true, 0, 0,
                    "Thủ +10",
                    "Đôi chiến hài rèn theo bộ giáp Hắc Long.\nTăng độ ổn định thân pháp và che chắn tốt\ntrên chiến trường."),

                // 23-24: Extra Weapons (Trang bị)
                MakeItem("Dao Bản Rồng Uốn Cong", "dao_ban_rong_uon_cong.png", BagItemRarity.Epic, BagItemCategory.Equipment, false, 0, 0,
                    "ATK +10%",
                    "Loan đao uốn lượn như thân rồng đang bay.\nĐường đao hiểm hóc, dễ dàng xoay chuyển\ntrong cận chiến."),
                MakeItem("Quyền Trượng Hắc Ám", "quyen_truong_hac_am.png", BagItemRarity.Epic, BagItemCategory.Equipment, false, 0, 0,
                    "ATK +10%",
                    "Pháp trượng hấp thu hắc khí từ vực sâu.\nKhuếch đại ma pháp bóng tối với sức công phá\nđáng gờm."),

                // 25-26: Consumables (Tiêu hao)
                MakeItem("Bình Mana", "potion_mana.png", BagItemRarity.Common, BagItemCategory.Consumable, false, 0, 5,
                    "Hồi phục",
                    "Bình dược thủy xanh biếc chứa linh dịch.\nDùng trong chiến đấu để nhanh chóng khôi phục\nnăng lượng đã tiêu hao."),
                MakeItem("Đào Tiên", "peach_hp.png", BagItemRarity.Common, BagItemCategory.Consumable, false, 0, 3,
                    "Hồi phục",
                    "Trái đào thơm ngát kết tinh từ tiên khí.\nGiúp hồi phục sinh lực và xua tan mệt mỏi\nngay lập tức."),
            };
        }

        private static BagItemPlaceholderData MakeItem(
            string name,
            string iconFile,
            BagItemRarity rarity,
            BagItemCategory category,
            bool equipped,
            int plusLevel,
            int quantity,
            string statSummary,
            string description)
        {
            return new BagItemPlaceholderData
            {
                displayName = name,
                iconFileName = iconFile,
                rarity = rarity,
                category = category,
                equipSlot = ResolveDefaultEquipSlot(iconFile, category),
                equipped = equipped,
                plusLevel = plusLevel,
                quantity = quantity,
                statSummary = statSummary,
                description = description
            };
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

            switch (iconFileName.ToLowerInvariant())
            {
                case "helmet_256.png": return BagEquipSlot.Helm;
                case "armor_256.png": return BagEquipSlot.Chest;
                case "gauntlet_256.png": return BagEquipSlot.Gloves;
                case "boots_256.png": return BagEquipSlot.Boots;
                case "ring_256.png": return BagEquipSlot.Ring;
                default: return BagEquipSlot.Weapon;
            }
        }

        private void Awake()
        {
            EnsureEquipSlotsAssigned();
            WireTabButtons();
            WirePopupButtons();
            WireStatsAndNoticeButtons();
            WireEquipSlotButtons();
            WireZoomButton();
            CloseItemDetail();
            CloseNoticePopup();
            SetStatsExpanded(false);
            SetHeroZoomed(false);
        }

        private void Start()
        {
            SelectCategory(BagItemCategory.All);
            RefreshAllEquipSlotVisuals();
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

            if (rotate360Indicator != null)
            {
                rotate360Indicator.SetActive(!zoomed);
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
            noticePopupRoot.SetActive(true);
            Canvas.ForceUpdateCanvases();
            AlignOverlayInFrontOfHero(noticePopupRoot);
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
        }

        private void OnPopupLeftButtonClicked()
        {
            if (_selectedItem == null || _selectedItem.equipSlot == BagEquipSlot.None)
            {
                // Materials & consumables show "Dùng" (display-only in B16)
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
            if (item == null || item.equipSlot == BagEquipSlot.None) return;

            // 1. Unequip any other item currently occupying the same equipment slot
            for (int i = 0; i < items.Count; i++)
            {
                BagItemPlaceholderData other = items[i];
                if (other != null && other != item && other.equipSlot == item.equipSlot && other.equipped)
                {
                    other.equipped = false;
                }
            }

            // 2. Mark new item equipped
            item.equipped = true;

            // 3. Sync target equipment slot visual + grid E badges
            RefreshEquipSlotVisual(item.equipSlot);
            RebuildGridPreservingScroll();

            // 4. Keep popup open and update in-place to equipped layout
            if (_selectedItem == item && IsPopupOpen)
            {
                RefreshPopupContent(item);
            }
        }

        public void UnequipItem(BagItemPlaceholderData item)
        {
            if (item == null || item.equipSlot == BagEquipSlot.None || !item.equipped) return;

            // 1. Mark item unequipped
            item.equipped = false;

            // 2. Empty target equipment slot + remove grid E badge
            RefreshEquipSlotVisual(item.equipSlot);
            RebuildGridPreservingScroll();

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
            if (slot == BagEquipSlot.None || items == null) return null;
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
                scrollRect.verticalNormalizedPosition = savedScroll;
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
                if (_currentCategory != BagItemCategory.All && item.category != _currentCategory)
                {
                    continue;
                }

                CreateCell(item, count);
                count++;
            }

            _currentVisibleCount = count;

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

            // 4. Badge "E" (top-left, 38x38 gold circle, dark Crimson Text Bold 26)
            if (item.equipped)
            {
                var eGo = new GameObject("Badge_E", typeof(RectTransform));
                eGo.layer = 5;
                eGo.transform.SetParent(cellGo.transform, false);
                var eRt = eGo.GetComponent<RectTransform>();
                eRt.anchorMin = new Vector2(0f, 1f);
                eRt.anchorMax = new Vector2(0f, 1f);
                eRt.pivot = new Vector2(0f, 1f);
                eRt.anchoredPosition = new Vector2(4f, -4f);
                eRt.sizeDelta = new Vector2(38f, 38f);

                var eBg = eGo.AddComponent<Image>();
                eBg.sprite = _circleSprite;
                eBg.color = Color.white;
                eBg.raycastTarget = false;

                var eTxtGo = new GameObject("Text", typeof(RectTransform));
                eTxtGo.layer = 5;
                eTxtGo.transform.SetParent(eGo.transform, false);
                var eTxtRt = eTxtGo.GetComponent<RectTransform>();
                eTxtRt.anchorMin = Vector2.zero;
                eTxtRt.anchorMax = Vector2.one;
                eTxtRt.offsetMin = Vector2.zero;
                eTxtRt.offsetMax = Vector2.zero;

                var eTmp = eTxtGo.AddComponent<TextMeshProUGUI>();
                eTmp.font = crimsonFont;
                eTmp.text = "E";
                eTmp.fontSize = 26f;
                eTmp.fontStyle = FontStyles.Bold;
                eTmp.color = BadgeDarkTextColor;
                eTmp.alignment = TextAlignmentOptions.Center;
                eTmp.raycastTarget = false;
            }

            // 5. Numeric badge (+N or ×N) at bottom-right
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
        }
    }
}
