using System;
using System.Collections.Generic;

namespace RPGWaifuPluzze.Core
{
    [Serializable]
    public class HeroSaveData
    {
        public string heroId;
        public int level;
        public int exp;
    }

    [Serializable]
    public class HeroesData
    {
        public List<HeroSaveData> ownedHeroes = new List<HeroSaveData>();
        public string activeHeroId;
    }
}
