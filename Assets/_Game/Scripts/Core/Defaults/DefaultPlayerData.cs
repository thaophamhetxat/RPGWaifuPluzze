using System.Collections.Generic;

namespace RPGWaifuPluzze.Core
{
    /// <summary>
    /// Canonical starting numbers for a new game (ARCHITECTURE.md §3.4). Single source of defaults.
    /// Numbers below are the CURRENT placeholders consolidated from the Hero screen (B22–B28: gold 1480, gems 168, stamina 120/120, level 4, power 12500) — the MainHall screen still shows its own placeholders (12.5K / 2.853) until Phase 3 unifies the UI on the save.
    /// Hero id literal "RebelClause" duplicates HeroFactory.RebelClauseId (Unity side); Core cannot reference it (asmdef). If a second hero is added, move the id to a Core constant.
    /// Inventory starts EMPTY: the bag's 26 items have no stable item ids yet (BagGridController says real inventory binding is Phase 3) — Phase 3 defines item ids + seeds the starting inventory then.
    /// NOTE (C04): the UI still shows its own placeholders; these defaults only feed NEW save files for now. No controller changes its displayed numbers in C04.
    /// </summary>
    public static class DefaultPlayerData
    {
        public static PlayerSaveData CreateNew()
        {
            return new PlayerSaveData
            {
                version = 1,
                player = new PlayerData
                {
                    gold = 1480,
                    gems = 168,
                    stamina = 120,
                    staminaMax = 120,
                    level = 4,
                    power = 12500
                },
                heroes = new HeroesData
                {
                    activeHeroId = "RebelClause",
                    ownedHeroes = new List<HeroSaveData>
                    {
                        new HeroSaveData { heroId = "RebelClause", level = 4, exp = 0 }
                    }
                },
                inventory = new InventoryData
                {
                    items = new List<InventoryItemData>()
                },
                costumes = new CostumesData
                {
                    wornIndex = 0,
                    unlockedIndices = new List<int> { 0 }
                },
                progress = new ProgressData
                {
                    clearedStageIds = new List<int>()
                },
                settings = new SettingsData
                {
                    music = true,
                    sfx = true,
                    graphics = 1
                }
            };
        }
    }
}
