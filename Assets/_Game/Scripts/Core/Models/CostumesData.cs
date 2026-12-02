using System;
using System.Collections.Generic;

namespace RPGWaifuPluzze.Core
{
    [Serializable]
    public class CostumesData
    {
        public int wornIndex;
        public List<int> unlockedIndices = new List<int>();
    }
}
