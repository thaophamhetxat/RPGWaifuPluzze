using System.Collections.Generic;
using UnityEngine;

namespace RPGWaifuPluzze.Unity
{
    // Note: Stats in assets are placeholders copied from Hero.unity (B22-B28, hero at Level 4).
    // Per-level stat scaling and derived power calculation will be implemented in a later prompt.
    [CreateAssetMenu(fileName = "Hero_", menuName = "RPGWaifuPluzze/HeroConfig")]
    public class HeroConfig : ScriptableObject
    {
        public string heroId;
        public string displayName;
        public string heroClass;
        public string element;
        public int maxLevel;
        public int hp;
        public int mana;
        public int rage; // Nộ base (bắt đầu trận = 0, max battle = 100 — xem Match3ArenaController.rageMaxPlaceholder)
        public int attack;
        public int pen; // Xuyên giáp base (Lv1 = 0, tăng level không tăng — chỉ tăng bằng trang bị; công thức lực chiến: pen × 10)
        public int defense;
        public int speed;
        public int critRate;
        public int critDamage;
        public int dodge;
        public int accuracy;
        public int power;
        public List<SkillConfig> skills = new List<SkillConfig>();
    }
}
