#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using UnityEngine.SceneManagement;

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
            "Sói (BossRoot)"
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

            Transform hero = board != null && board.heroRoot != null ? board.heroRoot
                : arena != null && arena.heroRoot != null ? arena.heroRoot
                : battle != null && battle.heroRoot != null ? battle.heroRoot
                : null;
            if (hero == null)
            {
                GameObject heroGo = GameObject.Find("HeroRoot");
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
    }
}
#endif
