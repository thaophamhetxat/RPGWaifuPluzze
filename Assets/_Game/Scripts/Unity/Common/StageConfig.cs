using UnityEngine;

namespace RPGWaifuPluzze.Unity
{
    // Note: Rewards and boss in assets are demo placeholders until Thao defines real numbers (Q2).
    [CreateAssetMenu(fileName = "Stage_", menuName = "RPGWaifuPluzze/StageConfig")]
    public class StageConfig : ScriptableObject
    {
        public string stageId;
        public string displayName;
        public BossConfig boss;
        public int miniBossCount;
        public int goldReward;
        public int gemReward;
        public string description;
    }
}
