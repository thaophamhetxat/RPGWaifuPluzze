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
        public int starCount = 4;
    }
}
