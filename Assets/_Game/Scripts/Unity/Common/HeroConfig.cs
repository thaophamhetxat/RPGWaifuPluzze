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
        public int attack;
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
