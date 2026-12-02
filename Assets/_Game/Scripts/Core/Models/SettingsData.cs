using System;

namespace RPGWaifuPluzze.Core
{
    /// <summary>graphics: 0 = Thap, 1 = Trung binh, 2 = Cao.</summary>
    [Serializable]
    public class SettingsData
    {
        public bool music = true;
        public bool sfx = true;
        public int graphics = 1;
    }
}
