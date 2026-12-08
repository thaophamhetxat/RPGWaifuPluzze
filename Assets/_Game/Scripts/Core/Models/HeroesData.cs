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
        // Số sao của anh hùng (mặc định 3 sao; dùng để mở giới hạn cấp 30/50/70/90)
        public int stars = 3;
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
