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
        public bool isPassive;
        public string unlockText;
    }
}
