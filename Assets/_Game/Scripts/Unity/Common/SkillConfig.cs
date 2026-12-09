using UnityEngine;

namespace RPGWaifuPluzze.Unity
{
    // Note: Values in assets are placeholders copied from Hero.unity (B22-B28).
    // 'level' is a scene placeholder (save does not store skill levels yet; will migrate to save in a later prompt).
    // 'energyKind' is configured per asset (e.g. rage resource per B25 design decision, not hardcoded in code).
    [CreateAssetMenu(fileName = "Skill_", menuName = "RPGWaifuPluzze/SkillConfig")]
    public class SkillConfig : ScriptableObject
    {
        public string skillId;
        public string displayName;
        public Sprite icon;
        public string description;
        public string skillType;
        public int cooldownSeconds;
        public int energyCost;
        public string energyKind;
        public int level;
        public int maxLevel;
        public float damagePercentMin;
        public float damagePercentMax;
        public float shieldMaxHpPercent;
        public int shieldDurationTurns;
        // Số viên kim cương thường tối thiểu / tối đa bị triệt tiêu ngẫu nhiên (Skill 2 — Không Khoan Nhượng: 4–6).
        public int destroyGemMin;
        public int destroyGemMax;
        // TẠM (Prompt 86) — Thao chỉnh sau Play-test: buff cộng thẳng Atk (+50) và số lượt duy trì (3 lượt, đếm cả lượt hero + boss).
        public int buffAtkFlat;
        public int buffDurationTurns;
        // Xác suất làm choáng boss (%) và số lượt choáng (Skill 3 — Đòn Quyết Định: 50%, 1 lượt).
        public int stunChancePercent;
        public int stunDurationTurns;
        // Bị động (Skill 4 — Sức Mạnh Của Gaia): mỗi đòn đánh thứ N gây thêm % Atk (đòn thứ 3, +20% Atk).
        public int passiveEveryNthAttack;
        public float passiveBonusAtkPercent;
        public bool isPassive;
        public string unlockText;
    }
}
