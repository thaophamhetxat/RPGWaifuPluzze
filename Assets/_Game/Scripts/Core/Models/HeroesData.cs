using System;
using System.Collections.Generic;

namespace RPGWaifuPluzze.Core
{
    public static class HeroIds
    {
        public const string RebelClause = "RebelClause";
        public const string Isaiah = "Isaiah";
    }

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
        public string hallHeroId;
        public List<string> formationHeroIds = new List<string>();
    }
}
