using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Điều khiển thanh kỹ năng 5 ô trong màn Match-3 (Prompt 43, thiết kế lại Prompt 86):
    /// - Ô 1 (index 0): Trọng Kích (10 Mana, 6s, 250% Atk, chém từ trên xuống)
    /// - Ô 2 (index 1): Không Khoan Nhượng (10 Mana, 8s, triệt tiêu 4–6 gem thường + buff +50 Atk 3 lượt)
    /// - Ô 3 (index 2): Đòn Quyết Định (10 Mana, 10s, 500% Atk, hiệu ứng Kiếm Vũ cũ, 50% choáng boss 1 lượt)
    /// - Ô 4 (index 3): Sức Mạnh Của Gaia (Bị động, chỉ hiển thị — bấm mở popup mô tả, không cast)
    /// - Ô 5 (index 4): Kỹ năng Isaiah (Hỗ trợ tự kích hoạt mỗi 5 lượt, chỉ hiển thị — bấm mở popup mô tả, không cast)
    /// Toàn bộ thông số đọc từ SkillConfig asset; gắn trên SkillBarPanel.
    /// </summary>
    public class Match3SkillController : MonoBehaviour
    {
        // Giá trị energyKind trong SkillConfig (cấu hình theo từng asset).
        public const string RageEnergyKind = "Nộ";
        public const string ManaEnergyKind = "Mana";
        private const int ActiveHeroSkillSlotCount = 3;
        private const float LongPressThresholdSeconds = 0.45f;

        private static readonly Color ReadyIconColor = Color.white;
        private static readonly Color DimmedIconColor = new Color(0.5f, 0.5f, 0.5f, 1f);

        [Header("References")]
        public Match3BoardController boardController;
        public HeroConfig heroConfig;
        public HeroConfig supportHeroConfig;
        public StageConfig stageConfig;

        [Header("Skill Bar UI (index 0..3 = Hero skills 1..4, index 4 = Isaiah support skill)")]
        public Button[] skillButtons;
        public Image[] skillIconImages;

        // Hồi chiêu tính bằng GIÂY THỰC (Time.deltaTime).
        private float[] cooldownRemaining;
        private bool[] skillReady;
        private bool[] suppressNextClick;

        // Popup mô tả kỹ năng (mở khi bấm ô 4/ô 5 hoặc bấm giữ ô 1..3).
        private GameObject _infoPopupRoot;
        private TMP_Text _infoTitleText;
        private TMP_Text _infoMetaText;
        private TMP_Text _infoDescText;
        private int _lastInfoPopupSkillIndex = -1;

        /// <summary>Kiểm tra popup mô tả kỹ năng có đang mở hay không.</summary>
        public bool IsSkillInfoPopupOpen => _infoPopupRoot != null && _infoPopupRoot.activeSelf;
        /// <summary>Tiêu đề đang hiển thị trong popup mô tả kỹ năng.</summary>
        public string SkillInfoPopupTitle => _infoTitleText != null ? _infoTitleText.text : string.Empty;
        /// <summary>Nội dung mô tả đang hiển thị trong popup mô tả kỹ năng.</summary>
        public string SkillInfoPopupDescription => _infoDescText != null ? _infoDescText.text : string.Empty;
        /// <summary>Chỉ số ô kỹ năng đang mở trong popup mô tả.</summary>
        public int LastInfoPopupSkillIndex => _lastInfoPopupSkillIndex;

        public float GetCooldownRemaining(int skillIndex)
        {
            return cooldownRemaining != null && skillIndex >= 0 && skillIndex < cooldownRemaining.Length
                ? cooldownRemaining[skillIndex]
                : 0f;
        }

        public bool IsSkillReady(int skillIndex)
        {
            return skillReady != null && skillIndex >= 0 && skillIndex < skillReady.Length && skillReady[skillIndex];
        }

        private void Start()
        {
            if (supportHeroConfig == null && boardController != null)
            {
                supportHeroConfig = boardController.supportHeroConfig;
            }

            if (boardController == null || heroConfig == null || stageConfig == null || stageConfig.boss == null ||
                skillButtons == null || skillButtons.Length == 0 ||
                skillIconImages == null || skillIconImages.Length != skillButtons.Length)
            {
                Debug.LogError("[Match3SkillController] boardController/heroConfig/stageConfig/skillButtons/skillIconImages is not assigned.", this);
                enabled = false;
                return;
            }

            cooldownRemaining = new float[skillButtons.Length];
            skillReady = new bool[skillButtons.Length];
            suppressNextClick = new bool[skillButtons.Length];
            AttachLongPressHandlers();
            RefreshSkillIcons();
        }

        private void Update()
        {
            if (cooldownRemaining == null)
            {
                return;
            }

            for (int i = 0; i < cooldownRemaining.Length; i++)
            {
                if (cooldownRemaining[i] > 0f)
                {
                    cooldownRemaining[i] = Mathf.Max(0f, cooldownRemaining[i] - Time.deltaTime);
                }
            }

            // Đọc HeroRage/HeroMana của board mỗi frame để cập nhật icon (không cần board gọi ngược).
            RefreshSkillIcons();
        }

        /// <summary>
        /// Gọi từ onClick của các ô trên thanh skill (0..2: skill chủ động; 3..4: chỉ hiển thị -> mở popup mô tả).
        /// </summary>
        public void OnSkillButton(int skillIndex)
        {
            if (!enabled || cooldownRemaining == null || skillIndex < 0 || skillIndex >= cooldownRemaining.Length)
            {
                return;
            }

            // Nếu vừa kích hoạt bấm giữ mở popup mô tả -> bỏ qua sự kiện click nhả tay.
            if (suppressNextClick != null && skillIndex < suppressNextClick.Length && suppressNextClick[skillIndex])
            {
                suppressNextClick[skillIndex] = false;
                return;
            }

            SkillConfig skill = GetSkill(skillIndex);

            // Ô 4 (Gaia bị động) và Ô 5 (Isaiah hỗ trợ) KHÔNG bao giờ cast: chỉ mở popup mô tả, không trừ Mana, không hồi chiêu.
            if (IsDisplayOnlySlot(skillIndex, skill))
            {
                if (skill != null)
                {
                    ShowSkillInfoPopup(skillIndex);
                }
                else
                {
                    Debug.Log($"[Match3SkillController] Skill index {skillIndex} không có SkillConfig — bỏ qua.");
                }
                return;
            }

            // (1) Skill chủ động chỉ bấm được khi tới lượt hero (Prompt 43).
            if (!boardController.IsHeroTurn)
            {
                return;
            }

            // (2) Đã thắng/thua hoặc đang chạy animation thì bỏ qua.
            if (boardController.IsBoardLocked)
            {
                return;
            }

            // (3) Đang hồi chiêu.
            if (cooldownRemaining[skillIndex] > 0f)
            {
                return;
            }

            // (4) Tiêu năng lượng theo energyKind trong SkillConfig ("Nộ" -> trừ Nộ, "Mana" -> trừ Mana).
            if (IsEnergyKind(skill.energyKind, RageEnergyKind))
            {
                if (!boardController.TrySpendRage(skill.energyCost))
                {
                    return;
                }
            }
            else if (IsEnergyKind(skill.energyKind, ManaEnergyKind))
            {
                if (!boardController.TrySpendMana(skill.energyCost))
                {
                    return;
                }
            }
            else
            {
                Debug.Log($"[Match3SkillController] '{skill.skillId}' chưa cấu hình energyKind ('{skill.energyKind}') — bỏ qua.");
                return;
            }

            // (5a) Kỹ năng triệt tiêu gem + buff Atk (Skill 2 — Không Khoan Nhượng, Prompt 86):
            // đọc destroyGemMin/Max, buffAtkFlat, buffDurationTurns từ SkillConfig asset.
            if (skill.destroyGemMax > 0 || skill.buffAtkFlat > 0)
            {
                Debug.Log($"[Match3SkillController] '{skill.skillId}' Lv{skill.level}: destroy {skill.destroyGemMin}-{skill.destroyGemMax} gems + buff +{skill.buffAtkFlat} Atk ({skill.buffDurationTurns} turns) (spent {skill.energyCost} {skill.energyKind})");

                cooldownRemaining[skillIndex] = skill.cooldownSeconds;
                RefreshSkillIcons();

                boardController.ExecuteActiveHeroGemDestroyBuffSkill(
                    skill.skillId,
                    skill.destroyGemMin,
                    skill.destroyGemMax,
                    skill.buffAtkFlat,
                    skill.buffDurationTurns,
                    skill.icon);
                return;
            }

            // (5b) Kỹ năng phòng thủ tạo khiên theo % Max HP hero (giữ tương thích nếu có asset dùng shieldMaxHpPercent).
            if (skill.shieldMaxHpPercent > 0f)
            {
                int shieldAmount = CalculateSkillShield(skill.shieldMaxHpPercent, heroConfig.hp);
                int shieldTurns = Mathf.Max(1, skill.shieldDurationTurns);
                Debug.Log($"[Match3SkillController] '{skill.skillId}' Lv{skill.level}: shield {skill.shieldMaxHpPercent:0.##}% MaxHP ({heroConfig.hp}) -> +{shieldAmount} shield ({shieldTurns} turns) (spent {skill.energyCost} {skill.energyKind})");

                cooldownRemaining[skillIndex] = skill.cooldownSeconds;
                RefreshSkillIcons();

                boardController.ExecuteActiveHeroShieldSkill(skill.skillId, shieldAmount, shieldTurns);
                return;
            }

            // (6) Sát thương kỹ năng chủ động (Trọng Kích 250%, Đòn Quyết Định 500%):
            // dùng EffectiveHeroAttack (gồm cả buff +50 Atk nếu đang có) và công thức CalculateSkillDamage cũ.
            float percent = ResolveSkillDamagePercent(skill);
            int effectiveAtk = boardController.EffectiveHeroAttack;
            int total = CalculateSkillDamage(percent, effectiveAtk, stageConfig.boss.defense, heroConfig.pen);
            bool hit = Match3BoardController.RollHit(heroConfig.accuracy, stageConfig.boss.dodge, Random.value);
            bool crit = false;
            if (!hit)
            {
                total = 0;
            }
            else if (Match3BoardController.RollCrit(heroConfig.critRate, Random.value))
            {
                crit = true;
                total = Match3BoardController.ApplyCrit(total, heroConfig.critDamage);
            }

            Debug.Log($"[Match3SkillController] '{skill.skillId}' Lv{skill.level}: {percent:0.##}% Atk ({effectiveAtk}), hit={hit}, crit={crit} -> damage {total}, stun={skill.stunChancePercent}%/{skill.stunDurationTurns}t (spent {skill.energyCost} {skill.energyKind})");

            // (7) Hồi chiêu theo cooldownSeconds trong SkillConfig (Ô 1 = 6s, Ô 2 = 8s, Ô 3 = 10s).
            cooldownRemaining[skillIndex] = skill.cooldownSeconds;
            RefreshSkillIcons();

            // (8) Skill là 1 lượt đi của hero -> thực thi hiệu ứng + sát thương + roll choáng (nếu có) + chuyển lượt.
            boardController.ExecuteActiveHeroSkill(skill.skillId, total, skill.stunChancePercent, skill.stunDurationTurns);
        }

        /// <summary>
        /// Mở popup mô tả kỹ năng theo SkillConfig tại ô chỉ định (dùng cho bấm ô 4/ô 5 và bấm giữ ô 1..3).
        /// </summary>
        public void ShowSkillInfoPopup(int skillIndex)
        {
            SkillConfig skill = GetSkill(skillIndex);
            if (skill == null)
            {
                return;
            }

            EnsureInfoPopupUI();
            if (_infoPopupRoot == null)
            {
                return;
            }

            _lastInfoPopupSkillIndex = skillIndex;
            if (_infoTitleText != null)
            {
                _infoTitleText.text = string.IsNullOrEmpty(skill.displayName) ? skill.skillId : skill.displayName;
            }

            if (_infoMetaText != null)
            {
                if (skill.isPassive)
                {
                    _infoMetaText.text = $"Bị động • Lv.{Mathf.Max(1, skill.level)}";
                }
                else if (skill.energyCost > 0 && skill.cooldownSeconds > 0)
                {
                    _infoMetaText.text = $"Lv.{Mathf.Max(1, skill.level)} • {skill.energyCost} {skill.energyKind} • Hồi chiêu {skill.cooldownSeconds}s";
                }
                else
                {
                    _infoMetaText.text = string.IsNullOrEmpty(skill.skillType) ? "Tự động kích hoạt" : skill.skillType;
                }
            }

            if (_infoDescText != null)
            {
                _infoDescText.text = string.IsNullOrEmpty(skill.description) ? "Chưa có mô tả." : skill.description;
            }

            _infoPopupRoot.SetActive(true);
            _infoPopupRoot.transform.SetAsLastSibling();
        }

        /// <summary>Đóng popup mô tả kỹ năng nếu đang mở.</summary>
        public void HideSkillInfoPopup()
        {
            if (_infoPopupRoot != null)
            {
                _infoPopupRoot.SetActive(false);
            }
        }

        /// <summary>
        /// Cập nhật icon 5 ô skill: đồng bộ sprite từ SkillConfig.icon;
        /// ô chủ động quét hồi chiêu + sáng/mờ theo năng lượng; ô bị động (Gaia) và hỗ trợ (Isaiah) luôn sáng nguyên (display-only).
        /// </summary>
        public void RefreshSkillIcons()
        {
            if (skillIconImages == null || cooldownRemaining == null || boardController == null)
            {
                return;
            }

            for (int i = 0; i < skillIconImages.Length; i++)
            {
                Image icon = skillIconImages[i];
                SkillConfig skill = GetSkill(i);
                if (icon == null)
                {
                    continue;
                }

                if (skill != null && skill.icon != null && icon.sprite != skill.icon)
                {
                    icon.sprite = skill.icon;
                }

                if (IsDisplayOnlySlot(i, skill))
                {
                    skillReady[i] = false;
                    icon.fillAmount = 1f;
                    icon.color = ReadyIconColor;
                    continue;
                }

                bool coolingDown = cooldownRemaining[i] > 0f;
                bool enoughEnergy = HasEnoughEnergy(skill);
                skillReady[i] = !coolingDown && enoughEnergy;

                icon.fillAmount = coolingDown ? 1f - cooldownRemaining[i] / skill.cooldownSeconds : 1f;
                icon.color = skillReady[i] ? ReadyIconColor : DimmedIconColor;
            }
        }

        /// <summary>
        /// Lấy SkillConfig ứng với chỉ số ô trên thanh skill (0..3: hero chính; 4: kỹ năng của hero phụ Isaiah).
        /// </summary>
        public SkillConfig GetSkill(int skillIndex)
        {
            if (skillIndex < 0)
            {
                return null;
            }

            if (heroConfig != null && heroConfig.skills != null && skillIndex < heroConfig.skills.Count)
            {
                return heroConfig.skills[skillIndex];
            }

            // Ô 5 (index 4): kỹ năng của hero phụ Isaiah (tự kích hoạt mỗi 5 lượt, chỉ hiển thị).
            int supportIdx = heroConfig != null && heroConfig.skills != null ? heroConfig.skills.Count : 4;
            if (skillIndex == supportIdx)
            {
                HeroConfig support = supportHeroConfig != null
                    ? supportHeroConfig
                    : (boardController != null ? boardController.supportHeroConfig : null);
                if (support != null && support.skills != null && support.skills.Count > 0)
                {
                    return support.skills[0];
                }
            }

            return null;
        }

        /// <summary>
        /// Kiểm tra ô skill có phải dạng chỉ hiển thị (không bấm cast) hay không:
        /// ô 4 (Gaia bị động), ô 5 (Isaiah hỗ trợ), hoặc bất kỳ skill nào có isPassive / energyCost &lt;= 0 / cooldownSeconds &lt;= 0.
        /// </summary>
        public static bool IsDisplayOnlySlot(int skillIndex, SkillConfig skill)
        {
            if (skillIndex >= ActiveHeroSkillSlotCount)
            {
                return true;
            }

            if (skill == null || skill.isPassive || skill.energyCost <= 0 || skill.cooldownSeconds <= 0)
            {
                return true;
            }

            return false;
        }

        private bool HasEnoughEnergy(SkillConfig skill)
        {
            if (IsEnergyKind(skill.energyKind, RageEnergyKind))
            {
                return boardController.HeroRage >= skill.energyCost;
            }

            if (IsEnergyKind(skill.energyKind, ManaEnergyKind))
            {
                return boardController.HeroMana >= skill.energyCost;
            }

            return false;
        }

        private void AttachLongPressHandlers()
        {
            if (skillButtons == null)
            {
                return;
            }

            for (int i = 0; i < skillButtons.Length; i++)
            {
                Button btn = skillButtons[i];
                if (btn == null)
                {
                    continue;
                }

                SkillSlotLongPressTrigger trigger = btn.GetComponent<SkillSlotLongPressTrigger>();
                if (trigger == null)
                {
                    trigger = btn.gameObject.AddComponent<SkillSlotLongPressTrigger>();
                }

                int capturedIndex = i;
                trigger.Configure(LongPressThresholdSeconds, () =>
                {
                    if (suppressNextClick != null && capturedIndex < suppressNextClick.Length)
                    {
                        suppressNextClick[capturedIndex] = true;
                    }
                    ShowSkillInfoPopup(capturedIndex);
                });
            }
        }

        private void EnsureInfoPopupUI()
        {
            if (_infoPopupRoot != null)
            {
                return;
            }

            Canvas canvas = GetComponentInParent<Canvas>();
            Transform parent = canvas != null ? canvas.transform : transform;
            int uiLayer = parent.gameObject.layer;

            _infoPopupRoot = new GameObject("SkillInfoPopup_Runtime", typeof(RectTransform), typeof(Image), typeof(Button));
            _infoPopupRoot.layer = uiLayer;
            _infoPopupRoot.transform.SetParent(parent, false);
            RectTransform rootRt = _infoPopupRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            Image dimImg = _infoPopupRoot.GetComponent<Image>();
            dimImg.color = new Color(0f, 0f, 0f, 0.35f);
            Button dimBtn = _infoPopupRoot.GetComponent<Button>();
            dimBtn.transition = Selectable.Transition.None;
            dimBtn.onClick.AddListener(HideSkillInfoPopup);

            GameObject cardGo = new GameObject("Card", typeof(RectTransform), typeof(Image));
            cardGo.layer = uiLayer;
            cardGo.transform.SetParent(_infoPopupRoot.transform, false);
            RectTransform cardRt = cardGo.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0f);
            cardRt.anchorMax = new Vector2(0.5f, 0f);
            cardRt.pivot = new Vector2(0.5f, 0f);
            cardRt.anchoredPosition = new Vector2(0f, 290f);
            cardRt.sizeDelta = new Vector2(860f, 290f);
            Image cardImg = cardGo.GetComponent<Image>();
            cardImg.color = new Color(0.10f, 0.09f, 0.13f, 0.96f);

            TMP_FontAsset font = boardController != null && boardController.turnCountText != null
                ? boardController.turnCountText.font
                : null;

            _infoTitleText = CreatePopupLabel(cardGo.transform, "Title", uiLayer, font, 34f, FontStyles.Bold,
                new Color32(0xDE, 0xBA, 0x6A, 255), new Vector2(28f, -22f), new Vector2(804f, 44f));
            _infoMetaText = CreatePopupLabel(cardGo.transform, "Meta", uiLayer, font, 24f, FontStyles.Normal,
                new Color32(0xB8, 0xAF, 0x9E, 255), new Vector2(28f, -72f), new Vector2(804f, 34f));
            _infoDescText = CreatePopupLabel(cardGo.transform, "Desc", uiLayer, font, 26f, FontStyles.Normal,
                new Color32(0xF0, 0xE6, 0xD2, 255), new Vector2(28f, -118f), new Vector2(804f, 150f));
            _infoDescText.textWrappingMode = TextWrappingModes.Normal;

            _infoPopupRoot.SetActive(false);
        }

        private static TMP_Text CreatePopupLabel(
            Transform parent,
            string name,
            int layer,
            TMP_FontAsset font,
            float fontSize,
            FontStyles style,
            Color color,
            Vector2 pos,
            Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.layer = layer;
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            if (font != null)
            {
                tmp.font = font;
            }
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.TopLeft;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static bool IsEnergyKind(string value, string expected)
        {
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            return string.Equals(
                value.Trim().Normalize(NormalizationForm.FormC),
                expected.Normalize(NormalizationForm.FormC),
                System.StringComparison.OrdinalIgnoreCase);
        }

        // ===================================================================================
        // Static logic (test EditMode được, không random bên trong)
        // ===================================================================================

        /// <summary>
        /// Đọc % sát thương từ SkillConfig asset (damagePercentMin -> damagePercentMax theo level/maxLevel).
        /// Nếu damagePercentMax == damagePercentMin (sát thương cố định như Prompt 86) thì trả đúng damagePercentMin.
        /// </summary>
        public static float ResolveSkillDamagePercent(SkillConfig skill)
        {
            if (skill == null)
            {
                return 0f;
            }

            if (skill.damagePercentMin > 0f)
            {
                float maxPct = skill.damagePercentMax > 0f ? skill.damagePercentMax : skill.damagePercentMin;
                if (skill.maxLevel <= 1 || Mathf.Approximately(maxPct, skill.damagePercentMin))
                {
                    return skill.damagePercentMin;
                }

                return skill.damagePercentMin
                    + (skill.level - 1) * (maxPct - skill.damagePercentMin) / (skill.maxLevel - 1);
            }

            return SkillDamagePercent(skill.level, skill.maxLevel);
        }

        /// <summary>
        /// Fallback % sát thương cũ (180% -> 210%) khi asset chưa điền damagePercentMin.
        /// </summary>
        public static float SkillDamagePercent(int level, int maxLevel)
        {
            if (maxLevel <= 1)
            {
                return 180f;
            }

            return 180f + (level - 1) * (210f - 180f) / (maxLevel - 1);
        }

        /// <summary>
        /// Sát thương skill = max(1, RoundToInt(percent/100 x Atk hero - Def boss x (1 - pen hero/100)))
        /// — cùng công thức đã chốt cho đòn ATK, tối thiểu 1 HP.
        /// </summary>
        public static int CalculateSkillDamage(float damagePercent, int heroAtk, int bossDef, int heroPen)
        {
            return Mathf.Max(1, Mathf.RoundToInt(damagePercent / 100f * heroAtk - bossDef * (1f - heroPen / 100f)));
        }

        /// <summary>
        /// Giá trị khiên từ skill phòng thủ = RoundToInt(shieldMaxHpPercent / 100f x heroMaxHp).
        /// </summary>
        public static int CalculateSkillShield(float shieldMaxHpPercent, int heroMaxHp)
        {
            if (shieldMaxHpPercent <= 0f || heroMaxHp <= 0)
            {
                return 0;
            }

            return Mathf.Max(1, Mathf.RoundToInt(shieldMaxHpPercent / 100f * heroMaxHp));
        }
    }

    /// <summary>
    /// Component phụ bắt sự kiện bấm giữ (long-press) trên ô kỹ năng để mở popup mô tả mà không cast nhầm.
    /// </summary>
    internal sealed class SkillSlotLongPressTrigger : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private float _threshold = 0.45f;
        private System.Action _onLongPress;
        private bool _pointerDown;
        private bool _triggered;
        private float _downTime;

        public void Configure(float thresholdSeconds, System.Action onLongPress)
        {
            _threshold = Mathf.Max(0.15f, thresholdSeconds);
            _onLongPress = onLongPress;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _pointerDown = true;
            _triggered = false;
            _downTime = Time.unscaledTime;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _pointerDown = false;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _pointerDown = false;
        }

        private void Update()
        {
            if (_pointerDown && !_triggered && Time.unscaledTime - _downTime >= _threshold)
            {
                _triggered = true;
                _pointerDown = false;
                _onLongPress?.Invoke();
            }
        }
    }
}
