using System.Collections.Generic;
using System.IO;
using RPGWaifuPluzze.Core;
using UnityEngine;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// JSON save in Application.persistentDataPath (save.json, version 1).
    /// Safe write: write save.json.tmp, copy current save.json to save.json.bak, then replace.
    /// Read order: save.json → save.json.bak → new save (DefaultPlayerData).
    /// Migrates the old PlayerPrefs "HeroWornCostume" key once (when creating a new save; a stale key is also deleted when a save already exists), then the key is dead.
    /// Split rule (not implemented yet): when save.json exceeds ~1MB, split into Data/*.json — each section is its own class, so splitting moves sections without changing DTOs.
    /// </summary>
    public class LocalSaveService : ISaveService
    {
        private const string SaveFileName = "save.json";
        private const string BackupFileName = "save.json.bak";
        private const string TempFileName = "save.json.tmp";
        private const int CurrentVersion = 1;

        private string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);
        private string BackupPath => Path.Combine(Application.persistentDataPath, BackupFileName);
        private string TempPath => Path.Combine(Application.persistentDataPath, TempFileName);

        public bool HasSave()
        {
            return File.Exists(SavePath) || File.Exists(BackupPath);
        }

        public PlayerSaveData Load()
        {
            PlayerSaveData data = TryLoadFile(SavePath) ?? TryLoadFile(BackupPath);
            if (data == null)
            {
                data = DefaultPlayerData.CreateNew();
                MigrateWornCostumeFromPlayerPrefs(data);
                Save(data);
                return data;
            }
            DeleteStalePlayerPrefsKey();
            bool seededInventory = EnsureInventorySeeded(data);
            bool seededHeroes = HeroFormationService.EnsureOwnedHeroesAndFormation(data);
            bool migratedEquip = HeroStatCalculator.MigrateEquippedHeroIds(data);
            // Migrate một lần cho save cũ: gán 3 sao mặc định nếu thiếu field stars, bổ sung 5 nguyên liệu Prompt 79 và 26 vật phẩm Prompt 80 nếu chưa có
            bool migratedStars = HeroStarProgression.MigrateHeroStars(data);
            bool seededStarMaterials = HeroStarProgression.EnsureStarBreakthroughMaterialsSeeded(data);
            bool seededPrompt80Items = DefaultPlayerData.EnsurePrompt80ItemsSeeded(data);
            if (seededInventory || seededHeroes || migratedEquip || migratedStars || seededStarMaterials || seededPrompt80Items)
            {
                Save(data);
            }
            return data;
        }

        public void Save(PlayerSaveData data)
        {
            try
            {
                data.version = CurrentVersion;
                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(TempPath, json);
                if (File.Exists(SavePath))
                {
                    File.Copy(SavePath, BackupPath, true);
                }
                if (File.Exists(SavePath))
                {
                    File.Delete(SavePath);
                }
                File.Move(TempPath, SavePath);
            }
            catch (System.Exception exception)
            {
                Debug.LogError($"[LocalSaveService] Could not save '{SavePath}': {exception.Message}");
            }
        }

        public void DeleteSave()
        {
            if (File.Exists(SavePath)) File.Delete(SavePath);
            if (File.Exists(BackupPath)) File.Delete(BackupPath);
            if (File.Exists(TempPath)) File.Delete(TempPath);
        }

        private PlayerSaveData TryLoadFile(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                PlayerSaveData data = JsonUtility.FromJson<PlayerSaveData>(File.ReadAllText(path));
                if (data == null || data.version != CurrentVersion) return null;
                return data;
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning($"[LocalSaveService] Could not load '{path}': {exception.Message}");
                return null;
            }
        }

        private void MigrateWornCostumeFromPlayerPrefs(PlayerSaveData data)
        {
            string key = GameConstants.PlayerPrefsKeys.WornCostume;
            if (!PlayerPrefs.HasKey(key)) return;
            data.costumes.wornIndex = Mathf.Clamp(PlayerPrefs.GetInt(key, 0), 0, 2);
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
            Debug.Log($"[LocalSaveService] Migrated worn costume {data.costumes.wornIndex} from PlayerPrefs into save.json.");
        }

        // C04/C05 saves on device have an empty inventory; without seeding, the bag would be empty after D03.
        // Equipment items are non-consumable so a valid post-D03 inventory is never empty, making Count == 0 safe.
        private bool EnsureInventorySeeded(PlayerSaveData data)
        {
            if (data.inventory == null)
            {
                data.inventory = new InventoryData();
            }
            if (data.inventory.items == null)
            {
                data.inventory.items = new List<InventoryItemData>();
            }
            if (data.inventory.items.Count > 0) return false;
            data.inventory.items = DefaultPlayerData.CreateStartingInventory();
            Debug.Log("[LocalSaveService] Seeded starting inventory (26 items) into existing save.");
            return true;
        }

        private void DeleteStalePlayerPrefsKey()
        {
            string key = GameConstants.PlayerPrefsKeys.WornCostume;
            if (PlayerPrefs.HasKey(key))
            {
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
                Debug.Log("[LocalSaveService] Deleted stale PlayerPrefs worn-costume key (save.json is authoritative).");
            }
        }
    }
}
