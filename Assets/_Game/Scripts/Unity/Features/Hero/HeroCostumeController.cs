using System.Collections.Generic;
using RPGWaifuPluzze.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Controls the fullscreen Hero Costume screen (HeroCostume.unity):
    /// manages costume selection via card tap or horizontal swipe (0..2, circular),
    /// updates title/description/card borders/action button/equipped badge/pagination dots,
    /// swaps the 3D Rebel Clause costume on stage via RebelClauseAssembler when MẶC is pressed,
    /// back navigation to Hero, and procedural sprites.
    /// </summary>
    [ExecuteAlways]
    public class HeroCostumeController : MonoBehaviour
    {
        private static readonly Color GoldColor = new Color32(222, 186, 106, 255);
        private static readonly Color InactiveBorderColor = new Color32(110, 110, 120, 255);
        private static readonly Color CardTopFill = new Color32(22, 20, 28, 245);
        private static readonly Color CardBottomFill = new Color32(16, 15, 22, 245);

        private static readonly Color EquippedBtnTop = new Color32(110, 110, 120, 255);
        private static readonly Color EquippedBtnBottom = new Color32(70, 70, 78, 255);
        private static readonly Color EquippedBtnBorder = new Color32(148, 148, 158, 255);
        private static readonly Color EquippedBtnText = new Color32(210, 210, 218, 255);

        private static readonly Color EquipBtnTop = new Color32(38, 174, 134, 255);
        private static readonly Color EquipBtnBottom = new Color32(22, 124, 96, 255);
        private static readonly Color EquipBtnBorder = new Color32(118, 238, 198, 255);
        private static readonly Color EquipBtnText = new Color32(255, 255, 255, 255);

        private static readonly Vector2 EquippedBadgePos = new Vector2(60f, -292f);
        private static readonly Vector2 EquippedBadgeSize = new Vector2(180f, 38f);

        private const string ActionLabelEquipped = "ĐANG DÙNG";
        private const string ActionLabelEquip = "MẶC";

        [Header("Scene References")]
        [SerializeField] private SceneNavigator sceneNavigator;
        [SerializeField] private Transform heroRoot;
        [SerializeField] private GameObject currentHeroModel;
        [SerializeField] private GameObject heroDragZone;
        [SerializeField] private Button backButton;
        [SerializeField] private Button actionButton;
        [SerializeField] private BagProceduralGraphic actionButtonGraphic;
        [SerializeField] private TMP_Text actionButtonLabel;
        [SerializeField] private TMP_Text costumeTitleText;
        [SerializeField] private TMP_Text costumeDescText;
        [SerializeField] private Button[] costumeCardButtons;
        [SerializeField] private BagProceduralGraphic[] costumeCardFrames;
        [SerializeField] private Image[] paginationDotImages;

        [Header("Costume 3D Assets (0=Vari05, 1=Cos20Advance, 2=Cos21Ash)")]
        [SerializeField] private RuntimeAnimatorController heroAnimatorController;
        [SerializeField] private GameObject facialPrefab;
        [SerializeField] private CostumeConfig[] costumes;
        [SerializeField] private HeroPresentationEntry[] heroCatalog;

        [Header("Procedural Graphics")]
        [SerializeField] private Image equippedBadgeImage;
        [SerializeField] private Image[] silhouetteImages;
        [SerializeField] private Image[] padlockImages;

        [Header("Swipe Settings")]
        [SerializeField] private float swipeMinDistancePx = 90f;
        [SerializeField] private float swipeMaxDurationSec = 0.55f;

        [SerializeField] private int selectedIndex;
        [SerializeField] private int equippedIndex;

        private readonly List<Texture2D> _runtimeTextures = new List<Texture2D>();
        private readonly List<Sprite> _runtimeSprites = new List<Sprite>();
        private Sprite _dotSprite;
        private string _activeHeroId = HeroIds.RebelClause;
        private HeroPresentationEntry _activeEntry;
        private CostumeConfig[] _activeCostumes;
        private RuntimeAnimatorController _activeAnimatorController;
        private GameObject _activeFacialPrefab;
        private int _displayedCostumeIndex = -1;

        private bool _trackingSwipe;
        private Vector2 _swipeStartPos;
        private float _swipeStartTime;

        public string ActiveHeroId => _activeHeroId;
        public int ActiveCostumeCount => _activeCostumes != null ? _activeCostumes.Length : 0;
        public int SelectedIndex => selectedIndex;
        public int EquippedIndex => equippedIndex;
        public Transform HeroRoot => heroRoot;
        public GameObject CurrentHeroModel => currentHeroModel;
        public GameObject HeroDragZone => heroDragZone;
        public Button BackButton => backButton;
        public Button ActionButton => actionButton;
        public TMP_Text ActionButtonLabel => actionButtonLabel;
        public TMP_Text CostumeTitleText => costumeTitleText;
        public TMP_Text CostumeDescText => costumeDescText;
        public Button[] CostumeCardButtons => costumeCardButtons;
        public Image[] PaginationDotImages => paginationDotImages;

        private void OnEnable()
        {
            ApplyProceduralSprites();
            BindSwipeTrigger();
            EnsureActiveHeroData();
            ApplySelectionVisuals();
        }

        private void Start()
        {
            if (Application.isPlaying)
            {
                string targetHeroId = GameRoot.Instance != null && !string.IsNullOrEmpty(GameRoot.Instance.SelectedHeroId)
                    ? GameRoot.Instance.SelectedHeroId
                    : HeroIds.RebelClause;
                ConfigureForHero(targetHeroId);
            }
        }

        public void ConfigureForHero(string heroId)
        {
            _activeHeroId = string.IsNullOrEmpty(heroId) ? HeroIds.RebelClause : heroId;
            EnsureActiveHeroData();

            CostumesData costumesData = GameRoot.Instance != null && GameRoot.Instance.SaveData != null
                ? GameRoot.Instance.SaveData.costumes
                : null;
            int count = _activeCostumes != null ? _activeCostumes.Length : 0;
            int wornIndex = HeroFormationService.GetWornCostumeIndex(costumesData, _activeHeroId, count);
            equippedIndex = wornIndex;
            selectedIndex = wornIndex;
            _displayedCostumeIndex = -1;

            if (GameRoot.Instance == null || GameRoot.Instance.HeroFactory == null)
            {
                Debug.LogError("[HeroCostumeController] GameRoot/HeroFactory is missing; worn costume was not applied.", this);
            }
            else if (_activeCostumes != null && _activeCostumes.Length > 0)
            {
                GameObject wornModel = GameRoot.Instance.HeroFactory.Create(
                    _activeHeroId,
                    wornIndex,
                    heroRoot,
                    currentHeroModel,
                    _activeAnimatorController,
                    _activeFacialPrefab,
                    _activeCostumes);
                if (wornModel != null)
                {
                    currentHeroModel = wornModel;
                    _displayedCostumeIndex = wornIndex;
                }
            }

            RefreshCostumeCardsForActiveHero();
            SelectCostume(selectedIndex);
        }

        private void EnsureActiveHeroData()
        {
            HeroPresentationEntry found = null;
            if (heroCatalog != null)
            {
                for (int i = 0; i < heroCatalog.Length; i++)
                {
                    HeroPresentationEntry entry = heroCatalog[i];
                    if (entry != null && entry.heroConfig != null &&
                        string.Equals(entry.heroConfig.heroId, _activeHeroId, System.StringComparison.Ordinal))
                    {
                        found = entry;
                        break;
                    }
                }
            }

            if (found != null)
            {
                _activeEntry = found;
                _activeCostumes = found.costumes;
                _activeAnimatorController = found.animatorController;
                _activeFacialPrefab = found.facialPrefab;
            }
            else
            {
                _activeEntry = new HeroPresentationEntry
                {
                    animatorController = heroAnimatorController,
                    facialPrefab = facialPrefab,
                    costumes = costumes
                };
                _activeCostumes = costumes;
                _activeAnimatorController = heroAnimatorController;
                _activeFacialPrefab = facialPrefab;
            }
        }

        private void RefreshCostumeCardsForActiveHero()
        {
            int count = _activeCostumes != null ? _activeCostumes.Length : 0;
            if (costumeCardButtons != null)
            {
                for (int i = 0; i < costumeCardButtons.Length; i++)
                {
                    Button btn = costumeCardButtons[i];
                    if (btn == null) continue;
                    bool visible = i < count;
                    btn.gameObject.SetActive(visible);
                    if (!visible) continue;

                    RectTransform rt = btn.GetComponent<RectTransform>();
                    if (rt != null)
                    {
                        float cardScale = count >= 4 ? 0.81f : 1f;
                        float posY = count >= 4 ? -1370f : -1330f;
                        float posX;
                        if (count == 1) posX = 390f;
                        else if (count == 2) posX = 219f + i * 342f;
                        else if (count == 3) posX = 48f + i * 342f;
                        else posX = 24f + i * 263f;
                        rt.localScale = new Vector3(cardScale, cardScale, 1f);
                        rt.anchoredPosition = new Vector2(posX, posY);
                    }

                    CostumeConfig cfg = _activeCostumes[i];
                    TMP_Text nameTxt = btn.transform.Find("Txt_Name")?.GetComponent<TMP_Text>();
                    if (nameTxt != null && cfg != null)
                    {
                        nameTxt.text = ExtractShortCostumeName(cfg.title, cfg.name);
                    }

                    TMP_Text subTxt = btn.transform.Find("Txt_Sub")?.GetComponent<TMP_Text>();
                    if (subTxt != null)
                    {
                        subTxt.text = i == 0 ? "Mặc định" : "Đã mở";
                    }

                    Image portraitImg = btn.transform.Find("PortraitMask/PortraitImage")?.GetComponent<Image>();
                    if (portraitImg != null)
                    {
                        Sprite portrait = HeroPortraitSnapshotUtility.ResolvePortrait(_activeEntry, i, _runtimeTextures, _runtimeSprites);
                        if (portrait != null)
                        {
                            portraitImg.sprite = portrait;
                            portraitImg.preserveAspect = true;
                        }
                    }
                }
            }

            if (paginationDotImages != null)
            {
                for (int i = 0; i < paginationDotImages.Length; i++)
                {
                    Image dot = paginationDotImages[i];
                    if (dot == null) continue;
                    bool visible = i < count;
                    dot.gameObject.SetActive(visible);
                    if (!visible) continue;

                    RectTransform rt = dot.rectTransform;
                    if (rt != null)
                    {
                        float startX = 540f - (count - 1) * 20f;
                        rt.anchoredPosition = new Vector2(startX + i * 40f, -2020f);
                    }
                }
            }
        }

        private static string ExtractShortCostumeName(string title, string fallbackName)
        {
            if (string.IsNullOrEmpty(title)) return fallbackName ?? "";
            int dashIdx = title.IndexOf('—');
            if (dashIdx > 0) return title.Substring(0, dashIdx).Trim();
            int hyphenIdx = title.IndexOf(" - ", System.StringComparison.Ordinal);
            if (hyphenIdx > 0) return title.Substring(0, hyphenIdx).Trim();
            return title;
        }

        private void OnDestroy()
        {
            ReleaseRuntimeSprites();
        }

        public void SelectCostume0() => SelectCostume(0);
        public void SelectCostume1() => SelectCostume(1);
        public void SelectCostume2() => SelectCostume(2);
        public void SelectCostume3() => SelectCostume(3);

        public void SelectNextCostume()
        {
            int count = _activeCostumes != null ? _activeCostumes.Length : 0;
            if (count == 0) return;
            SelectCostume((selectedIndex + 1) % count);
        }

        public void SelectPrevCostume()
        {
            int count = _activeCostumes != null ? _activeCostumes.Length : 0;
            if (count == 0) return;
            SelectCostume((selectedIndex - 1 + count) % count);
        }

        public void SelectCostume(int index)
        {
            int count = _activeCostumes != null ? _activeCostumes.Length : 0;
            if (count == 0) return;

            selectedIndex = ((index % count) + count) % count;
            if (Application.isPlaying &&
                _displayedCostumeIndex != selectedIndex &&
                GameRoot.Instance != null &&
                GameRoot.Instance.HeroFactory != null &&
                _activeCostumes != null &&
                _activeCostumes.Length > 0)
            {
                SwapHeroCostume(selectedIndex);
            }
            ApplySelectionVisuals();
        }

        public void ApplyCostume()
        {
            if (selectedIndex == equippedIndex)
            {
                return;
            }

            if (!Application.isPlaying || _displayedCostumeIndex != selectedIndex || currentHeroModel == null)
            {
                if (!SwapHeroCostume(selectedIndex))
                {
                    return;
                }
            }

            equippedIndex = selectedIndex;
            if (GameRoot.Instance != null && GameRoot.Instance.SaveData != null)
            {
                int count = _activeCostumes != null ? _activeCostumes.Length : 1;
                HeroFormationService.SetWornCostumeIndex(GameRoot.Instance.SaveData.costumes, _activeHeroId, equippedIndex, count);
                if (GameRoot.Instance.AutoSaveRunner != null)
                {
                    GameRoot.Instance.AutoSaveRunner.SaveNow();
                }
                else if (GameRoot.Instance.SaveService != null)
                {
                    GameRoot.Instance.SaveService.Save(GameRoot.Instance.SaveData);
                }
            }
            ApplySelectionVisuals();
        }

        public void OnCostumeActionClicked()
        {
            ApplyCostume();
        }

        public void OnBackClicked()
        {
            if (sceneNavigator != null)
            {
                sceneNavigator.OpenHero();
            }
        }

        private bool SwapHeroCostume(int costumeIndex)
        {
            if (GameRoot.Instance == null || GameRoot.Instance.HeroFactory == null)
            {
                Debug.LogError("[HeroCostumeController] GameRoot/HeroFactory is missing; costume was not swapped.", this);
                return false;
            }
            GameObject newHeroModel = GameRoot.Instance.HeroFactory.Create(_activeHeroId, costumeIndex, heroRoot, currentHeroModel, _activeAnimatorController, _activeFacialPrefab, _activeCostumes);
            if (newHeroModel == null)
            {
                return false;
            }
            currentHeroModel = newHeroModel;
            _displayedCostumeIndex = costumeIndex;
            return true;
        }

        private void BindSwipeTrigger()
        {
            if (!Application.isPlaying || heroDragZone == null) return;

            var trigger = heroDragZone.GetComponent<EventTrigger>();
            if (trigger == null)
            {
                trigger = heroDragZone.AddComponent<EventTrigger>();
            }

            trigger.triggers.RemoveAll(e =>
                e.eventID == EventTriggerType.BeginDrag ||
                e.eventID == EventTriggerType.EndDrag);

            var beginEntry = new EventTrigger.Entry { eventID = EventTriggerType.BeginDrag };
            beginEntry.callback.AddListener(OnStageBeginDrag);
            trigger.triggers.Add(beginEntry);

            var endEntry = new EventTrigger.Entry { eventID = EventTriggerType.EndDrag };
            endEntry.callback.AddListener(OnStageEndDrag);
            trigger.triggers.Add(endEntry);
        }

        public void OnStageBeginDrag(BaseEventData data)
        {
            if (data is PointerEventData ped)
            {
                _trackingSwipe = true;
                _swipeStartPos = ped.position;
                _swipeStartTime = Time.unscaledTime;
            }
        }

        public void OnStageEndDrag(BaseEventData data)
        {
            if (!_trackingSwipe) return;
            _trackingSwipe = false;

            if (!(data is PointerEventData ped)) return;

            float duration = Time.unscaledTime - _swipeStartTime;
            Vector2 delta = ped.position - _swipeStartPos;

            if (duration <= swipeMaxDurationSec &&
                Mathf.Abs(delta.x) >= swipeMinDistancePx &&
                Mathf.Abs(delta.x) > Mathf.Abs(delta.y) * 1.2f)
            {
                if (delta.x < 0f)
                {
                    SelectNextCostume();
                }
                else
                {
                    SelectPrevCostume();
                }
            }
        }

        private void ApplySelectionVisuals()
        {
            CostumeConfig selectedConfig = (_activeCostumes != null && selectedIndex >= 0 && selectedIndex < _activeCostumes.Length)
                ? _activeCostumes[selectedIndex]
                : null;

            if (costumeTitleText != null && selectedConfig != null)
            {
                costumeTitleText.text = selectedConfig.title;
            }

            if (costumeDescText != null && selectedConfig != null)
            {
                costumeDescText.text = selectedConfig.description;
            }

            bool isSelectedEquipped = (selectedIndex == equippedIndex);
            if (actionButtonLabel != null)
            {
                actionButtonLabel.text = isSelectedEquipped ? ActionLabelEquipped : ActionLabelEquip;
                actionButtonLabel.color = isSelectedEquipped ? EquippedBtnText : EquipBtnText;
            }

            if (actionButtonGraphic == null && actionButton != null)
            {
                actionButtonGraphic = actionButton.GetComponent<BagProceduralGraphic>();
            }

            if (actionButtonGraphic != null)
            {
                if (isSelectedEquipped)
                {
                    actionButtonGraphic.ConfigureRoundedPanel(
                        12f,
                        2.5f,
                        EquippedBtnTop,
                        EquippedBtnBottom,
                        EquippedBtnBorder);
                }
                else
                {
                    actionButtonGraphic.ConfigureRoundedPanel(
                        12f,
                        2.5f,
                        EquipBtnTop,
                        EquipBtnBottom,
                        EquipBtnBorder);
                }
            }

            // Move "Đang dùng" badge to the currently equipped card
            if (equippedBadgeImage != null &&
                costumeCardButtons != null &&
                equippedIndex >= 0 &&
                equippedIndex < costumeCardButtons.Length &&
                costumeCardButtons[equippedIndex] != null)
            {
                Transform targetCard = costumeCardButtons[equippedIndex].transform;
                RectTransform badgeRt = equippedBadgeImage.rectTransform;
                if (badgeRt != null)
                {
                    if (badgeRt.parent != targetCard)
                    {
                        badgeRt.SetParent(targetCard, false);
                    }
                    badgeRt.anchorMin = new Vector2(0f, 1f);
                    badgeRt.anchorMax = new Vector2(0f, 1f);
                    badgeRt.pivot = new Vector2(0f, 1f);
                    badgeRt.anchoredPosition = EquippedBadgePos;
                    badgeRt.sizeDelta = EquippedBadgeSize;
                    badgeRt.SetAsLastSibling();
                }
            }

            if (costumeCardFrames != null)
            {
                for (int i = 0; i < costumeCardFrames.Length; i++)
                {
                    if (costumeCardFrames[i] == null) continue;
                    bool isSelected = (i == selectedIndex);
                    costumeCardFrames[i].ConfigureRoundedPanel(
                        14f,
                        isSelected ? 4f : 3f,
                        CardTopFill,
                        CardBottomFill,
                        isSelected ? GoldColor : InactiveBorderColor);
                }
            }

            if (paginationDotImages != null)
            {
                for (int i = 0; i < paginationDotImages.Length; i++)
                {
                    Image dot = paginationDotImages[i];
                    if (dot == null) continue;

                    bool isSelected = (i == selectedIndex);
                    if (_dotSprite != null)
                    {
                        dot.sprite = _dotSprite;
                        dot.type = Image.Type.Simple;
                    }
                    dot.color = isSelected ? GoldColor : InactiveBorderColor;
                    var rt = dot.rectTransform;
                    if (rt != null)
                    {
                        float diameter = isSelected ? 20f : 16f;
                        rt.sizeDelta = new Vector2(diameter, diameter);
                    }
                }
            }
        }

        public void ApplyProceduralSprites()
        {
            ReleaseRuntimeSprites();

            _dotSprite = CreateCircleSprite(64, 64);

            if (equippedBadgeImage != null)
            {
                equippedBadgeImage.sprite = CreateRoundedRectSprite(
                    180,
                    38,
                    8f,
                    new Color32(34, 138, 68, 235),
                    new Color32(106, 224, 142, 255),
                    1.5f);
                equippedBadgeImage.type = Image.Type.Simple;
            }

            if (silhouetteImages != null && silhouetteImages.Length > 0)
            {
                Sprite silSprite = CreateSilhouetteSprite(180, 180);
                for (int i = 0; i < silhouetteImages.Length; i++)
                {
                    if (silhouetteImages[i] != null)
                    {
                        silhouetteImages[i].sprite = silSprite;
                        silhouetteImages[i].type = Image.Type.Simple;
                        silhouetteImages[i].preserveAspect = true;
                    }
                }
            }

            if (padlockImages != null && padlockImages.Length > 0)
            {
                Sprite lockSprite = CreatePadlockSprite(96, 96);
                for (int i = 0; i < padlockImages.Length; i++)
                {
                    if (padlockImages[i] != null)
                    {
                        padlockImages[i].sprite = lockSprite;
                        padlockImages[i].type = Image.Type.Simple;
                        padlockImages[i].preserveAspect = true;
                    }
                }
            }

            if (paginationDotImages != null)
            {
                for (int i = 0; i < paginationDotImages.Length; i++)
                {
                    if (paginationDotImages[i] != null)
                    {
                        paginationDotImages[i].sprite = _dotSprite;
                        paginationDotImages[i].type = Image.Type.Simple;
                    }
                }
            }
        }

        private Sprite RegisterTexture(Texture2D tex)
        {
            tex.hideFlags = HideFlags.DontSave;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply(false, false);

            var sprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, 0.5f),
                100f);
            sprite.hideFlags = HideFlags.DontSave;

            _runtimeTextures.Add(tex);
            _runtimeSprites.Add(sprite);
            return sprite;
        }

        private void ReleaseRuntimeSprites()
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
            _dotSprite = null;
        }

        private Sprite CreateCircleSprite(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];
            float cx = w * 0.5f;
            float cy = h * 0.5f;
            float r = Mathf.Min(cx, cy) - 1.5f;

            for (int y = 0; y < h; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy) - r;
                    float alpha = Mathf.Clamp01(0.75f - dist);
                    pixels[y * w + x] = alpha > 0f
                        ? (Color32)new Color(1f, 1f, 1f, alpha)
                        : new Color32(0, 0, 0, 0);
                }
            }

            tex.SetPixels32(pixels);
            return RegisterTexture(tex);
        }

        private Sprite CreateRoundedRectSprite(int w, int h, float radius, Color fill, Color border, float borderPx)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];
            float halfW = w * 0.5f;
            float halfH = h * 0.5f;
            float r = Mathf.Clamp(radius, 0f, Mathf.Min(halfW, halfH) - 0.5f);
            float innerW = halfW - r;
            float innerH = halfH - r;

            for (int y = 0; y < h; y++)
            {
                float py = Mathf.Abs((y + 0.5f) - halfH) - innerH;
                float qy = Mathf.Max(py, 0f);
                for (int x = 0; x < w; x++)
                {
                    float px = Mathf.Abs((x + 0.5f) - halfW) - innerW;
                    float qx = Mathf.Max(px, 0f);
                    float dist = Mathf.Sqrt(qx * qx + qy * qy) + Mathf.Min(Mathf.Max(px, py), 0f) - r;
                    float outerAlpha = Mathf.Clamp01(0.5f - dist);
                    if (outerAlpha <= 0f)
                    {
                        pixels[y * w + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color finalCol = fill;
                    if (borderPx > 0f)
                    {
                        float bMix = Mathf.Clamp01(0.5f - (-borderPx - dist));
                        finalCol = Color.Lerp(fill, border, bMix);
                    }
                    finalCol.a *= outerAlpha;
                    pixels[y * w + x] = finalCol;
                }
            }

            tex.SetPixels32(pixels);
            return RegisterTexture(tex);
        }

        private Sprite CreateSilhouetteSprite(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];
            Color bodyColor = new Color32(82, 82, 92, 210);

            for (int y = 0; y < h; y++)
            {
                float ny = (y + 0.5f) / h;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f) / w;

                    float dxH = nx - 0.5f;
                    float dyH = ny - 0.72f;
                    float distHead = Mathf.Sqrt(dxH * dxH + dyH * dyH) - 0.175f;

                    float dxS = (nx - 0.5f) / 0.36f;
                    float dyS = (ny - 0.14f) / 0.34f;
                    float distShoulders = (Mathf.Sqrt(dxS * dxS + dyS * dyS) - 1f) * 0.34f;
                    if (ny < 0.08f) distShoulders = Mathf.Max(distShoulders, 0.08f - ny);

                    float dist = Mathf.Min(distHead, distShoulders);
                    float alpha = Mathf.Clamp01((0.015f - dist) / 0.03f);
                    if (alpha > 0f)
                    {
                        Color c = bodyColor;
                        c.a *= alpha;
                        pixels[y * w + x] = c;
                    }
                    else
                    {
                        pixels[y * w + x] = new Color32(0, 0, 0, 0);
                    }
                }
            }

            tex.SetPixels32(pixels);
            return RegisterTexture(tex);
        }

        private Sprite CreatePadlockSprite(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];
            Color goldTop = new Color32(238, 202, 114, 255);
            Color goldBot = new Color32(194, 148, 66, 255);
            Color keyholeCol = new Color32(34, 28, 20, 255);

            for (int y = 0; y < h; y++)
            {
                float ny = (y + 0.5f) / h;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f) / w;

                    float sx = nx - 0.5f;
                    float sy = Mathf.Max(ny - 0.62f, 0f);
                    float shackleRing = Mathf.Abs(Mathf.Sqrt(sx * sx + sy * sy) - 0.17f) - 0.042f;
                    if (ny < 0.50f) shackleRing = 1f;

                    float bx = Mathf.Abs(nx - 0.5f) - 0.22f;
                    float by = Mathf.Abs(ny - 0.33f) - 0.15f;
                    float bodyDist = Mathf.Sqrt(Mathf.Max(bx, 0f) * Mathf.Max(bx, 0f) + Mathf.Max(by, 0f) * Mathf.Max(by, 0f))
                                     + Mathf.Min(Mathf.Max(bx, by), 0f) - 0.06f;

                    float dist = Mathf.Min(shackleRing, bodyDist);
                    float alpha = Mathf.Clamp01((0.012f - dist) / 0.024f);
                    if (alpha <= 0f)
                    {
                        pixels[y * w + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float khCircle = Mathf.Sqrt((nx - 0.5f) * (nx - 0.5f) + (ny - 0.37f) * (ny - 0.37f)) - 0.052f;
                    float khSlotX = Mathf.Abs(nx - 0.5f) - 0.024f;
                    float khSlotY = Mathf.Abs(ny - 0.28f) - 0.065f;
                    float khSlot = Mathf.Max(khSlotX, khSlotY);
                    float khDist = Mathf.Min(khCircle, khSlot);

                    float khMask = Mathf.Clamp01((0.010f - khDist) / 0.020f);
                    Color baseCol = Color.Lerp(goldBot, goldTop, Mathf.Clamp01(ny));
                    Color finalCol = Color.Lerp(baseCol, keyholeCol, khMask);
                    finalCol.a *= alpha;
                    pixels[y * w + x] = finalCol;
                }
            }

            tex.SetPixels32(pixels);
            return RegisterTexture(tex);
        }
    }
}
