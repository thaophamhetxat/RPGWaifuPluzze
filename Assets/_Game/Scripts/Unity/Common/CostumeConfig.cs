using UnityEngine;

namespace RPGWaifuPluzze.Unity
{
    [CreateAssetMenu(fileName = "Costume_", menuName = "RPGWaifuPluzze/CostumeConfig")]
    public class CostumeConfig : ScriptableObject
    {
        public GameObject bodyPrefab;
        public GameObject weaponPrefab;
        public GameObject hairPrefab;
        public Sprite portrait;
        public string title;
        [TextArea] public string description;
    }
}
