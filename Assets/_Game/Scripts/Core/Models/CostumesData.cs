using System;
using System.Collections.Generic;

namespace RPGWaifuPluzze.Core
{
    [Serializable]
    public class HeroCostumeSaveData
    {
        public string heroId;
        public int wornIndex;
        public List<int> unlockedIndices = new List<int>();
    }

    [Serializable]
    public class CostumesData
    {
        public int wornIndex;
        public List<int> unlockedIndices = new List<int>();
        public List<HeroCostumeSaveData> heroCostumes = new List<HeroCostumeSaveData>();
    }
}
