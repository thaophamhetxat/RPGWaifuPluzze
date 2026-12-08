#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// DevTools tab: select character via dropdown (Hero / Isaiah / Soi), tune position (step 0.1) & rotationY (step 1 deg) live,
    /// Reset to scene defaults, Copy Config, or Save all 3 characters to CharacterPositions.json / persistentDataPath.
    /// </summary>
    public class TransformTunerTab
    {
        public const float PositionStep = 0.1f;
        public const float RotationYStep = 1f;

        public static readonly string[] CharacterLabels =
        {
            "Hero (HeroRoot)",
            "Isaiah (SupportHeroRoot)",
            "Thú Băng Tinh (BossRoot)"
        };

        public static readonly string[] CharacterKeys =
        {
            CharacterPositionConfigStore.HeroKey,
            CharacterPositionConfigStore.IsaiahKey,
            CharacterPositionConfigStore.BossKey
        };

        private readonly Transform[] targets = new Transform[3];
        private readonly Vector3[] defaultPositions = new Vector3[3];
        private readonly float[] defaultRotationsY = new float[3];
        private string cachedSceneName = string.Empty;
        private int selectedIndex;
        private bool dropdownOpen;
        private string statusMessage = string.Empty;
        private float statusMessageTime;

        public int SelectedIndex => selectedIndex;
        public string SelectedLabel => CharacterLabels[selectedIndex];
        public Transform SelectedTarget => targets[selectedIndex];
        public string TargetName => SelectedTarget != null ? SelectedTarget.name : null;
        public string LastStatusMessage => statusMessage;

        public void Refresh()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            Match3BoardController board = Object.FindAnyObjectByType<Match3BoardController>();
            Match3ArenaController arena = Object.FindAnyObjectByType<Match3ArenaController>();
            BattleController battle = Object.FindAnyObjectByType<BattleController>();
            Match3SupportHeroController support = Object.FindAnyObjectByType<Match3SupportHeroController>();
            HeroController heroController = Object.FindAnyObjectByType<HeroController>();

            Transform hero = board != null && board.heroRoot != null ? board.heroRoot
                : arena != null && arena.heroRoot != null ? arena.heroRoot
                : battle != null && battle.heroRoot != null ? battle.heroRoot
                : heroController != null && heroController.HeroRoot != null ? heroController.HeroRoot
                : null;
            if (hero == null)
            {
                GameObject heroGo = GameObject.Find("HeroRoot") ?? GameObject.Find("HeroStageRoot");
                if (heroGo != null)
                {
                    hero = heroGo.transform;
                }
                else
                {
                    RebelClauseAssembler assembler = Object.FindAnyObjectByType<RebelClauseAssembler>();
                    if (assembler != null)
                    {
                        hero = assembler.transform.parent != null ? assembler.transform.parent : assembler.transform;
                    }
                }
            }

            Transform isaiah = support != null ? support.transform : null;
            if (isaiah == null)
            {
                GameObject isaiahGo = GameObject.Find("SupportHeroRoot");
                if (isaiahGo != null)
                {
                    isaiah = isaiahGo.transform;
                }
                else if (heroController != null &&
                         heroController.FormationSlot2StageRoot != null &&
                         heroController.FormationSlot2StageRoot.gameObject.activeInHierarchy)
                {
                    isaiah = heroController.FormationSlot2StageRoot;
                }
                else
                {
                    GameObject slot2Go = GameObject.Find("FormationSlot2StageRoot");
                    if (slot2Go != null)
                    {
                        isaiah = slot2Go.transform;
                    }
                }
            }

            Transform boss = board != null && board.bossRoot != null ? board.bossRoot
                : battle != null && battle.bossPlaceholder != null ? battle.bossPlaceholder
                : null;
            if (boss == null)
            {
                GameObject bossGo = GameObject.Find("BossRoot") ?? GameObject.Find("BossPlaceholder");
                if (bossGo != null)
                {
                    boss = bossGo.transform;
                }
            }

            SetTargetsInternal(sceneName, hero, isaiah, boss);
        }

        public void SetTargetsForTest(Transform hero, Transform isaiah, Transform boss, string sceneName = "Match3Battle")
        {
            cachedSceneName = string.Empty;
            SetTargetsInternal(sceneName, hero, isaiah, boss);
        }

        private void SetTargetsInternal(string sceneName, Transform hero, Transform isaiah, Transform boss)
        {
            Transform[] next = { hero, isaiah, boss };
            bool sceneChanged = sceneName != cachedSceneName;
            cachedSceneName = sceneName;

            for (int i = 0; i < 3; i++)
            {
                if (sceneChanged || next[i] != targets[i])
                {
                    targets[i] = next[i];
                    if (targets[i] != null)
                    {
                        CharacterPositionConfigStore.TryGetSceneDefault(
                            targets[i],
                            out defaultPositions[i],
                            out defaultRotationsY[i]);
                    }
                    else
                    {
                        defaultPositions[i] = Vector3.zero;
                        defaultRotationsY[i] = 0f;
                    }
                }
            }
        }

        public void SelectCharacter(int index)
        {
            selectedIndex = Mathf.Clamp(index, 0, CharacterLabels.Length - 1);
            dropdownOpen = false;
        }

        public void StepPosition(int axis, int direction)
        {
            Transform target = SelectedTarget;
            if (target == null || direction == 0)
            {
                return;
            }

            float delta = Mathf.Sign(direction) * PositionStep;
            Vector3 pos = target.localPosition;
            if (axis == 0) pos.x = Mathf.Clamp(pos.x + delta, -5f, 5f);
            else if (axis == 1) pos.y = Mathf.Clamp(pos.y + delta, -3f, 3f);
            else if (axis == 2) pos.z = Mathf.Clamp(pos.z + delta, -5f, 5f);
            target.localPosition = pos;
        }

        public void StepRotationY(int direction)
        {
            Transform target = SelectedTarget;
            if (target == null || direction == 0)
            {
                return;
            }

            float delta = Mathf.Sign(direction) * RotationYStep;
            Vector3 euler = target.localEulerAngles;
            float nextY = CharacterPositionConfigStore.NormalizeAngle(euler.y + delta);
            target.localEulerAngles = new Vector3(euler.x, nextY, euler.z);
        }

        public void ResetSelected()
        {
            Transform target = SelectedTarget;
            if (target == null)
            {
                return;
            }

            target.localPosition = defaultPositions[selectedIndex];
            Vector3 euler = target.localEulerAngles;
            target.localEulerAngles = new Vector3(euler.x, defaultRotationsY[selectedIndex], euler.z);
        }

        public bool SaveAll(out string savedPath, string customOutputPath = null)
        {
            string sceneName = !string.IsNullOrEmpty(cachedSceneName)
                ? cachedSceneName
                : SceneManager.GetActiveScene().name;
            bool ok = CharacterPositionConfigStore.SaveForScene(
                sceneName,
                targets[0],
                targets[1],
                targets[2],
                out savedPath,
                customOutputPath);

            statusMessage = ok
                ? "Đã lưu: " + savedPath
                : "Lưu thất bại: " + savedPath;
            statusMessageTime = Time.unscaledTime;
            return ok;
        }

        public void Draw()
        {
            if (targets[0] == null && targets[1] == null && targets[2] == null)
            {
                GUILayout.Label("No characters in this scene.");
                return;
            }

            string arrow = dropdownOpen ? " ▲" : " ▼";
            if (GUILayout.Button("Nhân vật: " + CharacterLabels[selectedIndex] + arrow, GUILayout.Height(36)))
            {
                dropdownOpen = !dropdownOpen;
            }

            if (dropdownOpen)
            {
                GUILayout.BeginVertical("box");
                for (int i = 0; i < CharacterLabels.Length; i++)
                {
                    string prefix = i == selectedIndex ? "● " : "   ";
                    if (GUILayout.Button(prefix + CharacterLabels[i], GUILayout.Height(32)))
                    {
                        SelectCharacter(i);
                    }
                }
                GUILayout.EndVertical();
            }

            Transform target = SelectedTarget;
            if (target == null)
            {
                GUILayout.Label("Không có " + CharacterLabels[selectedIndex] + " trong scene này.");
            }
            else
            {
                GUILayout.Label("Target: " + target.name);
                Vector3 pos = target.localPosition;
                float rotY = CharacterPositionConfigStore.NormalizeAngle(target.localEulerAngles.y);

                pos.x = AxisRow("Pos X", pos.x, -5f, 5f, PositionStep, out bool changedX);
                pos.y = AxisRow("Pos Y", pos.y, -3f, 3f, PositionStep, out bool changedY);
                pos.z = AxisRow("Pos Z", pos.z, -5f, 5f, PositionStep, out bool changedZ);
                if (changedX || changedY || changedZ)
                {
                    target.localPosition = pos;
                }

                float nextRotY = AxisRow("Rot Y", rotY, 0f, 360f, RotationYStep, out bool changedRot);
                if (changedRot)
                {
                    Vector3 euler = target.localEulerAngles;
                    target.localEulerAngles = new Vector3(
                        euler.x,
                        CharacterPositionConfigStore.NormalizeAngle(nextRotY),
                        euler.z);
                }
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Save", GUILayout.Height(40)))
            {
                SaveAll(out _);
            }
            if (GUILayout.Button("Reset", GUILayout.Height(40)))
            {
                ResetSelected();
            }
            if (GUILayout.Button("Copy Config", GUILayout.Height(40)) && target != null)
            {
                Vector3 p = target.localPosition;
                float ry = CharacterPositionConfigStore.NormalizeAngle(target.localEulerAngles.y);
                string json = string.Format(
                    "{{\"character\":\"{0}\",\"root\":\"{1}\",\"position\":{{\"x\":{2:F4},\"y\":{3:F4},\"z\":{4:F4}}},\"rotationY\":{5:F2}}}",
                    CharacterKeys[selectedIndex], target.name, p.x, p.y, p.z, ry);
                GUIUtility.systemCopyBuffer = json;
                statusMessage = "Copied: " + json;
                statusMessageTime = Time.unscaledTime;
            }
#if UNITY_EDITOR
            if (GUILayout.Button("Bake to Scene", GUILayout.Height(40)))
            {
                BakeToScene(out _);
            }
#endif
            GUILayout.EndHorizontal();

            if (!string.IsNullOrEmpty(statusMessage) && Time.unscaledTime - statusMessageTime < 5f)
            {
                GUILayout.Label(statusMessage);
            }
        }

        private static float AxisRow(string label, float value, float min, float max, float step, out bool changed)
        {
            changed = false;
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(70));
            float sliderVal = GUILayout.HorizontalSlider(value, min, max);
            if (GUILayout.Button("-", GUILayout.Width(34)))
            {
                value = Mathf.Clamp(value - step, min, max);
                changed = true;
            }
            else if (GUILayout.Button("+", GUILayout.Width(34)))
            {
                value = Mathf.Clamp(value + step, min, max);
                changed = true;
            }
            else if (!Mathf.Approximately(sliderVal, value))
            {
                value = Mathf.Clamp(sliderVal, min, max);
                changed = true;
            }
            GUILayout.Label(value.ToString("F2"), GUILayout.Width(64));
            GUILayout.EndHorizontal();
            return value;
        }

