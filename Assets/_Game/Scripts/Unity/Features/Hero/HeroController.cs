using System.Collections.Generic;
using System.Globalization;
using RPGWaifuPluzze.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Controls the Hero screen (Hero.unity): manages tabs (Anh hùng / Đội hình / Nâng cấp / Kỹ năng),
    /// shared header & detail stage, back-button tab behavior, camera/hero framing per tab,
    /// drag-rotate toggling, and crisp procedural sprites for cards, formation, upgrade, and skills UI.
    /// </summary>
    [ExecuteAlways]
    public class HeroController : MonoBehaviour
    {
        private static readonly Color GoldColor = new Color32(0xDE, 0xBA, 0x6A, 255);
        private static readonly Color MutedTabColor = new Color32(0xBD, 0xB4, 0xA2, 255);

        [Header("Scene References")]
        [SerializeField] private SceneNavigator sceneNavigator;
        [SerializeField] private Camera mainCamera;
        [SerializeField] private Transform heroRoot;
        [SerializeField] private GameObject heroDragZone;
        [SerializeField] private GameObject currencyPillsRoot;
        [SerializeField] private GameObject heroTabContent;
        [SerializeField] private GameObject formationTabContent;
        [SerializeField] private GameObject detailStageContent;
        [SerializeField] private GameObject upgradeTabContent;
        [SerializeField] private GameObject skillsTabContent;
        [SerializeField] private TMP_Text headerTitleText;
        [SerializeField] private RectTransform tabBarRect;
        [SerializeField] private Button backButton;
        [SerializeField] private Button outfitButton;
        [SerializeField] private Button expandStatsButton;
        [SerializeField] private Button[] tabButtons;
        [SerializeField] private Button[] heroCardButtons;
        [SerializeField] private Sprite tabActiveSprite;
        [SerializeField] private Sprite tabInactiveSprite;

        [Header("Tab Camera & Hero Framing")]
        [SerializeField] private Vector3 heroTabCameraPos = new Vector3(0f, 0.50f, 9.20f);
        [SerializeField] private Vector3 heroTabCameraEuler = new Vector3(12f, 180f, 0f);
        [SerializeField] private float heroTabCameraFov = 55f;
        [SerializeField] private Vector3 heroTabHeroPos = Vector3.zero;
        [SerializeField] private Vector3 heroTabHeroEuler = Vector3.zero;

        [SerializeField] private Vector3 formationTabCameraPos = new Vector3(0f, 0.45f, 8.20f);
        [SerializeField] private Vector3 formationTabCameraEuler = new Vector3(11f, 180f, 0f);
        [SerializeField] private float formationTabCameraFov = 55f;
        [SerializeField] private Vector3 formationTabHeroPos = new Vector3(-0.42f, -0.55f, 0f);
        [SerializeField] private Vector3 formationTabHeroEuler = Vector3.zero;

        [SerializeField] private Vector3 detailTabCameraPos = new Vector3(0f, 0.40f, 8.15f);
        [SerializeField] private Vector3 detailTabCameraEuler = new Vector3(11f, 180f, 0f);
        [SerializeField] private float detailTabCameraFov = 55f;
        [SerializeField] private Vector3 detailTabHeroPos = new Vector3(0f, -0.56f, 0f);
        [SerializeField] private Vector3 detailTabHeroEuler = Vector3.zero;

        [Header("Formation Display-Only Buttons")]
        [SerializeField] private Button formationStageSlot2Button;
        [SerializeField] private Button formationCard1Button;
        [SerializeField] private Button formationCard2Button;

        [Header("Upgrade Display-Only Buttons")]
        [SerializeField] private Button upgradeLevel1Button;
        [SerializeField] private Button upgradeLevel5Button;

        [Header("Skills Display-Only Buttons")]
        [SerializeField] private Button[] skillSlotButtons;
        [SerializeField] private Button skillUpgradeButton;

        [Header("Stats Panel (B27)")]
        [SerializeField] private RectTransform expandStatsChevron;
        [SerializeField] private GameObject statsPanelRoot;
        [SerializeField] private GameObject heroGridObject;
        [SerializeField] private GameObject heroHintObject;

        [Header("Procedural Card & HUD Graphics")]
        [SerializeField] private Image[] silhouetteImages;
        [SerializeField] private Image[] padlockImages;
        [SerializeField] private Image[] starImages;
        [SerializeField] private Image expTrackImage;
        [SerializeField] private Image expFillImage;
        [SerializeField] private Image equippedBadgeImage;

        [Header("Procedural Formation Graphics")]
        [SerializeField] private Image formationRingImage;
        [SerializeField] private Image formationPlusCircleImage;
        [SerializeField] private Image formationCard2PlusImage;
        [SerializeField] private Image badgeMainImage;
        [SerializeField] private Image badgeSupportImage;

        [Header("Procedural Detail & Upgrade Graphics")]
        [SerializeField] private Image detailPowerIconImage;
        [SerializeField] private Image upgradeLevelArrowImage;
        [SerializeField] private Image[] upgradeStatArrowImages;
        [SerializeField] private Image upgradeExpTrackImage;
        [SerializeField] private Image upgradeExpFillImage;
        [SerializeField] private Image materialPotionSmallImage;
        [SerializeField] private Image materialPotionLargeImage;
        [SerializeField] private Image materialFireStoneImage;

        [Header("Procedural Skills Graphics")]
        [SerializeField] private Image[] skillCircleMaskImages;
        [SerializeField] private Image skillSelectedGlowImage;
        [SerializeField] private Image skillSelectedBorderImage;
        [SerializeField] private Image[] skillUnselectedBorderImages;
        [SerializeField] private Image skillLockedBorderImage;
        [SerializeField] private Image skillLockedPadlockImage;
        [SerializeField] private Image skillBookImage;
        [SerializeField] private Image skillUpgradeNotifyDotImage;

        [SerializeField] private int activeTabIndex;

        [Header("Costume 3D Assets (0=Vari05, 1=Cos20Advance, 2=Cos21Ash)")]
        [SerializeField] private GameObject currentHeroModel;
        [SerializeField] private RuntimeAnimatorController heroAnimatorController;
        [SerializeField] private GameObject facialPrefab;
        [SerializeField] private CostumeConfig[] costumes;

        [Header("Data Binding (D04)")]
        [SerializeField] private HeroConfig heroConfig;
        [SerializeField] private TMP_Text[] heroNameTexts;
        [SerializeField] private TMP_Text[] heroClassTexts;
        [SerializeField] private TMP_Text[] heroLevelTexts;
        [SerializeField] private TMP_Text heroSubText;
        [SerializeField] private TMP_Text levelCurText;
        [SerializeField] private TMP_Text statsPowerText;
        [SerializeField] private TMP_Text statHpText;
        [SerializeField] private TMP_Text statManaText;
        [SerializeField] private TMP_Text statAtkText;
        [SerializeField] private TMP_Text statDefText;
        [SerializeField] private TMP_Text[] statValueTexts;
        [SerializeField] private TMP_Text[] skillNameTexts;
        [SerializeField] private TMP_Text[] skillLevelTexts;
        [SerializeField] private Image[] skillIconImages;
        [SerializeField] private TMP_Text skillTitleText;
        [SerializeField] private TMP_Text skillTypeText;
        [SerializeField] private TMP_Text skillDescText;
        [SerializeField] private TMP_Text skillCooldownText;
        [SerializeField] private TMP_Text skillEnergyText;
        [SerializeField] private TMP_Text skillLockDescText;
        [SerializeField] private TMP_Text goldValueText;
        [SerializeField] private TMP_Text gemValueText;

        private static bool _persistedStatsExpanded;
        private bool _isStatsExpanded;
        private int _selectedSkillIndex;
        private Sprite _selectedSkillRingSprite;
        private Sprite _unselectedSkillRingSprite;
        private Sprite _lockedSkillRingSprite;

        private readonly List<Texture2D> _runtimeTextures = new List<Texture2D>();
        private readonly List<Sprite> _runtimeSprites = new List<Sprite>();

        public int ActiveTabIndex => activeTabIndex;
        public Transform HeroRoot => heroRoot;
        public GameObject HeroDragZone => heroDragZone;
        public GameObject CurrencyPillsRoot => currencyPillsRoot;
        public GameObject HeroTabContent => heroTabContent;
        public GameObject FormationTabContent => formationTabContent;
        public GameObject DetailStageContent => detailStageContent;
        public GameObject UpgradeTabContent => upgradeTabContent;
        public GameObject SkillsTabContent => skillsTabContent;
        public TMP_Text HeaderTitleText => headerTitleText;
        public RectTransform TabBarRect => tabBarRect;
        public Button BackButton => backButton;
        public Button OutfitButton => outfitButton;
        public Button ExpandStatsButton => expandStatsButton;
        public Button[] TabButtons => tabButtons;
        public Button[] HeroCardButtons => heroCardButtons;
        public Button FormationStageSlot2Button => formationStageSlot2Button;
        public Button FormationCard1Button => formationCard1Button;
        public Button FormationCard2Button => formationCard2Button;
        public Button UpgradeLevel1Button => upgradeLevel1Button;
        public Button UpgradeLevel5Button => upgradeLevel5Button;
        public Button[] SkillSlotButtons => skillSlotButtons;
        public Button SkillUpgradeButton => skillUpgradeButton;
        public RectTransform ExpandStatsChevron => expandStatsChevron;
        public GameObject StatsPanelRoot => statsPanelRoot;
        public bool IsStatsExpanded => _isStatsExpanded;

        private void OnEnable()
        {
            ApplyProceduralSprites();
        }

        private void Start()
        {
            if (Application.isPlaying)
            {
                _isStatsExpanded = _persistedStatsExpanded;
                SelectTab(activeTabIndex);

                if (heroRoot != null && costumes != null && costumes.Length > 0)
                {
                    if (GameRoot.Instance == null || GameRoot.Instance.HeroFactory == null)
                    {
                        Debug.LogError("[HeroController] GameRoot/HeroFactory is missing; worn costume was not applied.", this);
                    }
                    else
                    {
                        GameObject wornModel = GameRoot.Instance.HeroFactory.CreateWorn(HeroFactory.RebelClauseId, heroRoot, currentHeroModel, heroAnimatorController, facialPrefab, costumes);
                        if (wornModel != null)
                        {
                            currentHeroModel = wornModel;
                        }
                    }
                }

                RefreshHeroFromConfig();

                if (skillSlotButtons != null)
                {
                    for (int i = 0; i < skillSlotButtons.Length; i++)
                    {
                        if (skillSlotButtons[i] == null) continue;
                        int capturedIndex = i;
                        skillSlotButtons[i].onClick.AddListener(() => SelectSkill(capturedIndex));
                    }
                }
            }
        }

        private void OnDestroy()
        {
            ReleaseRuntimeSprites();
        }

        public void SelectHeroTab() => SelectTab(0);
        public void SelectFormationTab() => SelectTab(1);
        public void SelectUpgradeTab() => SelectTab(2);
        public void SelectSkillsTab() => SelectTab(3);

        public void SelectTab(int tabIndex)
        {
            // B25: all 4 tabs (0 Anh hùng, 1 Đội hình, 2 Nâng cấp, 3 Kỹ năng) are active.
            if (tabIndex < 0 || tabIndex > 3)
            {
                return;
            }

            activeTabIndex = tabIndex;
            bool isHeroTab = (tabIndex == 0);
            bool isFormationTab = (tabIndex == 1);
            bool isUpgradeTab = (tabIndex == 2);
            bool isSkillsTab = (tabIndex == 3);
            bool isDetailTab = (tabIndex == 2 || tabIndex == 3);

            if (heroTabContent != null) heroTabContent.SetActive(isHeroTab);
            if (formationTabContent != null) formationTabContent.SetActive(isFormationTab);
            if (detailStageContent != null) detailStageContent.SetActive(isDetailTab);
            if (upgradeTabContent != null) upgradeTabContent.SetActive(isUpgradeTab);
            if (skillsTabContent != null) skillsTabContent.SetActive(isSkillsTab);

            // Pills visible on Anh hùng / Nâng cấp / Kỹ năng; hidden on Đội hình.
            if (currencyPillsRoot != null) currencyPillsRoot.SetActive(!isFormationTab);
            // Drag rotate only active on Anh hùng.
            if (heroDragZone != null) heroDragZone.SetActive(isHeroTab);

            if (headerTitleText != null)
            {
                headerTitleText.text = tabIndex switch
                {
                    2 => "NÂNG CẤP",
                    3 => "KỸ NĂNG",
                    _ => "ANH HÙNG"
                };
            }

            if (tabBarRect != null)
            {
                Vector2 pos = tabBarRect.anchoredPosition;
                pos.y = 0f;
                tabBarRect.anchoredPosition = pos;
            }

            if (mainCamera != null)
            {
                Vector3 camPos = isHeroTab ? heroTabCameraPos : (isFormationTab ? formationTabCameraPos : detailTabCameraPos);
                Vector3 camEuler = isHeroTab ? heroTabCameraEuler : (isFormationTab ? formationTabCameraEuler : detailTabCameraEuler);
                float camFov = isHeroTab ? heroTabCameraFov : (isFormationTab ? formationTabCameraFov : detailTabCameraFov);

                mainCamera.transform.position = camPos;
                mainCamera.transform.rotation = Quaternion.Euler(camEuler);
                mainCamera.fieldOfView = camFov;
            }

            if (heroRoot != null)
            {
                Vector3 hPos = isHeroTab ? heroTabHeroPos : (isFormationTab ? formationTabHeroPos : detailTabHeroPos);
                Vector3 hEuler = isHeroTab ? heroTabHeroEuler : (isFormationTab ? formationTabHeroEuler : detailTabHeroEuler);
                heroRoot.position = hPos;
                heroRoot.rotation = Quaternion.Euler(hEuler);
            }

            UpdateTabVisuals();
            ApplyStatsPanelState();
        }

        public void ToggleStatsPanel()
        {
            SetStatsExpanded(!_isStatsExpanded);
        }

        public void SetStatsExpanded(bool expanded)
        {
            _isStatsExpanded = expanded;
            _persistedStatsExpanded = expanded;
            ApplyStatsPanelState();
        }

        private void ApplyStatsPanelState()
        {
            bool showExpandedOnHero = (activeTabIndex == 0) && _isStatsExpanded;

            if (statsPanelRoot != null)
            {
                statsPanelRoot.SetActive(_isStatsExpanded);
            }

            if (heroGridObject != null)
            {
                heroGridObject.SetActive(!_isStatsExpanded);
            }

            if (heroHintObject != null)
            {
                heroHintObject.SetActive(!_isStatsExpanded);
            }

            if (tabBarRect != null)
            {
                tabBarRect.gameObject.SetActive(!showExpandedOnHero);
            }

            if (expandStatsChevron != null)
            {
                expandStatsChevron.localEulerAngles = new Vector3(0f, 0f, _isStatsExpanded ? 180f : 0f);
            }
        }

        public void OnBackClicked()
        {
            // On Đội hình / Nâng cấp / Kỹ năng -> return to tab Anh hùng; on Anh hùng -> return to MainHall.
            if (activeTabIndex != 0)
            {
                SelectTab(0);
                return;
            }

            _persistedStatsExpanded = false;
            if (sceneNavigator != null)
            {
                sceneNavigator.OpenMainHall();
            }
        }

        private void UpdateTabVisuals()
        {
            if (tabButtons == null) return;
            for (int i = 0; i < tabButtons.Length; i++)
            {
                if (tabButtons[i] == null) continue;
                bool isActive = (i == activeTabIndex);

                Image img = tabButtons[i].GetComponent<Image>();
                if (img != null)
                {
                    if (isActive && tabActiveSprite != null) img.sprite = tabActiveSprite;
                    else if (!isActive && tabInactiveSprite != null) img.sprite = tabInactiveSprite;
                }

                TMP_Text label = tabButtons[i].GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    label.color = isActive ? GoldColor : MutedTabColor;
                }
            }
        }

        public static string FormatSkillLevel(SkillConfig skill)
        {
            if (skill == null) return "";
            return skill.isPassive ? "Bị động" : $"Lv.{skill.level}/{skill.maxLevel}";
        }

        public static string FormatStatValue(int index, HeroConfig hero)
        {
            if (hero == null) return "";
            return index switch
            {
                0 => $"{hero.hp}",
                1 => $"{hero.mana}",
                2 => $"{hero.attack}",
                3 => $"{hero.defense}",
                4 => $"{hero.speed}",
                5 => $"{hero.critRate}%",
                6 => $"{hero.critDamage}%",
                7 => $"{hero.dodge}%",
                8 => $"{hero.accuracy}%",
                _ => ""
            };
        }

        public static string FormatPower(int power)
        {
            return $"Lực chiến: {power.ToString("N0", CultureInfo.InvariantCulture)}";
        }

        public static string FormatSkillCooldown(SkillConfig skill)
        {
            if (skill == null || skill.cooldownSeconds <= 0) return "";
            return $"Hồi chiêu: {skill.cooldownSeconds}s";
        }

        public static string FormatSkillEnergy(SkillConfig skill)
        {
            if (skill == null || skill.energyCost <= 0) return "";
            return $"Năng lượng: <color=#DEBA6A>{skill.energyCost} {skill.energyKind}</color>";
        }

        public static string ApplySkillDescColors(string plainDescription)
        {
            if (string.IsNullOrEmpty(plainDescription)) return "";
            string result = plainDescription;
            result = result.Replace("180% -> 210%", "<color=#4CE07A>180% -> 210%</color>");
            result = result.Replace("sát thương Kiếm lên", "sát thương <color=#F0786E>Kiếm</color> lên");
            result = result.Replace("trong 3 lượt", "trong <color=#F5A623>3</color> lượt");
            return result;
        }

        private void RefreshHeroFromConfig()
        {
            if (heroConfig == null)
            {
                Debug.LogError("[HeroController] HeroConfig is not assigned.", this);
                return;
            }

            int level = 1;
            PlayerSaveData save = GameRoot.Instance != null ? GameRoot.Instance.SaveData : null;
            if (save != null && save.heroes != null && save.heroes.ownedHeroes != null)
            {
                HeroSaveData found = null;
                for (int i = 0; i < save.heroes.ownedHeroes.Count; i++)
                {
                    if (save.heroes.ownedHeroes[i] != null && save.heroes.ownedHeroes[i].heroId == heroConfig.heroId)
                    {
                        found = save.heroes.ownedHeroes[i];
                        break;
                    }
                }
                if (found == null && !string.IsNullOrEmpty(save.heroes.activeHeroId))
                {
                    for (int i = 0; i < save.heroes.ownedHeroes.Count; i++)
                    {
                        if (save.heroes.ownedHeroes[i] != null && save.heroes.ownedHeroes[i].heroId == save.heroes.activeHeroId)
                        {
                            found = save.heroes.ownedHeroes[i];
                            break;
                        }
                    }
                }
                if (found != null)
                {
                    level = found.level;
                }
                else
                {
                    Debug.LogError($"[HeroController] HeroSaveData not found for '{heroConfig.heroId}'; defaulting level to 1.", this);
                }
            }
            else
            {
                Debug.LogWarning("[HeroController] SaveData.heroes is not available; defaulting level to 1.", this);
            }

            SetTextArray(heroNameTexts, heroConfig.displayName, nameof(heroNameTexts));
            SetTextArray(heroClassTexts, heroConfig.heroClass, nameof(heroClassTexts));
            SetTextArray(heroLevelTexts, $"Cấp {level} / {heroConfig.maxLevel}", nameof(heroLevelTexts));
            SetTextSingle(heroSubText, $"{heroConfig.heroClass} • Cấp {level}", nameof(heroSubText));
            SetTextSingle(levelCurText, $"Cấp {level}", nameof(levelCurText));
            SetTextSingle(statsPowerText, FormatPower(heroConfig.power), nameof(statsPowerText));

            SetTextSingle(statHpText, $"HP {heroConfig.hp}", nameof(statHpText));
            SetTextSingle(statManaText, $"Mana {heroConfig.mana}", nameof(statManaText));
            SetTextSingle(statAtkText, $"Công {heroConfig.attack}", nameof(statAtkText));
            SetTextSingle(statDefText, $"Thủ {heroConfig.defense}", nameof(statDefText));

            if (statValueTexts != null && statValueTexts.Length == 9)
            {
                for (int i = 0; i < 9; i++)
                {
                    if (statValueTexts[i] != null)
                    {
                        statValueTexts[i].text = FormatStatValue(i, heroConfig);
                    }
                }
            }
            else
            {
                Debug.LogError("[HeroController] statValueTexts must have 9 elements.", this);
                return;
            }

            if (save != null && save.player != null)
            {
                SetTextSingle(goldValueText, save.player.gold.ToString(), nameof(goldValueText));
                SetTextSingle(gemValueText, save.player.gems.ToString(), nameof(gemValueText));
            }
            else
            {
                Debug.LogWarning("[HeroController] SaveData.player is not available; keeping scene currency text.", this);
            }

            if (heroConfig.skills != null && heroConfig.skills.Count == 4 &&
                skillNameTexts != null && skillNameTexts.Length == 4 &&
                skillLevelTexts != null && skillLevelTexts.Length == 4 &&
                skillIconImages != null && skillIconImages.Length == 4)
            {
                for (int i = 0; i < 4; i++)
                {
                    SkillConfig sk = heroConfig.skills[i];
                    if (sk == null) continue;
                    if (skillNameTexts[i] != null) skillNameTexts[i].text = sk.displayName.ToUpperInvariant();
                    if (skillLevelTexts[i] != null) skillLevelTexts[i].text = FormatSkillLevel(sk);
                    if (skillIconImages[i] != null)
                    {
                        if (sk.icon != null)
                        {
                            skillIconImages[i].sprite = sk.icon;
                        }
                        else
                        {
                            Debug.LogWarning($"[HeroController] Skill '{sk.skillId}' has null icon; keeping scene sprite.", this);
                        }
                    }
                }
            }
            else
            {
                Debug.LogError("[HeroController] Skills config or skill UI arrays do not have 4 elements.", this);
                return;
            }

            SelectSkill(0);
        }

        public void SelectSkill(int index)
        {
            if (heroConfig == null || heroConfig.skills == null || index < 0 || index >= heroConfig.skills.Count)
            {
                Debug.LogWarning($"[HeroController] SelectSkill index {index} out of range.", this);
                return;
            }

            _selectedSkillIndex = index;
            SkillConfig skill = heroConfig.skills[index];
            if (skill == null) return;

            SetTextSingle(skillTitleText, skill.displayName.ToUpperInvariant(), nameof(skillTitleText));
            SetTextSingle(skillTypeText, string.IsNullOrEmpty(skill.skillType) ? "" : skill.skillType, nameof(skillTypeText));
            SetTextSingle(skillDescText, ApplySkillDescColors(skill.description), nameof(skillDescText));
            SetTextSingle(skillCooldownText, FormatSkillCooldown(skill), nameof(skillCooldownText));
            SetTextSingle(skillEnergyText, FormatSkillEnergy(skill), nameof(skillEnergyText));

            // Slot 3 (Lac Hong) holds skillLockedPadlockImage and skillLockDescText directly in Hero.unity.
            if (heroConfig.skills.Count > 3 && heroConfig.skills[3] != null)
            {
                bool slot3Locked = heroConfig.skills[3].isPassive;
                if (skillLockedPadlockImage != null)
                {
                    skillLockedPadlockImage.gameObject.SetActive(slot3Locked);
                }
                if (skillLockDescText != null)
                {
                    skillLockDescText.text = slot3Locked ? heroConfig.skills[3].unlockText : "";
                    skillLockDescText.gameObject.SetActive(slot3Locked);
                }
            }

            // Move SelectedGlow under the selected skill slot and update all 4 border ring sprites.
            if (skillSelectedGlowImage != null && skillSlotButtons != null && index < skillSlotButtons.Length && skillSlotButtons[index] != null)
            {
                skillSelectedGlowImage.transform.SetParent(skillSlotButtons[index].transform, false);
                skillSelectedGlowImage.transform.SetAsFirstSibling();
                skillSelectedGlowImage.gameObject.SetActive(true);
            }

            for (int i = 0; i < heroConfig.skills.Count; i++)
            {
                Image borderImg = GetSkillBorderImage(i);
                if (borderImg == null) continue;
                if (i == _selectedSkillIndex && _selectedSkillRingSprite != null)
                {
                    borderImg.sprite = _selectedSkillRingSprite;
                }
                else if (heroConfig.skills[i] != null && heroConfig.skills[i].isPassive && _lockedSkillRingSprite != null)
                {
                    borderImg.sprite = _lockedSkillRingSprite;
                }
                else if (_unselectedSkillRingSprite != null)
                {
                    borderImg.sprite = _unselectedSkillRingSprite;
                }
            }
        }

        private Image GetSkillBorderImage(int slotIndex)
        {
            return slotIndex switch
            {
                0 => skillSelectedBorderImage,
                1 => (skillUnselectedBorderImages != null && skillUnselectedBorderImages.Length > 0) ? skillUnselectedBorderImages[0] : null,
                2 => (skillUnselectedBorderImages != null && skillUnselectedBorderImages.Length > 1) ? skillUnselectedBorderImages[1] : null,
                3 => skillLockedBorderImage,
                _ => null
            };
        }

        private void SetTextArray(TMP_Text[] targets, string value, string fieldName)
        {
            if (targets == null || targets.Length == 0)
            {
                Debug.LogWarning($"[HeroController] Field '{fieldName}' is null or empty.", this);
                return;
            }
            for (int i = 0; i < targets.Length; i++)
            {
                if (targets[i] != null) targets[i].text = value;
            }
        }

        private void SetTextSingle(TMP_Text target, string value, string fieldName)
        {
            if (target == null)
            {
                Debug.LogWarning($"[HeroController] Field '{fieldName}' is not assigned.", this);
                return;
            }
            target.text = value;
        }

        public void ConfigureFormationTab(
            SceneNavigator nav,
            Camera cam,
            GameObject dragZone,
            GameObject pillsRoot,
            GameObject heroContent,
            GameObject formationContent,
            Sprite activeTabSpr,
            Sprite inactiveTabSpr,
            Vector3 formCamPos,
            Vector3 formCamEuler,
            float formCamFov,
            Vector3 formHeroPos,
            Vector3 formHeroEuler,
            Button stageSlot2Btn,
            Button card1Btn,
            Button card2Btn,
            Image ringImg,
            Image plusCircleImg,
            Image card2PlusImg,
            Image mainBadgeImg,
            Image supportBadgeImg)
        {
            sceneNavigator = nav;
            mainCamera = cam;
            heroDragZone = dragZone;
            currencyPillsRoot = pillsRoot;
            heroTabContent = heroContent;
            formationTabContent = formationContent;
            tabActiveSprite = activeTabSpr;
            tabInactiveSprite = inactiveTabSpr;

            formationTabCameraPos = formCamPos;
            formationTabCameraEuler = formCamEuler;
            formationTabCameraFov = formCamFov;
            formationTabHeroPos = formHeroPos;
            formationTabHeroEuler = formHeroEuler;

            formationStageSlot2Button = stageSlot2Btn;
            formationCard1Button = card1Btn;
            formationCard2Button = card2Btn;

            formationRingImage = ringImg;
            formationPlusCircleImage = plusCircleImg;
            formationCard2PlusImage = card2PlusImg;
            badgeMainImage = mainBadgeImg;
            badgeSupportImage = supportBadgeImg;

            ApplyProceduralSprites();
        }

        public void ConfigureUpgradeTab(
            TMP_Text headerTitle,
            RectTransform tabBar,
            GameObject detailStage,
            GameObject upgradeContent,
            Vector3 detCamPos,
            Vector3 detCamEuler,
            float detCamFov,
            Vector3 detHeroPos,
            Vector3 detHeroEuler,
            Button level1Btn,
            Button level5Btn,
            Image powerIconImg,
            Image levelArrowImg,
            Image[] statArrowImgs,
            Image upgExpTrackImg,
            Image upgExpFillImg,
            Image potionSmallImg,
            Image potionLargeImg,
            Image fireStoneImg)
        {
            headerTitleText = headerTitle;
            tabBarRect = tabBar;
            detailStageContent = detailStage;
            upgradeTabContent = upgradeContent;

            detailTabCameraPos = detCamPos;
            detailTabCameraEuler = detCamEuler;
            detailTabCameraFov = detCamFov;
            detailTabHeroPos = detHeroPos;
            detailTabHeroEuler = detHeroEuler;

            upgradeLevel1Button = level1Btn;
            upgradeLevel5Button = level5Btn;

            detailPowerIconImage = powerIconImg;
            upgradeLevelArrowImage = levelArrowImg;
            upgradeStatArrowImages = statArrowImgs;
            upgradeExpTrackImage = upgExpTrackImg;
            upgradeExpFillImage = upgExpFillImg;
            materialPotionSmallImage = potionSmallImg;
            materialPotionLargeImage = potionLargeImg;
            materialFireStoneImage = fireStoneImg;

            ApplyProceduralSprites();
        }

        public void ConfigureSkillsTab(
            GameObject skillsContent,
            Button[] slotButtons,
            Button upgradeSkillBtn,
            Image[] circleMasks,
            Image selectedGlow,
            Image selectedBorder,
            Image[] unselectedBorders,
            Image lockedBorder,
            Image lockedPadlock,
            Image bookImg,
            Image notifyDotImg)
        {
            skillsTabContent = skillsContent;
            skillSlotButtons = slotButtons;
            skillUpgradeButton = upgradeSkillBtn;
            skillCircleMaskImages = circleMasks;
            skillSelectedGlowImage = selectedGlow;
            skillSelectedBorderImage = selectedBorder;
            skillUnselectedBorderImages = unselectedBorders;
            skillLockedBorderImage = lockedBorder;
            skillLockedPadlockImage = lockedPadlock;
            skillBookImage = bookImg;
            skillUpgradeNotifyDotImage = notifyDotImg;

            ApplyProceduralSprites();
        }

        public void SetReferences(
            Transform hero,
            Button back,
            Button outfit,
            Button expandStats,
            Button[] tabs,
            Button[] cards,
            Image[] silhouettes,
            Image[] padlocks,
            Image[] stars,
            Image expTrack,
            Image expFill,
            Image equippedBadge)
        {
            heroRoot = hero;
            backButton = back;
            outfitButton = outfit;
            expandStatsButton = expandStats;
            tabButtons = tabs;
            heroCardButtons = cards;
            silhouetteImages = silhouettes;
            padlockImages = padlocks;
            starImages = stars;
            expTrackImage = expTrack;
            expFillImage = expFill;
            equippedBadgeImage = equippedBadge;
            activeTabIndex = 0;
            ApplyProceduralSprites();
        }

        public void ApplyProceduralSprites()
        {
            ReleaseRuntimeSprites();

            if (silhouetteImages != null && silhouetteImages.Length > 0)
            {
                Sprite silSprite = CreateSilhouetteSprite(128, 128);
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

            if (starImages != null && starImages.Length > 0)
            {
                Sprite starSprite = CreateStarSprite(64, 64);
                for (int i = 0; i < starImages.Length; i++)
                {
                    if (starImages[i] != null)
                    {
                        starImages[i].sprite = starSprite;
                        starImages[i].type = Image.Type.Simple;
                        starImages[i].preserveAspect = true;
                    }
                }
            }

            if (expTrackImage != null)
            {
                Sprite trackSprite = CreateCapsuleSprite(200, 18, new Color32(28, 26, 36, 255), new Color32(60, 56, 72, 255), 1.5f);
                expTrackImage.sprite = trackSprite;
                expTrackImage.type = Image.Type.Simple;
            }

            if (expFillImage != null)
            {
                Sprite fillSprite = CreateCapsuleSprite(66, 14, new Color32(76, 212, 114, 255), new Color32(118, 240, 150, 255), 0f);
                expFillImage.sprite = fillSprite;
                expFillImage.type = Image.Type.Simple;
            }

            if (equippedBadgeImage != null)
            {
                Sprite badgeSprite = CreateRoundedRectSprite(124, 34, 8f, new Color32(34, 138, 68, 235), new Color32(106, 224, 142, 255), 1.5f);
                equippedBadgeImage.sprite = badgeSprite;
                equippedBadgeImage.type = Image.Type.Simple;
            }

            if (formationRingImage != null)
            {
                formationRingImage.sprite = CreateEllipseRingSprite(200, 60, 4f, GoldColor);
                formationRingImage.type = Image.Type.Simple;
            }

            if (formationPlusCircleImage != null)
            {
                formationPlusCircleImage.sprite = CreatePlusCircleSprite(96, 96, new Color32(16, 15, 22, 235), GoldColor, 3.5f);
                formationPlusCircleImage.type = Image.Type.Simple;
                formationPlusCircleImage.preserveAspect = true;
            }

            if (formationCard2PlusImage != null)
            {
                formationCard2PlusImage.sprite = CreatePlusGlyphSprite(96, 96, GoldColor);
                formationCard2PlusImage.type = Image.Type.Simple;
                formationCard2PlusImage.preserveAspect = true;
            }

            if (badgeMainImage != null)
            {
                badgeMainImage.sprite = CreateRoundedRectSprite(126, 38, 8f, new Color32(20, 92, 48, 255), GoldColor, 2f);
                badgeMainImage.type = Image.Type.Simple;
            }

            if (badgeSupportImage != null)
            {
                badgeSupportImage.sprite = CreateRoundedRectSprite(126, 38, 8f, new Color32(40, 38, 48, 255), new Color32(110, 110, 120, 255), 2f);
                badgeSupportImage.type = Image.Type.Simple;
            }

            if (detailPowerIconImage != null)
            {
                detailPowerIconImage.sprite = CreateCrossedSwordsSprite(96, 96);
                detailPowerIconImage.type = Image.Type.Simple;
                detailPowerIconImage.preserveAspect = true;
            }

            if (upgradeLevelArrowImage != null)
            {
                upgradeLevelArrowImage.sprite = CreateRightArrowSprite(128, 48, new Color32(82, 224, 122, 255), new Color32(44, 168, 82, 255));
                upgradeLevelArrowImage.type = Image.Type.Simple;
            }

            if (upgradeStatArrowImages != null && upgradeStatArrowImages.Length > 0)
            {
                Sprite smallArrow = CreateRightArrowSprite(72, 32, new Color32(82, 224, 122, 255), new Color32(44, 168, 82, 255));
                for (int i = 0; i < upgradeStatArrowImages.Length; i++)
                {
                    if (upgradeStatArrowImages[i] != null)
                    {
                        upgradeStatArrowImages[i].sprite = smallArrow;
                        upgradeStatArrowImages[i].type = Image.Type.Simple;
                    }
                }
            }

            if (upgradeExpTrackImage != null)
            {
                upgradeExpTrackImage.sprite = CreateCapsuleSprite(370, 32, new Color32(22, 20, 30, 255), new Color32(168, 142, 86, 170), 2f);
                upgradeExpTrackImage.type = Image.Type.Simple;
            }

            if (upgradeExpFillImage != null)
            {
                upgradeExpFillImage.sprite = CreateCapsuleSprite(122, 28, new Color32(68, 204, 108, 255), new Color32(118, 238, 150, 255), 0f);
                upgradeExpFillImage.type = Image.Type.Simple;
            }

            if (materialPotionSmallImage != null)
            {
                materialPotionSmallImage.sprite = CreateExpPotionSprite(192, 192, new Color32(66, 206, 96, 255), new Color32(32, 128, 56, 255));
                materialPotionSmallImage.type = Image.Type.Simple;
                materialPotionSmallImage.preserveAspect = true;
            }

            if (materialPotionLargeImage != null)
            {
                materialPotionLargeImage.sprite = CreateExpPotionSprite(192, 192, new Color32(224, 68, 56, 255), new Color32(142, 32, 28, 255));
                materialPotionLargeImage.type = Image.Type.Simple;
                materialPotionLargeImage.preserveAspect = true;
            }

            if (materialFireStoneImage != null)
            {
                materialFireStoneImage.sprite = CreateFireCrystalSprite(192, 192);
                materialFireStoneImage.type = Image.Type.Simple;
                materialFireStoneImage.preserveAspect = true;
            }

            if (skillCircleMaskImages != null && skillCircleMaskImages.Length > 0)
            {
                Sprite circleMask = CreateCircleFillSprite(256, 256);
                for (int i = 0; i < skillCircleMaskImages.Length; i++)
                {
                    if (skillCircleMaskImages[i] != null)
                    {
                        skillCircleMaskImages[i].sprite = circleMask;
                        skillCircleMaskImages[i].type = Image.Type.Simple;
                        skillCircleMaskImages[i].preserveAspect = true;
                    }
                }
            }

            if (skillSelectedGlowImage != null)
            {
                skillSelectedGlowImage.sprite = CreateCircleGlowSprite(256, 256, new Color32(250, 224, 150, 255));
                skillSelectedGlowImage.type = Image.Type.Simple;
                skillSelectedGlowImage.preserveAspect = true;
            }

            if (skillSelectedBorderImage != null)
            {
                // 9px in 256px texture renders at ~6px on 170x170 UI rect
                _selectedSkillRingSprite = CreateCircleRingSprite(256, 256, 9f, new Color32(250, 224, 150, 255));
                skillSelectedBorderImage.sprite = _selectedSkillRingSprite;
                skillSelectedBorderImage.type = Image.Type.Simple;
                skillSelectedBorderImage.preserveAspect = true;
            }

            if (skillUnselectedBorderImages != null && skillUnselectedBorderImages.Length > 0)
            {
                // 6px in 256px texture renders at ~4px on 170x170 UI rect
                _unselectedSkillRingSprite = CreateCircleRingSprite(256, 256, 6f, new Color32(120, 110, 100, 255));
                for (int i = 0; i < skillUnselectedBorderImages.Length; i++)
                {
                    if (skillUnselectedBorderImages[i] != null)
                    {
                        skillUnselectedBorderImages[i].sprite = _unselectedSkillRingSprite;
                        skillUnselectedBorderImages[i].type = Image.Type.Simple;
                        skillUnselectedBorderImages[i].preserveAspect = true;
                    }
                }
            }

            if (skillLockedBorderImage != null)
            {
                _lockedSkillRingSprite = CreateCircleRingSprite(256, 256, 6f, new Color32(110, 105, 100, 255));
                skillLockedBorderImage.sprite = _lockedSkillRingSprite;
                skillLockedBorderImage.type = Image.Type.Simple;
                skillLockedBorderImage.preserveAspect = true;
            }

            if (skillLockedPadlockImage != null)
            {
                skillLockedPadlockImage.sprite = CreatePadlockSprite(96, 96);
                skillLockedPadlockImage.type = Image.Type.Simple;
                skillLockedPadlockImage.preserveAspect = true;
            }

            if (skillBookImage != null)
            {
                skillBookImage.sprite = CreateSkillBookSprite(168, 168);
                skillBookImage.type = Image.Type.Simple;
                skillBookImage.preserveAspect = true;
            }

            if (skillUpgradeNotifyDotImage != null)
            {
                skillUpgradeNotifyDotImage.sprite = CreateNotifyDotSprite(64, 64, new Color32(232, 54, 48, 255), Color.white, 5f);
                skillUpgradeNotifyDotImage.type = Image.Type.Simple;
                skillUpgradeNotifyDotImage.preserveAspect = true;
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
        }

        private Sprite CreateEllipseRingSprite(int w, int h, float strokePx, Color gold)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];
            float cx = w * 0.5f;
            float cy = h * 0.5f;
            float rx = cx - strokePx - 2f;
            float ry = cy - strokePx - 2f;
            float innerRx = rx * 0.78f;
            float innerRy = ry * 0.72f;

            for (int y = 0; y < h; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f) - cx;

                    // Approximate pixel distance to outer ellipse
                    float kOuter = Mathf.Sqrt((dx * dx) / (rx * rx) + (dy * dy) / (ry * ry));
                    float gradOuter = Mathf.Sqrt((dx * dx) / (rx * rx * rx * rx) + (dy * dy) / (ry * ry * ry * ry));
                    float distOuter = gradOuter > 1e-5f ? Mathf.Abs(kOuter - 1f) / gradOuter : 999f;

                    // Outer crisp 4px gold ring + soft glow
                    float outerAlpha = Mathf.Clamp01((strokePx * 0.5f + 0.7f - distOuter) / 1.4f);
                    float glowAlpha = Mathf.Exp(-distOuter * 0.28f) * 0.32f;

                    // Inner faint ring
                    float kInner = Mathf.Sqrt((dx * dx) / (innerRx * innerRx) + (dy * dy) / (innerRy * innerRy));
                    float gradInner = Mathf.Sqrt((dx * dx) / (innerRx * innerRx * innerRx * innerRx) + (dy * dy) / (innerRy * innerRy * innerRy * innerRy));
                    float distInner = gradInner > 1e-5f ? Mathf.Abs(kInner - 1f) / gradInner : 999f;
                    float innerAlpha = Mathf.Clamp01((1.6f - distInner) / 1.4f) * 0.35f;

                    // Subtle dark-gold interior fill
                    float fillAlpha = kOuter < 1f ? 0.14f * (1f - kOuter * 0.5f) : 0f;

                    float a = Mathf.Clamp01(Mathf.Max(outerAlpha, Mathf.Max(innerAlpha, glowAlpha + fillAlpha)));
                    if (a > 0.005f)
                    {
                        Color c = gold;
                        c.a = a;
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

        private Sprite CreatePlusCircleSprite(int w, int h, Color fill, Color gold, float borderPx)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];
            float cx = w * 0.5f;
            float cy = h * 0.5f;
            float r = Mathf.Min(cx, cy) - 2f;

            float armHalfLen = r * 0.44f;
            float armHalfThick = r * 0.105f;

            for (int y = 0; y < h; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy) - r;
                    float outerAlpha = Mathf.Clamp01(0.7f - dist);
                    if (outerAlpha <= 0f)
                    {
                        pixels[y * w + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float borderMix = Mathf.Clamp01(0.7f - (-borderPx - dist));
                    Color c = Color.Lerp(fill, gold, borderMix);

                    // Plus glyph in center
                    float hBar = Mathf.Max(Mathf.Abs(dx) - armHalfLen, Mathf.Abs(dy) - armHalfThick);
                    float vBar = Mathf.Max(Mathf.Abs(dx) - armHalfThick, Mathf.Abs(dy) - armHalfLen);
                    float plusDist = Mathf.Min(hBar, vBar);
                    float plusMix = Mathf.Clamp01(0.7f - plusDist);
                    c = Color.Lerp(c, gold, plusMix);

                    c.a *= outerAlpha;
                    pixels[y * w + x] = c;
                }
            }

            tex.SetPixels32(pixels);
            return RegisterTexture(tex);
        }

        private Sprite CreatePlusGlyphSprite(int w, int h, Color gold)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];
            float cx = w * 0.5f;
            float cy = h * 0.5f;
            float armHalfLen = Mathf.Min(cx, cy) * 0.68f;
            float armHalfThick = Mathf.Min(cx, cy) * 0.14f;

            for (int y = 0; y < h; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float hBar = Mathf.Max(Mathf.Abs(dx) - armHalfLen, Mathf.Abs(dy) - armHalfThick);
                    float vBar = Mathf.Max(Mathf.Abs(dx) - armHalfThick, Mathf.Abs(dy) - armHalfLen);
                    float d = Mathf.Min(hBar, vBar);
                    float alpha = Mathf.Clamp01(0.7f - d);
                    if (alpha > 0f)
                    {
                        Color c = gold;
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

        private Sprite CreateStarSprite(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];
            Color goldLight = new Color32(252, 218, 122, 255);
            Color goldDark = new Color32(218, 166, 68, 255);

            const int points = 5;
            float outerR = 0.44f;
            float innerR = 0.19f;
            Vector2[] verts = new Vector2[points * 2];
            for (int i = 0; i < points * 2; i++)
            {
                float angle = Mathf.PI * 0.5f + i * Mathf.PI / points;
                float r = (i % 2 == 0) ? outerR : innerR;
                verts[i] = new Vector2(0.5f + Mathf.Cos(angle) * r, 0.5f + Mathf.Sin(angle) * r);
            }

            for (int y = 0; y < h; y++)
            {
                float ny = (y + 0.5f) / h;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f) / w;
                    Vector2 p = new Vector2(nx, ny);
                    float sd = SignedDistancePolygon(p, verts);
                    float alpha = Mathf.Clamp01((0.015f - sd) / 0.03f);
                    if (alpha > 0f)
                    {
                        Color c = Color.Lerp(goldDark, goldLight, Mathf.Clamp01(ny));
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

        private Sprite CreateCapsuleSprite(int w, int h, Color fill, Color border, float borderPx)
        {
            return CreateRoundedRectSprite(w, h, h * 0.5f, fill, border, borderPx);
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

        private Sprite CreateCrossedSwordsSprite(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];
            Color bladeCol = new Color32(236, 234, 226, 255);
            Color hiltCol = new Color32(222, 186, 106, 255);

            // Sword 1: bottom-left to top-right
            Vector2 s1Pommel = new Vector2(w * 0.19f, h * 0.19f);
            Vector2 s1GuardC = new Vector2(w * 0.34f, h * 0.34f);
            Vector2 s1GuardL = new Vector2(w * 0.23f, h * 0.45f);
            Vector2 s1GuardR = new Vector2(w * 0.45f, h * 0.23f);
            Vector2 s1Tip = new Vector2(w * 0.82f, h * 0.82f);

            // Sword 2: bottom-right to top-left
            Vector2 s2Pommel = new Vector2(w * 0.81f, h * 0.19f);
            Vector2 s2GuardC = new Vector2(w * 0.66f, h * 0.34f);
            Vector2 s2GuardL = new Vector2(w * 0.55f, h * 0.23f);
            Vector2 s2GuardR = new Vector2(w * 0.77f, h * 0.45f);
            Vector2 s2Tip = new Vector2(w * 0.18f, h * 0.82f);

            float bladeR = w * 0.044f;
            float guardR = w * 0.036f;
            float gripR = w * 0.032f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float dBlade = Mathf.Min(
                        SegmentDist(p, s1GuardC, s1Tip) - bladeR,
                        SegmentDist(p, s2GuardC, s2Tip) - bladeR);
                    float dHilt = Mathf.Min(
                        Mathf.Min(SegmentDist(p, s1GuardL, s1GuardR) - guardR, SegmentDist(p, s1Pommel, s1GuardC) - gripR),
                        Mathf.Min(SegmentDist(p, s2GuardL, s2GuardR) - guardR, SegmentDist(p, s2Pommel, s2GuardC) - gripR));

                    float aBlade = Mathf.Clamp01(0.8f - dBlade);
                    float aHilt = Mathf.Clamp01(0.8f - dHilt);
                    float alpha = Mathf.Max(aBlade, aHilt);
                    if (alpha > 0.005f)
                    {
                        Color col = aHilt >= aBlade ? hiltCol : bladeCol;
                        col.a = alpha;
                        pixels[y * w + x] = col;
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

        private Sprite CreateRightArrowSprite(int w, int h, Color topColor, Color botColor)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];

            float cy = h * 0.5f;
            float shaftLeft = w * 0.06f;
            float shaftRight = w * 0.62f;
            float shaftHalfH = h * 0.18f;

            Vector2 headTip = new Vector2(w * 0.94f, cy);
            Vector2 headTop = new Vector2(w * 0.54f, h * 0.88f);
            Vector2 headBot = new Vector2(w * 0.54f, h * 0.12f);

            for (int y = 0; y < h; y++)
            {
                float ny = (y + 0.5f) / h;
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float dxShaft = Mathf.Max(shaftLeft - p.x, p.x - shaftRight);
                    float dyShaft = Mathf.Abs(p.y - cy) - shaftHalfH;
                    float dShaft = Mathf.Sqrt(Mathf.Max(dxShaft, 0f) * Mathf.Max(dxShaft, 0f) + Mathf.Max(dyShaft, 0f) * Mathf.Max(dyShaft, 0f))
                                   + Mathf.Min(Mathf.Max(dxShaft, dyShaft), 0f);
                    float dHead = TriangleDist(p, headTip, headTop, headBot);
                    float d = Mathf.Min(dShaft, dHead);
                    float alpha = Mathf.Clamp01(0.8f - d);
                    if (alpha > 0.005f)
                    {
                        Color col = Color.Lerp(botColor, topColor, ny);
                        col.a = alpha;
                        pixels[y * w + x] = col;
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

        private Sprite CreateExpPotionSprite(int w, int h, Color liquidBright, Color liquidDark)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];

            float cx = w * 0.5f;
            Vector2 bodyCenter = new Vector2(cx, h * 0.43f);
            float bodyR = w * 0.34f;
            float rimThick = w * 0.028f;

            Color glassDark = new Color32(58, 60, 70, 235);
            Color glassRim = new Color32(210, 214, 224, 255);
            Color corkTop = new Color32(204, 162, 108, 255);
            Color corkBot = new Color32(146, 106, 62, 255);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);

                    // Cork stopper at top (y: 0.80..0.92, width: 0.24)
                    float corkDx = Mathf.Abs(p.x - cx) - w * 0.115f;
                    float corkDy = Mathf.Abs(p.y - h * 0.86f) - h * 0.055f;
                    float dCork = Mathf.Sqrt(Mathf.Max(corkDx, 0f) * Mathf.Max(corkDx, 0f) + Mathf.Max(corkDy, 0f) * Mathf.Max(corkDy, 0f))
                                  + Mathf.Min(Mathf.Max(corkDx, corkDy), 0f) - 4f;

                    // Neck (y: 0.72..0.82, width: 0.17)
                    float neckDx = Mathf.Abs(p.x - cx) - w * 0.085f;
                    float neckDy = Mathf.Abs(p.y - h * 0.76f) - h * 0.055f;
                    float dNeck = Mathf.Max(neckDx, neckDy);

                    // Round glass flask body
                    float rBody = Vector2.Distance(p, bodyCenter);
                    float dBody = rBody - bodyR;

                    float aCork = Mathf.Clamp01(0.8f - dCork);
                    float aNeck = Mathf.Clamp01(0.8f - dNeck);
                    float aBody = Mathf.Clamp01(0.8f - dBody);

                    if (aCork <= 0.005f && aNeck <= 0.005f && aBody <= 0.005f)
                    {
                        pixels[y * w + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color finalCol = new Color(0f, 0f, 0f, 0f);
                    if (aNeck > 0.005f)
                    {
                        Color nCol = Color.Lerp(corkBot, corkTop, 0.45f);
                        nCol.a = aNeck;
                        finalCol = nCol;
                    }
                    if (aCork > 0.005f)
                    {
                        float t = Mathf.Clamp01((p.y - h * 0.80f) / (h * 0.12f));
                        Color cCol = Color.Lerp(corkBot, corkTop, t);
                        cCol.a = aCork;
                        finalCol = Color.Lerp(finalCol, cCol, aCork);
                    }
                    if (aBody > 0.005f)
                    {
                        // Interior vs outer glass rim
                        float innerR = bodyR - rimThick;
                        float innerMask = Mathf.Clamp01(0.8f - (rBody - innerR));

                        // Liquid fills lower ~62% of flask with a slight curved meniscus
                        float liquidLine = bodyCenter.y + bodyR * 0.20f + Mathf.Sin((p.x - cx) * 0.05f) * 2.5f;
                        float liquidMask = Mathf.Clamp01((liquidLine - p.y) * 0.35f + 0.5f);
                        float shade = Mathf.Clamp01((p.y - (bodyCenter.y - bodyR)) / (bodyR * 1.4f));
                        Color liqCol = Color.Lerp(liquidDark, liquidBright, shade);

                        Color interior = Color.Lerp(glassDark, liqCol, liquidMask);

                        // Specular glass highlight on upper-left
                        float hlDist = Vector2.Distance(p, bodyCenter + new Vector2(-bodyR * 0.38f, bodyR * 0.34f));
                        float hl = Mathf.Clamp01(1f - hlDist / (bodyR * 0.36f)) * 0.35f;
                        interior = Color.Lerp(interior, Color.white, hl);

                        Color bodyCol = Color.Lerp(glassRim, interior, innerMask);
                        bodyCol.a = aBody;
                        finalCol = bodyCol;
                    }

                    pixels[y * w + x] = finalCol;
                }
            }

            tex.SetPixels32(pixels);
            return RegisterTexture(tex);
        }

        private Sprite CreateFireCrystalSprite(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];

            // 6-vertex vertical hexagonal crystal silhouette
            Vector2 vTop = new Vector2(w * 0.50f, h * 0.90f);
            Vector2 vUpperL = new Vector2(w * 0.25f, h * 0.66f);
            Vector2 vLowerL = new Vector2(w * 0.27f, h * 0.28f);
            Vector2 vBot = new Vector2(w * 0.50f, h * 0.10f);
            Vector2 vLowerR = new Vector2(w * 0.73f, h * 0.28f);
            Vector2 vUpperR = new Vector2(w * 0.75f, h * 0.66f);
            Vector2 vCenter = new Vector2(w * 0.50f, h * 0.52f);
            Vector2 vMidL = new Vector2(w * 0.40f, h * 0.58f);
            Vector2 vMidR = new Vector2(w * 0.62f, h * 0.46f);

            Vector2[] poly = new[] { vTop, vUpperL, vLowerL, vBot, vLowerR, vUpperR };

            Color colBright = new Color32(255, 118, 92, 255);
            Color colMid = new Color32(236, 52, 42, 255);
            Color colDark = new Color32(158, 22, 26, 255);
            Color colDeep = new Color32(118, 16, 22, 255);
            Color colEdge = new Color32(255, 178, 148, 255);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float sd = SignedDistancePolygon(p, poly);
                    float alpha = Mathf.Clamp01(0.8f - sd);
                    if (alpha <= 0.005f)
                    {
                        // Subtle warm red outer glow
                        float glow = Mathf.Exp(-Mathf.Max(sd, 0f) * 0.14f) * 0.22f;
                        if (glow > 0.01f)
                        {
                            pixels[y * w + x] = new Color(0.95f, 0.22f, 0.18f, glow);
                        }
                        else
                        {
                            pixels[y * w + x] = new Color32(0, 0, 0, 0);
                        }
                        continue;
                    }

                    // Facet shading based on region relative to crystal ridge
                    Color c;
                    if (p.y > vCenter.y)
                    {
                        c = p.x < vMidL.x ? colBright : (p.x < vMidR.x ? colMid : colDark);
                    }
                    else
                    {
                        c = p.x < vCenter.x ? colMid : colDeep;
                    }

                    // Top-left bright facet highlight
                    if (TriangleDist(p, vTop, vUpperL, vMidL) <= 0f)
                    {
                        c = Color.Lerp(colBright, colEdge, 0.45f);
                    }
                    else if (TriangleDist(p, vTop, vMidL, vUpperR) <= 0f)
                    {
                        c = colBright;
                    }

                    // Crisp facet ridge lines
                    float ridge = Mathf.Min(
                        Mathf.Min(SegmentDist(p, vTop, vMidL), SegmentDist(p, vMidL, vBot)),
                        Mathf.Min(SegmentDist(p, vUpperL, vMidL), SegmentDist(p, vMidL, vUpperR)));
                    float ridgeGlow = Mathf.Clamp01((2.2f - ridge) / 2.2f) * 0.45f;
                    c = Color.Lerp(c, colEdge, ridgeGlow);

                    c.a = alpha;
                    pixels[y * w + x] = c;
                }
            }

            tex.SetPixels32(pixels);
            return RegisterTexture(tex);
        }

        private Sprite CreateCircleFillSprite(int w, int h)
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

        private Sprite CreateCircleRingSprite(int w, int h, float strokePx, Color ringColor)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];
            float cx = w * 0.5f;
            float cy = h * 0.5f;
            float outerR = Mathf.Min(cx, cy) - 1.5f;
            float innerR = outerR - strokePx;

            for (int y = 0; y < h; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float aOuter = Mathf.Clamp01(0.75f - (r - outerR));
                    float aInner = Mathf.Clamp01(0.75f - (innerR - r));
                    float alpha = aOuter * aInner;
                    if (alpha > 0.005f)
                    {
                        Color c = ringColor;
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

        private Sprite CreateCircleGlowSprite(int w, int h, Color glowColor)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];
            float cx = w * 0.5f;
            float cy = h * 0.5f;
            float maxR = Mathf.Min(cx, cy);
            float ringR = maxR * 0.80f;

            for (int y = 0; y < h; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r >= maxR)
                    {
                        pixels[y * w + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float t;
                    if (r <= ringR)
                    {
                        t = 0.42f;
                    }
                    else
                    {
                        float norm = (r - ringR) / Mathf.Max(maxR - ringR, 1f);
                        t = Mathf.Pow(1f - Mathf.Clamp01(norm), 2.1f) * 0.48f;
                    }

                    Color c = glowColor;
                    c.a = t;
                    pixels[y * w + x] = c;
                }
            }

            tex.SetPixels32(pixels);
            return RegisterTexture(tex);
        }

        private Sprite CreateNotifyDotSprite(int w, int h, Color fill, Color border, float borderPx)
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
                    float outerAlpha = Mathf.Clamp01(0.75f - dist);
                    if (outerAlpha <= 0f)
                    {
                        pixels[y * w + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float borderMix = Mathf.Clamp01(0.75f - (-borderPx - dist));
                    Color c = Color.Lerp(fill, border, borderMix);
                    c.a *= outerAlpha;
                    pixels[y * w + x] = c;
                }
            }

            tex.SetPixels32(pixels);
            return RegisterTexture(tex);
        }

        private Sprite CreateSkillBookSprite(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];

            Color frameTop = new Color32(118, 168, 244, 255);
            Color frameBot = new Color32(66, 114, 206, 255);
            Color coverTop = new Color32(42, 72, 142, 255);
            Color coverBot = new Color32(22, 38, 86, 255);
            Color spineCol = new Color32(20, 32, 72, 255);
            Color pageCol = new Color32(216, 228, 246, 255);
            Color runeBright = new Color32(104, 242, 168, 255);
            Color runeMid = new Color32(48, 198, 146, 255);

            float halfW = w * 0.42f;
            float halfH = h * 0.42f;
            float cornerR = w * 0.09f;
            float borderPx = w * 0.055f;
            float cx = w * 0.5f;
            float cy = h * 0.5f;

            Vector2 checkA = new Vector2(w * 0.36f, h * 0.46f);
            Vector2 checkB = new Vector2(w * 0.49f, h * 0.32f);
            Vector2 checkC = new Vector2(w * 0.72f, h * 0.58f);

            for (int y = 0; y < h; y++)
            {
                float ny = (y + 0.5f) / h;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f) / w;
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);

                    float px = Mathf.Abs(p.x - cx) - (halfW - cornerR);
                    float py = Mathf.Abs(p.y - cy) - (halfH - cornerR);
                    float dist = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f))
                                 + Mathf.Min(Mathf.Max(px, py), 0f) - cornerR;

                    float outerAlpha = Mathf.Clamp01(0.8f - dist);
                    if (outerAlpha <= 0.005f)
                    {
                        pixels[y * w + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float borderMix = Mathf.Clamp01(0.8f - (-borderPx - dist));
                    Color cover = Color.Lerp(coverBot, coverTop, ny);
                    Color frame = Color.Lerp(frameBot, frameTop, ny);

                    // Left book spine strip
                    if (nx >= 0.14f && nx <= 0.25f && ny >= 0.14f && ny <= 0.86f)
                    {
                        cover = Color.Lerp(cover, spineCol, 0.75f);
                    }

                    // Horizontal script lines on cover
                    float line1 = SegmentDist(p, new Vector2(w * 0.32f, h * 0.68f), new Vector2(w * 0.74f, h * 0.68f)) - w * 0.022f;
                    float line2 = SegmentDist(p, new Vector2(w * 0.32f, h * 0.55f), new Vector2(w * 0.66f, h * 0.55f)) - w * 0.020f;
                    float line3 = SegmentDist(p, new Vector2(w * 0.32f, h * 0.42f), new Vector2(w * 0.54f, h * 0.42f)) - w * 0.020f;
                    float aLines = Mathf.Clamp01(0.8f - Mathf.Min(line1, Mathf.Min(line2, line3)));
                    cover = Color.Lerp(cover, pageCol, aLines * 0.85f);

                    // Glowing green/teal rune check emblem
                    float dRune = Mathf.Min(SegmentDist(p, checkA, checkB), SegmentDist(p, checkB, checkC)) - w * 0.036f;
                    float aRune = Mathf.Clamp01(0.8f - dRune);
                    float runeGlow = Mathf.Exp(-Mathf.Max(dRune, 0f) * 0.22f) * 0.35f;
                    Color runeCol = Color.Lerp(runeMid, runeBright, ny);
                    cover = Color.Lerp(cover, runeCol, Mathf.Clamp01(aRune + runeGlow));

                    Color finalCol = Color.Lerp(cover, frame, borderMix);
                    finalCol.a = outerAlpha;
                    pixels[y * w + x] = finalCol;
                }
            }

            tex.SetPixels32(pixels);
            return RegisterTexture(tex);
        }

        private static float SegmentDist(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(Vector2.Dot(ba, ba), 1e-5f));
            return (pa - ba * h).magnitude;
        }

        private static float TriangleDist(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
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

        private static float SignedDistancePolygon(Vector2 p, Vector2[] v)
        {
            float d = Vector2.SqrMagnitude(p - v[0]);
            float s = 1f;
            int n = v.Length;
            for (int i = 0, j = n - 1; i < n; j = i, i++)
            {
                Vector2 e = v[j] - v[i];
                Vector2 w = p - v[i];
                float t = Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
                Vector2 b = w - e * t;
                d = Mathf.Min(d, Vector2.Dot(b, b));

                bool c1 = p.y >= v[i].y;
                bool c2 = p.y < v[j].y;
                bool c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3))
                {
                    s = -s;
                }
            }
            return s * Mathf.Sqrt(d);
        }
    }
}
