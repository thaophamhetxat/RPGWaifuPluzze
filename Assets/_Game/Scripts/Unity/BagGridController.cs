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

    [Serializable]
    public class BagItemPlaceholderData
    {
        public string displayName;
        public string iconFileName;
        public Sprite iconSprite;
        public BagItemRarity rarity;
        public BagItemCategory category;
        public bool equipped;
        public int plusLevel;
        public int quantity;
    }

    /// <summary>
    /// Manages the 4 category tabs and 5-column ScrollView item grid in Bag.unity
    /// using placeholder data (Phase 2). Real HeroData/Inventory binding happens in Phase 3.
    /// Grid cells are display-only in B14 (item detail popup is B15).
    /// </summary>
    public class BagGridController : MonoBehaviour
    {
        private const float CellSize = 176f;
        private const float CellSpacing = 18f;
        private const int Columns = 5;

        private static readonly Color32 ActiveTabTextColor = new Color32(0xDE, 0xBA, 0x6A, 255);
        private static readonly Color32 InactiveTabTextColor = new Color32(0xB8, 0xAF, 0x9E, 255);
        private static readonly Color32 IvoryColor = new Color32(0xF0, 0xE6, 0xD2, 255);
        private static readonly Color32 BadgeDarkTextColor = new Color32(0x18, 0x11, 0x06, 255);
        private static readonly Color32 EquippedGoldColor = new Color32(0xE8, 0xBF, 0x5A, 255);
        private static readonly Color32 EquippedBorderColor = new Color32(0x3A, 0x26, 0x0A, 255);
        private static readonly Color32 QtyBgColor = new Color32(0x0E, 0x0D, 0x12, 232);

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

        [Header("Placeholder Items (26 items, Phase 2 demo data)")]
        [SerializeField] private List<BagItemPlaceholderData> items = new List<BagItemPlaceholderData>();

        private BagItemCategory _currentCategory = BagItemCategory.All;
        private int _currentVisibleCount;

        private Texture2D _circleTex;
        private Sprite _circleSprite;
        private Texture2D _pillTex;
        private Sprite _pillSprite;

        public BagItemCategory CurrentCategory => _currentCategory;
        public int CurrentVisibleCount => _currentVisibleCount;
        public IReadOnlyList<BagItemPlaceholderData> Items => items;

        public static List<BagItemPlaceholderData> CreateDefaultPlaceholderItems()
        {
            return new List<BagItemPlaceholderData>
            {
                // 1-12: Weapons (Trang bị) — Note: Thái Dương Thần Kiếm has +9, NO E badge (Luật cứng 6)
                MakeItem("Thái Dương Thần Kiếm", "thai_duong_than_kiem.png", BagItemRarity.Legendary, BagItemCategory.Equipment, false, 9, 0),
                MakeItem("Thánh Kiếm", "thanh_kiem.png", BagItemRarity.Rare, BagItemCategory.Equipment, false, 6, 0),
                MakeItem("Ma Kiếm Hồng Ngọc", "ma_kiem_hong_ngoc.png", BagItemRarity.Rare, BagItemCategory.Equipment, false, 0, 0),
                MakeItem("Quyền Trượng Băng Giá", "quyen_truong_bang_gia.png", BagItemRarity.Epic, BagItemCategory.Equipment, false, 0, 0),
                MakeItem("Bảo Kiếm Băng Pha Lê", "bao_kiem_bang_pha_le.png", BagItemRarity.Epic, BagItemCategory.Equipment, false, 0, 0),
                MakeItem("Dao Găm Ma Thuật", "dao_gam_ma_thuat.png", BagItemRarity.Legendary, BagItemCategory.Equipment, false, 0, 0),
                MakeItem("Ma Kiếm Nguyệt Bạc", "ma_kiem_nguyet_bac.png", BagItemRarity.Legendary, BagItemCategory.Equipment, false, 0, 0),
                MakeItem("Thương Ba Kích Bóng Đêm", "thuong_ba_kich_bong_dem.png", BagItemRarity.Rare, BagItemCategory.Equipment, false, 0, 0),
                MakeItem("Song Đao Nguyệt Ánh", "cap_song_dao_nguyet_anh.png", BagItemRarity.Rare, BagItemCategory.Equipment, false, 0, 0),
                MakeItem("Quạt Xếp Ma Thuật", "quat_xep_ma_thuat.png", BagItemRarity.Uncommon, BagItemCategory.Equipment, false, 0, 0),
                MakeItem("Thần Kiếm Lông Vũ", "than_kiem_long_vu.png", BagItemRarity.Uncommon, BagItemCategory.Equipment, false, 0, 0),
                MakeItem("Cự Kiếm Thiết Giáp", "cu_kiem_thiet_giap.png", BagItemRarity.Epic, BagItemCategory.Equipment, false, 0, 0),

                // 13-16: Spirit Stones (Nguyên liệu)
                MakeItem("Linh Thạch Hạ Phẩm", "linh_thach_ha_pham_256.png", BagItemRarity.Common, BagItemCategory.Material, false, 0, 200),
                MakeItem("Linh Thạch Trung Phẩm", "linh_thach_trung_pham_256.png", BagItemRarity.Uncommon, BagItemCategory.Material, false, 0, 86),
                MakeItem("Linh Thạch Thượng Phẩm", "linh_thach_thuong_pham_256.png", BagItemRarity.Rare, BagItemCategory.Material, false, 0, 12),
                MakeItem("Linh Thạch Cực Phẩm", "linh_thach_cuc_pham_256.png", BagItemRarity.Epic, BagItemCategory.Material, false, 0, 3),

                // 17-22: 6 Black Dragon Equipped Items (Trang bị, equipped = true -> E badge)
                MakeItem("Kiếm Hắc Long", "sword_256.png", BagItemRarity.Epic, BagItemCategory.Equipment, true, 0, 0),
                MakeItem("Mũ Hắc Long", "helmet_256.png", BagItemRarity.Epic, BagItemCategory.Equipment, true, 0, 0),
                MakeItem("Áo Hắc Long", "armor_256.png", BagItemRarity.Epic, BagItemCategory.Equipment, true, 0, 0),
                MakeItem("Nhẫn Hắc Long", "ring_256.png", BagItemRarity.Epic, BagItemCategory.Equipment, true, 0, 0),
                MakeItem("Găng Hắc Long", "gauntlet_256.png", BagItemRarity.Rare, BagItemCategory.Equipment, true, 0, 0),
                MakeItem("Giày Hắc Long", "boots_256.png", BagItemRarity.Rare, BagItemCategory.Equipment, true, 0, 0),

                // 23-24: Extra Weapons (Trang bị)
                MakeItem("Dao Bản Rồng Uốn Cong", "dao_ban_rong_uon_cong.png", BagItemRarity.Epic, BagItemCategory.Equipment, false, 0, 0),
                MakeItem("Quyền Trượng Hắc Ám", "quyen_truong_hac_am.png", BagItemRarity.Epic, BagItemCategory.Equipment, false, 0, 0),

                // 25-26: Consumables (Tiêu hao)
                MakeItem("Bình Mana", "potion_mana.png", BagItemRarity.Common, BagItemCategory.Consumable, false, 0, 5),
                MakeItem("Đào Tiên", "peach_hp.png", BagItemRarity.Common, BagItemCategory.Consumable, false, 0, 3),
            };
        }

        private static BagItemPlaceholderData MakeItem(
            string name,
            string iconFile,
            BagItemRarity rarity,
            BagItemCategory category,
            bool equipped,
            int plusLevel,
            int quantity)
        {
            return new BagItemPlaceholderData
            {
                displayName = name,
                iconFileName = iconFile,
                rarity = rarity,
                category = category,
                equipped = equipped,
                plusLevel = plusLevel,
                quantity = quantity
            };
        }

        private void Awake()
        {
            WireTabButtons();
        }

        private void Start()
        {
            SelectCategory(BagItemCategory.All);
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

            // 1. Slot background (slot_normal)
            var bgImg = cellGo.AddComponent<Image>();
            bgImg.sprite = slotNormalSprite;
            bgImg.type = Image.Type.Sliced;
            bgImg.raycastTarget = false;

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
