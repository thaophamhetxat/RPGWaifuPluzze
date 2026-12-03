using UnityEngine;

namespace RPGWaifuPluzze.Unity
{
    public static class GameConstants
    {
        public static class Scenes
        {
            public const string SampleScene = "SampleScene";
            public const string MainHall = "MainHall";
            public const string Bag = "Bag";
            public const string Hero = "Hero";
            public const string HeroCostume = "HeroCostume";
            public const string Battle = "Battle";
            public const string Match3Battle = "Match3Battle";
            // Scene test, không có trong Build Settings.
            public const string RebelClauseTest = "RebelClauseTest";
        }

        public static class PlayerPrefsKeys
        {
            // Key B28b đã lưu trên máy người chơi — KHÔNG đổi giá trị này.
            public const string WornCostume = "HeroWornCostume";
        }

        public static class ResourcePaths
        {
            // Gốc duy nhất của ảnh game dùng (xem Việc 8).
            public const string ImagesRoot = "Art/Images";
            public const string Icons = "Art/Images/Icons";
            public const string Items = "Art/Images/Items";
            public const string Skills = "Art/Images/Skills";
            public const string Backgrounds = "Art/Images/Backgrounds";
            public const string Ui = "Art/Images/UI";
        }

        public static class Colors
        {
            public static readonly Color32 Gold = new Color32(222, 186, 106, 255);        // #DEBA6A
            public static readonly Color32 PillTop = new Color32(14, 13, 16, 255);        // #0E0D10
            public static readonly Color32 PillMid = new Color32(22, 21, 26, 255);        // #16151A
            public static readonly Color32 PillBottom = new Color32(42, 40, 46, 255);     // #2A282E
            public static readonly Color32 PillEdge = new Color32(74, 60, 36, 255);       // #4A3C24
            public static readonly Color32 NumberIvory = new Color32(240, 238, 230, 255); // #F0EEE6
        }
    }
}
