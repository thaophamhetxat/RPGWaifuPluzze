using System;
using UnityEngine;

namespace RPGWaifuPluzze.Unity
{
    [Serializable]
    public class HeroPresentationEntry
    {
        public HeroConfig heroConfig;
        public RuntimeAnimatorController animatorController;
        public GameObject facialPrefab;
        public CostumeConfig[] costumes;
        public Sprite fallbackPortrait;
        // Mặc định 3 sao theo quy tắc nâng sao
        public int starCount = 3;
    }
}
