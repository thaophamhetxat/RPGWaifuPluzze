#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace RPGWaifuPluzze.Unity
{
    [Serializable]
    public class CharacterPositionEntry
    {
        public string name;
        public string scene;
        public Vector3 position;
        public float rotationY;
    }

    [Serializable]
    public class CharacterPositionsFile
    {
        public int version = 1;
        public List<CharacterPositionEntry> characters = new List<CharacterPositionEntry>();
    }

    /// <summary>
    /// Reads and writes calibrated character positions (Hero, Isaiah, Boss) for F1 DevTools.
    /// Read priority: persistentDataPath/character_positions.json -> Assets/_Game/Data/Config/CharacterPositions.json -> scene defaults.
    /// </summary>
    public static class CharacterPositionConfigStore
    {
        public const int CurrentVersion = 1;
        public const string HeroKey = "Hero";
        public const string IsaiahKey = "Isaiah";
        public const string BossKey = "Boss";
        private const string PersistentFileName = "character_positions.json";
        private const string ProjectRelativePath = "_Game/Data/Config/CharacterPositions.json";

        private struct CachedTransformDefault
        {
            public Vector3 Position;
            public float RotationY;
        }

        private static readonly Dictionary<Transform, CachedTransformDefault> SceneDefaults =
            new Dictionary<Transform, CachedTransformDefault>();

        public static string PersistentFilePath =>
            Path.Combine(Application.persistentDataPath, PersistentFileName);

        public static string ProjectFilePath =>
            Path.Combine(Application.dataPath, ProjectRelativePath);

        public static void ClearSceneDefaultCache()
        {
            SceneDefaults.Clear();
        }

        public static void RecordSceneDefaultIfAbsent(Transform tf)
        {
            if (tf == null)
            {
                return;
            }

            if (!SceneDefaults.ContainsKey(tf))
            {
                SceneDefaults[tf] = new CachedTransformDefault
                {
                    Position = tf.localPosition,
                    RotationY = NormalizeAngle(tf.localEulerAngles.y)
                };
            }
        }

        public static bool TryGetSceneDefault(Transform tf, out Vector3 position, out float rotationY)
        {
            if (tf != null && SceneDefaults.TryGetValue(tf, out CachedTransformDefault cached))
            {
                position = cached.Position;
                rotationY = cached.RotationY;
                return true;
            }

            if (tf != null)
            {
                position = tf.localPosition;
                rotationY = NormalizeAngle(tf.localEulerAngles.y);
                return true;
            }

            position = Vector3.zero;
            rotationY = 0f;
            return false;
        }

        public static CharacterPositionsFile LoadBestAvailable(
            string persistentPathOverride = null,
            string projectPathOverride = null)
        {
            string persistentPath = !string.IsNullOrEmpty(persistentPathOverride)
                ? persistentPathOverride
                : PersistentFilePath;
            CharacterPositionsFile data = TryLoadFile(persistentPath);
            if (data != null)
            {
                return data;
            }

            string projectPath = !string.IsNullOrEmpty(projectPathOverride)
                ? projectPathOverride
                : ProjectFilePath;
            return TryLoadFile(projectPath);
        }

        public static void ApplyForScene(
            string sceneName,
            Transform heroRoot,
            Transform supportHeroRoot,
            Transform bossRoot,
            string persistentPathOverride = null,
            string projectPathOverride = null)
        {
            RecordSceneDefaultIfAbsent(heroRoot);
            RecordSceneDefaultIfAbsent(supportHeroRoot);
            RecordSceneDefaultIfAbsent(bossRoot);

            CharacterPositionsFile file = LoadBestAvailable(persistentPathOverride, projectPathOverride);
            if (file == null || file.characters == null || file.characters.Count == 0)
            {
                return;
            }

            ApplyEntryIfPresent(file, sceneName, HeroKey, heroRoot);
            ApplyEntryIfPresent(file, sceneName, IsaiahKey, supportHeroRoot);
            ApplyEntryIfPresent(file, sceneName, BossKey, bossRoot);
        }

        public static bool SaveForScene(
            string sceneName,
            Transform heroRoot,
            Transform supportHeroRoot,
            Transform bossRoot,
            out string savedPath,
            string customOutputPath = null)
        {
            string targetPath;
            bool isEditorProjectWrite = false;
            if (!string.IsNullOrEmpty(customOutputPath))
            {
                targetPath = customOutputPath;
            }
            else
            {
#if UNITY_EDITOR
                targetPath = ProjectFilePath;
                isEditorProjectWrite = true;
#else
                targetPath = PersistentFilePath;
#endif
            }

            CharacterPositionsFile file = TryLoadFile(targetPath) ?? new CharacterPositionsFile();
            if (file.characters == null)
            {
                file.characters = new List<CharacterPositionEntry>();
            }

            file.version = CurrentVersion;
            UpsertEntry(file, sceneName, HeroKey, heroRoot);
            UpsertEntry(file, sceneName, IsaiahKey, supportHeroRoot);
            UpsertEntry(file, sceneName, BossKey, bossRoot);

            savedPath = targetPath;
            if (!WriteFileAtomic(targetPath, file))
            {
                return false;
            }

            if (isEditorProjectWrite)
            {
                // Keep persistent override synced if it already exists so Priority-1 never shadows Editor saves.
                if (File.Exists(PersistentFilePath))
                {
                    WriteFileAtomic(PersistentFilePath, file);
                }

#if UNITY_EDITOR
                UnityEditor.AssetDatabase.Refresh();
#endif
            }

            return true;
        }

        public static float NormalizeAngle(float deg)
        {
            float wrapped = deg % 360f;
            if (wrapped < 0f)
            {
                wrapped += 360f;
            }
            return wrapped;
        }

        private static void ApplyEntryIfPresent(
            CharacterPositionsFile file,
            string sceneName,
            string key,
            Transform target)
        {
            if (target == null)
            {
                return;
            }

            CharacterPositionEntry entry = FindEntry(file, sceneName, key);
            if (entry == null)
            {
                return;
            }

            target.localPosition = entry.position;
            Vector3 euler = target.localEulerAngles;
            target.localEulerAngles = new Vector3(euler.x, NormalizeAngle(entry.rotationY), euler.z);
        }

        private static CharacterPositionEntry FindEntry(
            CharacterPositionsFile file,
            string sceneName,
            string key)
        {
            CharacterPositionEntry fallback = null;
            for (int i = 0; i < file.characters.Count; i++)
            {
                CharacterPositionEntry item = file.characters[i];
                if (item == null || !string.Equals(item.name, key, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (string.Equals(item.scene, sceneName, StringComparison.OrdinalIgnoreCase))
                {
                    return item;
                }

                if (string.IsNullOrEmpty(item.scene) && fallback == null)
                {
                    fallback = item;
                }
            }

            return fallback;
        }

        private static void UpsertEntry(
            CharacterPositionsFile file,
            string sceneName,
            string key,
            Transform target)
        {
            if (target == null)
            {
                return;
            }

            Vector3 pos = new Vector3(
                (float)Math.Round(target.localPosition.x, 4),
                (float)Math.Round(target.localPosition.y, 4),
                (float)Math.Round(target.localPosition.z, 4));
            float rotY = (float)Math.Round(NormalizeAngle(target.localEulerAngles.y), 2);

            for (int i = 0; i < file.characters.Count; i++)
            {
                CharacterPositionEntry existing = file.characters[i];
                if (existing != null &&
                    string.Equals(existing.name, key, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(existing.scene, sceneName, StringComparison.OrdinalIgnoreCase))
                {
                    existing.position = pos;
                    existing.rotationY = rotY;
                    return;
                }
            }

            file.characters.Add(new CharacterPositionEntry
            {
                name = key,
                scene = sceneName,
                position = pos,
                rotationY = rotY
            });
        }

        private static CharacterPositionsFile TryLoadFile(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path))
                {
                    return null;
                }

                string raw = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(raw))
                {
                    return null;
                }

                CharacterPositionsFile data = JsonUtility.FromJson<CharacterPositionsFile>(raw);
                if (data == null || data.version != CurrentVersion)
                {
                    return null;
                }

                return data;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CharacterPositionConfigStore] Could not load '{path}': {ex.Message}");
                return null;
            }
        }

        private static bool WriteFileAtomic(string path, CharacterPositionsFile file)
        {
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string tempPath = path + ".tmp";
                string json = JsonUtility.ToJson(file, true);
                File.WriteAllText(tempPath, json);
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
                File.Move(tempPath, path);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[CharacterPositionConfigStore] Could not write '{path}': {ex.Message}");
                return false;
            }
        }
    }
}
#endif
