using System.Collections.Generic;
using UnityEngine;

namespace RPGWaifuPluzze.Unity
{
    public class RebelClauseAssembler : MonoBehaviour
    {
        private const string BonePrefix = "Bip001";
        private const string DefaultWeaponBoneName = "Bip001 R Hand";
        private const string ExpectedAnimRootName = "Hero_Clause_Traitor_Vari05_Body";

        public const string WornCostumePrefKey = "HeroWornCostume";
        public const int CostumeCount = 3;

        [SerializeField] private GameObject hairRoot;
        [SerializeField] private GameObject facialRoot;
        [SerializeField] private GameObject weaponRoot;
        [SerializeField] private string weaponBoneName = DefaultWeaponBoneName;
        [SerializeField] private Vector3 weaponLocalEulerOffset = new Vector3(5.18f, -11.38f, -0.52f);

        [Header("Optional Auto-Sync Worn Costume On Start (MainHall)")]
        [SerializeField] private bool syncWornCostumeOnStart;
        [SerializeField] private Transform syncHeroRoot;
        [SerializeField] private RuntimeAnimatorController syncAnimatorController;
        [SerializeField] private GameObject syncFacialPrefab;
        [SerializeField] private GameObject[] syncBodyPrefabs;
        [SerializeField] private GameObject[] syncWeaponPrefabs;
        [SerializeField] private GameObject[] syncHairPrefabs;

        private void Awake()
        {
            Assemble();
        }

        private void Start()
        {
            if (Application.isPlaying && syncWornCostumeOnStart && syncHeroRoot != null)
            {
                ApplyWornCostume(
                    syncHeroRoot,
                    gameObject,
                    syncAnimatorController,
                    syncFacialPrefab,
                    syncBodyPrefabs,
                    syncWeaponPrefabs,
                    syncHairPrefabs);
            }
        }

        public static int GetWornCostumeIndex()
        {
            return Mathf.Clamp(PlayerPrefs.GetInt(WornCostumePrefKey, 0), 0, CostumeCount - 1);
        }

