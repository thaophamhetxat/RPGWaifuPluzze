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
        public int rage; // Nộ base (TẠM — chờ Q2), battle start 0, battle max 100 — như HeroConfig.rage (D06)
        public int attack;
        public int pen; // Xuyên giáp base (TẠM — chờ Q2), chỉ tăng bằng trang bị; công thức lực chiến: pen × 10 — như HeroConfig.pen (D06)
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
