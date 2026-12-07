using RPGWaifuPluzze.Core;
using UnityEngine;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Persistent root for the whole play session (DontDestroyOnLoad).
    /// Created once — either from the Bootstrap scene's GameRoot.prefab instance,
    /// or by AutoInit when Play is pressed directly in any scene.
    /// Services (HeroFactory, LocalSaveService...) register here in C03/C04.
    /// </summary>
    public class GameRoot : MonoBehaviour
    {
        public static GameRoot Instance { get; private set; }
        public HeroFactory HeroFactory { get; private set; }
        public BossFactory BossFactory { get; private set; }
        public ISaveService SaveService { get; private set; }
        public PlayerSaveData SaveData { get; private set; }
        public AutoSaveRunner AutoSaveRunner { get; private set; }
        public string SelectedHeroId { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoInit()
        {
            if (Instance != null)
                return;
            GameObject rootObject = new GameObject("GameRoot");
            rootObject.AddComponent<GameRoot>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (Application.isPlaying)
            {
                DontDestroyOnLoad(gameObject);
            }
            HeroFactory = new HeroFactory(new RebelClauseCostumeAssembler(), new IsaiahCostumeAssembler());
            BossFactory = new BossFactory();
            SaveService = new LocalSaveService();
            SaveData = SaveService.Load();
            SelectedHeroId = SaveData != null && SaveData.heroes != null && !string.IsNullOrEmpty(SaveData.heroes.activeHeroId)
                ? SaveData.heroes.activeHeroId
                : HeroIds.RebelClause;
            AutoSaveRunner = gameObject.AddComponent<AutoSaveRunner>();
            AutoSaveRunner.Initialize(SaveService, SaveData);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            gameObject.AddComponent<DevOverlayController>();
#endif
        }
    }
}
