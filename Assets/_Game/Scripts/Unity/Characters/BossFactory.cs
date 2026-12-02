using UnityEngine;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Single creation point for bosses (ARCHITECTURE.md §3.3): whole prefab + config, no assembler.
    /// SKELETON — no boss exists yet (first boss comes in Phase 4). Create() with an unknown id returns null + logs an error.
    /// Do NOT invent a fake boss prefab or BossConfig asset to "test" this.
    /// </summary>
    public class BossFactory
    {
        public GameObject Create(string bossId, Transform parent, BossConfig[] configs)
        {
            if (configs != null)
            {
                foreach (BossConfig config in configs)
                {
                    if (config != null && config.bossId == bossId)
                    {
                        if (config.prefab == null)
                        {
                            Debug.LogError($"[BossFactory] BossConfig '{bossId}' has no prefab.");
                            return null;
                        }
                        return Object.Instantiate(config.prefab, parent);
                    }
                }
            }
            Debug.LogError($"[BossFactory] Unknown bossId '{bossId}'. No BossConfig matches.");
            return null;
        }
    }
}
