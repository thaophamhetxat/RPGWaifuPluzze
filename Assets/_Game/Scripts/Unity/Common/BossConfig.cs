using UnityEngine;

namespace RPGWaifuPluzze.Unity
{
    [CreateAssetMenu(fileName = "Boss_", menuName = "RPGWaifuPluzze/BossConfig")]
    public class BossConfig : ScriptableObject
    {
        public string bossId;
        public string displayName;
        public GameObject prefab;
    }
}