#if UNITY_EDITOR
        private const string PendingBakeScenePathKey = "RPGWaifuPluzze.DevTools.PendingBakeScenePath";
        private const string PendingBakeJsonPathKey = "RPGWaifuPluzze.DevTools.PendingBakeJsonPath";

        private static readonly string[] HeroCandidateNames = { "HeroRoot", "HeroStageRoot" };
        private static readonly string[] IsaiahCandidateNames = { "SupportHeroRoot", "FormationSlot2StageRoot" };
        private static readonly string[] Match3BossCandidateNames = { "BossRoot", "BossPlaceholder" };
        private static readonly string[] DefaultBossCandidateNames = { "BossPlaceholder", "BossRoot" };

        /// <summary>
        /// Reads saved positions from CharacterPositions.json and bakes matching characters into the active Editor scene file.
        /// In PlayMode, queues a deferred save upon exiting PlayMode so edits persist to the .unity asset cleanly.
        /// </summary>
        public bool BakeToScene(out string summary, string customJsonPath = null, bool saveScene = true)
        {
            bool ok = BakeActiveSceneFromJson(
                out _,
                out _,
                out _,
                out summary,
                customJsonPath,
                saveScene);
            statusMessage = summary;
            statusMessageTime = Time.unscaledTime;
            Debug.Log("[DevTools] " + summary);
            return ok;
        }

        public static bool BakeActiveSceneFromJson(
            out int appliedCount,
            out List<string> appliedNames,
            out List<string> skippedNames,
            out string summary,
            string customJsonPath = null,
            bool saveScene = true)
        {
            appliedCount = 0;
            appliedNames = new List<string>();
            skippedNames = new List<string>();

            string jsonPath = !string.IsNullOrEmpty(customJsonPath)
                ? customJsonPath
                : CharacterPositionConfigStore.ProjectFilePath;

            if (!TryReadPositionsFile(jsonPath, out CharacterPositionsFile file, out string readError))
            {
                summary = readError;
                return false;
            }

            Scene activeScene = EditorSceneManager.GetActiveScene();
            if (!activeScene.IsValid())
            {
                summary = "Bake thất bại: không có scene hợp lệ đang mở.";
                return false;
            }

            appliedCount = ApplyEntriesToScene(activeScene, file, appliedNames, skippedNames);
            if (appliedCount <= 0)
            {
                summary = string.Format(
                    "Không có nhân vật nào để áp cho scene: {0} ({1})",
                    activeScene.name,
                    string.Join(", ", skippedNames));
                return false;
            }

            string appliedText = string.Join(", ", appliedNames);
            if (!Application.isPlaying)
            {
                EditorSceneManager.MarkSceneDirty(activeScene);
                if (saveScene && !string.IsNullOrEmpty(activeScene.path))
                {
                    if (!EditorSceneManager.SaveScene(activeScene))
                    {
                        summary = "Bake thất bại khi lưu scene: " + activeScene.path;
                        return false;
                    }
                }

                summary = string.Format(
                    "Đã áp vào scene: {0} — {1} nhân vật ({2})",
                    activeScene.name,
                    appliedCount,
                    appliedText);
                return true;
            }

            if (saveScene && !string.IsNullOrEmpty(activeScene.path))
            {
                SessionState.SetString(PendingBakeScenePathKey, activeScene.path);
                SessionState.SetString(PendingBakeJsonPathKey, jsonPath);
                EditorApplication.playModeStateChanged -= OnPlayModeStateChangedForBake;
                EditorApplication.playModeStateChanged += OnPlayModeStateChangedForBake;
            }

            summary = string.Format(
                "Đã áp vào scene: {0} — {1} nhân vật ({2}) [tự lưu .unity khi tắt Play]",
                activeScene.name,
                appliedCount,
                appliedText);
            return true;
        }

        private static bool TryReadPositionsFile(
            string jsonPath,
            out CharacterPositionsFile file,
            out string error)
        {
            file = null;
            error = string.Empty;

            if (string.IsNullOrEmpty(jsonPath) || !File.Exists(jsonPath))
            {
                error = "Không tìm thấy file JSON: " + jsonPath;
                return false;
            }

            try
            {
                string raw = File.ReadAllText(jsonPath);
                if (string.IsNullOrWhiteSpace(raw))
                {
                    error = "File JSON rỗng: " + jsonPath;
                    return false;
                }

                file = JsonUtility.FromJson<CharacterPositionsFile>(raw);
                if (file == null || file.characters == null || file.characters.Count == 0)
                {
                    error = "File JSON không có dữ liệu nhân vật: " + jsonPath;
                    return false;
                }

                return true;
            }
            catch (System.Exception ex)
            {
                file = null;
                error = "Lỗi đọc JSON (" + jsonPath + "): " + ex.Message;
                return false;
            }
        }

        private static int ApplyEntriesToScene(
            Scene scene,
            CharacterPositionsFile file,
            List<string> appliedNames,
            List<string> skippedNames)
        {
            int appliedCount = 0;
            bool isMatch3Scene = string.Equals(scene.name, "Match3Battle", System.StringComparison.OrdinalIgnoreCase);

            ApplySingleCharacter(
                scene,
                file,
                CharacterPositionConfigStore.HeroKey,
                HeroCandidateNames,
                appliedNames,
                skippedNames,
                ref appliedCount);
            ApplySingleCharacter(
                scene,
                file,
                CharacterPositionConfigStore.IsaiahKey,
                IsaiahCandidateNames,
                appliedNames,
                skippedNames,
                ref appliedCount);
            ApplySingleCharacter(
                scene,
                file,
                CharacterPositionConfigStore.BossKey,
                isMatch3Scene ? Match3BossCandidateNames : DefaultBossCandidateNames,
                appliedNames,
                skippedNames,
                ref appliedCount);

            return appliedCount;
        }

        private static void ApplySingleCharacter(
            Scene scene,
            CharacterPositionsFile file,
            string key,
            string[] candidateNames,
            List<string> appliedNames,
            List<string> skippedNames,
            ref int appliedCount)
        {
            CharacterPositionEntry entry = FindEntryForScene(file, scene.name, key);
            if (entry == null)
            {
                skippedNames.Add(key + " (không có trong JSON)");
                return;
            }

            Transform target = FindTransformInScene(scene, candidateNames);
            if (target == null)
            {
                skippedNames.Add(key + " (không có trong scene)");
                return;
            }

            if (!Application.isPlaying)
            {
                Undo.RecordObject(target, "Bake Character Position");
            }

            target.localPosition = entry.position;
            Vector3 euler = target.localEulerAngles;
            target.localEulerAngles = new Vector3(
                euler.x,
                CharacterPositionConfigStore.NormalizeAngle(entry.rotationY),
                euler.z);

            if (!Application.isPlaying)
            {
                EditorUtility.SetDirty(target);
            }

            appliedNames.Add(key + " (" + target.name + ")");
            appliedCount++;
        }

        private static CharacterPositionEntry FindEntryForScene(
            CharacterPositionsFile file,
            string sceneName,
            string key)
        {
            CharacterPositionEntry fallback = null;
            for (int i = 0; i < file.characters.Count; i++)
            {
                CharacterPositionEntry item = file.characters[i];
                if (item == null || !string.Equals(item.name, key, System.StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (string.Equals(item.scene, sceneName, System.StringComparison.OrdinalIgnoreCase))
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

        private static Transform FindTransformInScene(Scene scene, string[] candidateNames)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int c = 0; c < candidateNames.Length; c++)
            {
                string candidate = candidateNames[c];
                for (int r = 0; r < roots.Length; r++)
                {
                    Transform[] transforms = roots[r].GetComponentsInChildren<Transform>(true);
                    for (int t = 0; t < transforms.Length; t++)
                    {
                        if (string.Equals(transforms[t].name, candidate, System.StringComparison.Ordinal))
                        {
                            return transforms[t];
                        }
                    }
                }
            }

            return null;
        }

        private static void OnPlayModeStateChangedForBake(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode)
            {
                return;
            }

            EditorApplication.playModeStateChanged -= OnPlayModeStateChangedForBake;
            string pendingScenePath = SessionState.GetString(PendingBakeScenePathKey, string.Empty);
            string pendingJsonPath = SessionState.GetString(PendingBakeJsonPathKey, string.Empty);
            SessionState.EraseString(PendingBakeScenePathKey);
            SessionState.EraseString(PendingBakeJsonPathKey);

            if (string.IsNullOrEmpty(pendingScenePath))
            {
                return;
            }

            Scene activeScene = EditorSceneManager.GetActiveScene();
            if (activeScene.IsValid() &&
                string.Equals(activeScene.path, pendingScenePath, System.StringComparison.OrdinalIgnoreCase))
            {
                BakeActiveSceneFromJson(
                    out _,
                    out _,
                    out _,
                    out string summary,
                    pendingJsonPath,
                    saveScene: true);
                Debug.Log("[DevTools] Play->Edit Bake: " + summary);
                return;
            }

            if (!TryReadPositionsFile(pendingJsonPath, out CharacterPositionsFile file, out string readError))
            {
                Debug.LogWarning("[DevTools] Play->Edit Bake skipped: " + readError);
                return;
            }

            Scene targetScene = EditorSceneManager.OpenScene(pendingScenePath, OpenSceneMode.Additive);
            if (!targetScene.IsValid())
            {
                return;
            }

            var appliedNames = new List<string>();
            var skippedNames = new List<string>();
            int appliedCount = ApplyEntriesToScene(targetScene, file, appliedNames, skippedNames);
            if (appliedCount > 0)
            {
                EditorSceneManager.MarkSceneDirty(targetScene);
                EditorSceneManager.SaveScene(targetScene);
                Debug.Log(string.Format(
                    "[DevTools] Play->Edit Bake saved {0}: {1} nhân vật ({2})",
                    targetScene.name,
                    appliedCount,
                    string.Join(", ", appliedNames)));
            }

            EditorSceneManager.CloseScene(targetScene, true);
        }
#endif
    }
}
#endif
