using UnityEngine;

namespace RPGWaifuPluzze.Unity
{
    // Note: Values in assets are placeholders (demo) until Thao defines real numbers (Q2).
    [CreateAssetMenu(fileName = "Boss_", menuName = "RPGWaifuPluzze/BossConfig")]
    public class BossConfig : ScriptableObject
    {
        public string bossId;
        public string displayName;
        public GameObject prefab;
        public string element;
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
        public string description;
    }
}
