using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Kich hoat skill tren thanh skill man Match-3 (Prompt 43).
    /// - Doc du lieu skill tu SkillConfig (D02): energyKind + energyCost (tieu No / Mana), cooldownSeconds (hoi chieu), level/maxLevel (sat thuong / khien).
    /// - Kiem Vu (Skill 1), Trong Kich (Skill 2), Ho The (Skill 3) da co du du lieu; Lac Hong (bi dong) bam khong co tac dung.
    /// - Skill la 1 lan di cua hero: dung xong thi het luot hero (bonus turn neu con, neu khong boss danh tra).
    /// - Chay mau cua Kiem Vu TAM THOI KHONG CO (Thao chot 2026-12-04 22:02).
    /// Gan tren GameObject SkillBarPanel; goi board controller qua API public (khong vong tham chieu nguoc).
    /// </summary>
    public class Match3SkillController : MonoBehaviour
    {
        // Gia tri energyKind trong SkillConfig (cau hinh theo tung asset — D02 / Thao 10:25).
        public const string RageEnergyKind = "Nộ";
        public const string ManaEnergyKind = "Mana";

        private static readonly Color ReadyIconColor = Color.white;
        private static readonly Color DimmedIconColor = new Color(0.5f, 0.5f, 0.5f, 1f);

        [Header("References")]
        public Match3BoardController boardController;
        public HeroConfig heroConfig;
        public StageConfig stageConfig;

        [Header("Skill Bar UI (index 0/1/2 = SkillSlot_1/2/3)")]
        public Button[] skillButtons;
        public Image[] skillIconImages;

        // Hoi chieu tinh bang GIAY THUC (Time.deltaTime) — cooldownSeconds = 6 la 6 giay, khong phai 6 luot.
        private float[] cooldownRemaining;
        private bool[] skillReady;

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

            // Doc HeroRage/HeroMana cua board moi frame de cap nhat icon (khong can board goi nguoc).
            RefreshSkillIcons();
        }

        /// <summary>
        /// Goi tu onClick cua SkillSlot_1/2/3 (tham so 0/1/2).
        /// </summary>
        public void OnSkillButton(int skillIndex)
        {
            if (!enabled || cooldownRemaining == null)
            {
                return;
            }

            // (1) Skill chi bam duoc khi toi luot hero (Prompt 43 Quyet dinh (6)).
            if (!boardController.IsHeroTurn)
            {
                return;
            }

            // (2) Da thang/thua thi bo qua.
            if (boardController.IsBoardLocked)
            {
                return;
            }

            // (3) Lay SkillConfig theo index trong heroConfig.skills.
            SkillConfig skill = GetSkill(skillIndex);
            if (skill == null || skillIndex >= cooldownRemaining.Length)
            {
                Debug.Log($"[Match3SkillController] Skill index {skillIndex} khong co SkillConfig — bo qua.");
                return;
            }

            // (4) Skill bi dong (Lac Hong) khong kich hoat bang tay.
            if (skill.isPassive)
            {
                Debug.Log($"[Match3SkillController] '{skill.skillId}' la skill bi dong — bo qua.");
                return;
            }

            // (5) Skill chua co du lieu (Trong Kich / Ho The — D02 de trong/0, khong tu bia).
            if (skill.energyCost <= 0 || skill.cooldownSeconds <= 0)
            {
                Debug.Log($"[Match3SkillController] '{skill.skillId}' chua co du lieu (energyCost={skill.energyCost}, cooldownSeconds={skill.cooldownSeconds}) — bo qua.");
                return;
            }

            // (6) Dang hoi chieu.
            if (cooldownRemaining[skillIndex] > 0f)
            {
                return;
            }

            // (7) Tieu theo energyKind trong SkillConfig (Thao chot 2026-12-04 10:25): "No" -> tru No, "Mana" -> tru Mana.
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
                Debug.Log($"[Match3SkillController] '{skill.skillId}' chua cau hinh energyKind ('{skill.energyKind}') — bo qua.");
                return;
            }

            // (7b) Skill phong thu tao khien theo % Max HP hero (Prompt 66 — Ho The):
            //   - doc shieldMaxHpPercent + shieldDurationTurns tu SkillConfig asset (khong hardcode % trong code);
            //   - hoi chieu theo cooldownSeconds (Ho The = 10s);
            //   - pha A mua anh sang vang quanh hero -> pha B dap manh kiem xuong dat + kich hoat khien + chuyen luot.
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

            // (8) Sat thuong skill — thu tu tinh (Prompt 43 / Prompt 65):
            //   1. percent = ResolveSkillDamagePercent(skill) (doc tu SkillConfig asset);
            //   2. total = CalculateSkillDamage(percent, Atk hero, Def boss, pen hero) — Def tru nhu don ATK;
            //   3. roll trung 1 lan (Chinh xac - Ne boss): truot -> 0 (No van tru, hoi chieu van chay);
            //   4. trung + roll crit 1 lan: chi mang -> ApplyCrit(total, critDamage);
            //   5. ExecuteActiveHeroSkill(skillId, total) — dong bo hieu ung + tru HP boss + chuyen luot.
            float percent = ResolveSkillDamagePercent(skill);
            int total = CalculateSkillDamage(percent, heroConfig.attack, stageConfig.boss.defense, heroConfig.pen);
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

            Debug.Log($"[Match3SkillController] '{skill.skillId}' Lv{skill.level}: {percent:0.##}% Atk, hit={hit}, crit={crit} -> damage {total} (spent {skill.energyCost} {skill.energyKind})");

            // (9) Hoi chieu theo cooldownSeconds trong SkillConfig (Kiem Vu = 6s, Trong Kich = 8s).
            cooldownRemaining[skillIndex] = skill.cooldownSeconds;
            RefreshSkillIcons();

            // (10) Skill la 1 lan di cua hero -> thuc thi hieu ung + sat thuong + chuyen luot.
            boardController.ExecuteActiveHeroSkill(skill.skillId, total);
        }

        /// <summary>
        /// Cap nhat icon skill: hoi chieu -> quet radial (fillAmount) + mo; khong du tieu -> mo; du tieu + san sang -> sang.
        /// Skill chua co du lieu / bi dong giu nguyen mau sang (display-only nhu truoc).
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

                bool configured = skill != null && !skill.isPassive && skill.energyCost > 0 && skill.cooldownSeconds > 0;
                if (!configured)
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

        private SkillConfig GetSkill(int skillIndex)
        {
            if (heroConfig == null || heroConfig.skills == null || skillIndex < 0 || skillIndex >= heroConfig.skills.Count)
            {
                return null;
            }

            return heroConfig.skills[skillIndex];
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
        // Static logic (test EditMode duoc, khong random ben trong)
        // ===================================================================================

        /// <summary>
        /// Doc % sat thuong tu SkillConfig asset (damagePercentMin -> damagePercentMax theo level/maxLevel).
        /// Neu damagePercentMax == damagePercentMin (hoac chua chot tang theo level) thi tra dung damagePercentMin.
        /// Neu asset cu chua dien damagePercentMin thi fallback ve SkillDamagePercent.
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
        /// % sat thuong Kiem Vu theo level — noi suy tuyen tinh "180% -> 210%" trong description (D02):
        /// Lv1 = 180%, LvMax = 210% (maxLevel 10 -> Lv4 = 190%). maxLevel &lt;= 1 thi tra 180%.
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
        /// Sat thuong skill = max(1, RoundToInt(percent/100 x Atk hero - Def boss x (1 - pen hero/100)))
        /// — cung cong thuc da chot cho don ATK (Thao chot 2026-12-04 07:47), toi thieu 1 HP.
        /// </summary>
        public static int CalculateSkillDamage(float damagePercent, int heroAtk, int bossDef, int heroPen)
        {
            return Mathf.Max(1, Mathf.RoundToInt(damagePercent / 100f * heroAtk - bossDef * (1f - heroPen / 100f)));
        }

        /// <summary>
        /// Gia tri khien tu skill phong thu (vd Ho The — Prompt 66) = RoundToInt(shieldMaxHpPercent / 100f x heroMaxHp).
        /// Doc shieldMaxHpPercent tu SkillConfig asset (khong hardcode % trong code).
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
}
