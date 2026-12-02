using System;

namespace RPGWaifuPluzze.Core
{
    /// <summary>Root save file (save.json, version 1). One section per class so a future split (save.json &gt; ~1MB → Data/*.json) moves sections without changing DTOs.</summary>
    [Serializable]
    public class PlayerSaveData
    {
        public int version = 1;
        public PlayerData player = new PlayerData();
        public HeroesData heroes = new HeroesData();
        public InventoryData inventory = new InventoryData();
        public CostumesData costumes = new CostumesData();
        public ProgressData progress = new ProgressData();
        public SettingsData settings = new SettingsData();
    }
}
