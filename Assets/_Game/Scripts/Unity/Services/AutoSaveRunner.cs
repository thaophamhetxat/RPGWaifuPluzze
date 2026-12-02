using RPGWaifuPluzze.Core;
using UnityEngine;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Auto-saves the loaded save data when dirty (debounced 2s), + force-save on pause/quit.
    /// Lives on the GameRoot GameObject; wired by GameRoot.Awake (Initialize).
    /// </summary>
    public class AutoSaveRunner : MonoBehaviour
    {
        private const float SaveDebounceSeconds = 2f;

        private ISaveService saveService;
        private PlayerSaveData saveData;
        private bool isDirty;
        private float lastSaveTime;

        public void Initialize(ISaveService saveService, PlayerSaveData saveData)
        {
            this.saveService = saveService;
            this.saveData = saveData;
        }

        public void MarkDirty()
        {
            isDirty = true;
        }

        private void Update()
        {
            if (isDirty && Time.unscaledTime - lastSaveTime >= SaveDebounceSeconds)
            {
                SaveNow();
            }
        }

        public void SaveNow()
        {
            if (saveService == null || saveData == null) return;
            saveService.Save(saveData);
            isDirty = false;
            lastSaveTime = Time.unscaledTime;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) SaveNow();
        }

        private void OnApplicationQuit()
        {
            SaveNow();
        }
    }
}