        public static void SaveWornCostumeIndex(int costumeIndex)
        {
            PlayerPrefs.SetInt(WornCostumePrefKey, Mathf.Clamp(costumeIndex, 0, CostumeCount - 1));
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Reads the persisted worn costume from PlayerPrefs and applies it to heroRoot.
        /// If costume 0 (Vari05) is already active, normalizes the hierarchy and binds the stable Animator on heroRoot.
        /// </summary>
        public static GameObject ApplyWornCostume(
            Transform heroRoot,
            GameObject currentHeroModel,
            RuntimeAnimatorController animatorController,
            GameObject facialPrefab,
            GameObject[] bodyPrefabs,
            GameObject[] weaponPrefabs,
            GameObject[] hairPrefabs)
        {
            int wornIndex = GetWornCostumeIndex();
            if (wornIndex == 0 && currentHeroModel != null)
            {
                GameObject normalized = NormalizeModelForHeroRoot(heroRoot, currentHeroModel);
                BindHeroRootAnimator(heroRoot, animatorController);
                return normalized;
            }

            if (SwapCostume(
                heroRoot,
                currentHeroModel,
                wornIndex,
                animatorController,
                facialPrefab,
                bodyPrefabs,
                weaponPrefabs,
                hairPrefabs,
                out GameObject newModel))
            {
                return newModel;
            }

            return currentHeroModel;
        }

        /// <summary>
        /// Shared costume swap for HeroCostume, Hero, and MainHall scenes.
        /// Keeps a single stable Animator on heroRoot and normalizes the swapped model hierarchy
        /// so Generic Idle clip curves (Hero_Clause_Traitor_Vari05_Body/Bip001/...) bind on every costume.
        /// </summary>
        public static bool SwapCostume(
            Transform heroRoot,
            GameObject currentHeroModel,
            int costumeIndex,
            RuntimeAnimatorController animatorController,
            GameObject facialPrefab,
            GameObject[] bodyPrefabs,
            GameObject[] weaponPrefabs,
            GameObject[] hairPrefabs,
            out GameObject newHeroModel)
        {
            newHeroModel = currentHeroModel;

            if (heroRoot == null)
            {
                Debug.LogError("[RebelClauseAssembler] heroRoot is not assigned.");
                return false;
            }

            if (bodyPrefabs == null || costumeIndex < 0 || costumeIndex >= bodyPrefabs.Length || bodyPrefabs[costumeIndex] == null)
            {
                Debug.LogError($"[RebelClauseAssembler] Missing bodyPrefab for costume index {costumeIndex}.");
                return false;
            }

            if (weaponPrefabs == null || costumeIndex >= weaponPrefabs.Length || weaponPrefabs[costumeIndex] == null)
            {
                Debug.LogError($"[RebelClauseAssembler] Missing weaponPrefab for costume index {costumeIndex}.");
                return false;
            }

            if (hairPrefabs == null || costumeIndex >= hairPrefabs.Length || hairPrefabs[costumeIndex] == null)
            {
                Debug.LogError($"[RebelClauseAssembler] Missing hairPrefab for costume index {costumeIndex}.");
                return false;
            }

            if (facialPrefab == null)
            {
                Debug.LogError("[RebelClauseAssembler] facialPrefab is not assigned.");
                return false;
            }

            // Detach & destroy previous model immediately from heroRoot so Animator.Rebind() never binds to a dying child.
            if (currentHeroModel != null)
            {
                DetachAndDestroy(currentHeroModel);
            }

            for (int i = heroRoot.childCount - 1; i >= 0; i--)
            {
                DetachAndDestroy(heroRoot.GetChild(i).gameObject);
            }

            // Instantiate inactive so RebelClauseAssembler.Awake() runs only after attachment fields are assigned.
            bool rootWasActive = heroRoot.gameObject.activeSelf;
            heroRoot.gameObject.SetActive(false);

            GameObject bodyInstance = Instantiate(bodyPrefabs[costumeIndex], heroRoot);
            bodyInstance.name = bodyPrefabs[costumeIndex].name;
            bodyInstance.SetActive(false);
            bodyInstance.transform.localPosition = Vector3.zero;
            bodyInstance.transform.localRotation = Quaternion.identity;
            bodyInstance.transform.localScale = Vector3.one;

            heroRoot.gameObject.SetActive(rootWasActive);

            GameObject hairInstance = Instantiate(hairPrefabs[costumeIndex], bodyInstance.transform);
            hairInstance.name = hairPrefabs[costumeIndex].name;
            hairInstance.transform.localPosition = Vector3.zero;
            hairInstance.transform.localRotation = Quaternion.identity;
            hairInstance.transform.localScale = Vector3.one;

            GameObject facialInstance = Instantiate(facialPrefab, bodyInstance.transform);
            facialInstance.name = facialPrefab.name;
            facialInstance.transform.localPosition = Vector3.zero;
            facialInstance.transform.localRotation = Quaternion.identity;
            facialInstance.transform.localScale = Vector3.one;

            GameObject weaponInstance = Instantiate(weaponPrefabs[costumeIndex], bodyInstance.transform);
            weaponInstance.name = weaponPrefabs[costumeIndex].name;
            weaponInstance.transform.localPosition = Vector3.zero;
            weaponInstance.transform.localRotation = Quaternion.identity;
            weaponInstance.transform.localScale = Vector3.one;

            // Attach and configure RebelClauseAssembler (reusing B06 remap logic without modifying it)
            RebelClauseAssembler assembler = bodyInstance.GetComponent<RebelClauseAssembler>();
            if (assembler == null)
            {
                assembler = bodyInstance.AddComponent<RebelClauseAssembler>();
            }
            assembler.hairRoot = hairInstance;
            assembler.facialRoot = facialInstance;
            assembler.weaponRoot = weaponInstance;
            assembler.syncWornCostumeOnStart = false;

            // Activate -> triggers RebelClauseAssembler.Awake() -> Assemble()
            bodyInstance.SetActive(true);
            if (!Application.isPlaying)
            {
                assembler.Assemble();
            }

            // Normalize hierarchy under heroRoot and bind the single stable Animator on heroRoot.
            newHeroModel = NormalizeModelForHeroRoot(heroRoot, bodyInstance);
            BindHeroRootAnimator(heroRoot, animatorController);
            return true;
        }

        private static GameObject NormalizeModelForHeroRoot(Transform heroRoot, GameObject bodyInstance)
        {
            if (heroRoot == null || bodyInstance == null)
            {
                return bodyInstance;
            }

            // Remove any nested Animator on bodyInstance or its children so only heroRoot's Animator drives the rig.
            Animator[] childAnimators = bodyInstance.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < childAnimators.Length; i++)
            {
                if (childAnimators[i] != null && childAnimators[i].transform != heroRoot)
                {
                    childAnimators[i].enabled = false;
                    if (Application.isPlaying) Destroy(childAnimators[i]);
                    else DestroyImmediate(childAnimators[i]);
                }
            }

            Transform bipRoot = FindTransformByName(bodyInstance.transform, BonePrefix);
            if (bipRoot == null)
            {
                bodyInstance.name = ExpectedAnimRootName;
                return bodyInstance;
            }

            Transform bipParent = bipRoot.parent;
            if (bipParent == bodyInstance.transform)
            {
                // Cos20Advance / Cos21Ash: Bip001 is a direct child of bodyInstance -> rename bodyInstance to ExpectedAnimRootName.
                bodyInstance.name = ExpectedAnimRootName;
                return bodyInstance;
            }

            // Vari05: Bip001 is under an inner wrapper child (Hero_Clause_Traitor_Vari05_Body).
            // Reparent sibling attachments (Hair, Facial) under bipParent, promote bipParent directly under heroRoot,
            // and destroy the empty outer wrapper so path from heroRoot is always ExpectedAnimRootName/Bip001/...
            for (int i = bodyInstance.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = bodyInstance.transform.GetChild(i);
                if (child == bipParent)
                {
                    continue;
                }

                child.SetParent(bipParent, true);
            }

            bipParent.SetParent(heroRoot, true);
            bipParent.name = ExpectedAnimRootName;
            DetachAndDestroy(bodyInstance);
            return bipParent.gameObject;
        }

        private static void BindHeroRootAnimator(Transform heroRoot, RuntimeAnimatorController animatorController)
        {
            if (heroRoot == null)
            {
                return;
            }

            Animator animator = heroRoot.GetComponent<Animator>();
            if (animator == null)
            {
                animator = heroRoot.gameObject.AddComponent<Animator>();
            }

            animator.avatar = null;
            animator.runtimeAnimatorController = animatorController;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.speed = 1f;
            animator.enabled = true;

            if (animator.runtimeAnimatorController != null)
            {
                animator.Rebind();
                animator.Play("Idle", 0, 0f);
                animator.Update(0f);
            }
        }

        private static Transform FindTransformByName(Transform root, string targetName)
        {
            if (root == null) return null;
            if (root.name == targetName) return root;

            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindTransformByName(root.GetChild(i), targetName);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private static void DetachAndDestroy(GameObject obj)
        {
            if (obj == null) return;
            obj.SetActive(false);
            obj.transform.SetParent(null, false);
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }

        public void Assemble()
        {
            Dictionary<string, Transform> bodyBones = CollectBodyBones();
            Transform bodyRootBone = FindBodyRootBone(bodyBones);

            if (bodyRootBone == null)
            {
                Debug.LogError($"[RebelClauseAssembler] Missing root bone '{BonePrefix}' in Body hierarchy.", this);
                return;
            }

            if (hairRoot != null)
            {
                RemapPart(hairRoot, "Hair", bodyBones, bodyRootBone);
            }
            else
            {
                Debug.LogError("[RebelClauseAssembler] hairRoot is not assigned.", this);
            }

            if (facialRoot != null)
            {
                RemapPart(facialRoot, "Facial", bodyBones, bodyRootBone);
            }
            else
            {
                Debug.LogError("[RebelClauseAssembler] facialRoot is not assigned.", this);
            }

            AttachWeapon(bodyBones);
        }

        private Dictionary<string, Transform> CollectBodyBones()
        {
            var bones = new Dictionary<string, Transform>();
            Transform bipRoot = FindBodyBipRoot(transform);
            if (bipRoot != null)
            {
                CollectSubtree(bipRoot, bones);
            }

            return bones;
        }

        private Transform FindBodyBipRoot(Transform current)
        {
            if (IsAttachmentRoot(current))
            {
                return null;
            }

            if (current.name == BonePrefix)
            {
                return current;
            }

            for (int i = 0; i < current.childCount; i++)
            {
                Transform found = FindBodyBipRoot(current.GetChild(i));
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private void CollectSubtree(Transform current, Dictionary<string, Transform> bones)
        {
            if (IsAttachmentRoot(current))
            {
                return;
            }

            if (!bones.ContainsKey(current.name))
            {
                bones.Add(current.name, current);
            }

            for (int i = 0; i < current.childCount; i++)
            {
                CollectSubtree(current.GetChild(i), bones);
            }
        }

        private bool IsAttachmentRoot(Transform candidate)
        {
            return (hairRoot != null && candidate == hairRoot.transform)
                || (facialRoot != null && candidate == facialRoot.transform)
                || (weaponRoot != null && candidate == weaponRoot.transform);
        }

        private Transform FindBodyRootBone(Dictionary<string, Transform> bodyBones)
        {
            if (bodyBones.TryGetValue(BonePrefix, out Transform bipRoot))
            {
                return bipRoot;
            }

            var renderers = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                SkinnedMeshRenderer smr = renderers[i];
                if (IsUnderAttachment(smr.transform))
                {
                    continue;
                }

                if (smr.rootBone != null)
                {
                    return smr.rootBone;
                }
            }

            return null;
        }

        private bool IsUnderAttachment(Transform candidate)
        {
            return (hairRoot != null && candidate.IsChildOf(hairRoot.transform))
                || (facialRoot != null && candidate.IsChildOf(facialRoot.transform))
                || (weaponRoot != null && candidate.IsChildOf(weaponRoot.transform));
        }

        private void RemapPart(
            GameObject partRoot,
            string partLabel,
            Dictionary<string, Transform> bodyBones,
            Transform bodyRootBone)
        {
            SkinnedMeshRenderer[] renderers = partRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (renderers.Length == 0)
            {
                Debug.LogError($"[RebelClauseAssembler] No SkinnedMeshRenderer found in '{partLabel}' ({partRoot.name}).", this);
                return;
            }

            for (int r = 0; r < renderers.Length; r++)
            {
                SkinnedMeshRenderer smr = renderers[r];
                Transform[] oldBones = smr.bones;
                Transform[] newBones = new Transform[oldBones.Length];
                bool hasMissingBone = false;

                for (int i = 0; i < oldBones.Length; i++)
                {
                    Transform oldBone = oldBones[i];
                    if (oldBone == null)
                    {
                        Debug.LogError($"[RebelClauseAssembler] Null bone reference at index {i} in '{partLabel}' ({smr.name}). Stopping remap for this part.", this);
                        hasMissingBone = true;
                        break;
                    }

                    if (!bodyBones.TryGetValue(oldBone.name, out Transform matchedBone))
                    {
                        Debug.LogError($"[RebelClauseAssembler] Missing bone '{oldBone.name}' in Body hierarchy for '{partLabel}' ({smr.name}). Stopping remap for this part.", this);
                        hasMissingBone = true;
                        break;
                    }

                    newBones[i] = matchedBone;
                }

                if (hasMissingBone)
                {
                    return;
                }

                smr.bones = newBones;
                smr.rootBone = bodyRootBone;
            }
        }

        private void AttachWeapon(Dictionary<string, Transform> bodyBones)
        {
            if (weaponRoot == null)
            {
                Debug.LogError("[RebelClauseAssembler] weaponRoot is not assigned.", this);
                return;
            }

            if (!bodyBones.TryGetValue(weaponBoneName, out Transform handBone))
            {
                Debug.LogError($"[RebelClauseAssembler] Missing weapon bone '{weaponBoneName}' in Body hierarchy. Stopping weapon attach.", this);
                return;
            }

            weaponRoot.transform.SetParent(handBone, false);
            weaponRoot.transform.localPosition = Vector3.zero;
            weaponRoot.transform.localRotation = Quaternion.Euler(weaponLocalEulerOffset);
        }
    }
}
